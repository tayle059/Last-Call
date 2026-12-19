using System.Collections.Generic;
using UnityEngine;
using Ring = LastCall.World.LoftMesh.Ring;

namespace LastCall.World
{
    /// <summary>
    /// A stand-in for the game's people: someone in a long coat and a hat, with as many triangles and bones
    /// as a finished character and a looping walk. It exists only to measure with.
    /// </summary>
    internal sealed class StandInCharacter
    {
        private const string WalkName = "Walk";
        private const float Coat = 0.125f, Skin = 0.375f, Hat = 0.625f, Shoes = 0.875f;

        private readonly struct Bone
        {
            public readonly string Name;
            public readonly int Parent;
            public readonly Vector3 Position;

            public Bone(string name, int parent, float x, float y, float z)
            {
                Name = name;
                Parent = parent;
                Position = new Vector3(x, y, z);
            }
        }

        private const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, HatBone = 5;
        private const int LeftArm = 6, RightArm = 11, LeftLeg = 16, RightLeg = 20, CoatTails = 24;
        private const int TailCount = 6;

        // Standing upright, facing +Z, feet at zero.
        private static readonly Bone[] Skeleton = MakeSkeleton();

        private readonly Mesh _mesh = MakeMesh();
        private readonly AnimationClip _walk = MakeWalk();
        private readonly Material[] _outfits =
        {
            MakeOutfit("Dark Coat", 0.35f), MakeOutfit("Grey Coat", 0.9f), MakeOutfit("Pale Coat", 1.7f)
        };

        /// <summary>Creates one person. Everyone shares the mesh, the walk and three outfits.</summary>
        /// <param name="start">How far into the walk to begin, from 0 to 1.</param>
        public GameObject Create(string name, Transform parent, int outfit, float start, float stridesPerSecond)
        {
            var person = new GameObject(name);
            person.transform.SetParent(parent, false);

            var bones = new Transform[Skeleton.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                Bone bone = Skeleton[i];
                bones[i] = new GameObject(bone.Name).transform;
                bones[i].SetParent(i == Hips ? person.transform : bones[bone.Parent], false);
                bones[i].localPosition = LocalPosition(i);
            }

            var body = new GameObject("Body").AddComponent<SkinnedMeshRenderer>();
            body.transform.SetParent(person.transform, false);
            body.sharedMesh = _mesh;
            body.bones = bones;
            body.rootBone = bones[Hips];
            body.localBounds = new Bounds(new Vector3(0f, -0.05f, 0f), new Vector3(1.4f, 2.1f, 1.4f));
            body.sharedMaterial = _outfits[outfit % _outfits.Length];

            var player = person.AddComponent<Animation>();
            player.AddClip(_walk, WalkName);
            player.clip = _walk;
            // Everyone is animated even out of view: the budget is for all of them.
            player.cullingType = AnimationCullingType.AlwaysAnimate;
            player.Play(WalkName);
            AnimationState state = player[WalkName];
            state.normalizedTime = start;
            state.speed = stridesPerSecond;
            return person;
        }

        private static Material MakeOutfit(string name, float brightness)
        {
            Color skin = Color.Lerp(NoirPalette.Wall, NoirPalette.LampLight, 0.45f);
            Color coat = NoirPalette.Wall * brightness;
            return StandInMaterials.Strip(name, 0.35f, coat, skin, NoirPalette.Road, NoirPalette.Water);
        }

        private static Bone[] MakeSkeleton()
        {
            var bones = new List<Bone>
            {
                new Bone("Hips", -1, 0f, 0.95f, 0f),
                new Bone("Spine", Hips, 0f, 1.08f, 0f),
                new Bone("Chest", Spine, 0f, 1.25f, 0f),
                new Bone("Neck", Chest, 0f, 1.49f, 0f),
                new Bone("Head", Neck, 0f, 1.57f, 0.01f),
                new Bone("Hat", Head, 0f, 1.73f, 0f)
            };
            AddArm(bones, "Left", -1f);
            AddArm(bones, "Right", 1f);
            AddLeg(bones, "Left", -1f);
            AddLeg(bones, "Right", 1f);
            for (int i = 0; i < TailCount; i++)
            {
                float angle = i * 2f * Mathf.PI / TailCount;
                bones.Add(new Bone("Coat Tail " + i, Hips, 0.17f * Mathf.Cos(angle), 0.9f, 0.14f * Mathf.Sin(angle)));
            }
            return bones.ToArray();
        }

