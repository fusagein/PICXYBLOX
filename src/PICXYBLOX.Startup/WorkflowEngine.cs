using PICXYBLOX.Core.Results;
using PICXYBLOX.Domain.Enums;
using PICXYBLOX.Domain.Models;
using PICXYBLOX.Storage;

namespace PICXYBLOX.Startup;

/// <summary>Configurable startup workflows: deterministic step execution with logging.</summary>
public class WorkflowEngine
{
    private readonly ActivityLogRepository _log;
    private readonly Func<WorkflowStep, Task<Result>> _executor;

    public WorkflowEngine(ActivityLogRepository log, Func<WorkflowStep, Task<Result>> executor)
    {
        _log = log;
        _executor = executor;
    }

    public List<WorkflowStep> DefaultSessionWorkflow() => new()
    {
        new() { Type = WorkflowStepType.LoadProfile, Argument = "Performance" },
        new() { Type = WorkflowStepType.CreateSnapshot, Argument = "Pre-launch" },
        new() { Type = WorkflowStepType.ApplyOptimizations, Argument = "Performance" },
        new() { Type = WorkflowStepType.LaunchRoblox, Argument = "" },
        new() { Type = WorkflowStepType.MonitorSession, Argument = "" },
        new() { Type = WorkflowStepType.RestoreState, Argument = "Pre-launch" },
    };

    public async Task<(bool Success, List<string> Log)> RunAsync(StartupWorkflow workflow, CancellationToken ct = default)
    {
        var lines = new List<string>();
        foreach (var step in workflow.Steps.Where(s => s.Enabled))
        {
            ct.ThrowIfCancellationRequested();
            var label = $"{step.Type}({step.Argument})";
            try
            {
                var result = await _executor(step);
                lines.Add($"{(result.Success ? "OK" : "FAIL")} — {label}: {result.Message}");
                _log.Add("Workflow", step.Type.ToString(), $"{label}: {result.Message}",
                    result.Success ? LogLevel.Info : LogLevel.Warning);
                if (!result.Success) return (false, lines);
            }
            catch (OperationCanceledException)
            {
                lines.Add($"CANCELLED — {label}");
                return (false, lines);
            }
            catch (Exception ex)
            {
                lines.Add($"ERROR — {label}: {ex.Message}");
                _log.Add("Workflow", step.Type.ToString(), ex.Message, LogLevel.Error);
                return (false, lines);
            }
        }
        return (true, lines);
    }
}

/// <summary>Startup options persisted by the application (registry access lives in Infrastructure).</summary>
public class StartupOptions
{
    public bool StartWithWindows { get; set; }
    public bool StartMinimized { get; set; }
    public bool LoadPreviousProfile { get; set; } = true;
    public bool AutomaticStartupBackup { get; set; } = true;
    public bool LaunchRobloxOnStartup { get; set; }
    public int StartupDelaySeconds { get; set; }
    public string ActiveWorkflowId { get; set; } = string.Empty;
}
