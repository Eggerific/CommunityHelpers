using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CommunityHelpers
{
    /// <summary>
    /// The card game's rules (design doc decisions, and the team's Nov 16 calls):
    /// - Draw freely: no turns. Cards are picked up off the deck as the player likes (Solo, D3).
    /// - +1 point for every card placed in its helper's slot, with sparkles, a "+1", a chime and a Robo cheer (no
    ///   vibration yet). The sounds come from Resources/GameAudio unless set below.
    /// - A card dropped on the wrong slot flies back to the hand mat (D6). <see cref="WrongCard"/> is where
    ///   Robo's spoken hint will plug in.
    /// - The round ends when every card is placed (D10; no timer for now). GameSceneController then shows the
    ///   round's end: a "You did it!" sign and Play again / Home buttons on the table.
    /// - A card dropped anywhere on its own helper's lane (column) is right: it glides into its own slot.
    /// - AI Suggestion cards (D1): the player judges each one. A true card goes on its helper's lane (into the
    ///   AI slot), a false one in the discard pile (D5). Either is +1; the wrong call sends the card back to the
    ///   hand with a hint, like any wrong card.
    /// - Stars: 3 per helper (Tool, Workplace, AI). The AI star lights once that helper's true AI card is
    ///   placed and all the false ones about them are thrown away.
    /// - A card that falls off the table or is thrown out of reach floats back up to the hand mat.
    /// Lives on the CardTable group; built and wired by CardTableBuilder / GameTableBuilder.
    /// </summary>
    public class CardGame : MonoBehaviour
    {
        public enum SlotKind { Tool = 0, Workplace = 1, AI = 2, Discard = 3 }

        [SerializeField] private CardTable table;
        [SerializeField] private GameSceneController board;
        [SerializeField] private RoboController robo;

        [Header("Correct-card effects")]
        [SerializeField] private ParticleSystem sparkles;
        [SerializeField] private int sparkleCount = 28;
        [Tooltip("Inactive template for the floating \"+1\".")]
        [SerializeField] private TextMeshPro plusOneTemplate;
        [SerializeField] private float plusOneRise = 0.09f;
        [SerializeField] private float plusOneTime = 1.1f;

        [Header("Sounds (empty = the clip in Resources/GameAudio)")]
        [SerializeField] private AudioClip correctSound;
        [SerializeField] private AudioClip laneDoneSound;
        [SerializeField] private AudioClip fanfareSound;
        [SerializeField] private AudioClip wrongSound;

        [Header("End of round")]
        [Tooltip("Pause after the last card before the end screen, so its own celebration plays first.")]
        [SerializeField] private float endDelay = 1.4f;

        /// <summary>Points so far and the points needed to finish.</summary>
        public event Action<int, int> ScoreChanged;
        /// <summary>A card landed on a slot that doesn't take it (it's already on its way back to the hand).
        /// Hook Robo's hint here.</summary>
        public event Action<CardScript, CardPlaceSlot> WrongCard;
        /// <summary>A right call: a card went in its slot, or a false AI card went on the discard pile.</summary>
        public event Action<CardScript> Scored;
        public event Action Finished;

        public int Score { get; private set; }
        public int Total => _goals.Count;
        public bool IsFinished { get; private set; }

        private class Goal
        {
            public PlayCard card;
            public int lane;
            public SlotKind kind;
            public CardPlaceSlot slot; // null for a card that goes on the discard pile
            public bool done;
        }

        private readonly List<Goal> _goals = new();
        private readonly Dictionary<CardScript, Goal> _byCard = new();
        private AudioSource _audio;
        private Camera _cam;

        private void Awake()
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;
            var clips = GameAudio.Clips;
            if (correctSound == null) correctSound = clips.correct;
            if (laneDoneSound == null) laneDoneSound = clips.laneDone;
            if (fanfareSound == null) fanfareSound = clips.fanfare;
            if (wrongSound == null) wrongSound = clips.wrong;
            if (plusOneTemplate != null) plusOneTemplate.gameObject.SetActive(false);
        }

        private void OnEnable() => CardScript.Placed += OnPlaced;
        private void OnDisable() => CardScript.Placed -= OnPlaced;

        private void Start()
        {
            _cam = Camera.main;
            if (table == null) table = GetComponent<CardTable>();
            if (table == null)
            {
                Debug.LogError("[CardGame] No CardTable to play on.", this);
                enabled = false;
                return;
            }

            // CardTable has already dealt (in its Awake): the active lanes and the deck are set.
            int lanes = table.ActiveLaneCount;
            for (int i = 0; i < lanes; i++)
            {
                var lane = table.Lanes[i];
                AddGoal(lane.toolCard, i, SlotKind.Tool, lane.toolSlot);
                AddGoal(lane.workplaceCard, i, SlotKind.Workplace, lane.workplaceSlot);
            }
            foreach (var ai in table.AiCards)
            {
                if (ai == null) continue;
                var info = ai.GetComponent<AiSuggestion>();
                if (info != null && !info.isTrue)
                {
                    // A false suggestion: it belongs on the discard pile, and its star goes in its helper's row.
                    int lane = LaneOf(info.helper, lanes);
                    if (lane >= 0) AddGoal(ai, lane, SlotKind.Discard, null);
                    continue;
                }
                for (int i = 0; i < lanes; i++)
                {
                    var slot = table.Lanes[i].aiSlot;
                    if (slot == null || !slot.Accepts(ai)) continue;
                    AddGoal(ai, i, SlotKind.AI, slot);
                    break;
                }
            }

            // 3 stars per helper: Tool, Workplace, and one for all of their AI cards together.
            var stars = new int[lanes];
            var hasAi = new bool[lanes];
            foreach (var g in _goals)
            {
                if (IsAi(g.kind)) hasAi[g.lane] = true;
                else stars[g.lane]++;
            }
            for (int i = 0; i < lanes; i++) if (hasAi[i]) stars[i]++;
            if (board != null) board.SetUpProgress(lanes, stars, Total);
            ScoreChanged?.Invoke(Score, Total);
            Debug.Log($"[CardGame] {GameSession.Mode}: {lanes} helpers, {Total} cards to place.");
        }

        private int LaneOf(string helper, int laneCount)
        {
            for (int i = 0; i < laneCount; i++)
                if (table.Lanes[i].helper == helper) return i;
            return -1;
        }

        private void AddGoal(CardScript card, int lane, SlotKind kind, CardPlaceSlot slot)
        {
            if (card == null || (slot == null && kind != SlotKind.Discard)) return;
            var play = card.GetComponent<PlayCard>();
            if (play == null) play = card.gameObject.AddComponent<PlayCard>();
            play.SetHome(table.HandArea);
            play.DroppedOnWrongSlot += OnWrongSlot;
            play.DroppedOnOwnLane += OnOwnLane;
            play.DroppedInDiscard += OnDiscard;
            play.Lost += OnLost;
            var goal = new Goal { card = play, lane = lane, kind = kind, slot = slot };
            _goals.Add(goal);
            _byCard[card] = goal;
        }

        // ------------------------------------------------------------------ Right card

        private static bool IsAi(SlotKind kind) => kind == SlotKind.AI || kind == SlotKind.Discard;

        private void OnPlaced(CardScript card, CardPlaceSlot slot)
        {
            if (IsFinished || !_byCard.TryGetValue(card, out var goal) || goal.done) return;
            Score1(goal, card, slot.transform.position);
        }

        /// <summary>Dropped anywhere on its own helper's lane: it glides into its slot and counts as placed.</summary>
        private void OnOwnLane(PlayCard card, CardPlaceSlot slot)
        {
            if (IsFinished || !_byCard.TryGetValue(card.Card, out var goal) || goal.done) return;
            card.GlideInto(slot, () =>
            {
                if (card.Card.IsLocked || goal.done) return;
                card.Card.PlaceInSlot(slot); // the game's own placement doesn't raise Placed, so score it here
                OnPlaced(card.Card, slot);
            });
        }

        /// <summary>A right call: +1, the effects, a star in the helper's row, and the end once it's all done.</summary>
        private void Score1(Goal goal, CardScript card, Vector3 at)
        {
            goal.done = true;
            Score++;

            bool laneDone = _goals.TrueForAll(g => g.lane != goal.lane || g.done);
            bool allDone = Score >= Total;

            Celebrate(card, at);
            Play(laneDone ? laneDoneSound : correctSound);
            if (robo != null && !allDone) robo.DoCheer(laneDone ? RoboController.Cheer.Yes : RoboController.Cheer.ThumbsUp);
            // Tool and Workplace light their own star; the AI star waits for all of the helper's AI cards.
            bool star = !IsAi(goal.kind) || _goals.TrueForAll(g => g.lane != goal.lane || !IsAi(g.kind) || g.done);
            if (board != null && star) board.MarkPlaced(goal.lane, at);
            Scored?.Invoke(card);
            ScoreChanged?.Invoke(Score, Total);

            if (allDone) StartCoroutine(Finish());
        }

        private void Celebrate(CardScript card, Vector3 at)
        {
            if (sparkles != null)
            {
                sparkles.transform.position = at + Vector3.up * 0.01f;
                sparkles.Emit(sparkleCount);
            }
            if (plusOneTemplate != null) StartCoroutine(FloatPlusOne(at + Vector3.up * 0.03f));
            var visual = card.transform.Find("Visual");
            if (visual != null) StartCoroutine(Pop(visual, 0.22f, 0.4f));
        }

        private IEnumerator FloatPlusOne(Vector3 start)
        {
            var label = Instantiate(plusOneTemplate, transform);
            label.gameObject.SetActive(true);
            var t = label.transform;
            Vector3 baseScale = t.localScale;
            for (float time = 0f; time < plusOneTime; time += Time.deltaTime)
            {
                float k = time / plusOneTime;
                t.position = start + Vector3.up * (plusOneRise * (1f - (1f - k) * (1f - k)));
                if (_cam != null) t.rotation = Quaternion.LookRotation(t.position - _cam.transform.position, Vector3.up);
                float pop = k < 0.15f ? Mathf.SmoothStep(0.4f, 1.15f, k / 0.15f) : Mathf.Lerp(1.15f, 1f, (k - 0.15f) / 0.2f);
                t.localScale = baseScale * pop;
                label.alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
                yield return null;
            }
            Destroy(label.gameObject);
        }

        /// <summary>Grows <paramref name="t"/> by <paramref name="amount"/> and back, over <paramref name="time"/> seconds.</summary>
        public static IEnumerator Pop(Transform t, float amount, float time)
        {
            Vector3 s0 = t.localScale;
            for (float x = 0f; x < time; x += Time.deltaTime)
            {
                if (t == null) yield break;
                t.localScale = s0 * (1f + amount * Mathf.Sin(x / time * Mathf.PI));
                yield return null;
            }
            if (t != null) t.localScale = s0;
        }

        // ------------------------------------------------------------------ Discard pile

        /// <summary>A card landed in the discard tray: on the pile if it's a false AI card, otherwise back to the hand.</summary>
        private void OnDiscard(PlayCard card, DiscardPile pile)
        {
            if (IsFinished) return;
            if (_byCard.TryGetValue(card.Card, out var goal) && goal.kind == SlotKind.Discard && !goal.done &&
                pile.Accepts(card.Card))
            {
                var spot = pile.TakeNextSpot(card.Card);
                card.Retire(spot);
                Score1(goal, card.Card, spot.position);
                return;
            }
            OnWrongSlot(card, null); // a true AI card, a tool or a workplace: it doesn't go in the bin
        }

        // ------------------------------------------------------------------ Wrong card

        /// <param name="slot">The slot it landed on, or null for the discard tray.</param>
        private void OnWrongSlot(PlayCard card, CardPlaceSlot slot)
        {
            if (IsFinished) return;
            Play(wrongSound);
            card.SendTo(HandSpotFor(card));
            WrongCard?.Invoke(card.Card, slot);
        }

        /// <summary>A free spot on the hand mat, keeping the card the way up it is (no auto-flip).</summary>
        private Pose HandSpotFor(PlayCard card)
        {
            var spot = table.HandSpot(FreeHandSpot(card.Card), card.Card);
            if (card.IsFaceDown) spot.rotation *= Quaternion.AngleAxis(180f, Vector3.forward);
            return spot;
        }

        // ------------------------------------------------------------------ Lost card

        /// <summary>Fell off the table or was thrown out of reach: it floats back up to the hand mat.</summary>
        private void OnLost(PlayCard card) => card.FloatTo(HandSpotFor(card));

        /// <summary>The first hand-mat spot (middle first) with no other card on it.</summary>
        private int FreeHandSpot(CardScript card)
        {
            var box = card.GetComponent<BoxCollider>();
            Vector3 half = box != null
                ? Vector3.Scale(box.size, card.transform.lossyScale) * 0.4f
                : new Vector3(0.03f, 0.005f, 0.05f);
            half.y = 0.01f;
            for (int i = 0; i < table.HandSpotCount; i++)
            {
                var pose = table.HandSpot(i, card);
                bool taken = false;
                foreach (var hit in Physics.OverlapBox(pose.position, half, pose.rotation, ~0, QueryTriggerInteraction.Ignore))
                {
                    var other = hit.GetComponent<CardScript>();
                    if (other != null && other != card) { taken = true; break; }
                }
                if (!taken) return i;
            }
            return 0;
        }

        // ------------------------------------------------------------------ End of round

        private IEnumerator Finish()
        {
            IsFinished = true;
            yield return new WaitForSeconds(endDelay);

            Play(fanfareSound);
            if (robo != null) robo.DoCheer(RoboController.Cheer.Jump);
            var sign = FindFirstObjectByType<TitleSignAnimator>();
            if (sign != null) sign.Burst();
            if (sparkles != null)
            {
                foreach (var g in _goals)
                {
                    var at = g.slot != null ? g.slot.transform : table.Discard != null ? table.Discard.transform : null;
                    if (at == null) continue;
                    sparkles.transform.position = at.position + Vector3.up * 0.01f;
                    sparkles.Emit(sparkleCount / 2);
                }
            }
            if (board != null) board.ShowEnd(Score, Total);
            Debug.Log($"[CardGame] All {Total} cards placed. {Score} points.");
            Finished?.Invoke();
        }

        private void Play(AudioClip clip)
        {
            if (clip != null && _audio != null) _audio.PlayOneShot(clip);
        }

#if UNITY_EDITOR
        /// <summary>Called by the editor table builder.</summary>
        public void EditorSetup(CardTable table, GameSceneController board, RoboController robo,
            ParticleSystem sparkles, TextMeshPro plusOneTemplate)
        {
            this.table = table;
            this.board = board;
            this.robo = robo;
            this.sparkles = sparkles;
            this.plusOneTemplate = plusOneTemplate;
        }

        private void Update()
        {
            // Editor shortcuts for testing without the headset:
            // P = put the next card where it goes (its slot or the discard pile), O = make the wrong call with
            // a card (it should fly back), J / K = the same as P / O but only for AI cards, L = drop a card off
            // the table (it should float back up).
            // (Not W: the Meta XR Simulator moves with WASD.)
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || IsFinished) return;
            if (kb.pKey.wasPressedThisFrame) DebugPlaceNext(NextOpen());
            if (kb.oKey.wasPressedThisFrame) DebugDropWrong(NextOpen());
            if (kb.jKey.wasPressedThisFrame) DebugPlaceNext(NextOpen(ai: true));
            if (kb.kKey.wasPressedThisFrame) DebugDropWrong(NextOpen(ai: true));
            if (kb.lKey.wasPressedThisFrame) DebugDropOffTable(NextOpen());
        }

        private Goal NextOpen(bool ai = false) => _goals.Find(g =>
            !g.done && !g.card.Card.IsLocked && !g.card.IsFlying && !g.card.IsRetired &&
            (!ai || g.kind == SlotKind.AI || g.kind == SlotKind.Discard));

        private void DebugPlaceNext(Goal g)
        {
            if (g == null) return;
            if (g.kind == SlotKind.Discard)
            {
                if (table.Discard != null) OnDiscard(g.card, table.Discard);
                return;
            }
            g.card.Card.PlaceInSlot(g.slot); // the game's own placement doesn't raise Placed, so score it here
            OnPlaced(g.card.Card, g.slot);
        }

        /// <summary>Drops the card just past the table's near edge, as if it was thrown off.</summary>
        private void DebugDropOffTable(Goal g)
        {
            if (g == null) return;
            var hand = table.HandArea;
            g.card.transform.position = hand.position - hand.forward * 0.35f + Vector3.up * 0.1f;
            var body = g.card.GetComponent<Rigidbody>();
            if (body != null) body.isKinematic = false;
        }

        private void DebugDropWrong(Goal g)
        {
            if (g == null) return;
            if (g.kind == SlotKind.AI && table.Discard != null)
            {
                // A true AI card thrown away.
                var bin = table.Discard.transform;
                g.card.transform.SetPositionAndRotation(bin.position + Vector3.up * 0.02f, bin.rotation);
                g.card.DebugDrop();
                return;
            }
            if (g.kind == SlotKind.Discard)
            {
                // A false AI card kept: dropped on its helper's AI slot.
                var ai = table.Lanes[g.lane].aiSlot;
                g.card.transform.SetPositionAndRotation(ai.transform.position + Vector3.up * 0.02f, ai.transform.rotation);
                g.card.DebugDrop();
                return;
            }
            // Another lane's slot of the same kind (or this lane's other slot when there's only one lane).
            var lanes = table.Lanes;
            int other = table.ActiveLaneCount > 1 ? (g.lane + 1) % table.ActiveLaneCount : g.lane;
            var lane = lanes[other];
            var wrong = other != g.lane
                ? (g.kind == SlotKind.Workplace ? lane.workplaceSlot : lane.toolSlot)
                : lane.helperSlot;
            var t = g.card.transform;
            t.SetPositionAndRotation(wrong.transform.position + Vector3.up * 0.02f, wrong.transform.rotation);
            g.card.DebugDrop();
        }
#endif
    }
}