        private static void AddArm(List<Bone> bones, string side, float sign)
        {
            int first = bones.Count;
            bones.Add(new Bone(side + " Collar", Chest, sign * 0.06f, 1.43f, 0f));
            bones.Add(new Bone(side + " Upper Arm", first, sign * 0.21f, 1.41f, 0f));
            bones.Add(new Bone(side + " Forearm", first + 1, sign * 0.24f, 1.14f, 0f));
            bones.Add(new Bone(side + " Hand", first + 2, sign * 0.25f, 0.89f, 0f));
            bones.Add(new Bone(side + " Fingers", first + 3, sign * 0.25f, 0.81f, 0f));
        }

        private static void AddLeg(List<Bone> bones, string side, float sign)
        {
            int first = bones.Count;
            bones.Add(new Bone(side + " Thigh", Hips, sign * 0.09f, 0.92f, 0f));
            bones.Add(new Bone(side + " Shin", first, sign * 0.1f, 0.5f, 0f));
            bones.Add(new Bone(side + " Foot", first + 1, sign * 0.1f, 0.09f, -0.02f));
            bones.Add(new Bone(side + " Toes", first + 2, sign * 0.1f, 0.03f, 0.1f));
        }

        private static Vector3 LocalPosition(int bone) =>
            bone == Hips ? Skeleton[bone].Position : Skeleton[bone].Position - Skeleton[Skeleton[bone].Parent].Position;

