using System.Management;
using System.Runtime.InteropServices;
using PICXYBLOX.Domain.Models;

namespace PICXYBLOX.Infrastructure;

/// <summary>Real hardware and OS detection via WMI and Win32 APIs. No fabricated values.</summary>
public class SystemInfoService
{
    public SystemSnapshot Collect()
    {
        var snap = new SystemSnapshot { WindowsVersion = GetWindowsCaption() };
        snap.Cpu = CollectCpu();
        snap.Gpus = CollectGpus();
        snap.Ram = CollectRam();
        snap.Disks = CollectDisks();
        snap.Displays = DisplayInterop.CollectDisplays();
        return snap;
    }

    public string GetWindowsCaption()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Caption FROM Win32_OperatingSystem");
            foreach (ManagementObject obj in searcher.Get())
                return obj["Caption"]?.ToString() ?? Environment.OSVersion.VersionString;
        }
        catch { /* fall through */ }
        return Environment.OSVersion.VersionString;
    }

    private static CpuInfo CollectCpu()
    {
        var info = new CpuInfo { LogicalProcessors = Environment.ProcessorCount };
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Name, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed FROM Win32_Processor");
            foreach (ManagementObject obj in searcher.Get())
            {
                info.Name = obj["Name"]?.ToString()?.Trim() ?? "Unknown CPU";
                info.PhysicalCores = Convert.ToInt32(obj["NumberOfCores"] ?? 0);
                info.LogicalProcessors = Convert.ToInt32(obj["NumberOfLogicalProcessors"] ?? Environment.ProcessorCount);
                info.MaxClockMHz = Convert.ToDouble(obj["MaxClockSpeed"] ?? 0);
                break;
            }
        }
        catch { info.Name = "Unknown CPU"; }
        return info;
    }

    private static List<GpuInfo> CollectGpus()
    {
        var list = new List<GpuInfo>();
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Name, DriverVersion, AdapterRAM, VideoProcessor FROM Win32_VideoController");
            foreach (ManagementObject obj in searcher.Get())
            {
                list.Add(new GpuInfo
                {
                    Name = obj["Name"]?.ToString() ?? "Unknown GPU",
                    DriverVersion = obj["DriverVersion"]?.ToString() ?? "Unknown",
                    AdapterRamBytes = Convert.ToInt64(obj["AdapterRAM"] ?? 0),
                    VideoProcessor = obj["VideoProcessor"]?.ToString() ?? string.Empty
                });
            }
        }
        catch { /* GPU info unavailable — reported honestly as empty list */ }
        return list;
    }

    public RamInfo CollectRam()
    {
        var status = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        if (GlobalMemoryStatusEx(ref status))
        {
            return new RamInfo
            {
                TotalBytes = (long)status.ullTotalPhys,
                AvailableBytes = (long)status.ullAvailPhys,
                UsedBytes = (long)(status.ullTotalPhys - status.ullAvailPhys)
            };
        }
        return new RamInfo();
    }

    private static List<DiskInfo> CollectDisks()
    {
        var list = new List<DiskInfo>();
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT DeviceID, Model, Size, FreeSpace FROM Win32_LogicalDisk WHERE DriveType=3");
            foreach (ManagementObject obj in searcher.Get())
            {
                list.Add(new DiskInfo
                {
                    Name = obj["DeviceID"]?.ToString() ?? "?",
                    Model = obj["Model"]?.ToString() ?? "Local Disk",
                    TotalBytes = Convert.ToInt64(obj["Size"] ?? 0),
                    FreeBytes = Convert.ToInt64(obj["FreeSpace"] ?? 0)
                });
            }
        }
        catch { /* disks unavailable */ }
        return list;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
}

/// <summary>Display detection and resolution switching via documented Win32 APIs.</summary>
public static class DisplayInterop
{
    private const int ENUM_CURRENT_SETTINGS = -1;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    public struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public int dmFields;
        public int dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
        public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    public struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [DllImport("user32.dll", CharSet = CharSet.Ansi)]
    private static extern bool EnumDisplayDevices(string? device, int devNum, ref DISPLAY_DEVICE lpDisplayDevice, int flags);

    [DllImport("user32.dll", CharSet = CharSet.Ansi)]
    private static extern int EnumDisplaySettings(string deviceName, int modeNum, ref DEVMODE devMode);

    [DllImport("user32.dll", CharSet = CharSet.Ansi)]
    private static extern int ChangeDisplaySettingsEx(string deviceName, ref DEVMODE devMode, IntPtr hwnd, int flags, IntPtr lParam);

    public static List<DisplayInfo> CollectDisplays()
    {
        var list = new List<DisplayInfo>();
        var dd = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
        for (int i = 0; EnumDisplayDevices(null, i, ref dd, 0); i++)
        {
            var dm = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
            if (EnumDisplaySettings(dd.DeviceName, ENUM_CURRENT_SETTINGS, ref dm) != 0)
            {
                list.Add(new DisplayInfo
                {
                    DeviceName = dd.DeviceName,
                    Width = dm.dmPelsWidth,
                    Height = dm.dmPelsHeight,
                    RefreshRateHz = dm.dmDisplayFrequency,
                    IsPrimary = (dd.StateFlags & 0x4) != 0
                });
            }
            dd.cb = Marshal.SizeOf<DISPLAY_DEVICE>();
        }
        return list;
    }

    /// <summary>Applies a display mode. Returns true when Windows accepted the change (DISP_CHANGE_SUCCESSFUL = 0).</summary>
    public static bool ApplyDisplayMode(string deviceName, int width, int height, int refreshRate)
    {
        var dm = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
        if (EnumDisplaySettings(deviceName, ENUM_CURRENT_SETTINGS, ref dm) == 0) return false;
        dm.dmPelsWidth = width;
        dm.dmPelsHeight = height;
        if (refreshRate > 0) dm.dmDisplayFrequency = refreshRate;
        dm.dmFields = 0x00080000 | 0x00100000 | (refreshRate > 0 ? 0x00400000 : 0); // DM_PELSWIDTH|DM_PELSHEIGHT|DM_DISPLAYFREQUENCY
        return ChangeDisplaySettingsEx(deviceName, ref dm, IntPtr.Zero, 0, IntPtr.Zero) == 0;
    }
}
