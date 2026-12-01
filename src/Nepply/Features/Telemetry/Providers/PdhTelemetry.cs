using System.Buffers;
using System.Globalization;
using System.Runtime.InteropServices;
using Nepply.Models;

namespace Nepply.Services.Telemetry;

/// <summary>Language-independent Windows PDH counters and ProcessorInformation user-mode clocks.</summary>
internal sealed class PdhTelemetry : IDisposable
{
    private const uint PdhFmtDouble = 0x00000200;
    private const uint PdhFmtNoCap100 = 0x00008000;
    private const uint PdhMoreData = 0x800007D2;
    private const uint PdhCstatusValidData = 0x00000000;
    private const uint PdhCstatusNewData = 0x00000001;
    private const int ProcessorInformationLevel = 11;

    [StructLayout(LayoutKind.Sequential)]
    private struct PdhFmtCounterValue
    {
        public uint CStatus;
        public double DoubleValue;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PdhFmtCounterValueItemW
    {
        public IntPtr Name;
        public PdhFmtCounterValue Value;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessorPowerInformation
    {
        public uint Number;
        public uint MaxMhz;
        public uint CurrentMhz;
        public uint MhzLimit;
        public uint MaxIdleState;
        public uint CurrentIdleState;
    }

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PdhOpenQueryW(string? dataSource, IntPtr userData, out IntPtr query);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PdhAddEnglishCounterW(IntPtr query, string fullCounterPath, IntPtr userData, out IntPtr counter);

    [DllImport("pdh.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PdhCollectQueryData(IntPtr query);

    [DllImport("pdh.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint format, out uint counterType, out PdhFmtCounterValue value);

    [DllImport("pdh.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref uint bufferSize, out uint itemCount, IntPtr itemBuffer);

    [DllImport("pdh.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PdhCloseQuery(IntPtr query);

    [DllImport("powrprof.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CallNtPowerInformation(int informationLevel, IntPtr inputBuffer, uint inputLength, IntPtr outputBuffer, uint outputLength);

    private IntPtr _query;
    private IntPtr _cpuUtility;
    private IntPtr _cpuPerformance;
    private IntPtr _gpuEngine;
    private bool _primed;
    private bool _unavailable;
    private readonly bool _includeGpuEngines;

    internal PdhTelemetry(bool includeGpuEngines)
    {
        _includeGpuEngines = includeGpuEngines;
    }

    internal bool EnsureInitialized()
    {
        if (_unavailable) return false;
        if (_query != IntPtr.Zero) return true;
        try
        {
            if (PdhOpenQueryW(null, IntPtr.Zero, out _query) != 0 || _query == IntPtr.Zero)
            {
                _unavailable = true;
                return false;
            }
            if (PdhAddEnglishCounterW(_query, @"\Processor Information(_Total)\% Processor Utility", IntPtr.Zero, out _cpuUtility) != 0)
            {
                PdhAddEnglishCounterW(_query, @"\Processor(_Total)\% Processor Time", IntPtr.Zero, out _cpuUtility);
            }
            PdhAddEnglishCounterW(_query, @"\Processor Information(_Total)\% Processor Performance", IntPtr.Zero, out _cpuPerformance);
            if (_includeGpuEngines)
            {
                PdhAddEnglishCounterW(_query, @"\GPU Engine(*)\Utilization Percentage", IntPtr.Zero, out _gpuEngine);
            }
            if (_cpuUtility == IntPtr.Zero && _cpuPerformance == IntPtr.Zero && _gpuEngine == IntPtr.Zero)
            {
                Dispose();
                _unavailable = true;
                return false;
            }
            PdhCollectQueryData(_query);
            _primed = true;
            return true;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            Dispose();
            _unavailable = true;
            return false;
        }
    }

    internal (float? CpuLoadPercent, float? CpuPerformancePercent, Dictionary<ulong, float> GpuLoadsByLuid) Sample()
    {
        var gpuLoads = new Dictionary<ulong, float>();
        if (!EnsureInitialized() || !_primed) return (null, null, gpuLoads);
        if (PdhCollectQueryData(_query) != 0) return (null, null, gpuLoads);

        float? cpuLoad = ReadDouble(_cpuUtility, PdhFmtDouble) is { } load
            ? (float)Math.Clamp(load, 0d, 100d) : null;
        float? cpuPerf = ReadDouble(_cpuPerformance, PdhFmtDouble | PdhFmtNoCap100) is { } perf && perf > 0
            ? (float)perf : null;

        if (_gpuEngine != IntPtr.Zero)
        {
            ReadGpuEngines(gpuLoads);
        }
        return (cpuLoad, cpuPerf, gpuLoads);
    }

    private static double? ReadDouble(IntPtr counter, uint format)
    {
        if (counter == IntPtr.Zero) return null;
        if (PdhGetFormattedCounterValue(counter, format, out _, out var val) != 0) return null;
        if (val.CStatus is not (PdhCstatusValidData or PdhCstatusNewData)) return null;
        return double.IsFinite(val.DoubleValue) ? val.DoubleValue : null;
    }

    private void ReadGpuEngines(Dictionary<ulong, float> gpuLoads)
    {
        uint size = 0;
        uint status = PdhGetFormattedCounterArrayW(_gpuEngine, PdhFmtDouble, ref size, out uint count, IntPtr.Zero);
        if (status != PdhMoreData || size == 0 || size > 16 * 1024 * 1024) return;
        IntPtr buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            if (PdhGetFormattedCounterArrayW(_gpuEngine, PdhFmtDouble, ref size, out count, buffer) != 0 || count == 0) return;
            var engineTotals = new Dictionary<(ulong Luid, string Engine), double>();
            int itemSize = Marshal.SizeOf<PdhFmtCounterValueItemW>();
            for (uint i = 0; i < count; i++)
            {
                var item = Marshal.PtrToStructure<PdhFmtCounterValueItemW>(buffer + (int)(i * itemSize));
                if (item.Name == IntPtr.Zero || item.Value.CStatus is not (PdhCstatusValidData or PdhCstatusNewData)) continue;
                if (!double.IsFinite(item.Value.DoubleValue) || item.Value.DoubleValue <= 0) continue;
                string? instance = Marshal.PtrToStringUni(item.Name);
                if (instance != null && TryParseGpuEngineInstance(instance, out ulong luid, out string engineKey))
                {
                    engineTotals[(luid, engineKey)] = engineTotals.GetValueOrDefault((luid, engineKey)) + item.Value.DoubleValue;
                }
            }
            foreach (var ((luid, _), sum) in engineTotals)
            {
                float clamped = (float)Math.Clamp(sum, 0d, 100d);
                if (!gpuLoads.TryGetValue(luid, out float existing) || clamped > existing)
                {
                    gpuLoads[luid] = clamped;
                }
            }
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    // Instance format: "pid_1234_luid_0x00000000_0x00012345_phys_0_eng_0_engtype_3D"
    internal static bool TryParseGpuEngineInstance(ReadOnlySpan<char> instance, out ulong luidKey, out string engineKey)
    {
        luidKey = 0;
        engineKey = "";
        int luidIdx = instance.IndexOf("_luid_0x", StringComparison.OrdinalIgnoreCase);
        if (luidIdx < 0) return false;
        var afterLuid = instance[(luidIdx + 8)..];
        int sep = afterLuid.IndexOf("_0x", StringComparison.OrdinalIgnoreCase);
        if (sep <= 0) return false;
        if (!uint.TryParse(afterLuid[..sep], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint highPart)) return false;
        var rest = afterLuid[(sep + 3)..];
        int endLow = rest.IndexOf('_');
        ReadOnlySpan<char> lowSpan = endLow >= 0 ? rest[..endLow] : rest;
        if (!uint.TryParse(lowSpan, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint lowPart)) return false;
        luidKey = GpuAdapterCatalog.PackLuid((int)highPart, lowPart);
        engineKey = endLow >= 0 ? rest[(endLow + 1)..].ToString() : "eng_0";
        return luidKey != 0;
    }

    internal static float? ReadProcessorPowerClockMHz()
    {
        int cpuCount = Math.Clamp(Environment.ProcessorCount, 1, 256);
        int structSize = Marshal.SizeOf<ProcessorPowerInformation>();
        int totalBytes = cpuCount * structSize;
        IntPtr buffer = Marshal.AllocHGlobal(totalBytes);
        try
        {
            if (CallNtPowerInformation(ProcessorInformationLevel, IntPtr.Zero, 0, buffer, (uint)totalBytes) != 0) return null;
            double sum = 0;
            int valid = 0;
            for (int i = 0; i < cpuCount; i++)
            {
                var info = Marshal.PtrToStructure<ProcessorPowerInformation>(buffer + i * structSize);
                if (info.CurrentMhz is > 0 and <= 15000) { sum += info.CurrentMhz; valid++; }
            }
            return valid > 0 ? MetricValue.Valid((float)(sum / valid), 1, 15000) : null;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return null;
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    public void Dispose()
    {
        if (_query != IntPtr.Zero)
        {
            PdhCloseQuery(_query);
            _query = IntPtr.Zero;
            _cpuUtility = IntPtr.Zero;
            _cpuPerformance = IntPtr.Zero;
            _gpuEngine = IntPtr.Zero;
        }
    }
}
