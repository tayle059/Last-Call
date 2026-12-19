using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastCall.Diagnostics
{
    /// <summary>
    /// Measures frame times by itself, in Play mode and in builds: it lets the scene settle, samples for a
    /// while, then logs one line starting with <c>[PERF]</c>.
    /// </summary>
    public sealed class PerfProbe : MonoBehaviour
    {
        private const float SettleSeconds = 5f;
        private const float SampleSeconds = 30f;

        // Room for 30 s at 1,000 fps, so sampling never has to grow the list.
        private readonly List<float> _samples = new List<float>((int)SampleSeconds * 1000);

        private bool _sampling;
        private bool _skipNextFrame = true; // The first frame includes loading the scene.
        private float _seconds;

        /// <summary>The frame times kept so far, in milliseconds.</summary>
        public IReadOnlyList<float> Samples => _samples;

        private void Update()
        {
            float seconds = Time.unscaledDeltaTime;
            if (_sampling)
                AddFrame(seconds * 1000f);
            else
                Settle(seconds);
        }

        private void OnApplicationFocus(bool hasFocus) => OnFocusChanged(hasFocus);

        private void OnApplicationPause(bool paused) => OnFocusChanged(!paused);

        /// <summary>Starts a new sample.</summary>
        public void BeginSampling()
        {
            _samples.Clear();
            _seconds = 0f;
            _skipNextFrame = false;
            _sampling = true;
        }

        /// <summary>Adds one frame to the sample, unless it is the first since the player came back.</summary>
        public void AddFrame(float milliseconds)
        {
            if (SkipThisFrame())
                return;
            _samples.Add(milliseconds);
            _seconds += milliseconds / 1000f;
            if (_seconds >= SampleSeconds)
                Finish();
        }

        /// <summary>
        /// Call when the player leaves or comes back. The first frame after coming back lasts as long as
        /// they were away, so it says nothing about speed.
        /// </summary>
        public void OnFocusChanged(bool hasFocus)
        {
            if (hasFocus)
                _skipNextFrame = true;
        }

        /// <summary>The line to log. Numbers use a period whatever the system language.</summary>
        public static string ReportLine(GraphicsDeviceType api, string quality, FrameStats stats) =>
            string.Format(CultureInfo.InvariantCulture,
                "[PERF] api={0} quality={1} frames={2} median={3:F2} p95={4:F2} worst={5:F2}",
                api, quality, stats.Frames, stats.MedianMs, stats.P95Ms, stats.WorstMs);

        private void Settle(float seconds)
        {
            if (SkipThisFrame())
                return;
            _seconds += seconds;
            if (_seconds >= SettleSeconds)
                BeginSampling();
        }

        private bool SkipThisFrame()
        {
            bool skip = _skipNextFrame;
            _skipNextFrame = false;
            return skip;
        }

        private void Finish()
        {
            _sampling = false;
            enabled = false;
            string quality = QualitySettings.names[QualitySettings.GetQualityLevel()];
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, this, "{0}",
                ReportLine(SystemInfo.graphicsDeviceType, quality, FrameStats.From(_samples)));
        }
    }
}
