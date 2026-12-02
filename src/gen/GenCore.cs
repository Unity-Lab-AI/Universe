// Universe · generators · the core the generators share: data in (numbers and words), what is made from them out, kept and made
// again only when the data changes. Each generator names its kind and hands its data; the core hashes the data, and a kind asked
// again with the same data gets what was made before. Made on a worker when asked to (MakeLater), so a frame never waits for it.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Universe.Gen
{
    internal static class GenCore
    {
        private static readonly Dictionary<string, KeyValuePair<ulong, object>> _made = new Dictionary<string, KeyValuePair<ulong, object>>();
        private static readonly HashSet<string> _making = new HashSet<string>();
        private static readonly object _lock = new object();

        /// <summary>A hash of the data (FNV-1a over the numbers' bits and the words' letters).</summary>
        public static ulong Hash(double[] numbers, string words)
        {
            ulong h = 14695981039346656037UL;
            if (numbers != null) foreach (var d in numbers) { ulong b = (ulong)BitConverter.DoubleToInt64Bits(d); for (int i = 0; i < 8; i++) { h ^= (b >> (i * 8)) & 0xFF; h *= 1099511628211UL; } }
            if (words != null) foreach (char c in words) { h ^= c; h *= 1099511628211UL; }
            return h;
        }

        /// <summary>What was made for this kind from this data, made now if it was not (or the data changed).</summary>
        public static T Get<T>(string kind, double[] numbers, string words, Func<T> make) where T : class
        {
            ulong h = Hash(numbers, words); KeyValuePair<ulong, object> kv;
            lock (_lock) if (_made.TryGetValue(kind, out kv) && kv.Key == h) return (T)kv.Value;
            var v = make();
            lock (_lock) _made[kind] = new KeyValuePair<ulong, object>(h, v);
            return v;
        }

        /// <summary>What was made for this kind from this data if it is ready (null if not yet); if not, it is made on a worker.</summary>
        public static T MakeLater<T>(string kind, double[] numbers, string words, Func<T> make) where T : class
        {
            ulong h = Hash(numbers, words); KeyValuePair<ulong, object> kv; string key = kind + "#" + h;
            lock (_lock)
            {
                if (_made.TryGetValue(kind, out kv) && kv.Key == h) return (T)kv.Value;
                if (!_making.Add(key)) return null;
            }
            Task.Run(() =>
            {
                T v = null; try { v = make(); } catch (Exception) { }
                lock (_lock) { if (v != null) _made[kind] = new KeyValuePair<ulong, object>(h, v); _making.Remove(key); }
            });
            return null;
        }

        /// <summary>Forgets what was made for a kind (made again the next time it is asked).</summary>
        public static void Forget(string kind) { lock (_lock) _made.Remove(kind); }
    }
}
