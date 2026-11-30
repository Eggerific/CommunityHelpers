using System.Collections.Generic;
using System.IO;
using System.Linq;
using Oculus.Interaction;
using Oculus.Interaction.Grab;
using Oculus.Interaction.HandGrab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static CommunityHelpers.EditorTools.BuildKit;

namespace CommunityHelpers.EditorTools
{
    /// <summary>
    /// Turns the card models in Assets/CardS into working, grabbable card prefabs (Assets/_Project/Prefabs/Cards).
    /// CardTableBuilder puts them on the Game scene table.
    ///
    /// Each prefab: root tagged "Card" with BoxCollider, Rigidbody, Grabbable and CardScript (cardCategory
    /// "Helper/Kind", e.g. "Doctor/Tool"); "Visual" child = the FBX, auto-oriented (art face-up, top of the
    /// art pointing away from the seat) and scaled to <see cref="CardLength"/>; "Grab" child = controller +
    /// hand grab interactables.
    /// AI Suggestion cards (<see cref="AiCatalog"/>) are built the same way, plus an AiSuggestion component.
    /// A true card's category is "Helper/AI" (its helper's AI slot takes it); a false card's is "Discard".
    /// Safe to re-run: prefabs are overwritten in place (same GUIDs).
    /// </summary>
    public static class CardDesignsBuilder
    {
        public const string PrefabDir = "Assets/_Project/Prefabs/Cards";
        private const string CardMaterialDir = MaterialDir + "/Cards";

        // ---- Card size (meters) ----
        // 12 cm: ~1.4x a real playing card, so K-2 hands can grab them and the art reads from the seat.
        public const float CardLength = 0.12f;     // long side; width follows the art's own aspect
        private const float MinThickness = 0.004f; // collider never thinner than this, so physics stays stable

        // ---- Texture sharpness (cards lie flat, so they're seen at a steep angle) ----
        private const int AnisoLevel = 16;

        // The "Community Helper" card art shows the helper and their job ("Helps sick people"),
        // so it is the helper card and the job card in one. There are no separate job cards.
        public enum Kind { Helper, Tool, Workplace }

        // One entry per community helper, in the design doc's order (Quick play uses the first three):
        // its helper, tool and workplace card models.
        public static readonly (string helper, string[] fbx)[] Catalog =
        {
            ("Firefighter", new[] { "Assets/CardS/FireFighter/fireFighter.fbx", "Assets/CardS/Tool for firefighter/Tool for firefighter.fbx", "Assets/CardS/WP Firefighter/WP Firefighter.fbx" }),
            ("Doctor", new[] { "Assets/CardS/Doctor/DR card.fbx", "Assets/CardS/Tool for DR/DR_tool.fbx", "Assets/CardS/WP DR/WP DR.fbx" }),
            ("Librarian", new[] { "Assets/CardS/Librarian/Librarian_card.fbx", "Assets/CardS/Tool for Lib/Tool for Lib.fbx", "Assets/CardS/WP Libririan/WP Libririan.fbx" }),
            ("PoliceOfficer", new[] { "Assets/CardS/Police officer/Police_card.fbx", "Assets/CardS/Tool for Police/Tool for Police.fbx", "Assets/CardS/WP Police Station/Workplace_police.fbx" }),
            ("Teacher", new[] { "Assets/CardS/Teacher/Teacher_card.fbx", "Assets/CardS/Tool for Teacher/Tool for Teacher.fbx", "Assets/CardS/WP TEACHER/WP TEACHER.fbx" }),
            ("MailCarrier", new[] { "Assets/CardS/Mail Carrier/Mailcarrier_card.fbx", "Assets/CardS/Tool for mail carrier/Tool for mail carrier.fbx", "Assets/CardS/WP MAIL/WP MAIL.fbx" }),
        };

        public struct BuiltCard
        {
            public int helperIndex;
            public Kind kind;
            public GameObject prefab;
        }

