using System;
using System.Text;

namespace LastCall.Core
{
    /// <summary>
    /// A small deterministic random number generator (SplitMix64).
    /// The same seed always gives the same sequence on every platform, which
    /// System.Random and UnityEngine.Random do not promise.
    /// </summary>
    public sealed class SeededRandom
    {
        private const ulong Increment = 0x9E3779B97F4A7C15UL;
        private const ulong FnvOffset = 0xCBF29CE484222325UL;
        private const ulong FnvPrime = 0x100000001B3UL;

        private ulong _state;

        public SeededRandom(ulong seed)
        {
            _state = seed;
        }

        /// <summary>The next 64 random bits.</summary>
        public ulong NextUInt64()
        {
            _state += Increment;
            return Mix(_state);
        }

        /// <summary>A float with 0 &lt;= x &lt; 1, using the top 24 bits so every value is exact.</summary>
        public float NextFloat()
        {
            return (NextUInt64() >> 40) * (1f / (1 << 24));
        }

        /// <summary>An int with minInclusive &lt;= x &lt; maxExclusive.</summary>
        public int Range(int minInclusive, int maxExclusive)
        {
            if (minInclusive >= maxExclusive)
                throw new ArgumentOutOfRangeException(
                    nameof(maxExclusive), "maxExclusive must be greater than minInclusive.");

            ulong span = (ulong)((long)maxExclusive - minInclusive);
            // The modulo bias is below 2^-32 because span never exceeds 2^32.
            return (int)(minInclusive + (long)(NextUInt64() % span));
        }

        /// <summary>
        /// A new generator for a named purpose, such as "heights" or "lamps". The same label on
        /// the same state always gives the same stream; different labels give unrelated streams.
        /// This generator's own sequence is not changed.
        /// </summary>
        public SeededRandom Fork(string label)
        {
            if (label == null) throw new ArgumentNullException(nameof(label));
            return new SeededRandom(Mix(_state ^ Fnv1a64(label)));
        }

        private static ulong Mix(ulong z)
        {
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        // string.GetHashCode differs between runs, so hash the UTF-8 bytes ourselves.
        private static ulong Fnv1a64(string text)
        {
            ulong hash = FnvOffset;
            foreach (byte b in Encoding.UTF8.GetBytes(text))
            {
                hash ^= b;
                hash *= FnvPrime;
            }
            return hash;
        }
    }
}
