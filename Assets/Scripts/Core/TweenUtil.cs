using System;
using System.Collections;
using UnityEngine;

namespace BotPack.Core
{
    /// <summary>
    /// Zero-dependency tween helper so project compiles cleanly before importing DOTween.
    /// </summary>
    public static class TweenUtil
    {
        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        public static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

        public static IEnumerator PopScale(Transform tr, Vector3 target, float duration = 0.24f)
        {
            if (tr == null) yield break;
            float elapsed = 0f;
            tr.localScale = Vector3.zero;
            while (elapsed < duration && tr != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                tr.localScale = target * EaseOutBack(t);
                yield return null;
            }
            if (tr != null) tr.localScale = target;
        }

        public static IEnumerator PunchScale(Transform tr, Vector3 baseScale, float amount = 0.18f, float duration = 0.16f)
        {
            if (tr == null) yield break;
            float elapsed = 0f;
            while (elapsed < duration && tr != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float pulse = Mathf.Sin(t * Mathf.PI) * amount;
                tr.localScale = baseScale * (1f + pulse);
                yield return null;
            }
            if (tr != null) tr.localScale = baseScale;
        }

        public static IEnumerator FlyArc(Transform tr, Vector3 start, Vector3 end, float arcHeight, float duration, Action onDone)
        {
            float elapsed = 0f;
            while (elapsed < duration && tr != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float e = EaseOutCubic(t);
                Vector3 pos = Vector3.Lerp(start, end, e);
                pos.y += Mathf.Sin(t * Mathf.PI) * arcHeight;
                tr.position = pos;
                tr.localScale = Vector3.one * Mathf.Lerp(1f, 0.45f, t);
                yield return null;
            }
            onDone?.Invoke();
        }
    }
}
