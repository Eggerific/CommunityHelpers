using System.Collections;
using TMPro;
using UnityEngine;

namespace CommunityHelpers
{
    /// <summary>
    /// A speech bubble over a speaker (Robo, Bubbles the goldfish), the same cream bubble the hint helpers at
    /// the window use. <see cref="Say"/> pops it in with a line, keeps it turned to the player, then shrinks it
    /// away. Lives on an always-active holder; the bubble itself is a hidden child. Built by Editor/PraiseBuilder.cs.
    /// </summary>
    public class SpeechBubble : MonoBehaviour
    {
        [SerializeField] private Transform bubble;
        [SerializeField] private TMP_Text text;
        [SerializeField] private float popTime = 0.22f;

        private Vector3 _scale = Vector3.one;
        private Coroutine _running;
        private Transform _cam;

        public bool Showing => bubble != null && bubble.gameObject.activeSelf;

        private void Awake()
        {
            if (bubble == null) return;
            _scale = bubble.localScale;
            bubble.gameObject.SetActive(false);
        }

        /// <summary>Shows <paramref name="line"/> for <paramref name="seconds"/> (replaces anything already showing).</summary>
        public void Say(string line, float seconds)
        {
            if (bubble == null) return;
            if (text != null) text.text = line;
            if (_running != null) StopCoroutine(_running);
            _running = StartCoroutine(Run(seconds));
        }

        private IEnumerator Run(float seconds)
        {
            bubble.gameObject.SetActive(true);
            // Pop in with a little overshoot.
            for (float t = 0f; t < popTime; t += Time.deltaTime)
            {
                float k = t / popTime;
                bubble.localScale = _scale * (Mathf.Sin(k * Mathf.PI * 0.5f) + 0.15f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            bubble.localScale = _scale;
            yield return new WaitForSeconds(seconds);
            for (float t = 0f; t < popTime; t += Time.deltaTime)
            {
                bubble.localScale = _scale * (1f - t / popTime);
                yield return null;
            }
            bubble.localScale = _scale;
            bubble.gameObject.SetActive(false);
            _running = null;
        }

        private void LateUpdate()
        {
            if (!Showing) return;
            if (_cam == null && Camera.main != null) _cam = Camera.main.transform;
            if (_cam == null) return;
            // Face the player, turning only about the vertical (the bubble is built facing -Z).
            Vector3 away = bubble.position - _cam.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) bubble.rotation = Quaternion.LookRotation(away, Vector3.up);
        }
    }
}
