using System.Linq;
using LastCall.World;
using NUnit.Framework;
using UnityEngine;

namespace LastCall.Tests.EditMode
{
    /// <summary>Lights near the camera stay lit within what a browser can draw; a desktop draws them all.</summary>
    public sealed class LightBudgetTests
    {
        // URP draws 32 lights per view in a browser, and the moon is one of them.
        private const int MostInABrowser = 31;
        private const int InView = 40;

        private int _levelBefore;
        private GameObject _root;
        private LightBudget _budget;
        private Light[] _lights;

        [SetUp]
        public void PutLightsInARowAheadOfTheCamera()
        {
            _levelBefore = QualitySettings.GetQualityLevel();
            _root = new GameObject("Light Budget Test");
            _budget = new GameObject("Camera").AddComponent<LightBudget>();
            _budget.transform.SetParent(_root.transform);
            // The farthest comes first, so being early in the list is no help.
            _lights = Enumerable.Range(0, InView).Select(i => AddLight(10f + 5f * (InView - 1 - i))).ToArray();
        }

        [TearDown]
        public void PutTheQualityLevelBack()
        {
            QualitySettings.SetQualityLevel(_levelBefore, true);
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void WebKeepsOnlyTheNearest31InViewLit()
        {
            Use(QualityLevels.Web);
            _budget.Watch(_lights);
            _budget.KeepWithinLimit();

            Assert.That(_lights.Count(l => l.enabled), Is.EqualTo(MostInABrowser));
            Assert.That(_lights.Skip(InView - MostInABrowser).All(l => l.enabled), Is.True, "the nearest are lit");
        }

        [Test]
        public void LightsOutOfViewTakeNoPlaceOnWeb()
        {
            Light[] behind = Enumerable.Range(0, 5).Select(i => AddLight(-30f - i)).ToArray();
            Use(QualityLevels.Web);
            _budget.Watch(behind.Concat(_lights).ToArray());
            _budget.KeepWithinLimit();

            Assert.That(behind.Any(l => l.enabled), Is.False);
            Assert.That(_lights.Count(l => l.enabled), Is.EqualTo(MostInABrowser));
        }

        [Test]
        public void DesktopLeavesEveryLightOn()
        {
            Use(QualityLevels.Desktop);
            _budget.Watch(_lights);
            _budget.KeepWithinLimit();

            Assert.That(_lights.All(l => l.enabled), Is.True);
        }

        [Test]
        public void SwitchingFromWebToDesktopLightsEverythingAgain()
        {
            Use(QualityLevels.Web);
            _budget.Watch(_lights);
            _budget.KeepWithinLimit();
            Assume.That(_lights.All(l => l.enabled), Is.False);

            Use(QualityLevels.Desktop);
            _budget.KeepWithinLimit();

            Assert.That(_lights.All(l => l.enabled), Is.True);
        }

        private static void Use(string level) =>
            QualitySettings.SetQualityLevel(System.Array.IndexOf(QualitySettings.names, level), true);

        private Light AddLight(float ahead)
        {
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(_root.transform);
            light.transform.position = new Vector3(0f, 0f, ahead);
            light.type = LightType.Spot;
            light.range = 5f;
            return light;
        }
    }
}
