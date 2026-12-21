using System;
using System.Collections.Concurrent;
using System.Linq;

namespace SMS_App.Utilities.GeoRestriction
{
    /// <summary>
    /// Counts sign-in attempts per school, address and window in memory (per process, like the other
    /// rate limits). A fixed window: the count resets when the window has passed.
    /// </summary>
    public class SignInThrottle
    {
        private readonly ConcurrentDictionary<string, (DateTime Start, int Count)> _windows = new();
        private DateTime _lastSweep = DateTime.UtcNow;

        /// <summary>Counts one attempt. False (with the wait) when the address has used up its attempts.</summary>
        public bool TryAcquire(string key, int limit, int windowMinutes, out TimeSpan retryAfter)
        {
            retryAfter = TimeSpan.Zero;
            if (limit <= 0) return true;
            var now = DateTime.UtcNow;
            var window = TimeSpan.FromMinutes(Math.Max(1, windowMinutes));
            Sweep(now);

            var allowed = true;
            var wait = TimeSpan.Zero;
            _windows.AddOrUpdate(key,
                _ => (now, 1),
                (_, current) =>
                {
                    if (now - current.Start >= window) return (now, 1);
                    if (current.Count >= limit)
                    {
                        allowed = false;
                        wait = current.Start + window - now;
                        return current;
                    }
                    return (current.Start, current.Count + 1);
                });
            retryAfter = wait;
            return allowed;
        }

        /// <summary>Drops finished windows now and then, so the table never grows without bound.</summary>
        private void Sweep(DateTime now)
        {
            if (now - _lastSweep < TimeSpan.FromMinutes(5)) return;
            _lastSweep = now;
            foreach (var old in _windows.Where(w => now - w.Value.Start > TimeSpan.FromHours(1)).Select(w => w.Key).ToList())
                _windows.TryRemove(old, out _);
        }
    }
}
