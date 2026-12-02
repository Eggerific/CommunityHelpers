using System;
using System.Collections;
using Oculus.Interaction;
using UnityEngine;

namespace CommunityHelpers
{
    /// <summary>
    /// Added at game start (by CardGame) to every card the player has to place or judge. It:
    /// - Own lane: when a card lands anywhere on its own helper's lane (LaneZone), raises
    ///   <see cref="DroppedOnOwnLane"/>; CardGame glides it into its slot (<see cref="GlideInto"/>).
    /// - Wrong card: when a card lands on another helper's lane, raises <see cref="DroppedOnWrongSlot"/>.
    /// - Discard: when a card lands in the discard tray, raises <see cref="DroppedInDiscard"/> (CardGame decides
    ///   whether it belongs there).
    /// - Lost card: when a card falls off the table or is thrown out of reach, raises <see cref="Lost"/>;
    ///   CardGame floats it back up to the hand mat (<see cref="FloatTo"/>).
    /// - Send back: <see cref="SendTo"/> flies the card to a spot (CardGame sends wrong cards back to the hand, rule D6).
    /// Cards drawn from the deck stay face down until the player turns them over (no auto-flip, team call Nov 17).
    /// Snapping into the right slot is still CardScript's job.
    /// </summary>
    [RequireComponent(typeof(CardScript))]
    public class PlayCard : MonoBehaviour
    {
        private const float SettleTimeout = 1.5f; // stop waiting for a dropped card to settle after this
        private const float SettleSpeed = 0.05f;  // m/s
        private const float FlyTime = 0.6f;
        private const float FlyArc = 0.08f;       // m above the straight line, at the middle of the flight

        // Lost cards (the room has no floor collider, so a card off the table falls forever).
        private const float LostDrop = 0.2f;      // m below the hand mat = it fell off the table
        private const float LostReach = 0.85f;    // m (flat) from the hand mat = landed out of reach
        private const float LostRestTime = 0.6f;  // s at rest out of reach before it floats back
        private const float FloatRise = 0.25f;    // m it rises above the hand mat on the way back

        /// <summary>The card came to rest on a slot that doesn't accept it (and on no slot that does).</summary>
        public event Action<PlayCard, CardPlaceSlot> DroppedOnWrongSlot;
        /// <summary>The card came to rest anywhere on its own helper's lane; the slot is the one it goes in.</summary>
        public event Action<PlayCard, CardPlaceSlot> DroppedOnOwnLane;
        /// <summary>The card came to rest in the discard tray (right or wrong is CardGame's call).</summary>
        public event Action<PlayCard, DiscardPile> DroppedInDiscard;
        /// <summary>The card fell off the table or landed out of reach.</summary>
        public event Action<PlayCard> Lost;

        public CardScript Card { get; private set; }
        public bool IsHeld => _grabbable != null && _grabbable.SelectingPointsCount > 0;
        public bool IsFlying => _fly != null;
        /// <summary>Filed on the discard pile: it stays put and can't be picked up again.</summary>
        public bool IsRetired { get; private set; }

        private Grabbable _grabbable;
        private Rigidbody _body;
        private BoxCollider _box;
        private Coroutine _watch, _fly;
        private Transform _home;      // the hand mat: "on the table" is measured from here
        private float _outOfReachFor;

        private void Awake()
        {
            Card = GetComponent<CardScript>();
            _grabbable = GetComponent<Grabbable>();
            _body = GetComponent<Rigidbody>();
            _box = GetComponent<BoxCollider>();
        }

        private void OnEnable()
        {
            if (_grabbable != null) _grabbable.WhenPointerEventRaised += OnPointer;
        }

        private void OnDisable()
        {
            if (_grabbable != null) _grabbable.WhenPointerEventRaised -= OnPointer;
        }

        /// <summary>Called by CardGame: the hand mat, which the lost-card check measures from.</summary>
        public void SetHome(Transform handArea) => _home = handArea;

        private void OnPointer(PointerEvent evt)
        {
            switch (evt.Type)
            {
                case PointerEventType.Select:
                    OnGrab();
                    break;
                case PointerEventType.Unselect:
                case PointerEventType.Cancel:
                    // The Grabbable has already updated its count (and the body's kinematic state) by now.
                    if (!IsHeld) OnRelease();
                    break;
            }
        }

        /// <summary>True when the card's face points down (as it's dealt on the deck).</summary>
        public bool IsFaceDown => Vector3.Dot(transform.up, Vector3.up) < 0f;

        private void OnGrab()
        {
            // Only the first hand on the card makes the sound (a second hand joining doesn't).
            if (_grabbable.SelectingPointsCount <= 1)
                GameAudio.Play(GameAudio.Clips.cardPickup, GameAudio.Clips.cardPickupVolume);
            if (_watch != null) { StopCoroutine(_watch); _watch = null; }
            if (_fly != null) EndFlight();
        }

