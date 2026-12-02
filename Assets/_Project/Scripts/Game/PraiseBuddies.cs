using System.Collections;
using UnityEngine;

namespace CommunityHelpers
{
    /// <summary>
    /// After each right card, Robo and Bubbles the goldfish take turns cheering the player in a speech bubble
    /// (the same bubble the hint helpers at the window use):
    /// - Robo's turn: Robo says a line and does a little dance.
    /// - Bubbles' turn: Bubbles jumps out of the bowl and says a line at the top of the jump, then Robo dances.
    /// The last card of the round is left to the end-of-round celebration. Built by Editor/PraiseBuilder.cs.
    /// </summary>
    public class PraiseBuddies : MonoBehaviour
    {
        [SerializeField] private CardGame game;
        [SerializeField] private RoboController robo;
        [SerializeField] private SpeechBubble roboBubble;
        [SerializeField] private Goldfish fish;
        [SerializeField] private SpeechBubble fishBubble;

        [SerializeField] private string[] roboLines =
        {
            "Good job!", "Well done!", "Great work!", "Way to go!", "Awesome!", "You got it!", "Super helper!", "Beep boop! Nice!",
        };
        [SerializeField] private string[] fishLines =
        {
            "Fin-tastic!", "Blub! Good job!", "Splash! Well done!", "Wow! Great work!", "Fishy high five!", "Yay! You did it!",
        };

        [Tooltip("How long a line stays up (s).")]
        [SerializeField] private float sayFor = 2.2f;
        [Tooltip("On Bubbles' turn, how long after the splash-down Robo starts dancing (s).")]
        [SerializeField] private float danceAfterFish = 0.2f;

        private bool _fishNext;
        private int _lastRobo = -1, _lastFish = -1;
        private Coroutine _fishTurn;

        private void OnEnable() { if (game != null) game.Scored += OnScored; }
        private void OnDisable() { if (game != null) game.Scored -= OnScored; }

        private void OnScored(CardScript card)
        {
            if (game.Score >= game.Total) return; // the round's end has its own big celebration

            bool fishTurn = _fishNext && fish != null && !fish.Leaping;
            _fishNext = !_fishNext;
            if (fishTurn)
            {
                if (_fishTurn != null) StopCoroutine(_fishTurn);
                _fishTurn = StartCoroutine(FishTurn());
            }
            else
            {
                if (roboBubble != null) roboBubble.Say(Pick(roboLines, ref _lastRobo), sayFor);
                if (robo != null) robo.Dance();
            }
        }

        private IEnumerator FishTurn()
        {
            fish.Leap();
            yield return new WaitForSeconds(Mathf.Max(0f, fish.LeapPeak - 0.3f)); // the line pops up on the way up
            if (fishBubble != null) fishBubble.Say(Pick(fishLines, ref _lastFish), sayFor);
            while (fish.Leaping && fish.transform.localPosition.y > 0.2f) yield return null; // until splash-down
            yield return new WaitForSeconds(danceAfterFish);
            if (robo != null) robo.Dance();
            _fishTurn = null;
        }

        /// <summary>A random line, never the same one twice in a row.</summary>
        private static string Pick(string[] lines, ref int last)
        {
            if (lines == null || lines.Length == 0) return "";
            int i = Random.Range(0, lines.Length);
            if (lines.Length > 1 && i == last) i = (i + 1) % lines.Length;
            last = i;
            return lines[i];
        }

        // Editor test without a headset: P (CardGame) places the next card right, which sets off the next cheer.

#if UNITY_EDITOR
        /// <summary>Called by PraiseBuilder.</summary>
        public void EditorSetup(CardGame game, RoboController robo, SpeechBubble roboBubble, Goldfish fish, SpeechBubble fishBubble)
        {
            this.game = game;
            this.robo = robo;
            this.roboBubble = roboBubble;
            this.fish = fish;
            this.fishBubble = fishBubble;
        }
#endif
    }
}
