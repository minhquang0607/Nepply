using System.Runtime.InteropServices;
using Nepply.Models;

namespace Nepply.Services.Telemetry;

internal sealed record GpuAdapterIdentity(string Name, GpuKind Kind);

internal sealed record GpuAdapterDescriptor(
    string Id,
    string Name,
    GpuKind Kind,
    ulong LuidKey,
    uint VendorId,
    uint DeviceId,
    float? TemperatureC,
    float? ClockMHz);

// DXCore reports IsIntegrated, LUID, vendor IDs, and optional WDDM 2.7+ temperature/clock states directly in user mode.
internal static class GpuAdapterCatalog
{
    internal const uint VendorAmd = 0x1002;
    internal const uint VendorNvidia = 0x10DE;
    internal const uint VendorIntel = 0x8086;

    internal static GpuKind Classify(string name, IReadOnlyList<GpuAdapterIdentity> adapters)
    {
        var key = Normalize(name);
        if (key.Length == 0) return GpuKind.Unknown;
        var matches = adapters.Where(a => Normalize(a.Name) == key).Select(a => a.Kind).Distinct().ToArray();
        // Identical names with contradictory hardware facts cannot be mapped safely.
        return matches.Length == 1 ? matches[0] : GpuKind.Unknown;
    }

    internal static string Normalize(string name) => string.Concat(name
        .Replace("(R)", "", StringComparison.OrdinalIgnoreCase)
        .Replace("(TM)", "", StringComparison.OrdinalIgnoreCase)
        .Replace("®", "").Replace("™", "").Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();

    internal static IReadOnlyList<GpuAdapterIdentity> Read()
        => ReadDetailed().Select(a => new GpuAdapterIdentity(a.Name, a.Kind)).ToArray();

    internal static IReadOnlyList<GpuAdapterDescriptor> ReadDetailed()
    {
        var result = new List<GpuAdapterDescriptor>();
        IAdapterFactory? factory = null;
        IAdapterList? list = null;
        try
        {
            var factoryId = typeof(IAdapterFactory).GUID;
            if (DXCoreCreateAdapterFactory(ref factoryId, out factory) < 0 || factory == null) return result;
            // D3D11 includes older graphics adapters as well as D3D12-capable GPUs.
            var graphics = new Guid("8c47866b-7583-450d-f0f0-6bada895af4b");
            var listId = typeof(IAdapterList).GUID;
            if (factory.CreateAdapterList(1, ref graphics, ref listId, out list) < 0 || list == null) return result;
            uint count = Math.Min(list.GetAdapterCount(), 64);
            for (uint index = 0; index < count; index++)
            {
                IAdapter? adapter = null;
                try
                {
                    var adapterId = typeof(IAdapter).GUID;
                    if (list.GetAdapter(index, ref adapterId, out adapter) < 0 || adapter == null || !adapter.IsValid()) continue;
                    if (ReadBoolean(adapter, AdapterProperty.IsHardware) != true) continue;
                    string? name = ReadProperty(adapter, AdapterProperty.DriverDescription,
                        (buffer, size) => Marshal.PtrToStringUTF8(buffer, size)?.TrimEnd('\0'));
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    bool? integrated = ReadBoolean(adapter, AdapterProperty.IsIntegrated);
                    var kind = integrated == true ? GpuKind.Integrated : integrated == false ? GpuKind.Discrete : GpuKind.Unknown;
                    ulong luid = ReadLuid(adapter);
                    var (vendorId, deviceId) = ReadHardwareIds(adapter);
                    string id = $"dxcore:{vendorId:x4}:{deviceId:x4}:{index}";
                    float? tempC = QueryTemperatureCelsius(adapter);
                    float? clockMHz = QueryEngineClockMHz(adapter);
                    result.Add(new(id, name, kind, luid, vendorId, deviceId, tempC, clockMHz));
                }
                finally { Release(adapter); }
            }
        }
        catch (Exception ex) when (ex is COMException or DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            // Older Windows/unsupported drivers remain usable, with an honest generic GPU label.
            AppLogger.Error(ex, "DXCore GPU identity");
        }
        finally { Release(list); Release(factory); }
        return result;
    }

    internal static ulong PackLuid(int highPart, uint lowPart) => ((ulong)(uint)highPart << 32) | lowPart;

    private static ulong ReadLuid(IAdapter adapter)
        => ReadProperty<ulong>(adapter, AdapterProperty.InstanceLuid, (buffer, size) =>
            size == 8 ? PackLuid(Marshal.ReadInt32(buffer, 4), (uint)Marshal.ReadInt32(buffer, 0)) : 0UL);

    private static (uint VendorId, uint DeviceId) ReadHardwareIds(IAdapter adapter)
        => ReadProperty<(uint, uint)>(adapter, AdapterProperty.HardwareID, (buffer, size) =>
            size >= 8 ? ((uint)Marshal.ReadInt32(buffer, 0), (uint)Marshal.ReadInt32(buffer, 4)) : (0u, 0u));

    private static float? QueryTemperatureCelsius(IAdapter adapter)
    {
        if (!adapter.IsQueryStateSupported(AdapterState.AdapterTemperatureCelsius)) return null;
        // Input is the physical adapter index (uint32); without it QueryState returns E_POINTER.
        // Output is a 32-bit float in degrees Celsius (measured on Windows 26300, Radeon iGPU).
        var input = Marshal.AllocHGlobal(4);
        var buffer = Marshal.AllocHGlobal(4);
        try
        {
            Marshal.WriteInt32(input, 0);
            if (adapter.QueryState(AdapterState.AdapterTemperatureCelsius, 4, input, 4, buffer) < 0) return null;
            float value = BitConverter.Int32BitsToSingle(Marshal.ReadInt32(buffer));
            return MetricValue.Valid(value, 1, 130);
        }
        finally { Marshal.FreeHGlobal(buffer); Marshal.FreeHGlobal(input); }
    }

    private static float? QueryEngineClockMHz(IAdapter adapter)
    {
        if (!adapter.IsQueryStateSupported(AdapterState.AdapterEngineFrequencyHertz)) return null;
        // Input is DXCoreAdapterEngineIndex { uint32 physicalAdapterIndex; uint32 engineIndex; };
        // output is DXCoreFrequencyQueryOutput { uint64 frequency, maxFrequency, maxOverclockedFrequency; }
        // (Windows SDK 10.0.26100 dxcore_interface.h). Engine 0 is assumed to be the graphics engine.
        var input = Marshal.AllocHGlobal(8);
        var buffer = Marshal.AllocHGlobal(24);
        try
        {
            Marshal.WriteInt64(input, 0);
            if (adapter.QueryState(AdapterState.AdapterEngineFrequencyHertz, 8, input, 24, buffer) < 0) return null;
            ulong hz = (ulong)Marshal.ReadInt64(buffer, 0);
            if (hz == 0) return null;
            return MetricValue.Valid((float)(hz / 1_000_000d), 1, 15000);
        }
        finally { Marshal.FreeHGlobal(buffer); Marshal.FreeHGlobal(input); }
    }

    private static bool? ReadBoolean(IAdapter adapter, AdapterProperty property)
        => ReadProperty(adapter, property, (buffer, size) => size == 1 ? Marshal.ReadByte(buffer) switch
        { 0 => (bool?)false, 1 => true, _ => null } : null);

    private static T? ReadProperty<T>(IAdapter adapter, AdapterProperty property, Func<IntPtr, int, T?> read)
    {
        if (!adapter.IsPropertySupported(property) || adapter.GetPropertySize(property, out var size) < 0 || size is 0 or > 4096)
            return default;
        var buffer = Marshal.AllocHGlobal((int)size);
        try { return adapter.GetProperty(property, size, buffer) >= 0 ? read(buffer, (int)size) : default; }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    private static void Release(object? value)
    {
        // RCWs are private to this call; no shared COM references are invalidated.
        if (value != null && Marshal.IsComObject(value)) Marshal.FinalReleaseComObject(value);
    }

    private enum AdapterProperty : uint { InstanceLuid = 0, DriverDescription = 2, HardwareID = 3, IsHardware = 11, IsIntegrated = 12 }
    private enum AdapterState : uint { AdapterTemperatureCelsius = 6, AdapterEngineFrequencyHertz = 9 }

    [DllImport("dxcore.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int DXCoreCreateAdapterFactory(ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IAdapterFactory? factory);

    [ComImport, Guid("78ee5945-c36e-4b13-a669-005dd11c0f06"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAdapterFactory
    {
        [PreserveSig] int CreateAdapterList(uint count, ref Guid attribute, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IAdapterList? list);
    }

    [ComImport, Guid("526c7776-40e9-459b-b711-f32ad76dfc28"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAdapterList
    {
        [PreserveSig] int GetAdapter(uint index, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IAdapter? adapter);
        [PreserveSig] uint GetAdapterCount();
    }

    [ComImport, Guid("f0db4c7f-fe5a-42a2-bd62-f2a6cf6fc83e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAdapter
    {
        [PreserveSig][return: MarshalAs(UnmanagedType.U1)] bool IsValid();
        [PreserveSig][return: MarshalAs(UnmanagedType.U1)] bool IsAttributeSupported(ref Guid attribute);
        [PreserveSig][return: MarshalAs(UnmanagedType.U1)] bool IsPropertySupported(AdapterProperty property);
        [PreserveSig] int GetProperty(AdapterProperty property, nuint size, IntPtr buffer);
        [PreserveSig] int GetPropertySize(AdapterProperty property, out nuint size);
        [PreserveSig][return: MarshalAs(UnmanagedType.U1)] bool IsQueryStateSupported(AdapterState property);
        [PreserveSig] int QueryState(AdapterState state, nuint inputStateDetailsSize, IntPtr inputStateDetails, nuint outputBufferSize, IntPtr outputBuffer);
    }
}
