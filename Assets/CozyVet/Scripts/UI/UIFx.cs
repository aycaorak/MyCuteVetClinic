using System.Collections;
using UnityEngine;

namespace CozyVet
{
    /// <summary>Küçük UI animasyonları (harici tween paketi gerektirmez).</summary>
    public static class UIFx
    {
        /// <summary>Nesneyi açar ve hafif taşmalı büyütür.</summary>
        public static IEnumerator Pop(RectTransform target, float duration = 0.25f)
        {
            target.gameObject.SetActive(true);
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = t / duration - 1f;
                target.localScale = Vector3.one * (1f + 2.7f * k * k * k + 1.7f * k * k);
                yield return null;
            }
            target.localScale = Vector3.one;
        }

        public static IEnumerator Pulse(Transform target, float scale, float duration)
        {
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                target.localScale = Vector3.one * Mathf.Lerp(1f, scale, Mathf.Sin(t / duration * Mathf.PI));
                yield return null;
            }
            target.localScale = Vector3.one;
        }

        public static IEnumerator Bounce(RectTransform target, Vector2 home, int times, float height)
        {
            float duration = 0.28f * times;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float y = Mathf.Abs(Mathf.Sin(t / duration * Mathf.PI * times)) * height;
                target.anchoredPosition = home + Vector2.up * y;
                yield return null;
            }
            target.anchoredPosition = home;
        }

        public static IEnumerator Shake(RectTransform target, Vector2 home)
        {
            const float duration = 0.45f;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                target.anchoredPosition = home + Vector2.right * Mathf.Sin(t * 55f) * 12f * (1f - t / duration);
                yield return null;
            }
            target.anchoredPosition = home;
        }

        public static IEnumerator Fade(CanvasGroup group, float to, float duration)
        {
            float from = group.alpha;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / duration);
                yield return null;
            }
            group.alpha = to;
        }
    }
}
