using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static CommunityHelpers.EditorTools.BuildKit;

namespace CommunityHelpers.EditorTools
{
    /// <summary>
    /// The class goldfish: a round glass bowl with pebbles and a plant on the table's back-left corner (clear of
    /// the card lanes and the menu board), and a little name card. Built from simple shapes, like Robo.
    /// The fish's swimming, bubbles and "say hi when looked at" live in Goldfish.cs.
    /// Table space: x right, z away from the player, y = 0 on the table top.
    /// </summary>
    public static class FishBowlBuilder
    {
        private static readonly Vector3 BowlSpot = new(-0.68f, 0f, 0.36f);
        private const float BowlWidth = 0.27f, BowlHeight = 0.25f;
        private const float WaterLine = 0.2f;
        private const string FishName = "Bubbles";

        private static readonly Color32 Gold = new(0xFF, 0x8C, 0x2E, 255);
        private static readonly Color32 GoldLight = new(0xFF, 0xB3, 0x5C, 255);

        public static void Build(Transform table)
        {
            var old = table.Find("FishBowl");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            // Turned a little toward the seat so the name card faces the player.
            var bowl = Group("FishBowl", table, BowlSpot, new Vector3(0, -25f, 0));

            var glass = Transparent("BowlGlass", new Color32(0xD8, 0xF1, 0xFF, 255), 0.16f, 0.95f, 3001);
            var water = Transparent("BowlWater", new Color32(0x7F, 0xC8, 0xF0, 255), 0.35f, 0.9f, 3000);

            // Flat glass foot so the bowl doesn't sit on a point, then the round bowl, open at the top (Bubbles
            // jumps out through it) with a little flared lip.
            Cyl("Foot", bowl, new Vector3(0, 0.005f, 0), 0.075f, 0.01f, glass);
            MeshKit.Show("Glass", bowl, MeshKit.Lathe("FishBowl_Glass", BowlProfile()), glass);
            Cyl("WaterTop", bowl, new Vector3(0, WaterLine, 0), BowlRadiusAt(WaterLine) - 0.004f, 0.002f, water);

            // Colorful pebbles and a wavy plant.
            var pebbleColors = new[] { UIColors.Coral, UIColors.Sun, UIColors.Sky, UIColors.Violet, UIColors.Yay, UIColors.Cream };
            var rnd = new System.Random(7);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 2.4f, r = 0.012f + 0.06f * (float)rnd.NextDouble();
                float s = 0.022f + 0.012f * (float)rnd.NextDouble();
                Sphere("Pebble", bowl, new Vector3(Mathf.Cos(a) * r, 0.022f, Mathf.Sin(a) * r), new Vector3(s, s * 0.6f, s),
                    Mat("Pebble_" + i % pebbleColors.Length, pebbleColors[i % pebbleColors.Length], 0.5f));
            }
            var leaf = MeshKit.Extrude("Bowl_Leaf", new[]
            {
                new Vector2(-0.006f, 0f), new Vector2(0.006f, 0f), new Vector2(0.01f, 0.04f), new Vector2(0.002f, 0.085f),
                new Vector2(-0.008f, 0.05f),
            }, 0.003f);
            var green = Mat("BowlPlant", new Color32(0x4C, 0xB8, 0x7A, 255), 0.3f);
            var plant = Group("Plant", bowl, new Vector3(-0.045f, 0.02f, 0.035f));
            for (int i = 0; i < 4; i++)
                MeshKit.Show("Leaf", plant, leaf, green, Vector3.zero, new Vector3(-8f + i * 5f, i * 47f, -12f + i * 8f));

            var fish = BuildFish(bowl);
            var bubbles = new List<Transform>();
            var bubbleMat = Transparent("Bubble", new Color32(0xFF, 0xFF, 0xFF, 255), 0.55f, 0.95f, 3002);
            for (int i = 0; i < 6; i++)
            {
                var b = Sphere("Bubble", bowl, Vector3.zero, Vector3.one * 0.01f, bubbleMat);
                b.SetActive(false);
                bubbles.Add(b.transform);
            }

            // Splash drops (hidden until Bubbles jumps).
            var drops = new List<Transform>();
            var dropMat = Transparent("Droplet", new Color32(0x9F, 0xDB, 0xFF, 255), 0.75f, 0.95f, 3002);
            for (int i = 0; i < 6; i++)
            {
                var d = Sphere("Droplet", bowl, new Vector3(0, WaterLine, 0), Vector3.one * 0.012f, dropMat);
                d.SetActive(false);
                drops.Add(d.transform);
            }

            // Jump and splash sounds come from the bowl.
            AssignSounds();
            var audio = bowl.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.rolloffMode = AudioRolloffMode.Linear;
            audio.minDistance = 0.5f;
            audio.maxDistance = 6f;

            var gf = fish.gameObject.AddComponent<Goldfish>();
            var so = new SerializedObject(gf);
            so.FindProperty("bowl").objectReferenceValue = bowl;
            so.FindProperty("tail").objectReferenceValue = fish.Find("Tail");
            so.FindProperty("waterLine").floatValue = WaterLine - 0.005f;
            so.FindProperty("audioSource").objectReferenceValue = audio;
            SetArray(so.FindProperty("bubbles"), bubbles);
            SetArray(so.FindProperty("droplets"), drops);
            so.ApplyModifiedPropertiesWithoutUndo();

            BuildNameCard(bowl);
        }

