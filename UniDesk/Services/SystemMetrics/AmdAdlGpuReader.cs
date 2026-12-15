using System.Runtime.InteropServices;

namespace UniDesk.Services;

public sealed class AmdAdlGpuReader : IDisposable
{
    private const int SensorGpuTemperatureEdge = 8;
    private const int SensorGpuActivity = 19;
    private const int SensorGpuTemperatureHotspot = 27;

    private readonly ADLMainMemoryAlloc _allocCallback = Alloc;
    private bool _initialized;
    private bool _disposed;
    private IntPtr _context = IntPtr.Zero;
    private CachedAdapter? _cachedAdapter;

    public GpuMetrics Read()
    {
        if (_disposed)
        {
            return GpuMetrics.Empty;
        }

        try
        {
            if (!EnsureInitialized()) return GpuMetrics.Empty;

            if (_cachedAdapter is { } cached && TryReadAdapterMetrics(cached, out var cachedMetrics))
            {
                return cachedMetrics;
            }

            _cachedAdapter = null;
            if (ADL2_Adapter_NumberOfAdapters_Get(_context, out var count) != 0 || count <= 0) return GpuMetrics.Empty;

            var size = Marshal.SizeOf<AdapterInfo>();
            var ptr = Marshal.AllocHGlobal(size * count);
            try
            {
                for (var i = 0; i < count; i++)
                {
                    Marshal.StructureToPtr(new AdapterInfo { iSize = size }, IntPtr.Add(ptr, i * size), false);
                }

                if (ADL2_Adapter_AdapterInfo_Get(_context, ptr, size * count) != 0) return GpuMetrics.Empty;

                for (var i = 0; i < count; i++)
                {
                    var info = Marshal.PtrToStructure<AdapterInfo>(IntPtr.Add(ptr, i * size));
                    if (string.IsNullOrEmpty(info.strAdapterName) ||
                        !info.strAdapterName.Contains("AMD", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    ADL2_Adapter_Active_Get(_context, info.iAdapterIndex, out var active);
                    if (active != 1 && i != 0) continue;

                    var candidate = new CachedAdapter(
                        info.iAdapterIndex,
                        info.strAdapterName,
                        FormatDeviceId(info.iVendorID, info.iBusNumber, info.iDeviceNumber, info.iFunctionNumber));

                    if (TryReadAdapterMetrics(candidate, out var metrics))
                    {
                        _cachedAdapter = candidate;
                        return metrics;
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }
        catch
        {
        }

        return GpuMetrics.Empty;
    }

    private bool TryReadAdapterMetrics(CachedAdapter adapter, out GpuMetrics metrics)
    {
        metrics = GpuMetrics.Empty;
        var data = new ADLPMLogDataOutput
        {
            size = Marshal.SizeOf<ADLPMLogDataOutput>(),
            sensors = new ADLSingleSensorData[256]
        };

        if (ADL2_New_QueryPMLogData_Get(_context, adapter.AdapterIndex, ref data) != 0)
        {
            return false;
        }

        double? temp = null;
        double? usage = null;
        if (data.sensors[SensorGpuTemperatureEdge].supported != 0 &&
            SensorSelection.IsValidTemperature(data.sensors[SensorGpuTemperatureEdge].value))
        {
            temp = data.sensors[SensorGpuTemperatureEdge].value;
        }
        else if (data.sensors[SensorGpuTemperatureHotspot].supported != 0 &&
                 SensorSelection.IsValidTemperature(data.sensors[SensorGpuTemperatureHotspot].value))
        {
            temp = data.sensors[SensorGpuTemperatureHotspot].value;
        }

        if (data.sensors[SensorGpuActivity].supported != 0 &&
            SensorSelection.IsValidPercentage(data.sensors[SensorGpuActivity].value))
        {
            usage = data.sensors[SensorGpuActivity].value;
        }

        if (!temp.HasValue && !usage.HasValue)
        {
            return false;
        }

        metrics = new GpuMetrics(
            usage,
            temp,
            adapter.AdapterName,
            20,
            true,
            usageSource: usage.HasValue ? "AMD ADL" : null,
            usageDeviceId: usage.HasValue ? adapter.DeviceId : null,
            temperatureSource: temp.HasValue ? "AMD ADL" : null,
            temperatureDeviceId: temp.HasValue ? adapter.DeviceId : null);
        return true;
    }

    public static string FormatDeviceId(int vendorId, int bus, int device, int function) =>
        $"pci:{vendorId:X4}:{bus:X2}:{device:X2}:{function:X1}".ToLowerInvariant();

    private bool EnsureInitialized()
    {
        if (_initialized) return _context != IntPtr.Zero;
        _initialized = true;
        try
        {
            return ADL2_Main_Control_Create(_allocCallback, 1, out _context) == 0 && _context != IntPtr.Zero;
        }
        catch
        {
            _context = IntPtr.Zero;
            return false;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _cachedAdapter = null;
        if (_context != IntPtr.Zero)
        {
            try { _ = ADL2_Main_Control_Destroy(_context); } catch { }
            _context = IntPtr.Zero;
        }
    }

    private readonly record struct CachedAdapter(int AdapterIndex, string AdapterName, string DeviceId);

    private static IntPtr Alloc(int size) => Marshal.AllocHGlobal(size);

    private delegate IntPtr ADLMainMemoryAlloc(int size);

    [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int ADL2_Main_Control_Create(ADLMainMemoryAlloc callback, int enumConnectedAdapters, out IntPtr context);

    [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int ADL2_Main_Control_Destroy(IntPtr context);

    [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int ADL2_Adapter_NumberOfAdapters_Get(IntPtr context, out int count);

    [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int ADL2_Adapter_AdapterInfo_Get(IntPtr context, IntPtr info, int inputSize);

    [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int ADL2_Adapter_Active_Get(IntPtr context, int adapterIndex, out int active);

    [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int ADL2_New_QueryPMLogData_Get(IntPtr context, int adapterIndex, ref ADLPMLogDataOutput output);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    private struct AdapterInfo
    {
        public int iSize;
        public int iAdapterIndex;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string strUDID;
        public int iBusNumber;
        public int iDeviceNumber;
        public int iFunctionNumber;
        public int iVendorID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string strAdapterName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string strDisplayName;
        public int iPresent;
        public int iExist;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string strDriverPath;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string strDriverPathExt;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string strPNPString;
        public int iOSDisplayIndex;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ADLSingleSensorData
    {
        public int supported;
        public int value;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ADLPMLogDataOutput
    {
        public int size;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
        public ADLSingleSensorData[] sensors;
    }
}
