namespace PICXYBLOX.Domain.Models;

public class CpuInfo
{
    public string Name { get; set; } = string.Empty;
    public int PhysicalCores { get; set; }
    public int LogicalProcessors { get; set; }
    public double MaxClockMHz { get; set; }
}

public class GpuInfo
{
    public string Name { get; set; } = string.Empty;
    public string DriverVersion { get; set; } = string.Empty;
    public long AdapterRamBytes { get; set; }
    public string VideoProcessor { get; set; } = string.Empty;
}

public class RamInfo
{
    public long TotalBytes { get; set; }
    public long UsedBytes { get; set; }
    public long AvailableBytes { get; set; }
    public double UsagePercent => TotalBytes <= 0 ? 0 : Math.Round(100.0 * UsedBytes / TotalBytes, 1);
}

public class DiskInfo
{
    public string Name { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public long TotalBytes { get; set; }
    public long FreeBytes { get; set; }
    public double UsagePercent => TotalBytes <= 0 ? 0 : Math.Round(100.0 * (TotalBytes - FreeBytes) / TotalBytes, 1);
}

public class DisplayInfo
{
    public string DeviceName { get; set; } = string.Empty;
    public int Width { get; set; }
    public int Height { get; set; }
    public int RefreshRateHz { get; set; }
    public bool IsPrimary { get; set; }
}

public class SystemSnapshot
{
    public string WindowsVersion { get; set; } = string.Empty;
    public CpuInfo Cpu { get; set; } = new();
    public List<GpuInfo> Gpus { get; set; } = new();
    public RamInfo Ram { get; set; } = new();
    public List<DiskInfo> Disks { get; set; } = new();
    public List<DisplayInfo> Displays { get; set; } = new();
    public DateTimeOffset CollectedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class LiveMetrics
{
    public double CpuPercent { get; set; }
    public double RamPercent { get; set; }
    public double GpuPercent { get; set; }
    public double DiskPercent { get; set; }
    public double? Fps { get; set; }
    public double? FrametimeMs { get; set; }
    public double? TemperatureC { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    /// <summary>True when a value could not be measured — displayed honestly, never fabricated.</summary>
    public bool GpuAvailable { get; set; } = true;
    public bool FpsAvailable { get; set; }
    public bool TemperatureAvailable { get; set; }
}
