using UnityEngine;

namespace CommunityHelpers
{
    /// <summary>
    /// Bubbles, the class goldfish. Wanders around its bowl, wags its tail, and now and then blows a bubble.
    /// When the player looks at the bowl for a moment, it swims to the front glass, faces them, wiggles and
    /// blows a few bubbles to say hi. <see cref="Leap"/> makes it jump out of the water with a somersault and
    /// splash back in (PraiseBuddies uses it when Bubbles cheers a right card).
    /// Lives on the fish; positions are in the bowl's space (bowl bottom = 0). Built by Editor/FishBowlBuilder.cs.
    /// </summary>
    public class Goldfish : MonoBehaviour
    {
        [SerializeField] private Transform bowl;
        [SerializeField] private Transform tail;
        [SerializeField] private Transform[] bubbles;
        [Tooltip("Water drops thrown up by a splash (hidden until then).")]
        [SerializeField] private Transform[] droplets;
        [SerializeField] private AudioSource audioSource;

        [Header("Swimming room inside the bowl (bowl space)")]
        [SerializeField] private float swimRadius = 0.07f;
        [SerializeField] private Vector2 swimHeight = new(0.07f, 0.15f);
        [SerializeField] private float waterLine = 0.2f;

        [Header("Moves")]
        [SerializeField] private float speed = 0.04f;
        [SerializeField] private float turnSpeed = 2.5f;
        [SerializeField] private float tailWag = 28f;

        [Header("Leap")]
        [Tooltip("How high above the water line the jump goes (m).")]
        [SerializeField] private float leapHeight = 0.13f;
        [SerializeField] private float leapAirTime = 0.8f;

        [Header("Say hi when looked at")]
        [Tooltip("How close (degrees) the player's gaze has to be to the bowl.")]
        [SerializeField] private float lookAngle = 14f;
        [SerializeField] private float lookTime = 0.6f;
        [SerializeField] private float hiTime = 2.5f;
        [SerializeField] private float hiCooldown = 8f;

        private const float LeapRise = 0.3f, LeapSettle = 0.45f;   // seconds before and after the jump
        private const float LeapStartY = 0.16f;                    // just under the water line

        private Vector3 _target;
        private float _pause, _lookedAt, _hiUntil, _nextHi, _nextBubble, _wagPhase;
        private Transform _head;
        private float[] _bubbleSpeed;
        private Vector3[] _dropVel;
        private bool _leaping;
        private float _leapT, _leapYaw;
        private Vector3 _leapFrom;
        private bool _aboveWater;

        /// <summary>Seconds from <see cref="Leap"/> until Bubbles is at the top of the jump.</summary>
        public float LeapPeak => LeapRise + leapAirTime * 0.5f;
        public bool Leaping => _leaping;

        private void Start()
        {
            if (bowl == null) bowl = transform.parent;
            var cam = Camera.main;
            if (cam != null) _head = cam.transform;
            _target = RandomSpot();
            _nextBubble = Time.time + Random.Range(2f, 5f);
            _bubbleSpeed = new float[bubbles != null ? bubbles.Length : 0];
            if (bubbles != null) foreach (var b in bubbles) b.gameObject.SetActive(false);
            _dropVel = new Vector3[droplets != null ? droplets.Length : 0];
            if (droplets != null) foreach (var d in droplets) d.gameObject.SetActive(false);
        }

        /// <summary>Jump out of the bowl (facing the player), somersault, and splash back in.</summary>
        public void Leap()
        {
            if (_leaping) return;
            _leaping = true;
            _leapT = 0f;
            _leapFrom = transform.localPosition;
            _hiUntil = 0f;
            _aboveWater = false;
            // Face the player for the jump (only turning about the vertical).
            Vector3 toHead = _head != null ? bowl.InverseTransformDirection(_head.position - bowl.position) : Vector3.back;
            toHead.y = 0f;
            _leapYaw = toHead.sqrMagnitude > 1e-6f ? Mathf.Atan2(toHead.x, toHead.z) * Mathf.Rad2Deg : 180f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_leaping)
            {
                UpdateLeap(dt);
                Bubbles(dt, false);
                Droplets(dt);
                return;
            }

            bool sayingHi = Time.time < _hiUntil;
            WatchForPlayer(sayingHi);

