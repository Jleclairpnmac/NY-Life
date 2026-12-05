using System.Collections.Generic;
using System.IO;
using NycGame.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Builds the six rooftop party guests from the Quaternius people, dressed for an evening out in dark jewel tones
    /// and satin, each with an Idle/Clap Animator Controller and a <see cref="GuestReaction"/>. Self-contained, so it can
    /// run before the Penthouse scene is built.
    /// </summary>
    public static class PartyGuestBuilder
    {
        public const string Folder = LifeAssetBuilder.Folder + "/Guests";

        readonly struct Swatch
        {
            public readonly string name;
            public readonly Color color; // sRGB
            public readonly float smoothness;

            public Swatch(string name, Color color, float smoothness)
            {
                this.name = name;
                this.color = color;
                this.smoothness = smoothness;
            }
        }

        // Fabrics and finishes.
        static readonly Swatch Emerald = new Swatch("Emerald", new Color(0.02f, 0.36f, 0.25f), 0.62f);
        static readonly Swatch Sapphire = new Swatch("Sapphire", new Color(0.07f, 0.17f, 0.52f), 0.6f);
        static readonly Swatch Wine = new Swatch("Wine", new Color(0.42f, 0.04f, 0.11f), 0.6f);
        static readonly Swatch Midnight = new Swatch("Midnight", new Color(0.05f, 0.07f, 0.15f), 0.32f);
        static readonly Swatch TealVelvet = new Swatch("TealVelvet", new Color(0.03f, 0.24f, 0.27f), 0.26f);
        static readonly Swatch Aubergine = new Swatch("Aubergine", new Color(0.27f, 0.08f, 0.25f), 0.4f);
        static readonly Swatch Charcoal = new Swatch("Charcoal", new Color(0.09f, 0.09f, 0.1f), 0.3f);
        static readonly Swatch BlackSatin = new Swatch("BlackSatin", new Color(0.03f, 0.03f, 0.035f), 0.45f);
        static readonly Swatch White = new Swatch("WhiteShirt", new Color(0.93f, 0.93f, 0.91f), 0.3f);
        static readonly Swatch Burgundy = new Swatch("BurgundySilk", new Color(0.45f, 0.06f, 0.1f), 0.6f);
        static readonly Swatch Onyx = new Swatch("Onyx", new Color(0.02f, 0.02f, 0.025f), 0.85f); // eyes, patent shoes, black tie
        static readonly Swatch Gold = new Swatch("Gold", new Color(0.76f, 0.6f, 0.32f), 0.75f);

        static readonly Swatch Skin0 = new Swatch("Skin0", new Color(0.96f, 0.80f, 0.69f), 0.35f);
        static readonly Swatch Skin1 = new Swatch("Skin1", new Color(0.87f, 0.67f, 0.52f), 0.35f);
        static readonly Swatch Skin2 = new Swatch("Skin2", new Color(0.72f, 0.52f, 0.38f), 0.35f);
        static readonly Swatch Skin3 = new Swatch("Skin3", new Color(0.52f, 0.35f, 0.24f), 0.35f);
        static readonly Swatch Skin4 = new Swatch("Skin4", new Color(0.34f, 0.22f, 0.15f), 0.35f);

        static readonly Swatch HairBlack = new Swatch("HairBlack", new Color(0.05f, 0.04f, 0.04f), 0.4f);
        static readonly Swatch HairBrown = new Swatch("HairBrown", new Color(0.2f, 0.12f, 0.07f), 0.4f);
        static readonly Swatch HairAuburn = new Swatch("HairAuburn", new Color(0.35f, 0.13f, 0.07f), 0.4f);
        static readonly Swatch HairBlonde = new Swatch("HairBlonde", new Color(0.78f, 0.64f, 0.4f), 0.4f);

        sealed class Guest
        {
            public readonly string file;
            public readonly float height;
            readonly Swatch top, bottom, skin, hair, shoes, shirt, tie;

            public Guest(string file, float height, Swatch top, Swatch bottom, Swatch skin, Swatch hair, Swatch shoes, Swatch? shirt = null, Swatch? tie = null)
            {
                this.file = file;
                this.height = height;
                this.top = top;
                this.bottom = bottom;
                this.skin = skin;
                this.hair = hair;
                this.shoes = shoes;
                this.shirt = shirt ?? White;
                this.tie = tie ?? Onyx;
            }

            public bool Woman => file.StartsWith("Woman");

            public Swatch For(PlayerRigBuilder.Slot slot) => slot switch
            {
                PlayerRigBuilder.Slot.Bottom => bottom,
                PlayerRigBuilder.Slot.Shirt => shirt,
                PlayerRigBuilder.Slot.Tie => tie,
                PlayerRigBuilder.Slot.Skin => skin,
                PlayerRigBuilder.Slot.Hair => hair,
                PlayerRigBuilder.Slot.Eyes => Onyx, // also the men's shoes
                PlayerRigBuilder.Slot.Shoes => shoes,
                _ => top,
            };
        }

        static readonly Guest[] Guests =
        {
            new Guest("Woman_Dress", 1.70f, Emerald, Emerald, Skin1, HairBrown, Gold),
            new Guest("Man_Suit", 1.84f, Midnight, Midnight, Skin3, HairBlack, Onyx, White, Burgundy),
            new Guest("Woman_TankTop", 1.67f, Sapphire, Sapphire, Skin0, HairBlonde, Onyx), // top and skirt in one colour read as a cocktail dress
            new Guest("Man_LongSleeves", 1.80f, Aubergine, Charcoal, Skin2, HairBlack, Onyx),
            new Guest("Woman_Dress", 1.68f, Wine, Wine, Skin4, HairBlack, Onyx),
            new Guest("Man_Suit", 1.79f, TealVelvet, BlackSatin, Skin1, HairAuburn, Onyx, White, Onyx),
        };

        /// <summary>Builds Guest_0..Guest_5 prefabs under <see cref="Folder"/>, standing with their soles at their origin.</summary>
        public static GameObject[] BuildAll()
        {
            Directory.CreateDirectory(Folder);
            var controllers = new Dictionary<string, AnimatorController>();
            var materials = new Dictionary<string, Material>();
            var prefabs = new GameObject[Guests.Length];
            for (int i = 0; i < Guests.Length; i++)
            {
                var guest = Guests[i];
                string model = $"{PlayerRigBuilder.PeopleFolder}/{guest.file}.glb";
                string prefix = guest.Woman ? "Female" : "Man";
                if (!controllers.TryGetValue(guest.file, out var controller))
                    controllers[guest.file] = controller = BuildController(model, guest.file, prefix);

                var root = new GameObject($"Guest_{i}");
                var animator = PlayerRigBuilder.Spawn(model, guest.height, PlayerRigBuilder.FindClip(model, prefix + "_Idle"), root.transform, 0f, out var skin);
                animator.runtimeAnimatorController = controller;
                var slots = skin.sharedMaterials;
                for (int s = 0; s < slots.Length; s++) slots[s] = Solid(guest.For(PlayerRigBuilder.SlotOf(slots[s])), materials);
                skin.sharedMaterials = slots;

                var reaction = root.AddComponent<GuestReaction>();
                SerializedTools.Set(reaction, "animator", animator);

                prefabs[i] = PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/Guest_{i}.prefab");
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            return prefabs;
        }

        static AnimatorController BuildController(string model, string file, string prefix)
        {
            string anim = Folder + "/Anim";
            var idle = PlayerRigBuilder.CopyClip(PlayerRigBuilder.FindClip(model, prefix + "_Idle"), $"{anim}/{file}_Idle.anim", true);
            var clap = PlayerRigBuilder.CopyClip(PlayerRigBuilder.FindClip(model, prefix + "_Clapping"), $"{anim}/{file}_Clap.anim", true);

            string path = $"{anim}/{file}.controller";
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            var idleState = machine.AddState("Idle");
            idleState.motion = idle;
            machine.defaultState = idleState;
            machine.AddState("Clap", new Vector3(250f, 120f, 0f)).motion = clap;
            AssetDatabase.SaveAssets();
            return controller;
        }

        static Material Solid(Swatch swatch, Dictionary<string, Material> made)
        {
            if (made.TryGetValue(swatch.name, out var m)) return m;
            string path = $"{Folder}/Materials/{swatch.name}.mat";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = m == null;
            if (created) m = MaterialLibrary.NewLit();
            m.SetColor("_BaseColor", swatch.color);
            m.SetFloat("_Smoothness", swatch.smoothness);
            m.SetFloat("_Metallic", 0f);
            m.enableInstancing = true;
            MaterialLibrary.Finish(m);
            if (created) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            return made[swatch.name] = m;
        }
    }
}
