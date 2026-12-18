using PICXYBLOX.Domain.Models;

namespace PICXYBLOX.Monitoring;

/// <summary>Tracks Roblox session lifetime for the Session Manager (real process observation).</summary>
public class SessionMonitor
{
    private SessionRecord? _current;

    public SessionRecord? CurrentSession => _current;
    public event Action<SessionRecord>? SessionStarted;
    public event Action<SessionRecord>? SessionEnded;

    public void NotifyProcessState(RobloxProcessState state, string? robloxVersion, string? profileName)
    {
        if (state.IsRunning && _current is null)
        {
            _current = new SessionRecord
            {
                StartedAt = state.StartedAt ?? DateTimeOffset.UtcNow,
                RobloxVersion = robloxVersion,
                ProfileName = profileName
            };
            SessionStarted?.Invoke(_current);
        }
        else if (!state.IsRunning && _current is not null)
        {
            _current.EndedAt = DateTimeOffset.UtcNow;
            SessionEnded?.Invoke(_current);
            _current = null;
        }
    }
}

/// <summary>Fixed-capacity metric history for charts (CPU / RAM / GPU / disk over time).</summary>
public class MetricsHistory
{
    private readonly Queue<LiveMetrics> _samples = new();
    public int Capacity { get; }

    public MetricsHistory(int capacity = 600) => Capacity = capacity;

    public void Add(LiveMetrics sample)
    {
        _samples.Enqueue(sample);
        while (_samples.Count > Capacity) _samples.Dequeue();
    }

    public IReadOnlyList<LiveMetrics> Snapshot() => _samples.ToList();

    public double? AverageCpu() => _samples.Count == 0 ? null : Math.Round(_samples.Average(s => s.CpuPercent), 1);
    public double? AverageRam() => _samples.Count == 0 ? null : Math.Round(_samples.Average(s => s.RamPercent), 1);
}
