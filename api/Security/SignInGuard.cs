using System.Collections.Concurrent;

namespace Hms.Api.Security;

/// <summary>
/// Locks an account for a while after too many wrong passwords or access codes in a row,
/// so that a patient number cannot be paired with guessed codes until one works.
/// </summary>
public sealed class SignInGuard(TimeProvider clock)
{
    public const int MaxFailures = 5;
    public static readonly TimeSpan LockFor = TimeSpan.FromMinutes(15);

    private sealed record Entry(int Failures, DateTimeOffset? LockedUntil);

    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.OrdinalIgnoreCase);

    public bool IsLocked(string key)
    {
        if (!_entries.TryGetValue(key, out var entry) || entry.LockedUntil is null) return false;
        if (entry.LockedUntil > clock.GetUtcNow()) return true;
        _entries.TryRemove(key, out _);
        return false;
    }

    /// <summary>Above this many remembered names or numbers, the ones that aren't locked are forgotten.</summary>
    internal const int MaxRemembered = 10_000;

    public void Failed(string key)
    {
        if (_entries.Count >= MaxRemembered) ForgetUnlocked();
        _entries.AddOrUpdate(key,
            _ => new Entry(1, null),
            (_, e) =>
            {
                var failures = e.Failures + 1;
                return failures >= MaxFailures ? new Entry(0, clock.GetUtcNow() + LockFor) : e with { Failures = failures };
            });
    }

    // Keeps memory bounded when someone tries endless made-up names. Locks are kept.
    private void ForgetUnlocked()
    {
        var now = clock.GetUtcNow();
        foreach (var (key, entry) in _entries)
            if (entry.LockedUntil is null || entry.LockedUntil <= now) _entries.TryRemove(key, out _);
    }

    internal int Remembered => _entries.Count;

    public void Succeeded(string key) => _entries.TryRemove(key, out _);

    /// <summary>For tests.</summary>
    internal void Clear() => _entries.Clear();
}
