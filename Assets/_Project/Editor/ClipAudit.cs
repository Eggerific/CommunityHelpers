using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CommunityHelpers.EditorTools
{
    /// <summary>
    /// Looks for objects in the classroom that poke into each other (props into walls, props into props,
    /// things into the table). Opens each built scene read-only, measures every object, and logs every pair
    /// that overlaps by more than <see cref="Tolerance"/>. The table is also checked at the lowest and highest
    /// height SeatAnchor can put it at runtime. Report goes to the Console and Logs/ClipAudit.txt.
    /// </summary>
    public static class ClipAudit
    {
        private const float Tolerance = 0.01f; // 1 cm: resting contact and tiny seams are fine
        private static readonly float[] TableHeights = { 0.45f, 0.80f }; // SeatAnchor minTableTop / maxTableTop

        // Pairs we expect to overlap (substring of item A, substring of item B, either order).
        private static readonly (string, string)[] Expected =
        {
            ("Table/Leg", "Room/Floor"),        // legs run below the floor so any table height works
            ("Table/Leg", "rugRectangle"),      // legs stand on the rug
            ("Table/Leg", "Table/Apron"),
            ("Table/Top", "Table/Apron"),
            ("Table/Top", "Table/Leg"),
        };

        [MenuItem("Community Helpers/Check Scenes for Clipping", priority = 20)]
        public static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string previous = EditorSceneManager.GetActiveScene().path;
            string report = Audit();
            if (!string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous);
            Debug.Log(report);
        }

        /// <summary>Command line: -batchmode -executeMethod CommunityHelpers.EditorTools.ClipAudit.RunAndExit</summary>
        public static void RunAndExit()
        {
            Debug.Log(Audit());
            EditorApplication.Exit(0);
        }

        private static string Audit()
        {
            var sb = new StringBuilder();
            foreach (var path in new[] { MainMenuSceneBuilder.ScenePath, MainMenuSceneBuilder.GameScenePath })
            {
                if (!System.IO.File.Exists(path)) { sb.AppendLine($"(missing {path})"); continue; }
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                AuditScene(path, sb);
            }
            System.IO.Directory.CreateDirectory("Logs");
            System.IO.File.WriteAllText("Logs/ClipAudit.txt", sb.ToString());
            return "[ClipAudit]\n" + sb;
        }

        private class Item
        {
            public string Name;
            public Transform Root;
            public List<Renderer> Renderers;
            public bool IsRoom, OnTable;
            public Bounds Bounds;
        }

        private static void AuditScene(string path, StringBuilder sb)
        {
            sb.AppendLine($"===== {path} =====");
            var world = GameObject.Find("World");
            if (world == null) { sb.AppendLine("No World object."); return; }
            var table = world.transform.Find("Table");
            var items = CollectItems(world.transform, table);

            sb.AppendLine($"{items.Count} objects checked. Room inside: x ±{MainMenuSceneBuilder.SideWallX - 0.05f:F2}, " +
                          $"z {MainMenuSceneBuilder.BehindWallZ + 0.05f:F2}..{MainMenuSceneBuilder.BackWallZ - 0.05f:F2}, " +
                          $"ceiling {MainMenuSceneBuilder.WallHeight:F2}");
            sb.AppendLine("Object sizes (world bounds, m):");
            foreach (var it in items.Where(i => !i.IsRoom))
                sb.AppendLine($"  {it.Name,-42} min {Fmt(it.Bounds.min)}  max {Fmt(it.Bounds.max)}");

            float baseY = table != null ? table.localPosition.y : 0f;
            sb.AppendLine($"-- Overlaps at the built table height ({baseY:F2} m) --");
            ReportOverlaps(items, sb, onlyTable: false);

            if (table != null)
            {
                foreach (float h in TableHeights)
                {
                    table.localPosition = new Vector3(table.localPosition.x, h, table.localPosition.z);
                    foreach (var it in items) it.Bounds = Measure(it.Renderers);
                    sb.AppendLine($"-- Overlaps involving the table at {h:F2} m (runtime range) --");
                    ReportOverlaps(items, sb, onlyTable: true);
                }
                table.localPosition = new Vector3(table.localPosition.x, baseY, table.localPosition.z);
            }
            sb.AppendLine();
        }

        private static List<Item> CollectItems(Transform world, Transform table)
        {
            var items = new List<Item>();
            void Add(Transform t, string name, bool room = false, bool onTable = false)
            {
                var rs = t.GetComponentsInChildren<Renderer>(false)
                    .Where(r => r.enabled && !(r is ParticleSystemRenderer) && !(r is LineRenderer)).ToList();
                if (rs.Count == 0) return;
                items.Add(new Item { Name = name, Root = t, Renderers = rs, IsRoom = room, OnTable = onTable, Bounds = Measure(rs) });
            }

            var room = world.Find("Room");
            if (room != null)
                foreach (var r in room.GetComponentsInChildren<MeshRenderer>(false))
                    Add(r.transform, "Room/" + Rel(r.transform, room), room: true);

            foreach (string groupName in new[] { "ClassroomProps", "Bunting" })
            {
                var g = world.Find(groupName);
                if (g == null) continue;
                foreach (Transform c in g) Add(c, $"{groupName}/{c.name}");
            }
            var sign = world.Find("TitleSign");
            if (sign != null) Add(sign, "TitleSign");

            // Table parts, and each thing standing on it (board, Robo, card layout) as one object.
            if (table != null)
                foreach (Transform c in table) Add(c, "Table/" + c.name, onTable: true);

            // Anything else directly under World that isn't the town (helpers walking indoors, etc.).
            foreach (Transform c in world)
            {
                if (c == table || c.name is "Room" or "ClassroomProps" or "Bunting" or "TitleSign" or "HelperTown") continue;
                Add(c, c.name);
            }
            return items;
        }

        private static void ReportOverlaps(List<Item> items, StringBuilder sb, bool onlyTable)
        {
            int found = 0;
            for (int i = 0; i < items.Count; i++)
            for (int j = i + 1; j < items.Count; j++)
            {
                var a = items[i];
                var b = items[j];
                if (a.IsRoom && b.IsRoom) continue;
                if (onlyTable && !(a.OnTable ^ b.OnTable)) continue;      // things on the table move together
                if (a.Root.IsChildOf(b.Root) || b.Root.IsChildOf(a.Root)) continue;
                if (IsExpected(a.Name, b.Name)) continue;

                float depth = Penetration(a.Bounds, b.Bounds, out int axis);
                if (depth <= Tolerance) continue;

                // Boxes can overlap at the corners while the meshes don't; count real vertices inside the other box.
                int inA = VertsInside(a.Renderers, b.Bounds, Tolerance);
                int inB = VertsInside(b.Renderers, a.Bounds, Tolerance);
                if (inA == 0 && inB == 0) continue;

                found++;
                sb.AppendLine($"  {a.Name}  x  {b.Name}: {depth * 100f:F1} cm along {"XYZ"[axis]} " +
                              $"({inA} verts of A inside B, {inB} of B inside A)");
            }
            if (found == 0) sb.AppendLine("  none");
        }

        private static bool IsExpected(string a, string b) =>
            Expected.Any(p => (a.Contains(p.Item1) && b.Contains(p.Item2)) || (a.Contains(p.Item2) && b.Contains(p.Item1)));

        /// <summary>Smallest overlap across the three axes (how far you'd push to separate them), 0 if apart.</summary>
        private static float Penetration(Bounds a, Bounds b, out int axis)
        {
            axis = 0;
            float best = float.MaxValue;
            for (int k = 0; k < 3; k++)
            {
                float o = Mathf.Min(a.max[k], b.max[k]) - Mathf.Max(a.min[k], b.min[k]);
                if (o <= 0f) return 0f;
                if (o < best) { best = o; axis = k; }
            }
            return best;
        }

        private static int VertsInside(List<Renderer> rs, Bounds box, float shrink)
        {
            box.Expand(-shrink * 2f);
            if (box.size.x <= 0 || box.size.y <= 0 || box.size.z <= 0) return 0;
            int n = 0;
            foreach (var r in rs)
            {
                var mf = r.GetComponent<MeshFilter>();
                var mesh = mf != null ? mf.sharedMesh : (r as SkinnedMeshRenderer)?.sharedMesh;
                if (mesh == null || !mesh.isReadable) { if (r.bounds.Intersects(box)) n++; continue; }
                var m = r.transform.localToWorldMatrix;
                foreach (var v in mesh.vertices)
                    if (box.Contains(m.MultiplyPoint3x4(v))) n++;
            }
            return n;
        }

        private static Bounds Measure(List<Renderer> rs)
        {
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Count; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        private static string Rel(Transform t, Transform root)
        {
            var parts = new List<string>();
            for (var x = t; x != null && x != root; x = x.parent) parts.Add(x.name);
            parts.Reverse();
            return string.Join("/", parts);
        }

        private static string Fmt(Vector3 v) => $"({v.x,6:F2},{v.y,5:F2},{v.z,6:F2})";
    }
}
