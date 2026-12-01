using System.Runtime.InteropServices;
using System.Text;
using Nepply.Models;

namespace Nepply.Services.Telemetry;

/// <summary>Clean-room flat C P/Invoke reader for System32\nvml.dll in isolated --sensor-host.</summary>
internal sealed class NvidiaTelemetry : IDisposable
{
    internal sealed record Sample(string Name, float? TemperatureC, float? ClockMHz);

    private bool _initialized;
    private bool _unavailable;

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int nvmlInit_v2();

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int nvmlShutdown();

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int nvmlDeviceGetCount_v2(out uint deviceCount);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int nvmlDeviceGetName(IntPtr device, byte[] name, uint length);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int nvmlDeviceGetTemperature(IntPtr device, int sensorType, out uint temp);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int nvmlDeviceGetClockInfo(IntPtr device, int clockType, out uint clockMHz);

    internal IReadOnlyList<Sample> ReadAll()
    {
        if (_unavailable) return [];
        try
        {
            if (!_initialized)
            {
                if (nvmlInit_v2() != 0) { _unavailable = true; return []; }
                _initialized = true;
            }
            if (nvmlDeviceGetCount_v2(out uint count) != 0 || count == 0) return [];
            uint bounded = Math.Min(count, 16u);
            var list = new List<Sample>((int)bounded);
            var nameBuffer = new byte[96];
            for (uint i = 0; i < bounded; i++)
            {
                if (nvmlDeviceGetHandleByIndex_v2(i, out var handle) != 0 || handle == IntPtr.Zero) continue;
                Array.Clear(nameBuffer);
                string name = "NVIDIA GPU";
                if (nvmlDeviceGetName(handle, nameBuffer, (uint)nameBuffer.Length) == 0)
                {
                    int nul = Array.IndexOf(nameBuffer, (byte)0);
                    name = Encoding.UTF8.GetString(nameBuffer, 0, nul >= 0 ? nul : nameBuffer.Length).Trim();
                }
                float? temp = nvmlDeviceGetTemperature(handle, 0, out uint rawTemp) == 0
                    ? MetricValue.Valid(rawTemp, 1, 130) : null;
                float? clock = nvmlDeviceGetClockInfo(handle, 0, out uint rawClock) == 0
                    ? MetricValue.Valid(rawClock, 1, 15000) : null;
                list.Add(new(name, temp, clock));
            }
            return list;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            _unavailable = true;
            return [];
        }
    }

    public void Dispose()
    {
        if (!_initialized) return;
        _initialized = false;
        try { _ = nvmlShutdown(); }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or SEHException)
        {
            AppLogger.Error(ex, "NVML shutdown");
        }
    }
}