        private void OnRelease()
        {
            if (Card.IsLocked || IsRetired) return;

            // The Grabbable puts the body back the way it was when grabbed. If it was grabbed mid-flight
            // (kinematic), that would leave it hanging in the air.
            if (_body != null) _body.isKinematic = false;

            _watch = StartCoroutine(WatchLanding());
        }

        // ------------------------------------------------------------------ Lost (thrown or dropped off the table)

        private void Update()
        {
            if (_home == null || IsRetired || Card.IsLocked || IsFlying || IsHeld) { _outOfReachFor = 0f; return; }

            Vector3 p = transform.position, h = _home.position;
            if (p.y < h.y - LostDrop)
            {
                _outOfReachFor = 0f;
                RaiseLost();
                return;
            }

            // Landed somewhere the player can't reach (the far end of the table, on Robo, ...): wait until it
            // settles, then bring it back.
            float flat = new Vector2(p.x - h.x, p.z - h.z).magnitude;
            bool resting = _body == null || _body.isKinematic || _body.linearVelocity.sqrMagnitude < SettleSpeed * SettleSpeed;
            _outOfReachFor = flat > LostReach && resting ? _outOfReachFor + Time.deltaTime : 0f;
            if (_outOfReachFor >= LostRestTime)
            {
                _outOfReachFor = 0f;
                RaiseLost();
            }
        }

        private void RaiseLost()
        {
            if (_watch != null) { StopCoroutine(_watch); _watch = null; }
            Lost?.Invoke(this);
        }

        // ------------------------------------------------------------------ Wrong slot / discard

        private IEnumerator WatchLanding()
        {
            // Wait for the card to land (it may have been dropped from above the slot).
            for (float t = 0f; t < SettleTimeout; t += Time.deltaTime)
            {
                if (Card.IsLocked || IsHeld) { _watch = null; yield break; }
                bool still = _body == null || _body.isKinematic ||
                             _body.linearVelocity.sqrMagnitude < SettleSpeed * SettleSpeed;
                if (t > 0.15f && still) break;
                yield return null;
            }
            yield return null; // give CardScript a frame to snap the card in if a slot took it
            _watch = null;
            if (Card.IsLocked || IsHeld || IsFlying || Card.slotPull != null) yield break;

            FindLanding(out var pile, out var own, out var wrong);
            if (pile != null) DroppedInDiscard?.Invoke(this, pile);
            else if (own != null) DroppedOnOwnLane?.Invoke(this, own);
            else if (wrong != null) DroppedOnWrongSlot?.Invoke(this, wrong);
        }

        /// <summary>
        /// Where the card landed:
        /// - <paramref name="pile"/>: in the discard tray (any part of the card over it).
        /// - <paramref name="own"/>: anywhere in its own helper's lane (where the card's middle is); this is the
        ///   slot it goes in.
        /// - <paramref name="wrong"/>: in another helper's lane; the slot nearest to where it landed.
        /// All null when it's on none of them (the hand mat, the bare table).
        /// </summary>
        private void FindLanding(out DiscardPile pile, out CardPlaceSlot own, out CardPlaceSlot wrong)
        {
            pile = null;
            own = null;
            wrong = null;
            if (_box == null) return;
            Vector3 center = transform.TransformPoint(_box.center);
            Vector3 half = Vector3.Scale(_box.size, transform.lossyScale) * 0.5f;
            var hits = Physics.OverlapBox(center, half, transform.rotation, ~0, QueryTriggerInteraction.Collide);
            foreach (var hit in hits)
            {
                var p = hit.GetComponent<DiscardPile>();
                if (p != null) { pile = p; return; }
            }

            var zone = LaneZone.At(center);
            if (zone != null)
            {
                own = zone.SlotFor(Card);
                if (own == null) wrong = zone.NearestSlot(center);
                return;
            }

            // No lane zones (a scene built before they existed): the old check, on the slots themselves.
            float best = float.MaxValue;
            foreach (var hit in hits)
            {
                var slot = hit.GetComponent<CardPlaceSlot>();
                if (slot == null) continue;
                if (slot.Accepts(Card)) { own = slot; wrong = null; return; }
                float d = (slot.transform.position - center).sqrMagnitude;
                if (d < best) { best = d; wrong = slot; }
            }
        }

        // ------------------------------------------------------------------ Own lane

        /// <summary>Glides the card into <paramref name="slot"/>, then calls <paramref name="arrived"/>.</summary>
        public void GlideInto(CardPlaceSlot slot, Action arrived)
        {
            if (Card.IsLocked || IsRetired) return;
            if (_watch != null) { StopCoroutine(_watch); _watch = null; }
            if (_fly != null) StopCoroutine(_fly);
            _fly = StartCoroutine(Glide(slot, arrived));
        }

