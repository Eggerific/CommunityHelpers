using UnityEngine;
using static CommunityHelpers.EditorTools.BuildKit;

namespace CommunityHelpers.EditorTools
{
    /// <summary>
    /// Game scene only: speech bubbles over Robo and over Bubbles' bowl (the same bubble the hint helpers at the
    /// window use, scaled down for the table), and the PraiseBuddies that has them take turns cheering each
    /// right card. Safe to re-run: replaces what it built before. Skipped in scenes without a card game.
    /// </summary>
    public static class PraiseBuilder
    {
        // The window helpers' bubble is sized for ~3.5 m away; Robo and the bowl are ~1.3 m away.
        private const float BubbleScale = 0.36f;
        private static readonly Vector3 OverRobo = new(0f, 0.56f, 0f);  // Robo root space (Robo is ~0.36 m tall)
        private static readonly Vector3 OverBowl = new(0f, 0.44f, 0f);  // bowl space (the jump peaks ~0.32 m up)

        public static void Build(Transform world)
        {
            var old = world.Find("Praise");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var game = Object.FindFirstObjectByType<CardGame>(FindObjectsInactive.Include);
            if (game == null) return; // the menu has no cards to cheer

            var table = world.Find("Table");
            var robo = table != null ? table.GetComponentInChildren<RoboController>(true) : null;
            var bowl = table != null ? table.Find("FishBowl") : null;
            var fish = bowl != null ? bowl.GetComponentInChildren<Goldfish>(true) : null;
            if (robo == null || fish == null)
                Debug.LogWarning("[PraiseBuilder] Missing " + (robo == null ? "Robo" : "the goldfish") + "; that one won't cheer.");

            var roboBubble = robo != null ? MakeBubble(robo.transform, OverRobo) : null;
            var fishBubble = bowl != null ? MakeBubble(bowl, OverBowl) : null;

            var praise = Group("Praise", world).gameObject.AddComponent<PraiseBuddies>();
            praise.EditorSetup(game, robo, roboBubble, fish, fishBubble);
        }

        private static SpeechBubble MakeBubble(Transform speaker, Vector3 at)
        {
            var old = speaker.Find("PraiseSpeech");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = Group("PraiseSpeech", speaker, at);
            var bubble = TownPeopleBuilder.BuildBubble(holder, Vector3.zero, out var text);
            bubble.localScale = Vector3.one * BubbleScale;
            var sb = holder.gameObject.AddComponent<SpeechBubble>();
            var so = new UnityEditor.SerializedObject(sb);
            so.FindProperty("bubble").objectReferenceValue = bubble;
            so.FindProperty("text").objectReferenceValue = text;
            so.ApplyModifiedPropertiesWithoutUndo();
            return sb;
        }
    }
}
