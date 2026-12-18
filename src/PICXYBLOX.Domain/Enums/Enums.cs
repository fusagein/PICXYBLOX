namespace PICXYBLOX.Domain.Enums;

public enum CompatibilityLevel { Supported, Conditional, Unsupported }

public enum ProfileKind { Experience, Performance, Customization, Startup, Audio, Font, Custom }

public enum BackupCategory { Full, Selective, PreLaunch, PreOptimization, PreCustomization, PreUpdate, Manual, Automatic }

public enum LogLevel { Debug, Info, Warning, Error }

public enum OptimizationPresetKind { Safe, Balanced, Performance, Custom }

public enum OptimizationCategory { PowerPlan, BackgroundApps, TempCleanup, StorageDiagnostics, GamingMode, GpuPreference, ProcessPriority, ResourceMonitoring, SessionPreparation }

public enum WorkflowStepType { LaunchApp, LoadProfile, CreateSnapshot, ApplyOptimizations, LaunchRoblox, MonitorSession, RestoreState, WaitSeconds, RunBackup, RunAnalysis }

public enum SyncStatus { Pending, Synced, Conflict, Failed }

public enum FontSource { System, UserInstalled, Imported, Bundled }
