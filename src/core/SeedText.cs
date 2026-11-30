// Universe · core · a seed as the player gives it: a number, or letters and words (easier to remember and to pass on). All digits that
// fit a 64-bit number are that number, as before; anything else (letters, words, digits mixed in, any case, spaces at its ends trimmed)
// is a fixed 64-bit hash of the text (FNV-1a over its lowercase UTF-8), the same on every machine, so a word is always the same universe.
using System;
using System.Text;

namespace Universe.Core
{
    internal static class SeedText
    {
        /// <summary>The seed a text stands for (null for an empty text): a whole number as itself, any other text by its hash.</summary>
        public static ulong? Parse(string text)
        {
            if (text == null) return null; string t = text.Trim(); if (t.Length == 0) return null;
            ulong v; bool digits = true; foreach (char c in t) if (c < '0' || c > '9') { digits = false; break; }
            if (digits && ulong.TryParse(t, out v)) return v;
            ulong h = 14695981039346656037UL;                                            // FNV-1a, 64 bits
            foreach (byte b in Encoding.UTF8.GetBytes(t.ToLowerInvariant())) { h ^= b; h *= 1099511628211UL; }
            return h;
        }
        /// <summary>A seed shown: the text the player gave when there was one (so it can be typed again), else its number.</summary>
        public static string Words(ulong seed, string given = null)
        {
            if (given != null) { var p = Parse(given); if (p.HasValue && p.Value == seed) return given.Trim(); }
            return seed.ToString();
        }
    }
}
