using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Windows.Media;
using Nepply.Models;
using Nepply.Services;
using Nepply.ViewModels;
using Nepply.Views;
using Nepply.Modules.Desktop;

/// <summary>Logic and OS-metric checks that need no WPF application; they run in every suite.</summary>
internal static class CoreLogicTests
{
    internal static void Run(Action<string, bool> check)
    {
        check("Rate uses actual elapsed time", SystemMetrics.CalculateRate(4096, 0, 2) == 2048);
        check("Reset counter invalidates rate", SystemMetrics.CalculateRate(100, 200, 1) == null);
        check("Resume gap invalidates rate", SystemMetrics.CalculateRate(4096, 0, 90) == null);
        check("Zero interval invalidates rate", SystemMetrics.CalculateRate(4096, 0, 0) == null);
        check("NaN interval invalidates rate", SystemMetrics.CalculateRate(4096, 0, double.NaN) == null);
        check("Missing sensor remains missing", MetricValue.Valid(null, 0, 100) == null);
        check("NaN sensor rejected", MetricValue.Valid(float.NaN, 0, 100) == null);
        check("Infinity sensor rejected", MetricValue.Valid(float.PositiveInfinity, 0, 100) == null);
        check("Zero RPM valid", MetricValue.Valid(0, 0, 30000) == 0);
        check("Invalid temperature rejected", MetricValue.Valid(0, 1, 130) == null);
        check("Missing network not formatted as zero", HardwareMonitorViewModel.FormatSpeed(null) == "—");
        check("Speed units binary", HardwareMonitorViewModel.FormatSpeed(1048576).Contains("MiB/s"));
        var settings = new AppSettings { PanelWidth = -5, Theme = (ThemeOption)99, PanelOpacity = double.NaN, MonitorUpdateIntervalMs = 0 };
        settings.Validate();
        check("Settings bounds and invalid enums", settings.PanelWidth == 320 && settings.Theme == ThemeOption.System && settings.PanelOpacity == 0.98 && settings.MonitorUpdateIntervalMs == 1000);
        var shiftOnly = new AppSettings { HotkeyModifiers = 4, HotkeyKey = 32 }; shiftOnly.Validate();
        var altShift = new AppSettings { HotkeyModifiers = 5, HotkeyKey = 32 }; altShift.Validate();
        check("Saved hotkey without Ctrl or Alt becomes unassigned", shiftOnly.HotkeyModifiers == 0 && shiftOnly.HotkeyKey == 0 && altShift.HotkeyModifiers == 5);
        check("Every allowed hotkey modifier set includes Ctrl or Alt", new[] { 1, 2, 3, 5, 6, 7 }.All(value =>
            { var s = new AppSettings { HotkeyModifiers = value, HotkeyKey = 32 }; s.Validate(); return s.HotkeyModifiers == value; }));
        var oversized = new AppSettings
        {
            GpuIdentifier = new string('g', 2049),
            IntegratedGpuIdentifier = new string('i', 4096),
            MonitorDevice = new string('m', 5000),
            NetworkInterfaceId = new string('n', 3000)
        };
        oversized.Validate();
        var limitGpu = new string('g', AppSettings.MaximumIdentifierLength);
        var atLimit = new AppSettings { GpuIdentifier = limitGpu, NetworkInterfaceId = null! }; atLimit.Validate();
        check("Oversized device identifiers fall back to automatic selection", oversized.GpuIdentifier == "" && oversized.IntegratedGpuIdentifier == ""
            && oversized.MonitorDevice == "" && oversized.NetworkInterfaceId == "" && atLimit.GpuIdentifier == limitGpu && atLimit.NetworkInterfaceId == "");
        var rc2Primary = new AppSettings { GpuDisplay = GpuDisplayMode.Primary, GpuIdentifier = "/gpu-nvidia/0", IntegratedGpuIdentifier = "/gpu-intel-integrated/0/0" };
        rc2Primary.Validate();
        var rc2Secondary = new AppSettings { GpuDisplay = GpuDisplayMode.Secondary, GpuIdentifier = "dxcore:10de:2684:1", IntegratedGpuIdentifier = "/gpu-amd/0" };
        rc2Secondary.Validate();
        var current = new AppSettings { GpuDisplay = GpuDisplayMode.Primary, GpuIdentifier = "dxcore:1002:1636:0" };
        current.Validate();
        check("A GPU chosen in rc.2 (old identifier) falls back to showing every GPU instead of none",
            rc2Primary.GpuIdentifier == "" && rc2Primary.IntegratedGpuIdentifier == "" && rc2Primary.GpuDisplay == GpuDisplayMode.All
            && rc2Secondary.IntegratedGpuIdentifier == "" && rc2Secondary.GpuIdentifier == "dxcore:10de:2684:1" && rc2Secondary.GpuDisplay == GpuDisplayMode.All);
        check("A GPU chosen with the current identifier is kept",
            current.GpuIdentifier == "dxcore:1002:1636:0" && current.GpuDisplay == GpuDisplayMode.Primary);
        var copy = settings.Clone(); copy.PanelWidth = 500;
        check("Settings draft isolated", settings.PanelWidth == 320);
        var legacy = new AppSettings { PanelHeight = 520, GridCellWidth = double.NaN, GridCellHeight = double.PositiveInfinity }; legacy.Validate();
        check("Legacy layout migrates once", legacy.PanelHeight == 320 && legacy.LayoutVersion == 1);
        check("Invalid grid values normalized", legacy.GridCellWidth == 88 && legacy.GridCellHeight == 90);
        legacy.PanelHeight = 520; legacy.Validate();
        check("Custom height survives subsequent validation", legacy.PanelHeight == 520);
        check("Disk percentage derived", new DiskDriveInfo("C:", "System", 50, 200).UsagePercent == 25);
        var screen = new Nepply.Helpers.DisplayScreen("test", -1920, 0, 0, 1080, 1, false);
        check("Edge rectangle excludes adjacent display", screen.Contains(-1, 200) && !screen.Contains(0, 200) && !screen.Contains(-1921, 200));
        var friendlyScreens = SettingsWindow.BuildScreenChoices(
            [
                new Nepply.Helpers.DisplayScreen(@"\\.\DISPLAY1", 0, 0, 1920, 1080, 1, true) { Name = "Dell U2720Q" },
                new Nepply.Helpers.DisplayScreen(@"\\.\DISPLAY2", 1920, 0, 3840, 1080, 1, false) { Name = "LG UltraGear" },
                new Nepply.Helpers.DisplayScreen(@"\\.\DISPLAY3", 3840, 0, 5760, 1080, 1, false) { Name = null! }
            ], "");
        check("Display settings show friendly monitor names when distinct and fall back to device name when unnamed",
            friendlyScreens.Length == 4 && friendlyScreens[1].Id == @"\\.\DISPLAY1"
            && friendlyScreens[1].Name == "Dell U2720Q · Chính"
            && friendlyScreens[2].Id == @"\\.\DISPLAY2" && friendlyScreens[2].Name == "LG UltraGear"
            && friendlyScreens[3].Id == @"\\.\DISPLAY3" && friendlyScreens[3].Name == "DISPLAY3");
        var duplicateFriendlyScreens = SettingsWindow.BuildScreenChoices(
            [
                new Nepply.Helpers.DisplayScreen(@"\\.\DISPLAY1", 0, 0, 1920, 1080, 1, true) { Name = "Dell U2720Q" },
                new Nepply.Helpers.DisplayScreen(@"\\.\DISPLAY2", 1920, 0, 3840, 1080, 1, false) { Name = "Dell U2720Q" }
            ], "");
        check("Display settings disambiguate identical friendly monitor names",
            duplicateFriendlyScreens.Length == 3
            && duplicateFriendlyScreens[1].Name == "Dell U2720Q (DISPLAY1) · Chính"
            && duplicateFriendlyScreens[2].Name == "Dell U2720Q (DISPLAY2)");
        SettingsWindow.NetworkAdapterOption[] networkFixtures =
        [
            new("wifi", "Wi-Fi", "Intel(R) Dual Band Wireless-AC 8260", System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211, System.Net.NetworkInformation.OperationalStatus.Up),
            new("vpn", "WireGuard", "WireGuard Tunnel", System.Net.NetworkInformation.NetworkInterfaceType.Tunnel, System.Net.NetworkInformation.OperationalStatus.Up),
            new("loop", "Loopback Pseudo-Interface 1", "Software Loopback Interface 1", System.Net.NetworkInformation.NetworkInterfaceType.Loopback, System.Net.NetworkInformation.OperationalStatus.Up),
            new("npcap-loop", "Ethernet 2", "Npcap Loopback Adapter", System.Net.NetworkInformation.NetworkInterfaceType.Ethernet, System.Net.NetworkInformation.OperationalStatus.Up),
            new("wsl", "vEthernet (WSL)", "Hyper-V Virtual Ethernet Adapter", System.Net.NetworkInformation.NetworkInterfaceType.Ethernet, System.Net.NetworkInformation.OperationalStatus.Up),
            new("wifidirect", "Local Area Connection* 1", "Microsoft Wi-Fi Direct Virtual Adapter", System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211, System.Net.NetworkInformation.OperationalStatus.Up),
            new("eth-down", "Ethernet", "Realtek Gaming 2.5GbE Family Controller", System.Net.NetworkInformation.NetworkInterfaceType.Ethernet, System.Net.NetworkInformation.OperationalStatus.Down)
        ];
        var networkChoices = SettingsWindow.BuildNetworkChoices(networkFixtures, "eth-down");
        check("Network settings keep active physical and VPN adapters while filtering down, loopback and virtual host switches",
            networkChoices.Select(c => c.Id).SequenceEqual(["", "wifi", "vpn", "eth-down"])
            && networkChoices.Single(c => c.Id == "eth-down").Name == "Ethernet · chưa kết nối");
        var savedVirtualChoices = SettingsWindow.BuildNetworkChoices(networkFixtures, "WSL");
        check("Saved active virtual network adapter retains its friendly name without disconnected label",
            savedVirtualChoices.Single(c => c.Id == "WSL").Name == "vEthernet (WSL)");
        SystemMetrics.NetworkAdapterCandidate[] autoNetworkFixtures =
        [
            new("npcap", "Ethernet 2", "Npcap Loopback Adapter", System.Net.NetworkInformation.NetworkInterfaceType.Ethernet, System.Net.NetworkInformation.OperationalStatus.Up, true, 10_000_000_000),
            new("kdnet", "Ethernet 3", "Microsoft Kernel Debug Network Adapter", System.Net.NetworkInformation.NetworkInterfaceType.Ethernet, System.Net.NetworkInformation.OperationalStatus.Up, true, 10_000_000_000),
            new("wsl", "vEthernet (WSL)", "Hyper-V Virtual Ethernet Adapter", System.Net.NetworkInformation.NetworkInterfaceType.Ethernet, System.Net.NetworkInformation.OperationalStatus.Up, true, 10_000_000_000),
            new("vpn", "WireGuard", "WireGuard Tunnel", System.Net.NetworkInformation.NetworkInterfaceType.Tunnel, System.Net.NetworkInformation.OperationalStatus.Up, true, 100_000_000_000),
            new("wifi", "Wi-Fi", "Intel(R) Dual Band Wireless-AC 8260", System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211, System.Net.NetworkInformation.OperationalStatus.Up, true, 866_000_000),
            new("eth-down", "Ethernet", "Realtek Gaming 2.5GbE Family Controller", System.Net.NetworkInformation.NetworkInterfaceType.Ethernet, System.Net.NetworkInformation.OperationalStatus.Down, true, 2_500_000_000)
        ];
        check("Auto network selection excludes loopback, kernel debug and virtual host switches and prefers physical adapter with gateway over high-speed tunnel",
            SystemMetrics.SelectNetworkAdapterId(autoNetworkFixtures, "") == "wifi");
        check("Auto network selection falls back to active VPN when no physical adapter is up",
            SystemMetrics.SelectNetworkAdapterId(autoNetworkFixtures.Where(a => a.Id != "wifi"), "") == "vpn");
        check("Explicit network selection honors case-insensitive active ID and rejects down adapter",
            SystemMetrics.SelectNetworkAdapterId(autoNetworkFixtures, "VPN") == "vpn"
            && SystemMetrics.SelectNetworkAdapterId(autoNetworkFixtures, "eth-down") == null);
        check("Shell context menu query flags add CMF_EXTENDEDVERBS only when requested",
            Nepply.Helpers.ShellContextMenu.BuildQueryFlags(false) == Nepply.Helpers.ShellContextMenu.CMF_NORMAL
            && Nepply.Helpers.ShellContextMenu.BuildQueryFlags(true) == Nepply.Helpers.ShellContextMenu.CMF_EXTENDEDVERBS);
        var invokePoint = new Nepply.Helpers.NativeInterop.POINT { X = 320, Y = 480 };
        var normalInvoke = Nepply.Helpers.ShellContextMenu.BuildInvokeInfo((IntPtr)42, 7, invokePoint, System.Windows.Input.ModifierKeys.None);
        var modifiedInvoke = Nepply.Helpers.ShellContextMenu.BuildInvokeInfo((IntPtr)42, 7, invokePoint, System.Windows.Input.ModifierKeys.Shift | System.Windows.Input.ModifierKeys.Control);
        check("Shell context menu invoke sets Unicode, ptInvoke, verb offset and modifier masks",
            normalInvoke.cbSize == System.Runtime.InteropServices.Marshal.SizeOf<Nepply.Helpers.NativeInterop.CMINVOKECOMMANDINFOEX>()
            && normalInvoke.fMask == (Nepply.Helpers.ShellContextMenu.CMIC_MASK_UNICODE | Nepply.Helpers.ShellContextMenu.CMIC_MASK_PTINVOKE)
            && normalInvoke.lpVerb == (IntPtr)6 && normalInvoke.lpVerbW == (IntPtr)6
            && normalInvoke.ptInvoke.X == 320 && normalInvoke.ptInvoke.Y == 480
            && modifiedInvoke.fMask == (Nepply.Helpers.ShellContextMenu.CMIC_MASK_UNICODE | Nepply.Helpers.ShellContextMenu.CMIC_MASK_PTINVOKE
                | Nepply.Helpers.ShellContextMenu.CMIC_MASK_SHIFT_DOWN | Nepply.Helpers.ShellContextMenu.CMIC_MASK_CONTROL_DOWN));
        check("Snapshot collection immutable", typeof(HardwareInfoSnapshot).GetProperty("Drives")!.PropertyType == typeof(ImmutableArray<DiskDriveInfo>));

        var memory = SystemMetrics.ReadMemory();
        check("Windows RAM coherent", memory.Total > 0 && memory.Used >= 0 && memory.Used <= memory.Total && Math.Abs(memory.Load!.Value - memory.Used!.Value / memory.Total!.Value * 100) < 0.01);
        var monitor = new HardwareMonitorService(1000);
        monitor.Configure(new AppSettings { HardwareSensorsEnabled = false, EcoMode = false, MonitorUpdateIntervalMs = 1000 }, true);
        using var sampled = new ManualResetEventSlim();
        var snapshots = new List<HardwareInfoSnapshot>();
        monitor.HardwareUpdated += value => { lock (snapshots) { snapshots.Add(value); if (snapshots.Count >= 3) sampled.Set(); } };
        monitor.Start();
        check("Monitor publishes three frames", sampled.Wait(10000));
        lock (snapshots)
        {
            check("Sequences monotonic", snapshots.Zip(snapshots.Skip(1), (a, b) => b.Sequence > a.Sequence).All(x => x));
            check("Physical RAM total stable", snapshots.Count >= 3 && snapshots.Max(x => x.RamTotalGB) == snapshots.Min(x => x.RamTotalGB));
            check("Disabled native sensors remain unavailable", snapshots.All(x => x.Hardware.CpuTemp == null));
        }
        var stopwatch = Stopwatch.StartNew(); monitor.Dispose(); stopwatch.Stop();
        // A blocking dispose waits for a sampling cycle (1.5 s); 500 ms leaves room for slow CI runners.
        check("Dispose returns without UI wait", stopwatch.ElapsedMilliseconds < 500);
        monitor.Dispose(); monitor.Configure(new AppSettings(), true); monitor.Start();
        check("Repeated teardown and late configuration do not throw", true);
        using (var cold = new HardwareMonitorService()) { cold.Dispose(); cold.Start(); }
        check("Dispose before start is safe", true);
        TelemetryFreshnessTests.RunRecovery(check);
        using (var broken = new HardwareMonitorService(() => throw new IOException("Injected provider failure"), 1000))
        {
            broken.Configure(new AppSettings { EcoMode = false, MonitorUpdateIntervalMs = 1000 }, true);
            using var healthyWindows = new ManualResetEventSlim();
            broken.HardwareUpdated += frame => { if (frame.Sequence >= 3 && frame.Hardware.Error != null && frame.RamTotalGB > 0) healthyWindows.Set(); };
            broken.Start();
            check("Provider failure does not stop Windows metrics", healthyWindows.Wait(7000));
        }

        using (var cadence = new HardwareMonitorService())
        {
            cadence.Configure(new AppSettings { HardwareSensorsEnabled = false, EcoMode = false, MonitorUpdateIntervalMs = 10000 }, true);
            using var ready = new ManualResetEventSlim(); cadence.HardwareUpdated += _ => ready.Set(); cadence.Start();
            check("Slow cadence initializes immediately", ready.Wait(5000));
            long beforeChange = cadence.WindowsSampleCount;
            cadence.Configure(new AppSettings { HardwareSensorsEnabled = false, EcoMode = false, MonitorUpdateIntervalMs = 1000 }, true);
            check("Interval applies without restart", SpinWait.SpinUntil(() => cadence.WindowsSampleCount >= beforeChange + 2, 3500));
            long beforeHidden = cadence.WindowsSampleCount;
            cadence.Configure(new AppSettings { HardwareSensorsEnabled = false, EcoMode = true, SuspendMonitorWhenHidden = false, MonitorUpdateIntervalMs = 1000 }, false);
            check("Hidden configuration wakes sampler once", SpinWait.SpinUntil(() => cadence.WindowsSampleCount > beforeHidden, 3000));
            long hiddenCount = cadence.WindowsSampleCount;
            Thread.Sleep(1500);
            check("Hidden eco cadence does not retain one-second polling", cadence.WindowsSampleCount == hiddenCount);
        }

        check("Home namespace rejected", !ShellDesktopReader.IsDesktopSystemIcon("::{F874310E-B6B7-47DC-BC84-B9E6B38F5903}"));
        check("Libraries namespace rejected", !ShellDesktopReader.IsDesktopSystemIcon("::{031E4825-7B94-4DC3-B131-E946B44C8DD5}"));
        check("Unsupported AMD metric rejected", AmdTelemetry.ValidateMetric(0, 45, 1, 130) == null);
        check("Invalid AMD temperature rejected", AmdTelemetry.ValidateMetric(1, 0, 1, 130) == null);
        check("Supported AMD temperature retained", AmdTelemetry.ValidateMetric(1, 45, 1, 130) == 45);
        check("HSV red converts to RGB", ColorField.FromHsv(0, 1, 1) == Colors.Red);
        check("HSV hue wraps", ColorField.FromHsv(360, 1, 1) == Colors.Red);
        check("HSV white and black endpoints", ColorField.FromHsv(100, 0, 1) == Colors.White && ColorField.FromHsv(100, 1, 0) == Colors.Black);
        var layoutDraft = new AppSettings(); var layoutClone = layoutDraft.Clone(); layoutClone.WidgetOrder[0] = "network";
        check("Layout settings clone isolated", layoutDraft.WidgetOrder[0] == "summary");
        layoutClone.WidgetOrder = ["network", "invalid", "network"]; layoutClone.Validate();
        check("Widget order normalized without retired details", layoutClone.WidgetOrder.SequenceEqual(new[] { "network", "summary", "gpus" }));

        check("Different shortcut paths are distinct", ShellDesktopReader.Identity(new DesktopIcon { Path = "C:\\User\\Chrome.lnk" }) != ShellDesktopReader.Identity(new DesktopIcon { Path = "C:\\Public\\Chrome.lnk" }));
        var gate = new EdgeActivationGate();
        check("Edge dwell waits", !gate.Update(true, true, false, 0, 120));
        check("Edge dwell opens once", gate.Update(true, true, false, 120, 120));
        check("Stationary edge never reopens", !gate.Update(true, true, false, 10000, 120));
        check("Release hysteresis prevents jitter", !gate.Update(false, true, false, 11000, 120) && !gate.Update(true, true, false, 12000, 0));
        gate.Update(false, false, false, 13000, 120);
        check("Leaving edge rearms reveal", gate.Update(true, true, false, 14000, 0));
        check("Animation cannot trigger reveal", !gate.Update(true, true, true, 15000, 0));
        check("Auto hide cancels false leave while pointer remains inside",
            AutoHidePolicy.Decide(false, false, false, true) == AutoHideAction.Cancel);
        check("Auto hide restarts full delay after animation",
            AutoHidePolicy.Decide(false, false, true, false) == AutoHideAction.RestartCountdown);
        check("Pinned and suppressed panels cancel pending hide",
            AutoHidePolicy.Decide(true, false, false, false) == AutoHideAction.Cancel
            && AutoHidePolicy.Decide(false, true, false, false) == AutoHideAction.Cancel);
        check("Stable pointer outside permits hide",
            AutoHidePolicy.Decide(false, false, false, false) == AutoHideAction.Hide);
        check("Installed RAM at least OS usable", SystemMetrics.ReadInstalledMemory() >= memory.Total);

        // Static Program.Main helper dispatch (must reject malformed worker args without booting WPF).
        check("Helper mode returns null for normal UI arguments", Nepply.Program.TryRunHelperMode([]) == null && Nepply.Program.TryRunHelperMode(["--show"]) == null);
        check("Malformed helper mode exits with code 2",
            Nepply.Program.TryRunHelperMode(["--desktop-host", "pipe"]) == 2
            && Nepply.Program.TryRunHelperMode(["--sensor-host", "pipe", "not-a-pid"]) == 2
            && Nepply.Program.TryRunHelperMode(["--sensor-host", "pipe", "0"]) == 2
            && Nepply.Program.TryRunHelperMode(["--restore-desktop", "extra"]) == 2);

        // Session lock & display sleep hibernation gate + POWERBROADCAST_SETTING parser.
        var activity = new Nepply.Helpers.SessionActivityGate();
        check("Session activity starts active", !activity.IsSuspended);
        check("Session lock suspends polling", activity.UpdateSessionLock(true) && activity.IsSuspended);
        check("Display off while locked stays suspended without duplicate transition", !activity.UpdateDisplayState(0) && activity.IsSuspended);
        check("Session unlock while display remains off stays suspended", !activity.UpdateSessionLock(false) && activity.IsSuspended);
        check("Display dim wakes polling once unlocked", activity.UpdateDisplayState(2) && !activity.IsSuspended);
        check("Display off alone suspends and on resumes", activity.UpdateDisplayState(0) && activity.IsSuspended && activity.UpdateDisplayState(1) && !activity.IsSuspended);
        IntPtr broadcast = System.Runtime.InteropServices.Marshal.AllocHGlobal(24);
        try
        {
            byte[] guid = Nepply.Helpers.SessionActivityGate.GuidConsoleDisplayState.ToByteArray();
            System.Runtime.InteropServices.Marshal.Copy(guid, 0, broadcast, 16);
            System.Runtime.InteropServices.Marshal.WriteInt32(broadcast, 16, 4);
            System.Runtime.InteropServices.Marshal.WriteInt32(broadcast, 20, 0);
            check("Console display off broadcast parses", Nepply.Helpers.SessionActivityGate.TryParseConsoleDisplayState(broadcast, out uint parsedOff) && parsedOff == 0);
            System.Runtime.InteropServices.Marshal.WriteInt32(broadcast, 20, 1);
            check("Console display on broadcast parses", Nepply.Helpers.SessionActivityGate.TryParseConsoleDisplayState(broadcast, out uint parsedOn) && parsedOn == 1);
            System.Runtime.InteropServices.Marshal.WriteInt32(broadcast, 16, 2);
            check("Short power broadcast payload rejected", !Nepply.Helpers.SessionActivityGate.TryParseConsoleDisplayState(broadcast, out _));
            System.Runtime.InteropServices.Marshal.Copy(Guid.NewGuid().ToByteArray(), 0, broadcast, 16);
            System.Runtime.InteropServices.Marshal.WriteInt32(broadcast, 16, 4);
            check("Unrelated power broadcast GUID ignored", !Nepply.Helpers.SessionActivityGate.TryParseConsoleDisplayState(broadcast, out _));
        }
        finally { System.Runtime.InteropServices.Marshal.FreeHGlobal(broadcast); }

        // Windows EcoQoS toggle and clean restore.
        check("EcoQoS toggles and restores cleanly", Nepply.Helpers.ProcessEfficiency.SetEcoQoS(true) && Nepply.Helpers.ProcessEfficiency.SetEcoQoS(false));

        // Desktop directory fingerprint change detection.
        string fpDir = Path.Combine(Path.GetTempPath(), "nepply-fp-" + Guid.NewGuid().ToString("N"));
        try
        {
            check("Missing directory fingerprint returns null", DesktopDirectoryFingerprint.Compute(fpDir) == null);
            Directory.CreateDirectory(fpDir);
            string? emptyDigest = DesktopDirectoryFingerprint.Compute(fpDir);
            check("Empty directory produces stable fingerprint", !string.IsNullOrEmpty(emptyDigest) && emptyDigest == DesktopDirectoryFingerprint.Compute(fpDir));
            string fpFile = Path.Combine(fpDir, "item.txt");
            File.WriteAllText(fpFile, "a");
            string? afterAdd = DesktopDirectoryFingerprint.Compute(fpDir);
            check("Added file changes directory fingerprint", afterAdd != null && afterAdd != emptyDigest);
            File.SetAttributes(fpFile, FileAttributes.Hidden);
            string? afterAttr = DesktopDirectoryFingerprint.Compute(fpDir);
            check("Attribute change updates directory fingerprint", afterAttr != null && afterAttr != afterAdd);
            File.SetAttributes(fpFile, FileAttributes.Normal);
            File.WriteAllText(fpFile, "longer-content");
            string? afterWrite = DesktopDirectoryFingerprint.Compute(fpDir);
            check("Modified file updates directory fingerprint", afterWrite != null && afterWrite != afterAttr);
        }
        finally { if (Directory.Exists(fpDir)) Directory.Delete(fpDir, true); }

        // ExplorerDesktopVisibility delayed toggle settle & SHGetSettings read.
        int settlePolls = 0;
        check("Desktop visibility settle catches delayed Explorer toggle without double toggle",
            ExplorerDesktopVisibility.WaitForVisibilitySettle(() => ++settlePolls >= 3, true, maxSteps: 5, stepDelayMs: 1, sleep: _ => { })
            && settlePolls == 3);
        check("Desktop visibility settle fails closed when Explorer never flips",
            !ExplorerDesktopVisibility.WaitForVisibilitySettle(() => false, true, maxSteps: 3, stepDelayMs: 1, sleep: _ => { }));
        _ = ExplorerDesktopVisibility.ReadShellIconsVisible();
        check("SHGetSettings SSF_HIDEICONS reads without throwing", true);

        // DesktopIconService bounded UI shutdown (F-17: hung guardian cannot block Dispose indefinitely).
        string leasePath = Path.Combine(Path.GetTempPath(), "nepply-shutdown-cap-" + Guid.NewGuid().ToString("N"), "Nepply", "desktop-visibility.lease");
        try
        {
            var stalledTcs = new TaskCompletionSource<IDesktopGuardianSession>(TaskCreationOptions.RunContinuationsAsynchronously);
            var lease = new DesktopVisibilityLease(new ToggleOnlyVisibility(), leasePath);
            var guarded = new GuardedDesktopVisibility(new ToggleOnlyVisibility(), lease, async token =>
            {
                await Task.Delay(TimeSpan.FromSeconds(15), CancellationToken.None);
                return await stalledTcs.Task;
            }, (_, _) => { });
            using var service = new DesktopIconService(guarded, lease, _ => Task.FromResult(new List<DesktopIcon>()));
            var hidePending = service.SetDesktopIconsHiddenAsync(true);
            Thread.Sleep(50);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            service.Dispose();
            sw.Stop();
            check($"DesktopIconService Dispose bounds stalled restore wait ({sw.ElapsedMilliseconds} ms)", sw.ElapsedMilliseconds < 4000);
        }
        finally
        {
            string? dir = Path.GetDirectoryName(Path.GetDirectoryName(leasePath));
            if (dir != null && Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        // Stage 3 UX: SearchScorer ranking, acronym & typo tolerance, PinnedPaths, 4-chip categories, and SHIL_JUMBO corner-stamp guard.
        int exactScore = SearchText.Score("Code", SearchText.Words("code"));
        int prefixScore = SearchText.Score("Code Insiders", SearchText.Words("code"));
        int acronymScore = SearchText.Score("Visual Studio Code", SearchText.Words("vsc"));
        int wordPrefixScore = SearchText.Score("My Code Notes", SearchText.Words("code"));
        int substringScore = SearchText.Score("XcodeBuild", SearchText.Words("code"));
        int typoScore = SearchText.Score("Chrome", SearchText.Words("chorme"));
        check("SearchScorer ranks Exact > Prefix > Acronym > WordPrefix > Substring > Typo",
            exactScore > prefixScore && prefixScore > acronymScore && acronymScore > wordPrefixScore
            && wordPrefixScore > substringScore && substringScore > typoScore && typoScore > 0);
        check("SearchScorer rejects short typo false positives",
            SearchText.Score("Tài liệu", SearchText.Words("tai anh")) == 0);

        var pinSettings = new AppSettings();
        var pinVm = new Nepply.ViewModels.DesktopIconViewModel();
        var appItem = new DesktopIcon { Name = "Visual Studio Code", Path = @"C:\Desktop\VSCode.lnk" };
        var folderItem = new DesktopIcon { Name = "Projects", Path = @"C:\Desktop\Projects", IsDirectory = true };
        var fileItem = new DesktopIcon { Name = "Notes.md", Path = @"C:\Desktop\Notes.md" };
        typeof(Nepply.ViewModels.DesktopIconViewModel)
            .GetField("_settings", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(pinVm, pinSettings);
        typeof(Nepply.ViewModels.DesktopIconViewModel)
            .GetField("_all", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(pinVm, new[] { appItem, folderItem, fileItem });
        pinVm.RefreshOrder();
        check("Pinning floats item to top of grid and sets IsPinned",
            pinVm.TogglePin(fileItem.Path) && fileItem.IsPinned && ReferenceEquals(pinVm.Icons[0], fileItem));
        pinVm.Category = DesktopItemCategory.Folders;
        check("Folders chip filters exclusively to directories",
            pinVm.Icons.Count == 1 && ReferenceEquals(pinVm.Icons[0], folderItem));
        pinVm.Category = DesktopItemCategory.Apps;
        check("Apps chip filters shortcuts and executables",
            pinVm.Icons.Count == 1 && ReferenceEquals(pinVm.Icons[0], appItem));
        pinVm.Category = DesktopItemCategory.Files;
        check("Files chip filters regular files",
            pinVm.Icons.Count == 1 && ReferenceEquals(pinVm.Icons[0], fileItem));
        pinVm.Category = DesktopItemCategory.All;
        check("Unpinning restores original item order",
            pinVm.TogglePin(fileItem.Path) && !fileItem.IsPinned && ReferenceEquals(pinVm.Icons[0], appItem));

        byte[] cornerStampPixels = new byte[256 * 256 * 4];
        cornerStampPixels[(10 * 256 + 10) * 4 + 3] = 255;
        var cornerStamp = System.Windows.Media.Imaging.BitmapSource.Create(256, 256, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, cornerStampPixels, 256 * 4);
        check("SHIL_JUMBO corner-stamp detector rejects 48x48 top-left stamp", !DesktopEntryReader.HasPixelsOutsideTopLeft(cornerStamp));

        byte[] fullJumboPixels = new byte[256 * 256 * 4];
        fullJumboPixels[(180 * 256 + 180) * 4 + 3] = 255;
        var fullJumbo = System.Windows.Media.Imaging.BitmapSource.Create(256, 256, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, fullJumboPixels, 256 * 4);
        var scaledJumbo = DesktopEntryReader.DownscaleIcon(fullJumbo);
        check("SHIL_JUMBO detector accepts real 256x256 icon and downscales to 88x88 frozen bitmap",
            DesktopEntryReader.HasPixelsOutsideTopLeft(fullJumbo)
            && scaledJumbo.IsFrozen && scaledJumbo.PixelWidth == DesktopEntryReader.HighDpiIconPixels && scaledJumbo.PixelHeight == DesktopEntryReader.HighDpiIconPixels);

        // Stage 3 Clean-Room User-Mode Telemetry: PDH GPU Engine LUID parser, PowerProf clock, and UserModeHardwareProvider smoke test.
        check("PDH GPU engine parser extracts 64-bit LUID and physical engine key",
            Nepply.Services.Telemetry.PdhTelemetry.TryParseGpuEngineInstance(
                "pid_4812_luid_0x00000000_0x00014A2B_phys_0_eng_3_engtype_3D",
                out ulong parsedLuid,
                out string parsedEngine)
            && parsedLuid == Nepply.Services.Telemetry.GpuAdapterCatalog.PackLuid(0, 0x00014A2Bu)
            && parsedEngine == "phys_0_eng_3_engtype_3D");
        check("PDH GPU engine parser rejects malformed and zero-LUID instances",
            !Nepply.Services.Telemetry.PdhTelemetry.TryParseGpuEngineInstance("pid_100_noluid", out _, out _)
            && !Nepply.Services.Telemetry.PdhTelemetry.TryParseGpuEngineInstance("pid_100_luid_0x00000000_0x00000000_phys_0", out _, out _));

        using (var userModeProvider = new Nepply.Services.Telemetry.UserModeHardwareProvider())
        {
            var reading = userModeProvider.Read(new AppSettings());
            var catalog = Nepply.Services.Telemetry.GpuAdapterCatalog.ReadDetailed();
            check("UserModeHardwareProvider reads non-empty CPU identity and valid clock without Ring-0 driver",
                !string.IsNullOrWhiteSpace(reading.CpuName)
                && (reading.CpuClockMHz == null || reading.CpuClockMHz is >= 1f and <= 15000f)
                && (reading.CpuTemp == null || reading.CpuTemp is >= 1f and <= 130f)
                && reading.Gpus.Length == catalog.DistinctBy(c => c.Id).Count());
        }
    }

    private sealed class ToggleOnlyVisibility : IDesktopVisibility
    {
        public bool Visible { get; set; } = true;
        public bool? IsVisible() => Visible;
        public bool SetVisible(bool visible) { Visible = visible; return true; }
    }
}
