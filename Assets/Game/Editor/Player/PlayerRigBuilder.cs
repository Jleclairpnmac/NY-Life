using System.IO;
using NycGame.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Builds the player's body from the CC0 Quaternius Man_Suit rig: black suit, white shirt, navy tie and polished
    /// shoes from the palette materials, 1.82 m tall with his soles on the ground. Also builds his Animator Controller
    /// (Idle/Walk/Run blend, Jump/Fall/Land, Clap) and a carry socket in the right hand, and wires a
    /// <see cref="PlayerAnimator"/> on the player root.
    /// </summary>
    public static class PlayerRigBuilder
    {
        public const string Folder = MaterialLibrary.GeneratedRoot + "/Player";
        public const string ControllerPath = Folder + "/PlayerAnimator.controller";
        internal const string PeopleFolder = "Assets/ThirdParty/Quaternius/People";
        const string Model = PeopleFolder + "/Man_Suit.glb";
        const float Height = 1.82f;

        // PlayerController's walk and run speeds, and how fast the planted foot moves in Man_Walk and Man_Run at 1.82 m
        // (measured from the clips). The blend tree's time scales make them agree so the feet don't slide.
        const float WalkSpeed = 1.5f, RunSpeed = 5.2f, SlowWalkSpeed = 0.6f;
        const float WalkClipSpeed = 1.6f, RunClipSpeed = 4.5f;

        // Normalized times in Man_Jump: leaving the ground, legs reaching down for the landing, touching down, settled.
        const float TakeOff = 0.22f, FallPose = 0.6f, TouchDown = 0.7f, Settled = 0.86f;

        /// <summary>What a Quaternius material slot covers, from its name.</summary>
        internal enum Slot { Top, Bottom, Shirt, Tie, Skin, Hair, Eyes, Shoes }

        /// <summary>
        /// Adds the dressed, animated man under <paramref name="root"/> with his soles at local height
        /// <paramref name="groundY"/>, and a wired <see cref="PlayerAnimator"/> on the root.
        /// </summary>
        public static PlayerAnimator Build(GameObject root, float groundY)
        {
            var controller = BuildController();
            var animator = Spawn(Model, Height, FindClip(Model, "Man_Idle"), root.transform, groundY, out var skin);
            animator.runtimeAnimatorController = controller;

            var materials = skin.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = MaterialLibrary.Get(SuitMaterial(SlotOf(materials[i])));
            skin.sharedMaterials = materials;

            // Grip point between palm and fingers. In the idle pose (sampled by Spawn) its axes match the character's,
            // and it cancels the armature's scale so whatever is parented to it keeps its own size.
            var model = animator.transform;
            var hand = FindBone(model, "Palm.R");
            var socket = new GameObject("RightHand").transform;
            socket.SetParent(hand, false);
            socket.SetPositionAndRotation(FindBone(model, "MiddleHand.R").position, root.transform.rotation);
            socket.localScale = Vector3.one / hand.lossyScale.x;

            var rig = root.AddComponent<PlayerAnimator>();
            SerializedTools.Set(rig, "animator", animator);
            SerializedTools.Set(rig, "torso", FindBone(model, "Torso"));
            SerializedTools.Set(rig, "neck", FindBone(model, "Neck"));
            SerializedTools.Set(rig, "head", FindBone(model, "Head"));
            SerializedTools.Set(rig, "rightHand", socket);
            SerializedTools.Set(rig, "rightForearm", FindBone(model, "LowerArm.R"));
            return rig;
        }

        static Mat SuitMaterial(Slot slot) => slot switch
        {
            Slot.Shirt => Mat.Shirt,
            Slot.Tie => Mat.Tie,
            Slot.Skin => Mat.Skin,
            Slot.Hair => Mat.Hair,
            Slot.Eyes or Slot.Shoes => Mat.Shoes, // Quaternius men share one dark material for eyes and shoes
            _ => Mat.Suit,                         // "Shirt" on Man_Suit is the jacket, "Pants" the trousers
        };

        // ---------------- controller ----------------

        static AnimatorController BuildController()
        {
            string anim = Folder + "/Anim";
            AnimationClip Copy(string clip, string state, bool loop) => CopyClip(FindClip(Model, clip), $"{anim}/Player_{state}.anim", loop);
            var idle = Copy("Man_Idle", "Idle", true);
            var walk = Copy("Man_Walk", "Walk", true);
            var run = Copy("Man_Run", "Run", true);
            var jump = Copy("Man_Jump", "Jump", false);
            var clap = Copy("Man_Clapping", "Clap", true);
            RemoveLift(jump);

            Directory.CreateDirectory(Folder);
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter { name = "Grounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Celebrate", AnimatorControllerParameterType.Bool);

            var locomotion = controller.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, SlowWalkSpeed); // same stride at a slower cadence, for the ramp up and analog sticks
            tree.AddChild(walk, WalkSpeed);
            tree.AddChild(run, RunSpeed);
            var children = tree.children;
            children[1].timeScale = SlowWalkSpeed / WalkClipSpeed;
            children[2].timeScale = WalkSpeed / WalkClipSpeed;
            children[3].timeScale = RunSpeed / RunClipSpeed;
            tree.children = children;

            var machine = controller.layers[0].stateMachine;
            machine.defaultState = locomotion;
            // At 0.8x the clip's air time matches a 1 m jump (0.67 s from take-off to touch-down).
            var jumpState = State(machine, "Jump", jump, 0.8f, new Vector3(500f, -60f, 0f));
            var fall = State(machine, "Fall", jump, 0f, new Vector3(750f, 40f, 0f)); // speed 0 holds the pose at the entry offset
            var land = State(machine, "Land", jump, 1.2f, new Vector3(500f, 160f, 0f));
            var clapState = State(machine, "Clap", clap, 1f, new Vector3(250f, 260f, 0f));

            var toJump = Fade(machine.AddAnyStateTransition(jumpState), 0.08f, TakeOff);
            toJump.canTransitionToSelf = false;
            toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

            Fade(jumpState.AddTransition(fall), 0.12f, FallPose, FallPose);
            Fade(locomotion.AddTransition(fall), 0.2f, FallPose).AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");

            foreach (var air in new[] { jumpState, fall })
            {
                var toLand = Fade(air.AddTransition(land), 0.08f, TouchDown);
                toLand.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
                toLand.AddCondition(AnimatorConditionMode.Less, 2f, "Speed");
                // Landing on the run goes straight back into the stride.
                var toRun = Fade(air.AddTransition(locomotion), 0.12f);
                toRun.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
                toRun.AddCondition(AnimatorConditionMode.Greater, 2f, "Speed");
            }
            Fade(land.AddTransition(locomotion), 0.15f, 0f, Settled);
            Fade(land.AddTransition(locomotion), 0.12f).AddCondition(AnimatorConditionMode.Greater, 2f, "Speed");

            var toClap = Fade(locomotion.AddTransition(clapState), 0.2f);
            toClap.AddCondition(AnimatorConditionMode.If, 0f, "Celebrate");
            toClap.AddCondition(AnimatorConditionMode.Less, 0.5f, "Speed");
            Fade(clapState.AddTransition(locomotion), 0.25f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Celebrate");
            Fade(clapState.AddTransition(locomotion), 0.2f).AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");

            AssetDatabase.SaveAssets();
            return controller;
        }

        static AnimatorState State(AnimatorStateMachine machine, string name, Motion motion, float speed, Vector3 position)
        {
            var state = machine.AddState(name, position);
            state.motion = motion;
            state.speed = speed;
            return state;
        }

        /// <summary>A fixed-length crossfade into the destination at normalized <paramref name="offset"/>; exits at <paramref name="exitTime"/> if given.</summary>
        static AnimatorStateTransition Fade(AnimatorStateTransition t, float seconds, float offset = 0f, float exitTime = -1f)
        {
            t.hasFixedDuration = true;
            t.duration = seconds;
            t.offset = offset;
            t.hasExitTime = exitTime >= 0f;
            if (t.hasExitTime) t.exitTime = exitTime;
            return t;
        }

        /// <summary>
        /// Man_Jump lifts the whole body about 0.45 m in place. The CharacterController already does the rising, so take
        /// that lift out of the hips and feet and keep only the crouch and the tucked legs.
        /// </summary>
        static void RemoveLift(AnimationClip clip)
        {
            var bindings = AnimationUtility.GetCurveBindings(clip);
            AnimationCurve body = null;
            foreach (var b in bindings)
                if (IsHeight(b, "Body")) body = AnimationUtility.GetEditorCurve(clip, b);
            if (body == null)
            {
                Debug.LogWarning($"{clip.name}: no Body height curve, jump keeps its built-in lift");
                return;
            }
            float rest = body.Evaluate(0f);
            foreach (var b in bindings)
            {
                if (!IsHeight(b, "Body") && !IsHeight(b, "Foot.L") && !IsHeight(b, "Foot.R")) continue;
                var keys = AnimationUtility.GetEditorCurve(clip, b).keys;
                for (int i = 0; i < keys.Length; i++) keys[i].value -= Mathf.Max(0f, body.Evaluate(keys[i].time) - rest);
                for (int i = 0; i < keys.Length; i++) // the source keys are linear; keep them linear after the edit
                {
                    keys[i].inTangent = i > 0 ? Slope(keys[i - 1], keys[i]) : 0f;
                    keys[i].outTangent = i < keys.Length - 1 ? Slope(keys[i], keys[i + 1]) : 0f;
                }
                AnimationUtility.SetEditorCurve(clip, b, new AnimationCurve(keys));
            }
            EditorUtility.SetDirty(clip);
        }

        static bool IsHeight(EditorCurveBinding b, string bone) =>
            b.type == typeof(Transform) && b.propertyName.EndsWith("LocalPosition.y") && (b.path == bone || b.path.EndsWith("/" + bone));

        static float Slope(Keyframe a, Keyframe b) => (b.value - a.value) / Mathf.Max(1e-5f, b.time - a.time);

        // ---------------- shared with PartyGuestBuilder ----------------

        /// <summary>
        /// Instantiates a Quaternius person under <paramref name="parent"/>, scaled to <paramref name="height"/>, posed in the
        /// first frame of <paramref name="pose"/> with its soles at local <paramref name="groundY"/>. Returns its Animator
        /// (root motion off, always animating) and the skinned renderer.
        /// </summary>
        internal static Animator Spawn(string modelPath, float height, AnimationClip pose, Transform parent, float groundY, out SkinnedMeshRenderer skin)
        {
            var inst = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
            inst.name = Path.GetFileNameWithoutExtension(modelPath);
            skin = inst.GetComponentInChildren<SkinnedMeshRenderer>();
            // The rest pose is a standing T-pose, so its bounds give the full height.
            inst.transform.localScale = Vector3.one * (height / LifeAssetBuilder.BakedWorldBounds(skin).size.y);
            pose.SampleAnimation(inst, 0f);
            float soles = LifeAssetBuilder.BakedWorldBounds(skin).min.y;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = new Vector3(0f, groundY - soles, 0f);

            skin.quality = SkinQuality.Bone4;
            skin.updateWhenOffscreen = true;
            skin.skinnedMotionVectors = false;
            skin.shadowCastingMode = ShadowCastingMode.On;

            var animator = inst.GetComponent<Animator>();
            if (animator == null) animator = inst.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return animator;
        }

        /// <summary>The model's clip whose glTF name is <paramref name="name"/> (glTFast prefixes it with the armature, e.g. HumanArmature|Man_Idle).</summary>
        internal static AnimationClip FindClip(string modelPath, string name)
        {
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(modelPath))
                if (a is AnimationClip c && !c.name.StartsWith("__preview") && (c.name == name || c.name.EndsWith("|" + name))) return c;
            throw new System.InvalidOperationException($"{modelPath} has no animation clip named {name}");
        }

        /// <summary>Saves a copy of <paramref name="source"/> at <paramref name="path"/> with looping set.</summary>
        internal static AnimationClip CopyClip(AnimationClip source, string path, bool loop)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.DeleteAsset(path);
            var copy = Object.Instantiate(source);
            copy.name = Path.GetFileNameWithoutExtension(path);
            var settings = AnimationUtility.GetAnimationClipSettings(copy);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(copy, settings);
            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }

        internal static Slot SlotOf(Material source)
        {
            string n = source != null ? source.name.ToLowerInvariant() : "";
            if (n.Contains("skin")) return Slot.Skin;
            if (n.Contains("hair") || n.Contains("brow")) return Slot.Hair;
            if (n.Contains("eye")) return Slot.Eyes;
            if (n.Contains("shoe") || n.Contains("boot")) return Slot.Shoes;
            if (n.Contains("tie")) return Slot.Tie;
            if (n.Contains("detail")) return Slot.Shirt; // collar, shirt front and cuffs on Man_Suit
            if (n.Contains("pant") || n.Contains("sock") || n.Contains("skirt")) return Slot.Bottom;
            return Slot.Top;
        }

        internal static Transform FindBone(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            throw new System.InvalidOperationException($"{root.name} has no bone named {name}");
        }
    }
}