        private IEnumerator Glide(CardPlaceSlot slot, Action arrived)
        {
            StartFlight();
            Vector3 p0 = transform.position;
            Quaternion r0 = transform.rotation;
            const float time = 0.3f;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float e = Mathf.SmoothStep(0f, 1f, t / time);
                // The slot may move with the table, so aim at where it is now.
                transform.position = Vector3.Lerp(p0, slot.transform.position, e) + Vector3.up * (0.03f * Mathf.Sin(e * Mathf.PI));
                transform.rotation = Quaternion.Slerp(r0, slot.transform.rotation, e);
                yield return null;
            }
            _fly = null;
            if (_box != null) _box.enabled = true;
            arrived?.Invoke(); // CardGame locks it in the slot (kinematic from here on)
        }

        // ------------------------------------------------------------------ Discard pile

        /// <summary>Flies the card onto the discard pile and leaves it there for good.</summary>
        public void Retire(Pose onPile)
        {
            IsRetired = true;
            if (_watch != null) { StopCoroutine(_watch); _watch = null; }
            // No more grabbing: the card has been judged.
            var grab = transform.Find("Grab");
            if (grab != null) grab.gameObject.SetActive(false);
            if (_fly != null) StopCoroutine(_fly);
            _fly = StartCoroutine(Fly(onPile, FlyTime, 0.05f, settle: false));
        }

        // ------------------------------------------------------------------ Fly to a spot

        /// <summary>Flies the card to <paramref name="target"/> in a little arc, then lets physics have it again.</summary>
        public void SendTo(Pose target)
        {
            if (Card.IsLocked || IsRetired) return;
            if (_watch != null) { StopCoroutine(_watch); _watch = null; }
            if (_fly != null) StopCoroutine(_fly);
            _fly = StartCoroutine(Fly(target, FlyTime, FlyArc, settle: true));
        }

        /// <summary>
        /// A lost card floats gently back: straight up where it is until it's above the table, then over to
        /// <paramref name="target"/>.
        /// </summary>
        public void FloatTo(Pose target)
        {
            if (Card.IsLocked || IsRetired) return;
            if (_watch != null) { StopCoroutine(_watch); _watch = null; }
            if (_fly != null) StopCoroutine(_fly);
            _fly = StartCoroutine(Float(target));
        }

        private void StartFlight()
        {
            // No collider while flying: the card can't be grabbed mid-air, and it can't snap into a slot it
            // passes over on the way.
            if (_box != null) _box.enabled = false;
            if (_body != null)
            {
                if (!_body.isKinematic)
                {
                    _body.linearVelocity = Vector3.zero;
                    _body.angularVelocity = Vector3.zero;
                }
                _body.isKinematic = true;
            }
        }

        private IEnumerator Fly(Pose target, float time, float arc, bool settle)
        {
            StartFlight();
            Vector3 p0 = transform.position;
            Quaternion r0 = transform.rotation;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float e = Mathf.SmoothStep(0f, 1f, t / time);
                transform.position = Vector3.Lerp(p0, target.position, e) + Vector3.up * (arc * Mathf.Sin(e * Mathf.PI));
                transform.rotation = Quaternion.Slerp(r0, target.rotation, e);
                yield return null;
            }
            transform.SetPositionAndRotation(target.position, target.rotation);
            if (settle) EndFlight();
            else
            {
                // Stays put (the discard pile): solid, so later cards rest on it, but never moves again.
                _fly = null;
                if (_box != null) _box.enabled = true;
                Card.ResetPull();
            }
        }

        private IEnumerator Float(Pose target)
        {
            StartFlight();
            Vector3 p0 = transform.position;
            Quaternion r0 = transform.rotation;
            // Bezier through a point straight above where it fell, a little above the table: it rises clear
            // of the table's edge, then drifts over to the hand mat.
            Vector3 c = new(p0.x, Mathf.Max(p0.y, target.position.y) + FloatRise, p0.z);
            float time = Mathf.Clamp(0.9f + Vector3.Distance(p0, target.position) * 0.35f, 0.9f, 2.2f);
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float k = t / time;
                float e = 1f - (1f - k) * (1f - k) * (1f - k); // eases out: quick start, soft landing
                float u = 1f - e;
                transform.position = u * u * p0 + 2f * u * e * c + e * e * target.position;
                // A gentle sway on the way, settling flat as it arrives.
                float sway = Mathf.Sin(k * Mathf.PI * 3f) * 12f * (1f - k);
                transform.rotation = Quaternion.Slerp(r0, target.rotation, Mathf.SmoothStep(0f, 1f, k)) *
                                     Quaternion.AngleAxis(sway, Vector3.forward);
                yield return null;
            }
            transform.SetPositionAndRotation(target.position, target.rotation);
            EndFlight();
        }

        private void EndFlight()
        {
            if (_fly != null) { StopCoroutine(_fly); _fly = null; }
            if (_box != null) _box.enabled = true;
            if (_body != null) _body.isKinematic = false;
            Card.ResetPull();
        }

#if UNITY_EDITOR
        /// <summary>Editor testing: act as if the player just let go of the card where it is.</summary>
        public void DebugDrop()
        {
            if (_body != null) _body.isKinematic = false;
            if (_watch != null) StopCoroutine(_watch);
            _watch = StartCoroutine(WatchLanding());
        }
#endif
    }
}
