using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LastCall.Diagnostics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastCall.Tests.EditMode
{
    /// <summary>The frame times that decide the web build are measured and printed correctly.</summary>
    public sealed class FrameStatsTests
    {
        private PerfProbe _probe;

        [SetUp]
        public void CreateProbe() => _probe = new GameObject("Probe").AddComponent<PerfProbe>();

        [TearDown]
        public void DestroyProbe() => Object.DestroyImmediate(_probe.gameObject);

        [Test]
        public void PercentilesUseNearestRank()
        {
            var s = FrameStats.From(Enumerable.Range(1, 100).Select(i => (float)i).ToList());
            Assert.That((s.MedianMs, s.P95Ms, s.WorstMs, s.Frames), Is.EqualTo((50f, 95f, 100f, 100)));
        }

        [Test]
        public void OneFrameIsEveryPercentile()
        {
            var s = FrameStats.From(new List<float> { 16f });
            Assert.That((s.MedianMs, s.P95Ms, s.WorstMs, s.Frames), Is.EqualTo((16f, 16f, 16f, 1)));
        }

        [Test]
        public void TwoFramesGiveTheFasterAsMedianAndTheSlowerAsP95()
        {
            var s = FrameStats.From(new List<float> { 30f, 10f });
            Assert.That((s.MedianMs, s.P95Ms, s.WorstMs, s.Frames), Is.EqualTo((10f, 30f, 30f, 2)));
        }

        [Test]
        public void TheSampleIsLeftInItsOwnOrder()
        {
            var sample = new List<float> { 3f, 1f, 2f };
            FrameStats.From(sample);
            Assert.That(sample, Is.EqualTo(new[] { 3f, 1f, 2f }));
        }

        [Test]
        public void EmptySampleIsRejected() =>
            Assert.Throws<ArgumentException>(() => FrameStats.From(new List<float>()));

        [Test]
        public void ProbeDiscardsTheFrameAfterLosingFocus()
        {
            _probe.BeginSampling();
            _probe.AddFrame(16f);
            _probe.OnFocusChanged(false);
            _probe.OnFocusChanged(true);
            _probe.AddFrame(4000f);
            _probe.AddFrame(17f);
            Assert.That(_probe.Samples, Is.EqualTo(new[] { 16f, 17f }));
        }

        [Test]
        public void ReportLineUsesPeriodsWhateverTheSystemLanguage()
        {
            CultureInfo before = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                string line = PerfProbe.ReportLine(GraphicsDeviceType.WebGPU, "Web",
                    FrameStats.From(new List<float> { 16.5f, 1250.25f }));
                Assert.That(line,
                    Is.EqualTo("[PERF] api=WebGPU quality=Web frames=2 median=16.50 p95=1250.25 worst=1250.25"));
            }
            finally
            {
                CultureInfo.CurrentCulture = before;
            }
        }

        [Test]
        public void LongPausesCannotCauseAGiantTimeStep() =>
            Assert.That(Time.maximumDeltaTime, Is.LessThanOrEqualTo(0.1f));
    }
}
