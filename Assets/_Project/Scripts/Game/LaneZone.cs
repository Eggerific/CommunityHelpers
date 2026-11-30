using System.Collections.Generic;
using UnityEngine;

namespace CommunityHelpers
{
    /// <summary>
    /// One helper's whole column on the table (its lane mat, the slots and the star track), as a drop target.
    /// A card dropped anywhere in its own helper's zone glides into its own slot; dropped in another helper's
    /// zone, it's a wrong card. Zones sit edge to edge, and where the card's middle is decides which one it's
    /// in, so a card overlapping two lanes still counts for the one it's mostly on.
    /// Built by CardTableBuilder (one per lane); a pure box, no collider.
    /// </summary>
    public class LaneZone : MonoBehaviour
    {
        private static readonly List<LaneZone> All = new();

        [SerializeField] private Vector3 center;
        [SerializeField] private Vector3 size = new(0.12f, 0.1f, 0.3f);
        [Tooltip("Helper, Tool, Workplace, AI.")]
        [SerializeField] private CardPlaceSlot[] slots = new CardPlaceSlot[0];

        public IReadOnlyList<CardPlaceSlot> Slots => slots;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        /// <summary>True when <paramref name="worldPoint"/> is inside the zone.</summary>
        public bool Contains(Vector3 worldPoint)
        {
            Vector3 p = transform.InverseTransformPoint(worldPoint) - center;
            return Mathf.Abs(p.x) <= size.x * 0.5f && Mathf.Abs(p.y) <= size.y * 0.5f && Mathf.Abs(p.z) <= size.z * 0.5f;
        }

        /// <summary>This lane's slot that takes <paramref name="card"/>, or null if the card isn't this helper's.</summary>
        public CardPlaceSlot SlotFor(CardScript card)
        {
            foreach (var s in slots)
                if (s != null && s.isActiveAndEnabled && !string.IsNullOrEmpty(s.cardCategory) && s.Accepts(card))
                    return s;
            return null;
        }

        /// <summary>The slot nearest <paramref name="worldPoint"/> (for reporting where a wrong card landed).</summary>
        public CardPlaceSlot NearestSlot(Vector3 worldPoint)
        {
            CardPlaceSlot best = null;
            float bestD = float.MaxValue;
            foreach (var s in slots)
            {
                if (s == null) continue;
                float d = (s.transform.position - worldPoint).sqrMagnitude;
                if (d < bestD) { bestD = d; best = s; }
            }
            return best;
        }

        /// <summary>The active zone that holds <paramref name="worldPoint"/>, or null.</summary>
        public static LaneZone At(Vector3 worldPoint)
        {
            foreach (var z in All)
                if (z.Contains(worldPoint)) return z;
            return null;
        }

#if UNITY_EDITOR
        /// <summary>Called by CardTableBuilder.</summary>
        public void EditorSetup(Vector3 center, Vector3 size, CardPlaceSlot[] slots)
        {
            this.center = center;
            this.size = size;
            this.slots = slots;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(center, size);
        }
#endif
    }
}