        // AI Suggestion cards (Van's art, Nov 21): one true card per helper and some false ones.
        // key: names the prefab and the false card's HintBook entry ("Doctor/AI/MailBag"); the true card's
        // entry is just "Doctor/AI". says: what the card's art says.
        public static readonly (string helper, bool isTrue, string key, string fbx, string says)[] AiCatalog =
        {
            ("Firefighter", true, "Hydrant", "Assets/CardS/AI_SUGG_fire_true/AI_SUGG_fire_true.fbx", "A firefighter uses a fire hydrant"),
            ("Firefighter", false, "School", "Assets/CardS/AI_SUGG_Fire_FAIL/AI_SUGG_Fire_FAIL.fbx", "A firefighter works at school"),
            ("Doctor", true, "Hospital", "Assets/CardS/AI_DR_TRUE/AI_DR_TRUE.fbx", "A doctor works at a hospital clinic"),
            ("Doctor", false, "MailBag", "Assets/CardS/AI_SUGG_DR_fail/AI_SUGG_DR_fail.fbx", "A doctor uses a mail bag"),
            ("Librarian", true, "FindBooks", "Assets/CardS/AI_LIB_TRUE/AI_LIB_TRUE.fbx", "A librarian helps you find books"),
            ("Librarian", false, "Fires", "Assets/CardS/AI_LIB_FAIL/AI_LIB_FAIL.fbx", "A librarian puts out fires"),
            ("PoliceOfficer", true, "Station", "Assets/CardS/AI_POL_TRUE/AI_POL_TRUE.fbx", "A police officer works at the police station"),
            ("PoliceOfficer", false, "PostOffice", "Assets/CardS/AI_POL_FAIL/AI_POL_FAIL.fbx", "A police officer works at the post office"),
            ("PoliceOfficer", false, "Books", "Assets/CardS/AI_POL_FAIL2/AI_POL_FAIL2.fbx", "A police officer helps you find books"),
            ("Teacher", true, "Whiteboard", "Assets/CardS/AI_TEA_TRUE/AI_TEA_TRUE.fbx", "A teacher teaches students using a whiteboard"),
            ("MailCarrier", true, "MailBag", "Assets/CardS/AI_SUGG_MAIL_TRUE/AI_SUGG_MAIL_TRUE.fbx", "A mail carrier carries mail in a mail bag"),
            ("MailCarrier", false, "Hospital", "Assets/CardS/AI_SUGG_MAIL_FAIL/AI_SUGG_MAIL_FAIL.fbx", "A mail carrier works at a hospital"),
            ("MailCarrier", false, "Library", "Assets/CardS/AI_SUGG_mail_false/AI_SUGG_mail_false.fbx", "A mail carrier works at a library"),
        };

        public static string AiHintKey(string helper, bool isTrue, string key) =>
            isTrue ? $"{helper}/AI" : $"{helper}/AI/{key}";

        public static string Category(string helper, Kind kind) => $"{helper}/{kind}";

        // ------------------------------------------------------------------ Menu items

        // Placing the cards in the Game scene: Community Helpers > Update Game Table (see GameTableBuilder).

        [MenuItem("Community Helpers/Cards/Rebuild Card Prefabs", priority = 21)]
        public static void RebuildPrefabsMenu()
        {
            BuildAllPrefabs();
            BuildAiPrefabs();
        }

        // ------------------------------------------------------------------ Prefabs

