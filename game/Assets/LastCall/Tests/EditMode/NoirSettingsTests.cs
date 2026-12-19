using System.Linq;
using LastCall.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastCall.Tests.EditMode
{
    /// <summary>The web and desktop quality levels are what the performance budget assumes.</summary>
    public sealed class NoirSettingsTests
    {
        [Test]
        public void OnlyWebAndDesktopLevelsExist() =>
            Assert.That(QualitySettings.names, Is.EqualTo(new[] { "Web", "Desktop" }));

        [TestCase("WebGL", "Web")]
        [TestCase("Standalone", "Desktop")]
        public void EachPlatformStartsAtItsOwnLevel(string platform, string level)
        {
            SerializedProperty defaults = new SerializedObject(
                    AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0])
                .FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < defaults.arraySize; i++)
            {
                SerializedProperty entry = defaults.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("first").stringValue != platform)
                    continue;
                int index = entry.FindPropertyRelative("second").intValue;
                Assert.That(QualitySettings.names[index], Is.EqualTo(level));
                Assert.That(QualitySettings.IsPlatformIncluded(platform, index), Is.True);
                return;
            }
            Assert.Fail("No default quality level for " + platform);
        }

        [TestCase("Web", "WebQuality", 0.85f, false, 25f)]
        [TestCase("Desktop", "DesktopQuality", 1f, true, 60f)]
        public void LevelsUseTheAgreedRenderSettings(
            string level, string asset, float scale, bool lampShadows, float shadowDistance)
        {
            var urp = (UniversalRenderPipelineAsset)QualitySettings.GetRenderPipelineAssetAt(
                QualitySettings.names.ToList().IndexOf(level));
            Assert.That(urp.name, Is.EqualTo(asset));
            Assert.That(urp.renderScale, Is.EqualTo(scale).Within(0.001f));
            Assert.That(urp.supportsAdditionalLightShadows, Is.EqualTo(lampShadows));
            Assert.That(urp.shadowDistance, Is.EqualTo(shadowDistance));
            Assert.That(urp.supportsHDR, Is.True, "bloom needs HDR");
        }

        // Plain Forward would light the map-wide ground meshes with only a few lamps.
        [TestCase("Web")]
        [TestCase("Desktop")]
        public void LevelsRenderForwardPlus(string level)
        {
            var urp = (UniversalRenderPipelineAsset)QualitySettings.GetRenderPipelineAssetAt(
                QualitySettings.names.ToList().IndexOf(level));
            foreach (ScriptableRendererData renderer in urp.rendererDataList.ToArray())
                Assert.That(((UniversalRendererData)renderer).renderingMode, Is.EqualTo(RenderingMode.ForwardPlus));
        }

        [Test]
        public void TheTestStreetIsTheOnlySceneInTheBuild() =>
            Assert.That(EditorBuildSettings.scenes.Select(s => s.path),
                Is.EqualTo(new[] { "Assets/Scenes/TestStreet.unity" }));

        [Test]
        public void NothingDesaturatesThePicture()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/NoirVolume.asset");
            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.TryGet(out Vignette vignette), Is.True);
            Assert.That(vignette.intensity.value, Is.EqualTo(0.3f));
            Assert.That(profile.Has<FilmGrain>() && profile.Has<Bloom>(), Is.True);
            if (profile.TryGet(out ColorAdjustments colours))
                Assert.That(colours.saturation.overrideState, Is.False);
        }

        [Test]
        public void NearestPicksTheFourClosestInOrder()
        {
            Vector3[] lamps = new[] { 50f, 10f, 40f, 5f, 30f, 20f }.Select(x => new Vector3(x, 0, 0)).ToArray();
            var nearest = new int[4];
            Assert.That(NearestLights.Find(Vector3.zero, lamps, lamps.Length, nearest), Is.EqualTo(4));
            Assert.That(nearest, Is.EqualTo(new[] { 3, 1, 5, 4 }));
        }

        [Test]
        public void NearestCopesWithFewerLampsThanPlaces()
        {
            var lamps = new[] { new Vector3(9, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 0) };
            var nearest = new int[4];
            Assert.That(NearestLights.Find(Vector3.zero, lamps, 2, nearest), Is.EqualTo(2));
            Assert.That(nearest.Take(2), Is.EqualTo(new[] { 1, 0 }));
        }
    }
}
