using NycGame.Interaction;
using NycGame.Player;
using NycGame.World;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Builds the player prefab: a placeholder man in a tailored black suit made of primitives, rigged with
    /// pivots for <see cref="SuitedManAnimator"/>, plus controller, interaction and area tracking.
    /// </summary>
    public static class SuitedManBuilder
    {
        public const string PrefabPath = MaterialLibrary.GeneratedRoot + "/Player.prefab";

        public static GameObject BuildPrefab()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            var root = new GameObject("Player");

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.28f;
            cc.center = new Vector3(0f, 0.92f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.04f;
            cc.minMoveDistance = 0f;

            var cameraTarget = new GameObject("CameraTarget").transform;
            cameraTarget.SetParent(root.transform, false);
            cameraTarget.localPosition = new Vector3(0f, 1.58f, 0f);

            var controller = root.AddComponent<PlayerController>();
            SerializedTools.Set(controller, "cameraTarget", cameraTarget);
            root.AddComponent<AreaTracker>();
            root.AddComponent<Interactor>();

            var model = new GameObject("SuitedMan").transform;
            model.SetParent(root.transform, false);

            var hips = Pivot("Hips", model, new Vector3(0f, 0.98f, 0f));
            Part(PrimitiveType.Cube, Mat.Suit, hips, new Vector3(0f, -0.03f, 0f), new Vector3(0.34f, 0.2f, 0.2f));

            var torso = Pivot("Torso", hips, new Vector3(0f, 0.02f, 0f));
            Part(PrimitiveType.Cube, Mat.Suit, torso, new Vector3(0f, 0.31f, 0f), new Vector3(0.42f, 0.5f, 0.23f));
            Part(PrimitiveType.Cube, Mat.Suit, torso, new Vector3(0f, 0.03f, 0.005f), new Vector3(0.4f, 0.16f, 0.24f));
            Part(PrimitiveType.Cube, Mat.Suit, torso, new Vector3(0f, 0.55f, 0f), new Vector3(0.48f, 0.1f, 0.22f));
            Part(PrimitiveType.Cube, Mat.Shirt, torso, new Vector3(0f, 0.47f, 0.112f), new Vector3(0.13f, 0.2f, 0.02f), new Vector3(0f, 0f, 0f));
            Part(PrimitiveType.Cube, Mat.Tie, torso, new Vector3(0f, 0.38f, 0.124f), new Vector3(0.055f, 0.3f, 0.02f));
            Part(PrimitiveType.Cube, Mat.Tie, torso, new Vector3(0f, 0.545f, 0.125f), new Vector3(0.06f, 0.05f, 0.025f));
            Part(PrimitiveType.Cube, Mat.Suit, torso, new Vector3(-0.075f, 0.44f, 0.118f), new Vector3(0.07f, 0.26f, 0.015f), new Vector3(0f, 0f, -16f));
            Part(PrimitiveType.Cube, Mat.Suit, torso, new Vector3(0.075f, 0.44f, 0.118f), new Vector3(0.07f, 0.26f, 0.015f), new Vector3(0f, 0f, 16f));
            Part(PrimitiveType.Cube, Mat.Shirt, torso, new Vector3(-0.14f, 0.46f, 0.118f), new Vector3(0.07f, 0.025f, 0.012f));
            Part(PrimitiveType.Cube, Mat.Gold, torso, new Vector3(0f, 0.2f, 0.118f), new Vector3(0.02f, 0.02f, 0.01f));
            Part(PrimitiveType.Cube, Mat.Shirt, torso, new Vector3(0f, 0.615f, -0.01f), new Vector3(0.15f, 0.05f, 0.15f));
            Part(PrimitiveType.Cylinder, Mat.Skin, torso, new Vector3(0f, 0.66f, 0f), new Vector3(0.1f, 0.05f, 0.1f));

            var head = Pivot("Head", torso, new Vector3(0f, 0.68f, 0f));
            Part(PrimitiveType.Sphere, Mat.Skin, head, new Vector3(0f, 0.13f, 0.01f), new Vector3(0.19f, 0.24f, 0.21f));
            Part(PrimitiveType.Sphere, Mat.Hair, head, new Vector3(0f, 0.2f, -0.008f), new Vector3(0.2f, 0.13f, 0.215f));
            Part(PrimitiveType.Cube, Mat.Skin, head, new Vector3(0f, 0.12f, 0.115f), new Vector3(0.03f, 0.05f, 0.04f));
            Part(PrimitiveType.Sphere, Mat.Skin, head, new Vector3(-0.098f, 0.13f, 0f), new Vector3(0.03f, 0.055f, 0.035f));
            Part(PrimitiveType.Sphere, Mat.Skin, head, new Vector3(0.098f, 0.13f, 0f), new Vector3(0.03f, 0.055f, 0.035f));

            var arms = new Transform[4];
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                var upper = Pivot(side == 0 ? "UpperArmL" : "UpperArmR", torso, new Vector3(0.25f * s, 0.54f, 0f));
                Part(PrimitiveType.Capsule, Mat.Suit, upper, new Vector3(0f, -0.15f, 0f), new Vector3(0.11f, 0.16f, 0.11f));
                var fore = Pivot(side == 0 ? "ForearmL" : "ForearmR", upper, new Vector3(0f, -0.3f, 0f));
                Part(PrimitiveType.Capsule, Mat.Suit, fore, new Vector3(0f, -0.13f, 0f), new Vector3(0.095f, 0.14f, 0.095f));
                Part(PrimitiveType.Cylinder, Mat.Shirt, fore, new Vector3(0f, -0.27f, 0f), new Vector3(0.085f, 0.015f, 0.085f));
                Part(PrimitiveType.Sphere, Mat.Skin, fore, new Vector3(0f, -0.34f, 0.005f), new Vector3(0.075f, 0.1f, 0.045f));
                arms[side] = upper;
                arms[side + 2] = fore;
            }

            var legs = new Transform[4];
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                var thigh = Pivot(side == 0 ? "ThighL" : "ThighR", hips, new Vector3(0.1f * s, -0.06f, 0f));
                Part(PrimitiveType.Capsule, Mat.Suit, thigh, new Vector3(0f, -0.22f, 0f), new Vector3(0.15f, 0.24f, 0.15f));
                var shin = Pivot(side == 0 ? "ShinL" : "ShinR", thigh, new Vector3(0f, -0.45f, 0f));
                Part(PrimitiveType.Capsule, Mat.Suit, shin, new Vector3(0f, -0.21f, 0f), new Vector3(0.125f, 0.23f, 0.125f));
                Part(PrimitiveType.Cube, Mat.Shoes, shin, new Vector3(0f, -0.435f, 0.045f), new Vector3(0.105f, 0.075f, 0.27f));
                legs[side] = thigh;
                legs[side + 2] = shin;
            }

            var animator = model.gameObject.AddComponent<SuitedManAnimator>();
            SerializedTools.Set(animator, "player", controller);
            SerializedTools.Set(animator, "hips", hips);
            SerializedTools.Set(animator, "torso", torso);
            SerializedTools.Set(animator, "head", head);
            SerializedTools.Set(animator, "thighL", legs[0]);
            SerializedTools.Set(animator, "thighR", legs[1]);
            SerializedTools.Set(animator, "shinL", legs[2]);
            SerializedTools.Set(animator, "shinR", legs[3]);
            SerializedTools.Set(animator, "upperArmL", arms[0]);
            SerializedTools.Set(animator, "upperArmR", arms[1]);
            SerializedTools.Set(animator, "forearmL", arms[2]);
            SerializedTools.Set(animator, "forearmR", arms[3]);

            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = playerLayer;

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PrefabPath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static Transform Pivot(string name, Transform parent, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        static void Part(PrimitiveType type, Mat mat, Transform parent, Vector3 localPos, Vector3 scale, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = type.ToString();
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Get(mat);
        }
    }
}
