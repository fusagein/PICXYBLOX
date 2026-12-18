using PICXYBLOX.Domain.Models;
using PICXYBLOX.Infrastructure;

namespace PICXYBLOX.Diagnostics;

/// <summary>System Analyzer: real detection, bottleneck identification, actionable recommendations.</summary>
public class SystemAnalyzer
{
    private readonly SystemInfoService _systemInfo;
    private readonly RobloxLocator _roblox;

    public SystemAnalyzer(SystemInfoService systemInfo, RobloxLocator roblox)
    {
        _systemInfo = systemInfo;
        _roblox = roblox;
    }

    public DiagnosticReport Analyze()
    {
        var report = new DiagnosticReport
        {
            System = _systemInfo.Collect(),
            Roblox = _roblox.GetLatestInstallation()
        };

        // Bottleneck identification from real collected data only.
        if (report.System.Ram.TotalBytes > 0 && report.System.Ram.TotalBytes < 8L * 1024 * 1024 * 1024)
        {
            report.Bottlenecks.Add($"RAM is {Math.Round(report.System.Ram.TotalBytes / 1024.0 / 1024 / 1024, 1)} GB — below the comfortable 8 GB for modern titles.");
            report.Recommendations.Add("Close background applications before launching Roblox, or use the 'Low-End System' profile.");
        }
        foreach (var disk in report.System.Disks)
        {
            if (disk.FreeBytes > 0 && disk.FreeBytes < 10L * 1024 * 1024 * 1024)
            {
                report.Bottlenecks.Add($"Drive {disk.Name} has under 10 GB free ({disk.UsagePercent}% used).");
                report.Recommendations.Add($"Run Temporary File Cleanup or free space on {disk.Name}.");
            }
        }
        if (report.System.Displays.Count > 0 && report.System.Displays[0].RefreshRateHz <= 60)
        {
            report.Recommendations.Add("Your primary display reports " + report.System.Displays[0].RefreshRateHz + " Hz. A higher refresh-rate display improves perceived smoothness.");
        }
        if (report.Roblox is null)
        {
            report.Bottlenecks.Add("Roblox Player installation not detected in the supported location.");
            report.Recommendations.Add("Install Roblox from the official website — PICXYBLOX launches it through official mechanisms only.");
        }
        if (report.System.Gpus.Count == 0)
        {
            report.Recommendations.Add("No dedicated GPU detected — the 'Low-End System' experience profile is recommended.");
        }
        return report;
    }

    public string ExportReport(DiagnosticReport report)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("# PICXYBLOX Diagnostic Report");
        sb.AppendLine($"Generated: {report.GeneratedAt:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine();
        sb.AppendLine("## System");
        sb.AppendLine($"- OS: {report.System.WindowsVersion}");
        sb.AppendLine($"- CPU: {report.System.Cpu.Name} ({report.System.Cpu.PhysicalCores} cores / {report.System.Cpu.LogicalProcessors} threads)");
        foreach (var gpu in report.System.Gpus)
            sb.AppendLine($"- GPU: {gpu.Name} (driver {gpu.DriverVersion})");
        sb.AppendLine($"- RAM: {Math.Round(report.System.Ram.TotalBytes / 1024.0 / 1024 / 1024, 1)} GB");
        foreach (var d in report.System.Disks)
            sb.AppendLine($"- Disk {d.Name}: {d.UsagePercent}% used ({Math.Round(d.FreeBytes / 1024.0 / 1024 / 1024, 1)} GB free)");
        foreach (var disp in report.System.Displays)
            sb.AppendLine($"- Display: {disp.Width}x{disp.Height} @{disp.RefreshRateHz}Hz{(disp.IsPrimary ? " (primary)" : "")}");
        sb.AppendLine();
        sb.AppendLine("## Roblox");
        sb.AppendLine(report.Roblox is null ? "- Not detected." : $"- Version: {report.Roblox.VersionString} at {report.Roblox.InstallPath}");
        sb.AppendLine();
        sb.AppendLine("## Bottlenecks");
        foreach (var b in report.Bottlenecks) sb.AppendLine($"- {b}");
        if (report.Bottlenecks.Count == 0) sb.AppendLine("- None detected.");
        sb.AppendLine();
        sb.AppendLine("## Recommendations");
        foreach (var r in report.Recommendations) sb.AppendLine($"- {r}");
        if (report.Recommendations.Count == 0) sb.AppendLine("- System looks healthy.");
        return sb.ToString();
    }
}
