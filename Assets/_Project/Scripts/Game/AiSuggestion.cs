using UnityEngine;

namespace CommunityHelpers
{
    /// <summary>
    /// Marks an AI Suggestion card (rule D1). The player judges it:
    /// - A true card ("A doctor works at a hospital") goes in its helper's AI slot (cardCategory "Doctor/AI").
    /// - A false card ("A doctor uses a mail bag") goes in the discard pile (cardCategory "Discard").
    /// Either one scores +1 and puts a star in that helper's row. Getting it wrong sends it back to the hand,
    /// and that helper comes to the window with a hint.
    /// Added to the AI card prefabs by CardDesignsBuilder.
    /// </summary>
    [RequireComponent(typeof(CardScript))]
    public class AiSuggestion : MonoBehaviour
    {
        public const string DiscardCategory = "Discard";

        [Tooltip("The helper the card is about, e.g. \"Doctor\".")]
        public string helper;

        [Tooltip("True: it goes in the helper's AI slot. False: it goes in the discard pile.")]
        public bool isTrue;

        [Tooltip("HintBook key, e.g. \"Doctor/AI\" (the true card) or \"Doctor/AI/MailBag\" (a false one).")]
        public string hintKey;

        [Tooltip("What the card says (for reference).")]
        [TextArea(1, 2)] public string says;

        /// <summary>The HintBook key for any card: an AI card's own key, otherwise its category.</summary>
        public static string HintKeyOf(CardScript card)
        {
            if (card == null) return null;
            var ai = card.GetComponent<AiSuggestion>();
            return ai != null && !string.IsNullOrEmpty(ai.hintKey) ? ai.hintKey : card.cardCategory;
        }

        /// <summary>The helper a card belongs to: an AI card's helper, otherwise the part of its category before "/".</summary>
        public static string HelperOf(CardScript card)
        {
            if (card == null) return null;
            var ai = card.GetComponent<AiSuggestion>();
            if (ai != null) return ai.helper;
            string c = card.cardCategory;
            if (string.IsNullOrEmpty(c)) return null;
            int slash = c.IndexOf('/');
            return slash >= 0 ? c.Substring(0, slash) : c;
        }
    }
}
