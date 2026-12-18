using PICXYBLOX.Domain.Models;

namespace PICXYBLOX.Backup;

/// <summary>Configuration snapshot system: create, compare (visual diff data), restore.</summary>
public class SnapshotEngine
{
    /// <summary>Creates a snapshot from a flat dictionary of configuration values.</summary>
    public Snapshot CreateSnapshot(string name, string sourceModule, Dictionary<string, string> values)
    {
        return new Snapshot
        {
            Name = name,
            SourceModule = sourceModule,
            Values = new Dictionary<string, string>(values)
        };
    }

    /// <summary>Computes a change list between two value sets (previous → new).</summary>
    public List<SnapshotChange> Diff(
        IReadOnlyDictionary<string, string> oldValues,
        IReadOnlyDictionary<string, string> newValues,
        string sourceModule)
    {
        var changes = new List<SnapshotChange>();
        foreach (var (key, newValue) in newValues)
        {
            oldValues.TryGetValue(key, out var oldValue);
            if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
            {
                changes.Add(new SnapshotChange
                {
                    Key = key,
                    OldValue = oldValue,
                    NewValue = newValue,
                    SourceModule = sourceModule,
                    OperationStatus = oldValue is null ? "Added" : "Changed"
                });
            }
        }
        foreach (var (key, oldValue) in oldValues)
        {
            if (!newValues.ContainsKey(key))
            {
                changes.Add(new SnapshotChange
                {
                    Key = key,
                    OldValue = oldValue,
                    NewValue = null,
                    SourceModule = sourceModule,
                    OperationStatus = "Removed"
                });
            }
        }
        return changes;
    }

    /// <summary>Compares two snapshots and returns the change list.</summary>
    public List<SnapshotChange> Compare(Snapshot a, Snapshot b) => Diff(a.Values, b.Values, b.SourceModule);

    /// <summary>Produces the value set that restores <paramref name="target"/> from <paramref name="source"/>.</summary>
    public Dictionary<string, string> ComputeRestoreValues(Snapshot source, Snapshot target)
    {
        var restore = new Dictionary<string, string>(source.Values);
        foreach (var key in target.Values.Keys)
        {
            if (!source.Values.ContainsKey(key)) restore[key] = string.Empty;
        }
        return restore;
    }
}