        public static List<BuiltCard> BuildAllPrefabs()
        {
            EnsureFolder(PrefabDir);
            var built = new List<BuiltCard>();
            for (int h = 0; h < Catalog.Length; h++)
            for (int k = 0; k < 3; k++)
            {
                string helper = Catalog[h].helper;
                var prefab = BuildCardPrefab($"Card_{helper}_{(Kind)k}", Category(helper, (Kind)k), Catalog[h].fbx[k]);
                if (prefab != null) built.Add(new BuiltCard { helperIndex = h, kind = (Kind)k, prefab = prefab });
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[CardDesignsBuilder] Built {built.Count} card prefabs in {PrefabDir}");
            return built;
        }

        /// <summary>Builds the AI Suggestion card prefabs (Card_AI_Doctor_True, Card_AI_Doctor_False_MailBag, ...).</summary>
        public static List<GameObject> BuildAiPrefabs()
        {
            EnsureFolder(PrefabDir);
            var built = new List<GameObject>();
            foreach (var c in AiCatalog)
            {
                string name = c.isTrue ? $"Card_AI_{c.helper}_True" : $"Card_AI_{c.helper}_False_{c.key}";
                string category = c.isTrue ? $"{c.helper}/AI" : AiSuggestion.DiscardCategory;
                var prefab = BuildCardPrefab(name, category, c.fbx, root =>
                {
                    var ai = root.AddComponent<AiSuggestion>();
                    ai.helper = c.helper;
                    ai.isTrue = c.isTrue;
                    ai.hintKey = AiHintKey(c.helper, c.isTrue, c.key);
                    ai.says = c.says;
                });
                if (prefab != null) built.Add(prefab);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[CardDesignsBuilder] Built {built.Count} AI Suggestion card prefabs in {PrefabDir}");
            return built;
        }

        private static GameObject BuildCardPrefab(string name, string category, string fbxPath,
            System.Action<GameObject> extra = null)
        {
            // Orientation is worked out from the mesh's vertices, so the mesh must be readable.
            if (AssetImporter.GetAtPath(fbxPath) is ModelImporter importer && !importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (model == null)
            {
                Debug.LogWarning("[CardDesignsBuilder] Missing card model: " + fbxPath);
                return null;
            }
            SharpenTextures(Path.GetDirectoryName(fbxPath).Replace('\\', '/'));

            var root = new GameObject(name); // at the world origin, so world space = card space while building
            try
            {
                root.tag = "Card";

                var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
                visual.name = "Visual";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one;
                FixMissingTextures(visual, fbxPath);
                Vector3 size = FitVisual(visual.transform, fbxPath);

                var col = root.AddComponent<BoxCollider>();
                col.size = new Vector3(size.x, Mathf.Max(size.y, MinThickness), size.z);

                var rb = root.AddComponent<Rigidbody>();
                rb.mass = 0.05f;
                // No interpolation: SeatAnchor moves the room (and raises the table) at startup, and an
                // interpolated body ignores its parent moving, so the cards would be left behind and fall.
                rb.interpolation = RigidbodyInterpolation.None;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

                var grabbable = root.AddComponent<Grabbable>();
                grabbable.InjectOptionalTargetTransform(root.transform);
                grabbable.InjectOptionalRigidbody(rb);
                grabbable.InjectOptionalKinematicWhileSelected(true);
                grabbable.InjectOptionalThrowWhenUnselected(true);

                root.AddComponent<CardScript>().cardCategory = category;
                extra?.Invoke(root);

                // Same setup the HandGrab building block gives Van's test card: controller + hand grabs.
                var grab = new GameObject("Grab");
                grab.transform.SetParent(root.transform, false);
                var controllerGrab = grab.AddComponent<GrabInteractable>();
                controllerGrab.InjectRigidbody(rb);
                controllerGrab.InjectOptionalPointableElement(grabbable);
                var handGrab = grab.AddComponent<HandGrabInteractable>();
                handGrab.InjectRigidbody(rb);
                handGrab.InjectOptionalPointableElement(grabbable);
                handGrab.InjectSupportedGrabTypes(GrabTypeFlags.Pinch | GrabTypeFlags.Palm);

                return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/{name}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ------------------------------------------------------------------ Orientation + size

        /// <summary>
        /// Rotates, scales and centers the model so the card lies flat in its parent's space:
        /// front art facing +Y, top of the art toward +Z, long side = <see cref="CardLength"/>.
        /// Returns the fitted card size (x = width, y = thickness, z = length).
        /// </summary>
        private static Vector3 FitVisual(Transform visual, string fbxPath)
        {
            var points = new List<Vector3>();
            Vector3 frontNormal = Vector3.zero, backNormal = Vector3.zero, artUp = Vector3.zero;

            foreach (var mf in visual.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                var toVisual = visual.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var verts = mesh.vertices.Select(v => toVisual.MultiplyPoint3x4(v)).ToArray();
                var uvs = mesh.uv;
                var renderer = mf.GetComponent<Renderer>();
                var mats = renderer != null ? renderer.sharedMaterials : new Material[0];
                points.AddRange(verts);

                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var tris = mesh.GetTriangles(s);
                    Vector3 n = Vector3.zero; // area-weighted face normal of this material's faces
                    for (int t = 0; t + 2 < tris.Length; t += 3)
                        n += Vector3.Cross(verts[tris[t + 1]] - verts[tris[t]], verts[tris[t + 2]] - verts[tris[t]]);

                    if (IsBack(s < mats.Length ? mats[s] : null)) backNormal += n;
                    else
                    {
                        frontNormal += n;
                        if (uvs.Length == verts.Length) artUp += UvUpDirection(verts, uvs, tris);
                    }
                }
            }
            if (points.Count == 0)
            {
                Debug.LogWarning("[CardDesignsBuilder] No mesh in " + fbxPath);
                return new Vector3(CardLength * 0.65f, MinThickness, CardLength);
            }

            // Face-up direction: front faces' normal (and the back faces' opposite), snapped to the card's thin axis.
            var bounds = BoundsOf(points);
            Vector3 thinAxis = SmallestAxis(bounds.size);
            Vector3 up = frontNormal.normalized - backNormal.normalized;
            float sign = Vector3.Dot(up, thinAxis);
            up = thinAxis * (sign < 0f ? -1f : 1f);

            // Top of the art: the direction the front texture's V coordinate increases, snapped to an axis.
            Vector3 forward = Vector3.ProjectOnPlane(artUp, up);
            if (forward.sqrMagnitude < 1e-20f)
            {
                forward = LargestAxisPerpendicular(bounds.size, up);
                Debug.LogWarning($"[CardDesignsBuilder] Couldn't read the art direction of {fbxPath}; it may be upside down.");
            }
            forward = SnapToAxis(forward);

            var rotation = Quaternion.Inverse(Quaternion.LookRotation(forward, up));
            var fitted = BoundsOf(points.Select(p => rotation * p));
            float longSide = Mathf.Max(fitted.size.x, fitted.size.z);
            float scale = longSide > 0f ? CardLength / longSide : 1f;

            visual.localRotation = rotation;
            visual.localScale = Vector3.one * scale;
            visual.localPosition = -fitted.center * scale;
            return fitted.size * scale;
        }

        /// <summary>Direction (in mesh space) along which the texture's V coordinate grows, i.e. "up" on the art.</summary>
        private static Vector3 UvUpDirection(Vector3[] verts, Vector2[] uvs, int[] tris)
        {
            var idx = new HashSet<int>(tris);
            if (idx.Count == 0) return Vector3.zero;
            Vector3 meanP = Vector3.zero;
            float meanV = 0f;
            foreach (int i in idx) { meanP += verts[i]; meanV += uvs[i].y; }
            meanP /= idx.Count;
            meanV /= idx.Count;
            Vector3 dir = Vector3.zero;
            foreach (int i in idx) dir += (verts[i] - meanP) * (uvs[i].y - meanV);
            return dir;
        }

        private static bool IsBack(Material m) =>
            m != null && (m.name.ToLowerInvariant().Contains("back") ||
                          (m.mainTexture != null && m.mainTexture.name.ToLowerInvariant().Contains("back")));

        private static Bounds BoundsOf(IEnumerable<Vector3> points)
        {
            bool first = true;
            var b = new Bounds();
            foreach (var p in points)
            {
                if (first) { b = new Bounds(p, Vector3.zero); first = false; }
                else b.Encapsulate(p);
            }
            return b;
        }

        private static Vector3 SmallestAxis(Vector3 size) =>
            size.x <= size.y && size.x <= size.z ? Vector3.right : size.y <= size.z ? Vector3.up : Vector3.forward;

        private static Vector3 LargestAxisPerpendicular(Vector3 size, Vector3 normal)
        {
            Vector3 best = Vector3.forward;
            float bestLen = -1f;
            foreach (var (axis, len) in new[] { (Vector3.right, size.x), (Vector3.up, size.y), (Vector3.forward, size.z) })
            {
                if (Mathf.Abs(Vector3.Dot(axis, normal)) > 0.5f || len <= bestLen) continue;
                best = axis;
                bestLen = len;
            }
            return best;
        }

        private static Vector3 SnapToAxis(Vector3 v)
        {
            Vector3 a = new(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
            if (a.x >= a.y && a.x >= a.z) return new Vector3(Mathf.Sign(v.x), 0, 0);
            if (a.y >= a.z) return new Vector3(0, Mathf.Sign(v.y), 0);
            return new Vector3(0, 0, Mathf.Sign(v.z));
        }

        // ------------------------------------------------------------------ Texture sharpness

        /// <summary>
        /// Import settings for card art seen flat on a table in VR. Unity's defaults (anisotropic level 1,
        /// normal-quality compression) smear the art badly at a steep viewing angle.
        /// Full-quality compression (BC7 on PC, ASTC 4x4 on Quest), 16x anisotropic, trilinear, Kaiser mips.
        /// </summary>
        private static void SharpenTextures(string folder)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not TextureImporter ti) continue;
                if (ti.anisoLevel == AnisoLevel && ti.filterMode == FilterMode.Trilinear &&
                    ti.mipmapFilter == TextureImporterMipFilter.KaiserFilter &&
                    ti.textureCompression == TextureImporterCompression.CompressedHQ) continue;

                ti.anisoLevel = AnisoLevel;
                ti.filterMode = FilterMode.Trilinear;
                ti.mipmapEnabled = true;
                ti.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------ Materials

        /// <summary>
        /// The FBX files point at textures on the artist's machine (A:\UNCW\CARDS\...). Unity normally finds
        /// them next to the FBX by name; if it didn't, use a project material with the right texture instead.
        /// </summary>
        private static void FixMissingTextures(GameObject visual, string fbxPath)
        {
            string dir = Path.GetDirectoryName(fbxPath).Replace('\\', '/');
            var textures = AssetDatabase.FindAssets("t:Texture2D", new[] { dir })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(t => t != null).ToList();
            var backTex = textures.FirstOrDefault(t => t.name.ToLowerInvariant().Contains("back"));
            var frontTex = textures.FirstOrDefault(t => t != backTex);

            foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].mainTexture != null) continue;
                    var tex = IsBack(mats[i]) ? backTex : frontTex;
                    if (tex == null) continue;
                    string matName = $"{Path.GetFileNameWithoutExtension(fbxPath)}_{(mats[i] != null ? mats[i].name : "Mat" + i)}";
                    mats[i] = CardMaterial(matName, tex);
                    changed = true;
                }
                if (changed)
                {
                    r.sharedMaterials = mats;
                    Debug.Log($"[CardDesignsBuilder] {fbxPath}: textures weren't linked on import; assigned them from {dir}.");
                }
            }
        }

        private static Material CardMaterial(string name, Texture2D tex)
        {
            EnsureFolder(CardMaterialDir);
            string path = $"{CardMaterialDir}/{name.Replace(' ', '_')}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.mainTexture = tex;
            mat.SetFloat("_Glossiness", 0.1f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
