using Nepply.Models;
using Nepply.Services;
using Nepply.Services.Telemetry;

internal static class Program
{
    private static void Main()
    {
        var metrics = new SystemMetrics();
        _ = metrics.ReadCpu();
        Thread.Sleep(150);
        float? cpuLoad = metrics.ReadCpu();
        var (ramUsed, ramTotal, ramLoad) = SystemMetrics.ReadMemory();
        using var provider = new UserModeHardwareProvider();
        var reading = provider.Read(new AppSettings());

        Console.WriteLine("=== NEPPLY USER-MODE TELEMETRY DUMP ===");
        Console.WriteLine($"Provider: {provider.Name}");
        Console.WriteLine($"CPU: {reading.CpuName}");
        Console.WriteLine($"  Load: {(cpuLoad is { } cl ? $"{cl:F1}%" : "unavailable")}");
        Console.WriteLine($"  Temp: {(reading.CpuTemp is { } ct ? $"{ct:F1}°C" : "unavailable")}");
        Console.WriteLine($"  Clock: {(reading.CpuClockMHz is { } cc ? $"{cc:F0} MHz" : "unavailable")}");
        Console.WriteLine($"  Source: {reading.CpuTelemetrySource}");
        Console.WriteLine($"RAM: {(ramUsed is { } ru && ramTotal is { } rt ? $"{ru:F2} / {rt:F2} GiB ({ramLoad:F0}%)" : "unavailable")}");
        foreach (var gpu in reading.Gpus)
        {
            Console.WriteLine($"GPU [{gpu.Id}]: {gpu.Name} ({gpu.Kind})");
            Console.WriteLine($"  Load: {gpu.LoadText} | Temp: {(gpu.Temperature is { } gt ? $"{gt:F1}°C" : "unavailable")} | Clock: {gpu.ClockText}");
            Console.WriteLine($"  Source: {gpu.Source}");
        }
    }
}
