using System.Runtime.InteropServices;
using System.Windows.Interop;
using Microsoft.Win32;

namespace Nepply.Helpers;

/// <summary>Tracks whether interactive pointer polling should pause due to session lock or display sleep.</summary>
internal sealed class SessionActivityGate
{
    internal const int WmPowerBroadcast = 0x0218;
    internal const int PbtPowerSettingChange = 0x8013;
    internal const uint PowerMonitorOff = 0;
    internal static readonly Guid GuidConsoleDisplayState = new("6FE69556-704A-47A0-8F24-C28D936FDA47");

    public bool IsSessionLocked { get; private set; }
    public bool IsDisplayOff { get; private set; }
    public bool IsSuspended => IsSessionLocked || IsDisplayOff;

    public bool UpdateSessionLock(bool locked)
    {
        bool before = IsSuspended;
        IsSessionLocked = locked;
        return before != IsSuspended;
    }

    public bool UpdateDisplayState(uint displayState)
    {
        bool before = IsSuspended;
        IsDisplayOff = displayState == PowerMonitorOff;
        return before != IsSuspended;
    }

    // POWERBROADCAST_SETTING layout: Guid (16 bytes) + DWORD DataLength (4 bytes) + Data[1] (offset 20).
    internal static bool TryParseConsoleDisplayState(IntPtr lParam, out uint state)
    {
        state = 1;
        if (lParam == IntPtr.Zero) return false;
        byte[] guidBytes = new byte[16];
        Marshal.Copy(lParam, guidBytes, 0, 16);
        if (new Guid(guidBytes) != GuidConsoleDisplayState) return false;
        int dataLength = Marshal.ReadInt32(lParam, 16);
        if (dataLength < 4) return false;
        state = unchecked((uint)Marshal.ReadInt32(lParam, 20));
        return true;
    }
}

/// <summary>Subscribes to Windows session lock and console display power broadcasts for a window handle.</summary>
internal sealed class DisplayPowerWatcher : IDisposable
{
    private const uint DeviceNotifyWindowHandle = 0;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr RegisterPowerSettingNotification(IntPtr recipient, ref Guid powerSettingGuid, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterPowerSettingNotification(IntPtr handle);

    private readonly SessionActivityGate _gate = new();
    private readonly Action<bool> _onSuspendedChanged;
    private HwndSource? _source;
    private IntPtr _notification;
    private bool _disposed;

    public bool IsSuspended => _gate.IsSuspended;

    public DisplayPowerWatcher(IntPtr hwnd, Action<bool> onSuspendedChanged)
    {
        _onSuspendedChanged = onSuspendedChanged;
        SystemEvents.SessionSwitch += OnSessionSwitch;
        if (hwnd != IntPtr.Zero)
        {
            _source = HwndSource.FromHwnd(hwnd);
            if (_source != null)
            {
                _source.AddHook(WndProc);
                var guid = SessionActivityGate.GuidConsoleDisplayState;
                _notification = RegisterPowerSettingNotification(hwnd, ref guid, DeviceNotifyWindowHandle);
            }
        }
    }

    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (_disposed) return;
        bool? locked = e.Reason switch
        {
            SessionSwitchReason.SessionLock or SessionSwitchReason.ConsoleDisconnect or SessionSwitchReason.RemoteDisconnect => true,
            SessionSwitchReason.SessionUnlock or SessionSwitchReason.ConsoleConnect or SessionSwitchReason.RemoteConnect => false,
            _ => null
        };
        if (locked is { } state && _gate.UpdateSessionLock(state))
            _onSuspendedChanged(_gate.IsSuspended);
    }

    private IntPtr WndProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (!_disposed && message == SessionActivityGate.WmPowerBroadcast && wParam.ToInt64() == SessionActivityGate.PbtPowerSettingChange
            && SessionActivityGate.TryParseConsoleDisplayState(lParam, out uint state)
            && _gate.UpdateDisplayState(state))
        {
            _onSuspendedChanged(_gate.IsSuspended);
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        if (_notification != IntPtr.Zero)
        {
            UnregisterPowerSettingNotification(_notification);
            _notification = IntPtr.Zero;
        }
        _source?.RemoveHook(WndProc);
        _source = null;
    }
}
