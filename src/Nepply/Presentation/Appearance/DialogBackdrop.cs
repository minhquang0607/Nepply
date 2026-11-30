using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Nepply.Modules.Appearance;

/// <summary>
/// Requests hardware-anti-aliased DWM rounded corners (DWMWCP_ROUND) on secondary custom-chrome dialogs on Windows 11.
/// Safely ignored on Windows 10 builds that do not recognize attribute 33.
/// </summary>
internal static class DialogBackdrop
{
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpRound = 2;

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int pvAttribute, int cbAttribute);

    internal static void Attach(Window window)
    {
        window.SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero) return;
            int preference = DwmwcpRound;
            _ = DwmSetWindowAttribute(handle, DwmwaWindowCornerPreference, ref preference, sizeof(int));
        };
    }
}