        /// <summary>Cartoon goldfish about 8 cm long, nose toward +Z. The tail has its own pivot so it can wag.</summary>
        private static Transform BuildFish(Transform bowl)
        {
            var fish = Group("Goldfish", bowl, new Vector3(0.02f, 0.11f, -0.02f));
            var gold = Mat("Goldfish", Gold, 0.55f);
            var fin = Mat("GoldfishFin", GoldLight, 0.4f);
            var white = Mat("FishEye", UIColors.RoboEye, 0.6f);
            var ink = Mat("Ink", UIColors.Ink);

            Sphere("Body", fish, Vector3.zero, new Vector3(0.034f, 0.04f, 0.062f), gold);
            // Side-on fin shapes are drawn in XY then turned so they stand in the fish's YZ plane.
            var tailMesh = MeshKit.Extrude("Goldfish_Tail", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.034f, 0.02f), new Vector2(0.025f, 0f), new Vector2(0.034f, -0.02f),
            }, 0.004f);
            var tail = Group("Tail", fish, new Vector3(0, 0, -0.026f));
            MeshKit.Show("Fin", tail, tailMesh, fin, new Vector3(0.002f, 0, 0), new Vector3(0, 90f, 0));
            var dorsal = MeshKit.Extrude("Goldfish_Dorsal", new[]
            {
                new Vector2(-0.012f, 0f), new Vector2(0.016f, 0f), new Vector2(0.008f, 0.016f),
            }, 0.003f);
            MeshKit.Show("Dorsal", fish, dorsal, fin, new Vector3(0.0015f, 0.016f, 0), new Vector3(0, 90f, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                Sphere("SideFin", fish, new Vector3(s * 0.016f, -0.008f, 0.008f), new Vector3(0.004f, 0.012f, 0.018f), fin);
                Sphere("Eye", fish, new Vector3(s * 0.012f, 0.007f, 0.019f), Vector3.one * 0.013f, white);
                Sphere("Pupil", fish, new Vector3(s * 0.017f, 0.008f, 0.022f), Vector3.one * 0.0065f, ink);
            }
            Sphere("Mouth", fish, new Vector3(0, -0.002f, 0.031f), new Vector3(0.008f, 0.006f, 0.004f), Mat("Coral", UIColors.Coral));
            return fish;
        }

        private static void BuildNameCard(Transform bowl)
        {
            var card = Group("NameCard", bowl, new Vector3(0, 0, -BowlWidth * 0.5f - 0.04f));
            // A folded tent card, leaning back toward the bowl.
            Box("Card", card, new Vector3(0, 0.022f, 0), new Vector3(0.11f, 0.045f, 0.003f), Mat("Cream", UIColors.Cream), new Vector3(15f, 0, 0));
            Box("Back", card, new Vector3(0, 0.022f, 0.012f), new Vector3(0.11f, 0.045f, 0.003f), Mat("Cream", UIColors.Cream), new Vector3(-15f, 0, 0));
            Text3D("Name", card, FishName, FontSetup.Load(FontSetup.FredokaBold), 0.022f, Gold,
                new Vector3(0, 0.022f, -0.004f), new Vector2(0.1f, 0.04f), new Vector3(15f, 0, 0));
        }

        /// <summary>
        /// Side profile of the glass (radius, height), bottom to top: the round bowl cut off at OpeningY, then a
        /// small outward flare for the lip. Turned into the open-top glass by MeshKit.Lathe.
        /// </summary>
        private static List<Vector2> BowlProfile()
        {
            const float OpeningY = 0.23f;
            float h = BowlHeight * 0.5f;
            float top = Mathf.Asin((OpeningY - h) / h);
            var pts = new List<Vector2>();
            const int steps = 20;
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(-Mathf.PI * 0.5f, top, i / (float)steps);
                pts.Add(new Vector2(BowlWidth * 0.5f * Mathf.Cos(a), h + h * Mathf.Sin(a)));
            }
            var rim = pts[^1];
            pts.Add(rim + new Vector2(0.004f, 0.007f));
            pts.Add(rim + new Vector2(0.011f, 0.011f));
            return pts;
        }

        private static void SetArray(SerializedProperty arr, List<Transform> items)
        {
            arr.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        /// <summary>Puts the fish sounds into GameAudio.asset if those slots are empty.</summary>
        private static void AssignSounds()
        {
            var audio = AssetDatabase.LoadAssetAtPath<GameAudio>("Assets/Resources/GameAudio.asset");
            if (audio == null) { Debug.LogWarning("[FishBowlBuilder] No Assets/Resources/GameAudio.asset; the fish will be silent."); return; }
            var so = new SerializedObject(audio);
            foreach (var (field, file) in new[] { ("fishJump", "fish_jump"), ("fishSplash", "fish_splash") })
            {
                var p = so.FindProperty(field);
                if (p != null && p.objectReferenceValue == null)
                    p.objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Sounds/{file}.wav");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(audio);
        }

        /// <summary>The round bowl's horizontal radius at height y above its bottom.</summary>
        private static float BowlRadiusAt(float y)
        {
            float k = (y - BowlHeight * 0.5f) / (BowlHeight * 0.5f);
            return BowlWidth * 0.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - k * k));
        }

        /// <summary>Standard shader in Transparent mode (keeps the shine on glass). queue orders the layers.</summary>
        private static Material Transparent(string name, Color32 color, float alpha, float smoothness, int queue)
        {
            var m = Mat(name, color, smoothness);
            Color c = color;
            c.a = alpha;
            m.color = c;
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)BlendMode.One);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = queue;
            m.enableInstancing = false;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
