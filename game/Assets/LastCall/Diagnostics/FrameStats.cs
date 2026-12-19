using System;
using System.Collections.Generic;

namespace LastCall.Diagnostics
{
    /// <summary>How long a run of frames took, in milliseconds. Percentiles use the nearest-rank method.</summary>
    public readonly struct FrameStats
    {
        public float MedianMs { get; }
        public float P95Ms { get; }
        public float WorstMs { get; }
        public int Frames { get; }

        private FrameStats(float[] sorted)
        {
            Frames = sorted.Length;
            MedianMs = sorted[Rank(50, sorted.Length) - 1];
            P95Ms = sorted[Rank(95, sorted.Length) - 1];
            WorstMs = sorted[sorted.Length - 1];
        }

        /// <summary>Summarises a sample, which may be in any order and is not changed.</summary>
        public static FrameStats From(IReadOnlyList<float> frameMs)
        {
            if (frameMs == null)
                throw new ArgumentNullException(nameof(frameMs));
            if (frameMs.Count == 0)
                throw new ArgumentException("At least one frame is needed.", nameof(frameMs));

            var sorted = new float[frameMs.Count];
            for (int i = 0; i < sorted.Length; i++)
                sorted[i] = frameMs[i];
            Array.Sort(sorted);
            return new FrameStats(sorted);
        }

        // The smallest 1-based rank with at least this percentage of the sample at or below it.
        private static int Rank(int percent, int count) => (percent * count + 99) / 100;
    }
}
