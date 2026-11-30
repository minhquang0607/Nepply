using System.Runtime.InteropServices;
using System.Threading;

namespace Nepply.Helpers;

/// <summary>
/// Toggles Windows EcoQoS (PROCESS_POWER_THROTTLING_EXECUTION_SPEED) when the panel is idle and hidden.
/// </summary>
internal static class ProcessEfficiency
{
    private const int ProcessPowerThrottling = 4;
    private const uint CurrentVersion = 1;
    private const uint ExecutionSpeed = 0x1;

    private static int _ecoState = -1;

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessPowerThrottlingState
    {
        public uint Version;
        public uint ControlMask;
        public uint StateMask;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetProcessInformation(
        IntPtr process,
        int processInformationClass,
        ref ProcessPowerThrottlingState processInformation,
        uint processInformationSize);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    internal static bool SetEcoQoS(bool enable)
    {
        int target = enable ? 1 : 0;
        if (Volatile.Read(ref _ecoState) == target) return true;
        var state = new ProcessPowerThrottlingState
        {
            Version = CurrentVersion,
            ControlMask = ExecutionSpeed,
            StateMask = enable ? ExecutionSpeed : 0u
        };
        if (!SetProcessInformation(GetCurrentProcess(), ProcessPowerThrottling, ref state, (uint)Marshal.SizeOf<ProcessPowerThrottlingState>()))
            return false;
        Volatile.Write(ref _ecoState, target);
        return true;
    }
}
