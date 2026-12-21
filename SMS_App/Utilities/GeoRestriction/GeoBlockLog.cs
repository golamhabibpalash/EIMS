using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace SMS_App.Utilities.GeoRestriction
{
    /// <summary>The last refused requests of each school, kept in memory since the app started.</summary>
    public class GeoBlockLog
    {
        public const int Keep = 200;
        private readonly ConcurrentDictionary<string, ConcurrentQueue<GeoBlockLogEntry>> _bySchool = new();
        private readonly ConcurrentDictionary<string, long> _totals = new();

        public void Record(string schoolKey, GeoBlockLogEntry entry)
        {
            var queue = _bySchool.GetOrAdd(schoolKey, _ => new ConcurrentQueue<GeoBlockLogEntry>());
            queue.Enqueue(entry);
            while (queue.Count > Keep && queue.TryDequeue(out _)) { }
            _totals.AddOrUpdate(schoolKey, 1, (_, n) => n + 1);
        }

        /// <summary>Newest first.</summary>
        public List<GeoBlockLogEntry> Recent(string schoolKey) =>
            _bySchool.TryGetValue(schoolKey, out var queue) ? queue.Reverse().ToList() : new List<GeoBlockLogEntry>();

        public long Total(string schoolKey) => _totals.TryGetValue(schoolKey, out var n) ? n : 0;
    }
}
