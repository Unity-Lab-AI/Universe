namespace Universe.Core
{
    /// <summary>Proper names for stars, their systems and galaxies, made from a seed (the same seed always the same name): two or three
    /// syllables of an invented tongue. Only Earth's own are the Sun, the Solar System and the Milky Way; every other gets its own.</summary>
    public static class Names
    {
        private static readonly string[] Onset = { "", "b", "c", "d", "f", "g", "k", "l", "m", "n", "p", "r", "s", "t", "v", "z", "th", "sh", "kr", "tr", "vel", "ar", "or", "qu" };
        private static readonly string[] Vowel = { "a", "e", "i", "o", "u", "ae", "ia", "ei", "ou", "y" };
        private static readonly string[] Coda = { "", "", "", "n", "r", "s", "l", "x", "th", "m" };
        public static string Proper(ulong seed)
        {
            ulong h = seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL;
            System.Func<int, int> next = n => { h ^= h >> 29; h *= 0xBF58476D1CE4E5B9UL; h ^= h >> 32; return (int)(h % (ulong)n); };
            int syl = 2 + next(2); var sb = new System.Text.StringBuilder();
            for (int i = 0; i < syl; i++) { sb.Append(Onset[next(Onset.Length)]); sb.Append(Vowel[next(Vowel.Length)]); if (i == syl - 1) sb.Append(Coda[next(Coda.Length)]); }
            string s = sb.ToString(); if (s.Length < 3) s += "ra";
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }
    }
}
