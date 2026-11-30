using System.Threading;
using Nepply.Services;

namespace Nepply;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (TryRunHelperMode(args) is int exitCode)
            return exitCode;

        var app = new App();
        app.InitializeComponent();
        return app.Run();
    }

    /// <summary>
    /// Dispatches helper worker modes before WPF initializes Application/App.xaml.
    /// Returns an exit code when the command line targets a helper mode, or null for the UI session.
    /// </summary>
    internal static int? TryRunHelperMode(string[] args)
    {
        if (args.Length == 1 && args[0] == "--restore-desktop")
        {
            // Keep the owned lease on timeout; never let a blocked native restore
            // keep the recovery process alive indefinitely after managed startup.
            using var deadline = new Timer(_ => Environment.Exit(4), null, TimeSpan.FromSeconds(20), Timeout.InfiniteTimeSpan);
            try
            {
                using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
                using var recoveryMutex = new Mutex(false, ProductIdentity.InstancePrefix + (identity.User?.Value ?? Environment.UserName));
                return (int)DesktopRecovery.Run(
                    () => Helpers.InstanceOwnership.TryAcquire(recoveryMutex),
                    DesktopVisibilityLease.RestorePreviousSession, recoveryMutex.ReleaseMutex);
            }
            catch (Exception ex)
            {
                AppLogger.Error(ex, "Restore Desktop before uninstall");
                return 1;
            }
            finally { AppLogger.FlushAndShutdown(); }
        }

        if (args.Length == 7 && args[0] == "--desktop-host" && int.TryParse(args[6], out var desktopParentId) && desktopParentId > 0)
        {
            try
            {
                DesktopScanProcess.RunHost(args[1], args[2] == "1", args[3] == "1", args[4] == "1", args[5] == "raw", desktopParentId);
                return 0;
            }
            catch (Exception ex)
            {
                AppLogger.Error(ex, "Desktop host");
                return 1;
            }
            finally { AppLogger.FlushAndShutdown(); }
        }

        if (args.Length == 3 && args[0] == "--sensor-host" && int.TryParse(args[2], out var parentId) && parentId > 0)
        {
            try
            {
                Services.Telemetry.SensorProcessProvider.RunHost(args[1], parentId);
                return 0;
            }
            catch (Exception ex)
            {
                AppLogger.Error(ex, "Sensor host");
                return 1;
            }
            finally { AppLogger.FlushAndShutdown(); }
        }

        // Malformed/legacy helper requests must never fall through into a normal desktop session.
        if (args.Any(arg => arg is "--desktop-host" or "--sensor-host" or "--restore-desktop"))
            return 2;

        return null;
    }
}
