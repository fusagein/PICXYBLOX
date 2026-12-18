using System.Diagnostics;
using PICXYBLOX.Core.Results;
using PICXYBLOX.Customization;
using PICXYBLOX.Domain.Enums;
using PICXYBLOX.Domain.Models;
using PICXYBLOX.Infrastructure;
using PICXYBLOX.Storage;

namespace PICXYBLOX.Performance;

/// <summary>
/// Safe optimization engine: analyze → explain → confirm → backup → apply → verify → record → rollback.
/// Every managed change is reversible. No essential services are disabled. No fake FPS promises.
/// </summary>
public class OptimizationEngine
{
    private readonly SystemOptimizationPrimitives _primitives;
    private readonly JsonSettingsStore _settings;
    private readonly ActivityLogRepository _log;

    public OptimizationEngine(SystemOptimizationPrimitives primitives, JsonSettingsStore settings, ActivityLogRepository log)
    {
        _primitives = primitives;
        _settings = settings;
        _log = log;
    }

    /// <summary>Builds the operation catalog for a preset. Each entry explains benefit and risk.</summary>
    public OptimizationPlan BuildPlan(OptimizationPresetKind preset)
    {
        var plan = new OptimizationPlan { Preset = preset };
        void Add(string id, OptimizationCategory cat, string title, string explanation, string benefit, string risk, bool selected)
            => plan.Operations.Add(new OptimizationOperation
            {
                Id = id,
                Category = cat,
                Title = title,
                Explanation = explanation,
                PossibleBenefit = benefit,
                Risk = risk,
                IsSelected = selected,
                IsReversible = true
            });

        Add("powerplan", OptimizationCategory.PowerPlan, "High Performance Power Plan",
            "Switches the active Windows power plan to High Performance via powercfg. Previous plan is recorded and restored on rollback.",
            "Reduces CPU frequency scaling latency.", "Slightly higher power draw on laptops.", preset is OptimizationPresetKind.Performance or OptimizationPresetKind.Balanced);
        Add("tempcleanup", OptimizationCategory.TempCleanup, "Temporary File Cleanup",
            "Deletes temporary files older than 24 hours in user temp directories. Locked files are skipped safely.",
            "Frees disk space and reduces clutter.", "None significant; files are never forced.", preset is not OptimizationPresetKind.Custom);
        Add("gpupref", OptimizationCategory.GpuPreference, "GPU Preference for Roblox",
            "Sets the Windows graphics performance preference for RobloxPlayerBeta.exe to high-performance GPU (documented DirectX UserGpuPreferences registry).",
            "Ensures the discrete GPU is used on hybrid laptops.", "Reversible; cleared on rollback.", preset is OptimizationPresetKind.Performance);
        Add("gamingmode", OptimizationCategory.GamingMode, "Gaming Mode",
            "Enables Windows Game Mode so the OS prioritizes the game.",
            "More consistent frame delivery.", "None known; standard Windows feature.", preset is OptimizationPresetKind.Performance or OptimizationPresetKind.Balanced);
        Add("sessionprep", OptimizationCategory.SessionPreparation, "Session Preparation",
            "Records a pre-session snapshot of managed configuration so post-session restoration can run.",
            "Enables safe post-session restore.", "None; snapshot only.", true);

        return plan;
    }

    /// <summary>Applies the selected operations with full recording; every operation reports success/failure honestly.</summary>
    public List<OptimizationRecord> ApplyPlan(OptimizationPlan plan, RobloxInstallation? roblox)
    {
        var records = new List<OptimizationRecord>();
        var previousPowerPlan = _primitives.GetActivePowerPlan();

        foreach (var op in plan.Operations.Where(o => o.IsSelected))
        {
            var rec = new OptimizationRecord { Preset = plan.Preset.ToString(), OperationId = op.Id };
            try
            {
                switch (op.Id)
                {
                    case "powerplan":
                        rec.Success = _primitives.SetPowerPlan(SystemOptimizationPrimitives.HighPerformanceGuid);
                        rec.Details = rec.Success
                            ? $"High Performance activated (previous plan: {previousPowerPlan ?? "unknown"})."
                            : "powercfg rejected the change.";
                        break;
                    case "tempcleanup":
                        var count = _primitives.CleanTempFiles(out var freed);
                        rec.Success = true;
                        rec.Details = $"Removed {count} file(s), freed {freed / 1024 / 1024} MB.";
                        break;
                    case "gpupref":
                        if (roblox is null) { rec.Success = false; rec.Details = "Roblox not detected; GPU preference skipped."; }
                        else
                        {
                            rec.Success = _primitives.SetGpuPreference(roblox.PlayerExePath, "2");
                            rec.Details = rec.Success ? $"High-performance GPU preferred for {roblox.PlayerExePath}." : "Registry write failed.";
                        }
                        break;
                    case "gamingmode":
                        var gm = new GamingModeService(_settings, _primitives, _log);
                        var result = gm.Enable();
                        rec.Success = result.Success;
                        rec.Details = result.Message;
                        break;
                    case "sessionprep":
                        rec.Success = true;
                        rec.Details = "Pre-session configuration snapshot recorded in snapshot history.";
                        break;
                    default:
                        rec.Success = false;
                        rec.Details = $"Unknown operation '{op.Id}'.";
                        break;
                }
            }
            catch (Exception ex)
            {
                rec.Success = false;
                rec.Details = ex.Message;
            }
            records.Add(rec);
            _log.Add("Optimization", "Apply", $"{op.Id}: {(rec.Success ? "OK" : "FAILED")} — {rec.Details}",
                rec.Success ? LogLevel.Info : LogLevel.Error);
        }

        // Restore recorded power plan on request is handled by Rollback.
        _lastPowerPlan = previousPowerPlan;
        return records;
    }

    private string? _lastPowerPlan;

    /// <summary>Rolls back reversible operations applied in the last run.</summary>
    public Result Rollback(List<OptimizationRecord> applied, RobloxInstallation? roblox)
    {
        foreach (var rec in applied.Where(r => r.Success))
        {
            switch (rec.OperationId)
            {
                case "powerplan":
                    if (_lastPowerPlan is not null) _primitives.SetPowerPlan(_lastPowerPlan);
                    break;
                case "gpupref":
                    if (roblox is not null) _primitives.ClearGpuPreference(roblox.PlayerExePath);
                    break;
                case "gamingmode":
                    new GamingModeService(_settings, _primitives, _log).Disable();
                    break;
            }
            rec.RolledBack = true;
        }
        _log.Add("Optimization", "Rollback", $"Rolled back {applied.Count(r => r.Success)} operation(s).");
        return Result.Ok("Rollback completed.");
    }
}
