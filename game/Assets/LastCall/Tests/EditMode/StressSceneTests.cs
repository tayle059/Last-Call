using System.Collections.Generic;
using System.Linq;
using LastCall.Core.Map;
using LastCall.Diagnostics;
using LastCall.World;
using LastCall.World.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LastCall.Tests.EditMode
{
    /// <summary>The stress scene carries the load the design asks for, and the same one every time.</summary>
    public sealed class StressSceneTests
    {
        private const string Map = "####\n.LS.\n====\n....\n##a#\nwwww";

        private readonly List<GameObject> _roots = new List<GameObject>();

        [TearDown]
        public void DestroyStreets()
        {
            foreach (GameObject root in _roots)
                Object.DestroyImmediate(root);
            _roots.Clear();
        }

        [Test]
        public void StressSceneHasTheAgreedLoad()
        {
            GameObject street = Populated(1);
            Assert.That(street.GetComponentsInChildren<SkinnedMeshRenderer>().Length, Is.EqualTo(60));
            Assert.That(street.transform.Find("Cars").childCount, Is.EqualTo(12));
        }

        [Test]
        public void EveryCharacterHasAboutEightThousandTrianglesAndThirtyMovingBones()
        {
            foreach (SkinnedMeshRenderer body in Populated(1).GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Assert.That(body.sharedMesh.triangles.Length / 3, Is.InRange(7500, 8500));
                Assert.That(body.bones.Distinct().Count(), Is.EqualTo(30));
                Assert.That(body.sharedMesh.bindposes.Length, Is.EqualTo(30));
            }
        }

        [Test]
        public void TheWalkMovesEveryBone()
        {
            Transform character = Populated(1).transform.Find("Characters").GetChild(0);
            Transform[] bones = character.GetComponentInChildren<SkinnedMeshRenderer>().bones;
            AnimationClip walk = character.GetComponent<Animation>().clip;

            var poses = new List<Quaternion[]>();
            for (int i = 0; i < 4; i++)
            {
                walk.SampleAnimation(character.gameObject, walk.length * i / 4f);
                poses.Add(bones.Select(b => b.localRotation).ToArray());
            }
            for (int b = 0; b < bones.Length; b++)
                Assert.That(poses.Max(p => Quaternion.Angle(p[b], poses[0][b])), Is.GreaterThan(0.1f), bones[b].name);
        }

        [Test]
        public void EveryCarHasTwoHeadlightSpots()
        {
            foreach (Transform car in Populated(1).transform.Find("Cars"))
                Assert.That(car.GetComponentsInChildren<Light>().Count(l => l.type == LightType.Spot), Is.EqualTo(2));
        }

        [Test]
        public void SameSeedPutsEveryoneInTheSameSpots()
        {
            Assert.That(Spots(Populated(1929), "Characters"), Is.EqualTo(Spots(Populated(1929), "Characters")));
            Assert.That(Spots(Populated(1929), "Cars"), Is.EqualTo(Spots(Populated(1929), "Cars")));
            Assert.That(Spots(Populated(1930), "Characters"), Is.Not.EqualTo(Spots(Populated(1929), "Characters")));
        }

        [Test]
        public void EveryoneKeepsMovingAndStaysOnTheirOwnSurface()
        {
            GameObject street = Populated(1);
            foreach (StreetWalker walker in street.GetComponentsInChildren<StreetWalker>())
            {
                CellKind surface = walker.transform.parent.name == "Cars" ? CellKind.Road : CellKind.Sidewalk;
                for (int step = 0; step < 600; step++)
                {
                    Vector3 before = walker.transform.position;
                    walker.Advance(0.05f);
                    Vector3 now = walker.transform.position;
                    Assert.That(now, Is.Not.EqualTo(before), walker.name + " stood still");
                    Assert.That(KindAt(now), Is.EqualTo(surface), walker.name + " left its surface at " + now);
                }
            }
        }

        [Test]
        public void CarsNeverDriveThroughEachOther()
        {
            var map = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/LastCall/Content/Maps/test-street.txt");
            GameObject street = StreetBuilder.Build(BlockPlan.Parse(map.text), 1929);
            _roots.Add(street);
            StressScene.Populate(street.transform, 1929);
            StreetWalker[] cars = street.transform.Find("Cars").GetComponentsInChildren<StreetWalker>();
            for (int step = 0; step < 1200; step++)
            {
                foreach (StreetWalker car in cars)
                    car.Advance(0.1f);
                for (int a = 0; a < cars.Length; a++)
                {
                    for (int b = 0; b < a; b++)
                    {
                        float gap = Vector3.Distance(cars[a].transform.position, cars[b].transform.position);
                        Assert.That(gap, Is.GreaterThan(3.5f), cars[a].name + " met " + cars[b].name + " at step " + step);
                    }
                }
            }
        }

        [Test]
        public void TheSavedSceneHasEverythingButTheCrowd()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/TestStreet.unity", OpenSceneMode.Additive);
            try
            {
                int Count<T>() where T : Component =>
                    scene.GetRootGameObjects().Sum(root => root.GetComponentsInChildren<T>(true).Length);
                Assert.That(Count<StressScene>(), Is.EqualTo(1));
                Assert.That(Count<StressFlythrough>(), Is.EqualTo(1));
                Assert.That(Count<PerfProbe>(), Is.EqualTo(1));
                Assert.That(Count<NearestLampShadows>(), Is.EqualTo(1));
                Assert.That(Count<LightBudget>(), Is.EqualTo(1));
                Assert.That(Count<RainFollower>(), Is.EqualTo(1));
                Assert.That(Count<Volume>(), Is.EqualTo(1));
                Assert.That(Count<StreetWalker>(), Is.Zero);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static CellKind KindAt(Vector3 position) => BlockPlan.Parse(Map).At(
            Mathf.RoundToInt(position.x / BlockPlan.CellSize), Mathf.RoundToInt(-position.z / BlockPlan.CellSize));

        private static Vector3[] Spots(GameObject street, string group) =>
            street.transform.Find(group).Cast<Transform>().Select(t => t.position).ToArray();

        private GameObject Populated(ulong seed)
        {
            GameObject street = StreetBuilder.Build(BlockPlan.Parse(Map), 1);
            _roots.Add(street);
            StressScene.Populate(street.transform, seed);
            return street;
        }
    }
}
