using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CozyVet
{
    /// <summary>Kıymık &amp; Bandaj: cımbızla kıymıkları yakalayıp çek, sonra yaralara bant yapıştır.</summary>
    public class SplinterGame : MiniGame
    {
        [Header("Tepsiler ve aletler")]
        public Sprite tweezersTray, emptyTray, bandTray;
        public Sprite tweezers, band;
        public Vector2 tweezersTip;

        [Header("Çerçeve içi (aynı sırada)")]
        public Image[] splinters;
        public Image[] wounds;
        public Image[] bands;
        [Tooltip("Kıymığın merkezi, yaraya göre")]
        public Vector2[] splinterOffsets;

        [Header("His")]
        public float grabRadius = 48f;
        [Tooltip("Yakalamak için kıymığın üstünde durma süresi (sn)")]
        public float grabDelay = 0.12f;
        public float pullDistance = 95f;
        public float bandRadius = 62f;

        const int Notches = 3; // kıymık üç kademede gevşer

        int held, notch, pulled, covered;
        bool[] isOut, isCovered;
        Vector2 grabPoint, lastTip;
        bool hovering;
        int hoverTarget = -1;
        float hoverTime;

        public Vector2 SplinterPosition(int i) => Pet.woundSpots[i] + splinterOffsets[i];

        protected override IEnumerator Run()
        {
            int count = splinters.Length;
            held = hoverTarget = -1;
            hovering = false;
            pulled = covered = 0;
            isOut = new bool[count];
            isCovered = new bool[count];
            Stage.SetScene(Pet.pawScene);
            Stage.SetTrays(tweezersTray, bandTray);
            for (int i = 0; i < count; i++)
            {
                splinters[i].rectTransform.anchoredPosition = SplinterPosition(i);
                splinters[i].color = Color.white;
                splinters[i].gameObject.SetActive(true);
                wounds[i].rectTransform.anchoredPosition = bands[i].rectTransform.anchoredPosition = Pet.woundSpots[i];
                wounds[i].gameObject.SetActive(false);
                bands[i].gameObject.SetActive(false);
            }

            Stage.Guide(1, 2, "Cımbızı sürükle, kıymığı ucuyla yakala ve çek!");
            Stage.topTray.ListenDrag(tweezers, 0.7f, tweezersTip, emptyTray, false, MoveTweezers, DropTweezers, true);
            yield return new WaitUntil(() => pulled == count);
            yield return new WaitForSeconds(0.25f);
            Stage.topTray.Off();

            Stage.Guide(2, 2, "Yara bantlarını yaraların üzerine yapıştır.");
            Stage.bottomTray.ListenDrag(band, 0.37f, Vector2.zero, null, false, null, DropBand);
            yield return new WaitUntil(() => covered == count);
            Stage.bottomTray.Off();
            yield return Stage.HappyBounce();
        }

        /// <summary>Cımbız kıymığın üstünde kısa bir an durunca yakalar; üstünden hızla geçmek yakalamaz.</summary>
        void Update()
        {
            if (!hovering || held >= 0) return;
            int near = -1;
            for (int i = 0; i < splinters.Length; i++)
            {
                float d = Vector2.Distance(lastTip, SplinterPosition(i));
                if (!isOut[i] && d < grabRadius && (near < 0 || d < Vector2.Distance(lastTip, SplinterPosition(near)))) near = i;
            }
            hoverTime = near >= 0 && near == hoverTarget ? hoverTime + Time.deltaTime : 0f;
            hoverTarget = near;
            if (near < 0 || hoverTime < grabDelay) return;
            held = near;
            notch = 0;
            grabPoint = lastTip;
            Sfx.Play(Sound.Click);
            Stage.StartCoroutine(UIFx.Pulse(splinters[near].transform, 1.25f, 0.2f));
        }

        void MoveTweezers(Vector2 tip)
        {
            lastTip = tip;
            hovering = true;
            if (held < 0) return;

            // Kıymık direnir: parmak uzaklaştıkça kademe kademe gevşer, sonunda çıkar.
            Vector2 pull = tip - grabPoint;
            if (pull.magnitude >= pullDistance) { PullOut(tip); return; }
            int now = (int)(pull.magnitude / pullDistance * Notches);
            if (now > notch) Sfx.Play(Sound.Click);
            notch = Mathf.Max(notch, now);
            splinters[held].rectTransform.anchoredPosition = SplinterPosition(held) + pull.normalized * notch * 6f + pull * 0.08f;
        }

        bool DropTweezers(Vector2 tip)
        {
            if (held >= 0) splinters[held].rectTransform.anchoredPosition = SplinterPosition(held);
            held = -1;
            hovering = false;
            return false; // cımbız her zaman tepsiye döner
        }

        void PullOut(Vector2 tip)
        {
            int i = held;
            held = -1;
            isOut[i] = true;
            pulled++;
            Stage.StartCoroutine(FlyAway(splinters[i], tip));
            Stage.StartCoroutine(UIFx.Pop(wounds[i].rectTransform));
            Stage.Good(Pet.woundSpots[i], 5);
        }

        static IEnumerator FlyAway(Image splinter, Vector2 from)
        {
            for (float t = 0; t < 0.45f; t += Time.deltaTime)
            {
                float k = t / 0.45f;
                splinter.rectTransform.anchoredPosition = from + new Vector2(-30f * k, 90f * k - 60f * k * k);
                splinter.color = new Color(1f, 1f, 1f, 1f - k * k);
                yield return null;
            }
            splinter.gameObject.SetActive(false);
        }

        bool DropBand(Vector2 point)
        {
            int best = -1;
            for (int i = 0; i < wounds.Length; i++)
            {
                float d = Vector2.Distance(point, Pet.woundSpots[i]);
                if (!isCovered[i] && d < bandRadius && (best < 0 || d < Vector2.Distance(point, Pet.woundSpots[best]))) best = i;
            }
            if (best < 0) return false;
            isCovered[best] = true;
            covered++;
            wounds[best].gameObject.SetActive(false);
            Stage.StartCoroutine(UIFx.Pop(bands[best].rectTransform));
            Stage.Good(Pet.woundSpots[best], 6);
            Stage.bottomTray.PutBack();
            return true;
        }
    }
}