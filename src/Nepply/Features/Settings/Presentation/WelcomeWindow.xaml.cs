using System.Windows;
using System.Windows.Input;
using Nepply.Models;
using Nepply.Services;

namespace Nepply.Views;

public partial class WelcomeWindow : Window
{
    private readonly AppSettings _settings;
    internal bool IsGuide { get; }
    /// <param name="guideOnly">Reopened from Settings or the tray: show the guide without first-run choices.</param>
    public WelcomeWindow(AppSettings settings, bool guideOnly = false)
    {
        _settings = settings;
        IsGuide = guideOnly;
        InitializeComponent();
        Modules.Appearance.DialogBackdrop.Attach(this);
        if (guideOnly)
        {
            SetupArea.Visibility = Visibility.Collapsed;
            StartButton.SetResourceReference(ContentProperty, "Loc.Close");
        }
        Loaded += (_, _) => Helpers.DialogPlacement.FitInitial(this);
        EdgeChoice.SelectedIndex = (int)settings.EdgePosition;
        HideIcons.IsChecked = false;
        CheckUpdates.IsChecked = _settings.AutoCheckUpdates;
        // The Store edition updates through Microsoft Store and has no such option.
        if (ProcessPackageIdentity.IsPackaged) CheckUpdates.Visibility = Visibility.Collapsed;
        LanguageChoice.ItemsSource = LocalizationService.Languages;
        LanguageChoice.SelectedValue = settings.Language;
        _languageReady = true;
        RefreshLanguage((int)settings.EdgePosition);
        LocalizationService.Changed += LanguageChanged;
        Closed += (_, _) =>
        {
            LocalizationService.Changed -= LanguageChanged;
            // Only a preview from this window needs undoing; a completed start already saved it.
            if (_previewedLanguage) LocalizationService.Apply(_settings.Language);
        };
    }
    private bool _languageReady, _previewedLanguage;
    internal string SelectedLanguage => LanguageChoice.SelectedValue as string ?? _settings.Language;
    // The first choice is shown live so the rest of the screen is readable before starting.
    private void LanguageChoice_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!_languageReady || LanguageChoice.SelectedValue is not string language || language == LocalizationService.CurrentLanguage) return;
        _previewedLanguage = true;
        LocalizationService.Apply(language);
    }
    private void LanguageChanged()
    {
        // A Windows preference change re-applies the saved language; keep the one being previewed.
        if (_previewedLanguage && LocalizationService.CurrentLanguage != SelectedLanguage)
        {
            LocalizationService.Apply(SelectedLanguage);
            return;
        }
        RefreshLanguage(EdgeChoice.SelectedIndex);
    }
    private void RefreshLanguage(int selected)
    {
        EdgeChoice.ItemsSource = Enum.GetNames<EdgePosition>().Select(LocalizationService.Get).ToArray();
        EdgeChoice.SelectedIndex = selected;
        string hotkey = MainWindow.HotkeyLabel(_settings);
        HotkeyHint.Text = string.Format(LocalizationService.Get("WelcomeHotkey"), hotkey.Length > 0 ? hotkey : LocalizationService.Get("ShortcutNone"));
        ShortcutList.ItemsSource = ShortcutLines(_settings);
    }
    /// <summary>"Action · Key" for every assigned shortcut except show/hide, which has its own line.</summary>
    internal static string[] ShortcutLines(AppSettings settings) => ShortcutBindings.All
        .Where(action => action != ShortcutAction.TogglePanel)
        .Select(action => (Action: action, Gesture: ShortcutBindings.Get(settings, action)))
        .Where(item => !item.Gesture.IsEmpty)
        .Select(item => LocalizationService.Get(SettingsWindow.ShortcutLabelKey(item.Action)) + " · " + item.Gesture)
        .ToArray();
    private void Start_Click(object sender, RoutedEventArgs e)
    {
        if (IsGuide) { Close(); return; }
        try
        {
            OnboardingService.Complete(_settings, (EdgePosition)EdgeChoice.SelectedIndex,
                HideIcons.IsChecked == true, CheckUpdates.IsChecked == true, draft => draft.Save(), SelectedLanguage);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            AppLogger.Error(ex, "Complete onboarding");
            ErrorText.SetResourceReference(System.Windows.Controls.TextBlock.TextProperty, "Loc.WelcomeSaveError");
        }
    }
    private void OpenLocalDocument_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button { Tag: string fileName }) return;
        string? path = SettingsWindow.FindLocalDocument(fileName);
        if (path == null) { ErrorText.SetResourceReference(System.Windows.Controls.TextBlock.TextProperty, "Loc.LocalDocumentMissing"); return; }
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true }); ErrorText.Text = ""; }
        catch (Exception ex) { AppLogger.Error(ex, "Open local documentation"); ErrorText.SetResourceReference(System.Windows.Controls.TextBlock.TextProperty, "Loc.LocalDocumentError"); }
    }
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void DragTitle(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }
}