            Vector3 pos = transform.localPosition;
            Vector3 to = _target - pos;
            float swim = 0f;

            if (sayingHi)
            {
                // Hover at the front glass, turned to the player.
                transform.localPosition = Vector3.Lerp(pos, _target, dt * 3f);
                Vector3 face = bowl.InverseTransformDirection(_head.position - transform.position);
                face.y = 0f;
                if (face.sqrMagnitude > 1e-6f)
                    transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(face), dt * 5f);
                swim = 1.6f; // excited wiggle
            }
            else if (_pause > 0f)
            {
                _pause -= dt;
                swim = 0.3f;
            }
            else if (to.magnitude < 0.01f)
            {
                _target = RandomSpot();
                if (Random.value < 0.3f) _pause = Random.Range(0.6f, 1.8f);
            }
            else
            {
                // Turn toward the target, then swim the way it's facing (so it moves like a fish, not a slider).
                Vector3 flat = new(to.x, to.y * 0.5f, to.z);
                var want = Quaternion.LookRotation(flat.normalized);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, want, dt * turnSpeed);
                float facing = Mathf.Clamp01(Vector3.Dot(transform.localRotation * Vector3.forward, to.normalized));
                transform.localPosition = pos + transform.localRotation * Vector3.forward * (speed * (0.3f + 0.7f * facing) * dt);
                swim = 1f;
            }

            // Stay inside the bowl.
            Vector3 p = transform.localPosition;
            Vector2 xz = Vector2.ClampMagnitude(new Vector2(p.x, p.z), swimRadius);
            transform.localPosition = new Vector3(xz.x, Mathf.Clamp(p.y, swimHeight.x, swimHeight.y), xz.y);

            Wag(dt, swim);
            Bubbles(dt, sayingHi);
            Droplets(dt);
        }

        private void UpdateLeap(float dt)
        {
            _leapT += dt;
            var under = new Vector3(0f, LeapStartY, 0f);
            var yawRot = Quaternion.Euler(0f, _leapYaw, 0f);

            if (_leapT < LeapRise)
            {
                // Dart up to the middle, just under the surface, nose tipping up.
                float k = Ease(_leapT / LeapRise);
                transform.localPosition = Vector3.Lerp(_leapFrom, under, k);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, yawRot * Quaternion.Euler(-45f * k, 0f, 0f), dt * 10f);
                Wag(dt, 2f);
                return;
            }

            float s = (_leapT - LeapRise) / leapAirTime;
            if (s < 1f)
            {
                // Up and over: a parabola straight up and back down the middle of the bowl, with a somersault.
                float y = LeapStartY + (waterLine + leapHeight - LeapStartY) * 4f * s * (1f - s);
                transform.localPosition = new Vector3(0f, y, 0f);
                transform.localRotation = yawRot * Quaternion.Euler(-45f - 360f * Ease(s), 0f, 0f);
                bool above = y > waterLine;
                if (above != _aboveWater)
                {
                    _aboveWater = above;
                    Splash(!above);
                    if (above) Play(GameAudio.Clips.fishJump);
                }
                Wag(dt, 2.2f);
                return;
            }

            // Back in the water: settle down and swim on.
            float r = Mathf.Clamp01((_leapT - LeapRise - leapAirTime) / LeapSettle);
            transform.localPosition = Vector3.Lerp(under, new Vector3(0f, (swimHeight.x + swimHeight.y) * 0.5f, 0f), Ease(r));
            transform.localRotation = Quaternion.Slerp(transform.localRotation, yawRot, dt * 6f);
            Wag(dt, 1.5f);
            if (r >= 1f)
            {
                _leaping = false;
                _target = RandomSpot();
            }
        }

        private void Splash(bool landing)
        {
            if (landing) Play(GameAudio.Clips.fishSplash);
            for (int i = 0; droplets != null && i < droplets.Length; i++)
            {
                var d = droplets[i];
                float a = (i + Random.value * 0.5f) * Mathf.PI * 2f / droplets.Length;
                d.localPosition = new Vector3(0f, waterLine, 0f);
                _dropVel[i] = new Vector3(Mathf.Cos(a) * 0.18f, Random.Range(0.45f, 0.7f), Mathf.Sin(a) * 0.18f);
                d.gameObject.SetActive(true);
            }
            if (landing)
                for (int i = 0; i < 3; i++)
                    SpawnBubble(new Vector3(Random.Range(-0.02f, 0.02f), LeapStartY - 0.02f * i, Random.Range(-0.02f, 0.02f)));
        }

        private void Droplets(float dt)
        {
            if (droplets == null) return;
            for (int i = 0; i < droplets.Length; i++)
            {
                var d = droplets[i];
                if (!d.gameObject.activeSelf) continue;
                _dropVel[i] += Vector3.down * (2.2f * dt);
                d.localPosition += _dropVel[i] * dt;
                if (_dropVel[i].y < 0f && d.localPosition.y < waterLine) d.gameObject.SetActive(false);
            }
        }

        private void Wag(float dt, float swim)
        {
            _wagPhase += dt * (4f + 8f * swim);
            if (tail != null) tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(_wagPhase) * tailWag * (0.4f + 0.6f * Mathf.Min(swim, 1.2f)), 0f);
        }

        private void Play(AudioClip clip)
        {
            if (audioSource == null || clip == null) return;
            audioSource.PlayOneShot(clip, GameAudio.Clips.fishVolume);
        }

        private void WatchForPlayer(bool sayingHi)
        {
            if (_head == null || sayingHi) { _lookedAt = 0f; return; }
            bool force = false;
#if UNITY_EDITOR
            // Editor test without a headset: G makes the fish come say hi, B makes it jump.
            var kb = UnityEngine.InputSystem.Keyboard.current;
            force = kb != null && kb.gKey.wasPressedThisFrame;
            if (kb != null && kb.bKey.wasPressedThisFrame) { Leap(); return; }
#endif
            if (!force && Time.time < _nextHi) { _lookedAt = 0f; return; }
            Vector3 toBowl = bowl.position + bowl.up * 0.11f - _head.position;
            if (force) _lookedAt = lookTime;
            else if (Vector3.Angle(_head.forward, toBowl) < lookAngle) _lookedAt += Time.deltaTime;
            else _lookedAt = 0f;
            if (_lookedAt < lookTime) return;

            // Front of the bowl, on the player's side.
            Vector3 toHead = bowl.InverseTransformDirection(_head.position - bowl.position);
            toHead.y = 0f;
            Vector3 front = toHead.sqrMagnitude > 1e-6f ? toHead.normalized * (swimRadius * 0.9f) : Vector3.zero;
            _target = new Vector3(front.x, (swimHeight.x + swimHeight.y) * 0.5f, front.z);
            _hiUntil = Time.time + hiTime;
            _nextHi = _hiUntil + hiCooldown;
            _nextBubble = Time.time + 0.5f;
            _lookedAt = 0f;
            _pause = 0f;
        }

        private void Bubbles(float dt, bool sayingHi)
        {
            if (bubbles == null || bubbles.Length == 0) return;
            if (!_leaping && Time.time >= _nextBubble)
            {
                SpawnBubble(transform.localPosition + transform.localRotation * new Vector3(0f, 0.005f, 0.04f));
                _nextBubble = Time.time + (sayingHi ? 0.35f : Random.Range(2.5f, 6f));
            }
            for (int i = 0; i < bubbles.Length; i++)
            {
                var b = bubbles[i];
                if (!b.gameObject.activeSelf) continue;
                Vector3 p = b.localPosition;
                p.y += _bubbleSpeed[i] * dt;
                p.x += Mathf.Sin(Time.time * 7f + i) * 0.004f * dt;
                b.localPosition = p;
                if (p.y >= waterLine) b.gameObject.SetActive(false);
            }
        }

        private void SpawnBubble(Vector3 at)
        {
            for (int i = 0; i < bubbles.Length; i++)
            {
                if (bubbles[i].gameObject.activeSelf) continue;
                var b = bubbles[i];
                b.localPosition = at;
                b.localScale = Vector3.one * Random.Range(0.007f, 0.012f);
                _bubbleSpeed[i] = Random.Range(0.035f, 0.05f);
                b.gameObject.SetActive(true);
                return;
            }
        }

        private Vector3 RandomSpot()
        {
            Vector2 c = Random.insideUnitCircle * swimRadius;
            return new Vector3(c.x, Random.Range(swimHeight.x, swimHeight.y), c.y);
        }

        private static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    }
}