        private static Mesh MakeMesh()
        {
            var loft = new LoftMesh();
            loft.Add(new[]
            {
                new Ring(0f, 0.42f, -0.01f, 0.25f, 0.21f), new Ring(0f, 0.62f, -0.01f, 0.225f, 0.185f),
                new Ring(0f, 0.86f, 0f, 0.195f, 0.155f), new Ring(0f, 1.04f, 0f, 0.165f, 0.125f),
                new Ring(0f, 1.22f, 0.01f, 0.205f, 0.14f), new Ring(0f, 1.38f, 0f, 0.225f, 0.13f),
                new Ring(0f, 1.46f, 0f, 0.16f, 0.1f), new Ring(0f, 1.52f, -0.01f, 0.1f, 0.095f),
                new Ring(0f, 1.57f, -0.015f, 0.105f, 0.1f)
            }, Coat, 34, 4, weigh: WeighCoat);
            loft.Add(new[]
            {
                new Ring(0f, 1.49f, 0.01f, 0.05f, 0.055f), new Ring(0f, 1.56f, 0.02f, 0.055f, 0.07f),
                new Ring(0f, 1.62f, 0.02f, 0.072f, 0.09f), new Ring(0f, 1.7f, 0.01f, 0.078f, 0.098f),
                new Ring(0f, 1.78f, 0f, 0.07f, 0.09f)
            }, Skin, 22, 4, weigh: _ => Only(Head));
            loft.Add(new[]
            {
                new Ring(0f, 1.735f, 0.005f, 0.085f, 0.105f), new Ring(0f, 1.725f, 0.01f, 0.155f, 0.185f),
                new Ring(0f, 1.737f, 0.01f, 0.158f, 0.188f), new Ring(0f, 1.75f, 0.005f, 0.092f, 0.112f),
                new Ring(0f, 1.84f, 0f, 0.088f, 0.108f), new Ring(0f, 1.875f, -0.005f, 0.05f, 0.085f),
                new Ring(0f, 1.865f, -0.005f, 0.01f, 0.06f)
            }, Hat, 28, 2, weigh: _ => Only(HatBone));
            AddLimbs(loft, -1f, LeftArm, LeftLeg);
            AddLimbs(loft, 1f, RightArm, RightLeg);

            Mesh mesh = loft.ToMesh("Stand-in Character");
            var bindPoses = new Matrix4x4[Skeleton.Length];
            for (int i = 0; i < bindPoses.Length; i++)
                bindPoses[i] = Matrix4x4.Translate(-Skeleton[i].Position);
            mesh.bindposes = bindPoses;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddLimbs(LoftMesh loft, float side, int arm, int leg)
        {
            loft.Add(new[]
            {
                new Ring(side * 0.252f, 0.87f, 0f, 0.052f, 0.056f), new Ring(side * 0.248f, 0.98f, 0f, 0.056f, 0.06f),
                new Ring(side * 0.24f, 1.14f, 0f, 0.06f, 0.064f), new Ring(side * 0.225f, 1.3f, 0f, 0.068f, 0.074f),
                new Ring(side * 0.195f, 1.42f, 0f, 0.07f, 0.08f), new Ring(side * 0.16f, 1.465f, 0f, 0.04f, 0.05f)
            }, Coat, 16, 5, weigh: p => AlongChain(p.y, arm + 1, 2));
            loft.Add(new[]
            {
                new Ring(side * 0.25f, 0.74f, 0.01f, 0.012f, 0.025f), new Ring(side * 0.252f, 0.8f, 0.005f, 0.02f, 0.042f),
                new Ring(side * 0.25f, 0.89f, 0f, 0.028f, 0.036f)
            }, Skin, 12, 4, weigh: p => AlongChain(p.y, arm + 3, 2));
            loft.Add(new[]
            {
                new Ring(side * 0.1f, 0.07f, -0.01f, 0.07f, 0.085f), new Ring(side * 0.1f, 0.28f, -0.01f, 0.068f, 0.08f),
                new Ring(side * 0.1f, 0.5f, 0f, 0.07f, 0.08f), new Ring(side * 0.095f, 0.72f, 0f, 0.082f, 0.092f),
                new Ring(side * 0.085f, 0.95f, 0f, 0.085f, 0.1f)
            }, Coat, 18, 6, weigh: p => AlongChain(p.y, leg, 2));
            loft.Add(new[]
            {
                new Ring(side * 0.1f, 0f, 0.045f, 0.045f, 0.145f, 0.2f), new Ring(side * 0.1f, 0.04f, 0.045f, 0.05f, 0.15f, 0.2f),
                new Ring(side * 0.1f, 0.08f, 0.01f, 0.045f, 0.1f), new Ring(side * 0.1f, 0.14f, -0.015f, 0.042f, 0.055f)
            }, Shoes, 16, 3, weigh: p => p.z > 0.1f ? Only(leg + 3) : Only(leg + 2));
        }

        // Above the waist the coat follows the back; below it, the two nearest of the bones round its hem.
        private static BoneWeight WeighCoat(Vector3 point)
        {
            if (point.y >= Skeleton[Hips].Position.y)
                return AlongSpine(point.y);
            float turn = Mathf.Repeat(Mathf.Atan2(point.z, point.x) / (2f * Mathf.PI), 1f) * TailCount;
            int near = (int)turn % TailCount;
            float toNext = turn - (int)turn;
            float loose = Mathf.InverseLerp(Skeleton[Hips].Position.y, 0.75f, point.y);
            return new BoneWeight
            {
                boneIndex0 = CoatTails + near, weight0 = loose * (1f - toNext),
                boneIndex1 = CoatTails + (near + 1) % TailCount, weight1 = loose * toNext,
                boneIndex2 = Hips, weight2 = 1f - loose
            };
        }

        private static BoneWeight AlongSpine(float height)
        {
            for (int bone = Neck; bone > Hips; bone--)
            {
                float bottom = Skeleton[bone - 1].Position.y;
                if (height >= bottom)
                    return Mix(bone - 1, bone, Mathf.InverseLerp(bottom, Skeleton[bone].Position.y, height));
            }
            return Only(Hips);
        }

        // Blends over a few centimetres round each joint of a limb that hangs down.
        private static BoneWeight AlongChain(float height, int first, int count)
        {
            const float softness = 0.06f;
            for (int bone = first + count - 1; bone > first; bone--)
            {
                float joint = Skeleton[bone].Position.y;
                if (height < joint + softness)
                    return Mix(bone, bone - 1, Mathf.InverseLerp(joint - softness, joint + softness, height));
            }
            return Only(first);
        }

        private static BoneWeight Only(int bone) => new BoneWeight { boneIndex0 = bone, weight0 = 1f };

        private static BoneWeight Mix(int a, int b, float towardsB) => new BoneWeight
        {
            boneIndex0 = a, weight0 = 1f - towardsB, boneIndex1 = b, weight1 = towardsB
        };

        // A real clip with keys for every bone, played by the Animation component. Unity can only fill
        // clips for that component at runtime; an Animator needs a clip saved in the project.
        private static AnimationClip MakeWalk()
        {
            const int keys = 16;
            var clip = new AnimationClip { name = WalkName, legacy = true, wrapMode = WrapMode.Loop };
            for (int bone = 0; bone < Skeleton.Length; bone++)
            {
                var curves = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                for (int key = 0; key <= keys; key++)
                {
                    float time = key / (float)keys;
                    Quaternion pose = Quaternion.Euler(WalkPose(bone, time * 2f * Mathf.PI));
                    for (int i = 0; i < 4; i++)
                        curves[i].AddKey(time, pose[i]);
                }
                string path = PathTo(bone);
                for (int i = 0; i < 4; i++)
                    clip.SetCurve(path, typeof(Transform), "localRotation." + "xyzw"[i], curves[i]);
            }

            var bob = new AnimationCurve();
            for (int key = 0; key <= keys; key++)
                bob.AddKey(key / (float)keys, Skeleton[Hips].Position.y + 0.02f * Mathf.Cos(key * 4f * Mathf.PI / keys));
            clip.SetCurve(PathTo(Hips), typeof(Transform), "localPosition.y", bob);
            clip.EnsureQuaternionContinuity();
            return clip;
        }

        // Degrees round each axis, with the left leg forward at a quarter of the stride.
        private static Vector3 WalkPose(int bone, float stride)
        {
            float swing = Mathf.Sin(stride);
            switch (bone)
            {
                case Hips: return new Vector3(2f, 5f * swing, 1.5f * Mathf.Cos(stride));
                case Spine: return new Vector3(2f, -4f * swing, 0f);
                case Chest: return new Vector3(1f, -6f * swing, -1f * Mathf.Cos(stride));
                case Neck: return new Vector3(2f, 3f * swing, 0f);
                case Head: return new Vector3(4f + Mathf.Cos(stride * 2f), 2f * swing, 0f);
                case HatBone: return new Vector3(0.5f * Mathf.Cos(stride * 2f), 0f, 0f);
            }
            if (bone >= CoatTails)
                return TailPose(bone - CoatTails, swing);
            if (bone >= LeftLeg)
                return bone < RightLeg ? LegPose(bone - LeftLeg, stride) : LegPose(bone - RightLeg, stride + Mathf.PI);
            return bone < RightArm ? ArmPose(bone - LeftArm, -swing, -1f) : ArmPose(bone - RightArm, swing, 1f);
        }

        private static Vector3 LegPose(int part, float stride)
        {
            float swing = Mathf.Sin(stride);
            float lift = Mathf.Max(0f, Mathf.Cos(stride)); // The knee bends while the foot comes forward.
            switch (part)
            {
                case 0: return new Vector3(-24f * swing - 8f * lift, 0f, 0f);
                case 1: return new Vector3(6f + 42f * lift, 0f, 0f);
                case 2: return new Vector3(8f * swing - 12f * lift, 0f, 0f);
                default: return new Vector3(-18f * Mathf.Max(0f, -swing), 0f, 0f);
            }
        }

        private static Vector3 ArmPose(int part, float swing, float side)
        {
            switch (part)
            {
                case 0: return new Vector3(0f, 2f * swing, 0f);
                case 1: return new Vector3(-20f * swing, 0f, side * 4f);
                case 2: return new Vector3(-18f - 10f * Mathf.Max(0f, swing), 0f, 0f);
                case 3: return new Vector3(-4f * swing, 0f, 0f);
                default: return new Vector3(-20f - 4f * swing, 0f, 0f);
            }
        }

        // Each part of the hem is pushed out by the leg behind it.
        private static Vector3 TailPose(int tail, float swing)
        {
            float angle = tail * 2f * Mathf.PI / TailCount;
            float side = Mathf.Cos(angle), front = Mathf.Sin(angle);
            return new Vector3(14f * swing * side - 5f * Mathf.Abs(swing) * front, 0f, 3f * Mathf.Abs(swing) * side);
        }

        private static string PathTo(int bone) =>
            bone == Hips ? Skeleton[bone].Name : PathTo(Skeleton[bone].Parent) + "/" + Skeleton[bone].Name;
    }
}
