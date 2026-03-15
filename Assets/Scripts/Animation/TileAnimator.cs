using System.Collections;
using UnityEngine;

/// <summary>
/// Utility MonoBehaviour that provides reusable tweening helpers for
/// any UI or world-space element.  Does NOT depend on DOTween or any
/// third-party library – everything uses plain Unity coroutines.
///
/// Attach to any GameObject that needs animation utilities, or call the
/// static helpers that accept a Transform/CanvasGroup parameter.
/// </summary>

namespace ColourMatch.Animation
{
    public class TileAnimator : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  Static coroutine runners
        //  These start coroutines on an existing MonoBehaviour so callers don't
        //  need their own MonoBehaviour reference just to tween something.
        // -----------------------------------------------------------------------

        /// <summary>Fades a CanvasGroup in or out over <paramref name="duration"/> seconds.</summary>
        public static IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to,
                                                  float duration, System.Action onComplete = null)
        {
            if (cg == null) yield break;
            float t = 0f;
            cg.alpha = from;
            while (t < duration)
            {
                t        += Time.unscaledDeltaTime;
                cg.alpha  = Mathf.Lerp(from, to, t / duration);
                yield return null;
            }
            cg.alpha = to;
            onComplete?.Invoke();
        }

        /// <summary>Slides a RectTransform from one anchored position to another.</summary>
        public static IEnumerator SlideRect(RectTransform rt, Vector2 from, Vector2 to,
                                            float duration, AnimationCurve curve = null)
        {
            if (rt == null) yield break;
            float t = 0f;
            rt.anchoredPosition = from;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float normalised = Mathf.Clamp01(t / duration);
                float curved     = curve != null ? curve.Evaluate(normalised) : normalised;
                rt.anchoredPosition = Vector2.Lerp(from, to, curved);
                yield return null;
            }
            rt.anchoredPosition = to;
        }

        /// <summary>Scales a Transform from <paramref name="from"/> to <paramref name="to"/>.</summary>
        public static IEnumerator ScaleTransform(Transform tf, Vector3 from, Vector3 to,
                                                 float duration)
        {
            if (tf == null) yield break;
            float t = 0f;
            tf.localScale = from;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                tf.localScale = Vector3.Lerp(from, to, Mathf.Clamp01(t / duration));
                yield return null;
            }
            tf.localScale = to;
        }

        /// <summary>Bounces a Transform (scale punch: grow then shrink).</summary>
        public static IEnumerator PunchScale(Transform tf, float peakScale = 1.25f,
                                             float duration = 0.25f)
        {
            if (tf == null) yield break;
            Vector3 normal = tf.localScale;
            Vector3 peak   = normal * peakScale;
            yield return ScaleTransform(tf, normal, peak, duration * 0.4f);
            yield return ScaleTransform(tf, peak,   normal, duration * 0.6f);
        }

        /// <summary>Shakes a RectTransform horizontally (for invalid actions).</summary>
        public static IEnumerator ShakeRect(RectTransform rt, float magnitude = 12f,
                                            float duration = 0.35f)
        {
            if (rt == null) yield break;
            Vector2 origin = rt.anchoredPosition;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float x = origin.x + Mathf.Sin(t * 55f) * magnitude * (1f - t / duration);
                rt.anchoredPosition = new Vector2(x, origin.y);
                yield return null;
            }
            rt.anchoredPosition = origin;
        }

        /// <summary>
        /// Animates a score number ticking up from <paramref name="from"/> to <paramref name="to"/>.
        /// Requires a TextMeshProUGUI component on <paramref name="label"/>.
        /// </summary>
        public static IEnumerator CountUp(TMPro.TextMeshProUGUI label, int from, int to,
                                          float duration = 0.6f, string prefix = "",
                                          string suffix = "")
        {
            if (label == null) yield break;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                int current = Mathf.RoundToInt(Mathf.Lerp(from, to, t / duration));
                label.text  = $"{prefix}{current:N0}{suffix}";
                yield return null;
            }
            label.text = $"{prefix}{to:N0}{suffix}";
        }

        /// <summary>
        /// Shows a floating "+score" text at world position, floats up, then destroys.
        /// Requires a Canvas with render mode = World Space, or an existing text prefab.
        /// Falls back gracefully if no prefab is provided.
        /// </summary>
        public static IEnumerator FloatingText(string text, Vector3 worldPos,
                                               Color colour, GameObject textPrefab,
                                               Transform parent, float lifetime = 0.8f)
        {
            if (textPrefab == null) yield break;

            GameObject go = Instantiate(textPrefab, worldPos, Quaternion.identity, parent);
            var tmp = go.GetComponentInChildren<TMPro.TextMeshPro>();
            if (tmp != null)
            {
                tmp.text  = text;
                tmp.color = colour;
            }

            float t = 0f;
            Vector3 startPos = worldPos;
            while (t < lifetime)
            {
                t += Time.deltaTime;
                go.transform.position = startPos + Vector3.up * (t * 1.2f);
                float alpha = Mathf.Lerp(1f, 0f, t / lifetime);
                if (tmp != null) tmp.alpha = alpha;
                yield return null;
            }

            Destroy(go);
        }

        // -----------------------------------------------------------------------
        //  Instance coroutine starters (so callers can do animator.StartFade(...))
        // -----------------------------------------------------------------------

        public Coroutine StartFade(CanvasGroup cg, float from, float to, float dur,
                                   System.Action done = null)
            => StartCoroutine(FadeCanvasGroup(cg, from, to, dur, done));

        public Coroutine StartSlide(RectTransform rt, Vector2 from, Vector2 to, float dur,
                                    AnimationCurve curve = null)
            => StartCoroutine(SlideRect(rt, from, to, dur, curve));

        public Coroutine StartPunch(Transform tf, float peak = 1.25f, float dur = 0.25f)
            => StartCoroutine(PunchScale(tf, peak, dur));

        public Coroutine StartCountUp(TMPro.TextMeshProUGUI label, int from, int to,
                                      float dur = 0.6f, string prefix = "", string suffix = "")
            => StartCoroutine(CountUp(label, from, to, dur, prefix, suffix));
    }
}
