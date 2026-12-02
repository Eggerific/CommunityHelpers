using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CommunityHelpers.EditorTools
{
    /// <summary>
    /// Renders the Main Menu classroom from the seat and a few close-ups, plus the Game scene posed mid-cheer
    /// (both praise bubbles up, Bubbles at the top of his jump), to PNGs in Logs/Snapshots, so layout changes
    /// can be checked without a headset. Doesn't change the scenes.
    /// </summary>
    public static class ClassroomSnapshots
    {
        private const string OutDir = "Logs/Snapshots";

        private static readonly (string name, Vector3 pos, Vector3 lookAt, float fov)[] Views =
        {
            ("01_seat_forward", new Vector3(0, 1.15f, 0), new Vector3(0, 1.0f, 3f), 90f),
            ("02_seat_left",    new Vector3(0, 1.15f, 0), new Vector3(-3f, 0.9f, 1.2f), 90f),
            ("03_seat_right",   new Vector3(0, 1.15f, 0), new Vector3(3f, 0.9f, 1.2f), 90f),
            ("04_behind",       new Vector3(0, 1.15f, 0), new Vector3(0, 1.0f, -3f), 90f),
            ("05_desk_close",   new Vector3(0.6f, 1.3f, 0.6f), new Vector3(2.0f, 0.5f, 2.2f), 60f),
            ("06_left_corner",  new Vector3(-0.8f, 1.3f, 0.8f), new Vector3(-2.4f, 0.7f, 2.3f), 60f),
            ("07_top_down",     new Vector3(0, 2.9f, 0.4f), new Vector3(0, 0f, 0.41f), 110f),
            ("08_title_sign",   new Vector3(0, 1.6f, 0.6f), new Vector3(0, 2.75f, 2.6f), 70f),
            ("10_fish_bowl",    new Vector3(-0.35f, 0.95f, 0.75f), new Vector3(-0.68f, 0.76f, 1.16f), 45f),
        };

        [MenuItem("Community Helpers/Take Classroom Snapshots", priority = 21)]
        public static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string previous = EditorSceneManager.GetActiveScene().path;
            Take(MainMenuSceneBuilder.ScenePath);
            if (!string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous);
            EditorUtility.RevealInFinder(OutDir);
        }

        /// <summary>Command line (needs graphics, so no -nographics): -batchmode -executeMethod CommunityHelpers.EditorTools.ClassroomSnapshots.RunAndExit</summary>
        public static void RunAndExit()
        {
            Take(MainMenuSceneBuilder.ScenePath);
            EditorApplication.Exit(0);
        }

        // Game scene, posed mid-cheer: both praise bubbles up and Bubbles at the top of his jump.
        private static readonly (string name, Vector3 pos, Vector3 lookAt, float fov)[] GameViews =
        {
            ("11_game_cheer_seat", new Vector3(0, 1.15f, 0), new Vector3(0, 0.95f, 1.6f), 90f),
            ("12_game_fish_jump",  new Vector3(-0.3f, 1.1f, 0.5f), new Vector3(-0.68f, 0.95f, 1.16f), 55f),
            ("13_game_robo_cheer", new Vector3(0.2f, 1.1f, 0.4f), new Vector3(0.6f, 0.95f, 1.1f), 55f),
        };

        private static void Take(string scenePath)
        {
            Render(scenePath, Views, null);
            Render(MainMenuSceneBuilder.GameScenePath, GameViews, PoseCheer);
        }

        private static void PoseCheer(Vector3 eye)
        {
            foreach (var sb in Object.FindObjectsByType<SpeechBubble>(FindObjectsSortMode.None))
            {
                var bubble = sb.transform.Find("Bubble");
                if (bubble == null) continue;
                bubble.gameObject.SetActive(true);
                var tmp = bubble.GetComponentInChildren<TMPro.TMP_Text>();
                if (tmp != null) tmp.text = sb.transform.parent.name == "FishBowl" ? "Fin-tastic!" : "Good job!";
                Vector3 away = bubble.position - eye;
                away.y = 0f;
                bubble.rotation = Quaternion.LookRotation(away, Vector3.up);
            }
            var fish = Object.FindFirstObjectByType<Goldfish>();
            if (fish != null)
            {
                fish.transform.localPosition = new Vector3(0f, 0.32f, 0f); // top of the jump
                fish.transform.localRotation = Quaternion.Euler(0f, 205f, 0f) * Quaternion.Euler(-30f, 0f, 0f);
            }
        }

        private static void Render(string scenePath, (string name, Vector3 pos, Vector3 lookAt, float fov)[] views,
            System.Action<Vector3> pose)
        {
            if (!File.Exists(scenePath)) return;
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(OutDir);
            pose?.Invoke(views[0].pos);

            // Hide the screen fader quad so it doesn't cover anything.
            var fader = GameObject.Find("ScreenFader");
            if (fader != null) fader.SetActive(false);

            var go = new GameObject("_SnapshotCam");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UIColors.SkyBlue;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 120f;
            var rt = new RenderTexture(1600, 1000, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);

            foreach (var v in views)
            {
                cam.fieldOfView = v.fov;
                go.transform.position = v.pos;
                go.transform.LookAt(v.lookAt);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                File.WriteAllBytes($"{OutDir}/{v.name}.png", tex.EncodeToPNG());
            }
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
            Debug.Log($"[ClassroomSnapshots] Saved {views.Length} views of {scenePath} to {OutDir}");
        }
    }
}
