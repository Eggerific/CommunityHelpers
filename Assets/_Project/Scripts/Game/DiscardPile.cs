using UnityEngine;

namespace CommunityHelpers
{
    /// <summary>
    /// The discard tray left of the hand mat (rule D5: AI cards only). Only false AI Suggestion cards
    /// (cardCategory "Discard") belong here. PlayCard notices a card landing in the tray; CardGame then either
    /// files it on the pile (right) or sends it back to the hand with a hint (wrong).
    /// Discarded cards stack up a little untidily, like a real pile, and stay there for the rest of the round.
    /// Built by CardTableBuilder; the trigger box covers the tray.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class DiscardPile : MonoBehaviour
    {
        [Tooltip("How far (m) each card may sit off the middle of the pile.")]
        [SerializeField] private float jitter = 0.006f;
        [Tooltip("How far (degrees) each card may be turned.")]
        [SerializeField] private float twist = 9f;

        public int Count { get; private set; }

        public bool Accepts(CardScript card) =>
            card != null && card.cardCategory == AiSuggestion.DiscardCategory;

        /// <summary>The world pose for the next card on the pile (face up), and counts it as filed.</summary>
        public Pose TakeNextSpot(CardScript card)
        {
            float thick = 0.004f;
            var box = card != null ? card.GetComponent<BoxCollider>() : null;
            if (box != null) thick = box.size.y * card.transform.lossyScale.y;

            // A fixed pattern per card number, so the pile looks the same every game.
            var rng = new System.Random(1234 + Count * 7919);
            float Rand() => (float)rng.NextDouble() * 2f - 1f;
            var local = new Vector3(Rand() * jitter, thick * 0.5f + Count * (thick + 0.0006f) + 0.001f, Rand() * jitter);
            var rot = transform.rotation * Quaternion.AngleAxis(Rand() * twist, Vector3.up);
            Count++;
            return new Pose(transform.TransformPoint(local), rot);
        }
    }
}
