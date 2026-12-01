using System.Collections.Immutable;
using System.Diagnostics;
using Microsoft.Win32;
using Nepply.Models;

namespace Nepply.Services.Telemetry;

/// <summary>
/// 100% user-mode hardware provider (zero Ring-0 kernel drivers, zero LibreHardwareMonitorLib).
/// Combines Windows DXCore + PDH + PowerProf with System32-only AMD ADL and NVIDIA NVML enrichment.
/// </summary>
public sealed class UserModeHardwareProvider : IHardwareProvider
{
    private static readonly (string Name, float? BaseMHz) CpuIdentity = ReadCpuRegistryIdentity();
    private PdhTelemetry? _pdh;
    private AmdTelemetry? _amd;
    private NvidiaTelemetry? _nvidia;

    public string Name => "Windows User-Mode (DXCore + PDH + ADL/NVML)";

    public HardwareReading Read(AppSettings settings)
    {
        if (_pdh == null)
        {
            _pdh = new(includeGpuEngines: true);
            _pdh.EnsureInitialized();
            Thread.Sleep(60);
        }

        var (_, cpuPerfPercent, gpuLoadsByLuid) = _pdh.Sample();
        var dxAdapters = GpuAdapterCatalog.ReadDetailed();
        bool hasAmd = dxAdapters.Any(a => a.VendorId == GpuAdapterCatalog.VendorAmd)
            || CpuIdentity.Name.Contains("AMD", StringComparison.OrdinalIgnoreCase);
        bool hasNvidia = dxAdapters.Any(a => a.VendorId == GpuAdapterCatalog.VendorNvidia);

        var amdSamples = hasAmd ? (_amd ??= new()).ReadActiveSamples() : [];
        var nvidiaSamples = hasNvidia ? (_nvidia ??= new()).ReadAll() : [];

        var amdCpu = CpuIdentity.Name.Contains("AMD", StringComparison.OrdinalIgnoreCase)
            ? amdSamples.FirstOrDefault(s => s.CpuTemperature != null || s.CpuClockMHz != null)
            : null;

        float? pdhBoostClock = CpuIdentity.BaseMHz is { } baseMHz && cpuPerfPercent is { } perf
            ? MetricValue.Valid(baseMHz * (perf / 100f), 1, 15000) : null;
        float? powerClock = pdhBoostClock == null ? PdhTelemetry.ReadProcessorPowerClockMHz() : null;
        float? cpuClock = pdhBoostClock ?? powerClock ?? amdCpu?.CpuClockMHz ?? CpuIdentity.BaseMHz;
        string? cpuClockSource = pdhBoostClock != null ? "Windows PDH · % Processor Performance"
            : powerClock != null ? "Windows PowerProf · ProcessorInformation"
            : amdCpu?.CpuClockMHz != null ? "AMD ADL PMLog · reported clock"
            : CpuIdentity.BaseMHz != null ? "Windows Registry · base clock" : null;

        float? cpuTemp = amdCpu?.CpuTemperature;
        string? cpuTempSource = cpuTemp != null ? "AMD ADL PMLog · CPU temperature" : null;

        int amdCursor = 0;
        int nvidiaCursor = 0;
        var gpus = new List<GpuReading>(dxAdapters.Count);
        foreach (var adapter in dxAdapters)
        {
            float? gpuLoad = adapter.LuidKey != 0
                ? (gpuLoadsByLuid.TryGetValue(adapter.LuidKey, out float loadValue) ? loadValue : 0f)
                : null;
            float? gpuTemp = adapter.TemperatureC;
            float? gpuClock = adapter.ClockMHz;
            bool usedAdlTemp = false;
            string apiLabel = "DXCore";

            if (adapter.VendorId == GpuAdapterCatalog.VendorAmd && amdCursor < amdSamples.Count)
            {
                var sample = amdSamples[amdCursor++];
                if (gpuTemp == null && sample.GpuTemperature is { } t) { gpuTemp = t; usedAdlTemp = true; }
                gpuClock ??= sample.GpuClockMHz;
            }
            else if (adapter.VendorId == GpuAdapterCatalog.VendorNvidia && nvidiaSamples.Count > 0)
            {
                var match = nvidiaSamples.FirstOrDefault(n => GpuAdapterCatalog.Normalize(n.Name) == GpuAdapterCatalog.Normalize(adapter.Name))
                    ?? (nvidiaCursor < nvidiaSamples.Count ? nvidiaSamples[nvidiaCursor] : null);
                if (nvidiaCursor < nvidiaSamples.Count) nvidiaCursor++;
                if (match != null)
                {
                    if (gpuTemp == null && match.TemperatureC is { } t) { gpuTemp = t; apiLabel = "DXCore + NVML"; }
                    if (gpuClock == null && match.ClockMHz is { } c) { gpuClock = c; apiLabel = "DXCore + NVML"; }
                }
            }

            string sourceText = $"{apiLabel} · load: busiest D3D engine"
                + (usedAdlTemp ? " · temperature: AMD ADL PMLog EDGE" : "");
            gpus.Add(new GpuReading(adapter.Id, adapter.Name, gpuLoad, gpuTemp, gpuClock, sourceText)
            {
                Kind = adapter.Kind,
                SourceInfo = new(apiLabel, D3dEngines: true, AdlTemperature: usedAdlTemp)
            });
        }

        var distinctGpus = gpus.DistinctBy(g => g.Id).ToImmutableArray();
        var primaryGpu = distinctGpus.FirstOrDefault(g => g.Id == settings.GpuIdentifier)
            ?? distinctGpus.FirstOrDefault();

        return new HardwareReading(
            DateTimeOffset.UtcNow,
            CpuIdentity.Name,
            primaryGpu?.Name ?? "GPU",
            cpuTemp,
            cpuClock,
            primaryGpu?.Load,
            primaryGpu?.Temperature,
            primaryGpu?.ClockMHz,
            null,
            null)
        {
            Gpus = distinctGpus,
            MonotonicTimestamp = Stopwatch.GetTimestamp(),
            CpuSourceInfo = new(
                cpuTempSource,
                cpuClockSource,
                TemperatureFallback: false,
                ClockFallback: pdhBoostClock == null && cpuClockSource != null),
            CpuTemperatureSourceId = cpuTemp != null ? "adl:cpu:0" : "",
            CpuTelemetrySource = "Temperature: " + (cpuTempSource ?? "unavailable")
                + " · Clock: " + (cpuClockSource ?? "unavailable")
        };
    }

    private static (string Name, float? BaseMHz) ReadCpuRegistryIdentity()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\Description\System\CentralProcessor\0");
            string name = (key?.GetValue("ProcessorNameString") as string)?.Trim() ?? "";
            float? mhz = key?.GetValue("~MHz") is int raw && raw is > 0 and <= 15000 ? raw : null;
            return (name.Length > 0 ? name : "CPU", mhz);
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException)
        {
            return ("CPU", null);
        }
    }

    public void Dispose()
    {
        using var pdh = Interlocked.Exchange(ref _pdh, null);
        using var amd = Interlocked.Exchange(ref _amd, null);
        using var nvidia = Interlocked.Exchange(ref _nvidia, null);
    }
}
