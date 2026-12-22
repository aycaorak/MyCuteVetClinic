using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CozyVet
{
    /// <summary>
    /// Tüy Bakımı: her karışık tüy parçası için tarak ayrı ayrı sürüklenir.
    /// Parça, üstünde ileri geri tarandıkça açılır; açılınca tarak tepsiye döner.
    /// </summary>
    public class CombGame : MiniGame
    {
        public Sprite brushTray, emptyTray, brush;
        public Vector2 brushTip;
        public float brushScale = 0.85f;
        [Tooltip("Karışık tüy parçaları (hayvandaki sırayla)")]
        public Image[] pieces;
        [Tooltip("Kalan bir karışık tüyün yerini gösteren parıltı")]
        public Image hint;
        [Tooltip("Tarak, parçanın görselinden bu kadar taşsa da tarar")]
        public float reach = 25f;
        [Tooltip("Bir parçayı açmak için toplam tarama yolu")]
        public float combDistance = 200f;

        int combed;
        float[] progress;
        bool touching;
        int target = -1;     // şu an taranan parça
        int candidate = -1;
        float slowTime, nearTime, idleTime;
        Vector2 last, lastFrame, lastMove;

        public Vector2 Focus(int i) => Pet.tangles[i].focus;
        public bool IsCombed(int i) => progress[i] >= 1f;

        protected override IEnumerator Run()
        {
            int count = Pet.tangles.Length;
            combed = 0;
            Release();
            progress = new float[count];
            idleTime = 0f;
            Stage.SetScene(Pet.combScene);
            Stage.SetSingleTray(brushTray);
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                pieces[i].sprite = Pet.tangles[i].sprite;
                pieces[i].color = Color.white;
                pieces[i].rectTransform.sizeDelta = pieces[i].sprite.rect.size / TouchItem.ArtScale;
                pieces[i].rectTransform.anchoredPosition = Pet.tangles[i].position;
            }

            Stage.Guide(1, count, "Tarağı karışık tüye sürükle, ileri geri tara!");
            Stage.topTray.ListenDrag(brush, brushScale, brushTip, emptyTray, false, Comb, _ => Release());
            for (int shown = 0; combed < count; )
            {
                yield return null;
                if (combed == shown || combed == count) continue;
                shown = combed;
                Stage.Guide(shown + 1, count, "Çok güzel! Tarağı sıradaki karışık tüye sürükle.");
            }
            yield return new WaitForSeconds(0.45f);
            Stage.topTray.Off();
            yield return Stage.CrossFade(Pet.combDoneScene, 0.5f);
            Stage.Good(Vector2.zero, 14);
            yield return Stage.HappyBounce();
        }

        bool Release()
        {
            touching = false;
            target = candidate = -1;
            lastMove = Vector2.zero;
            return false; // tarak her zaman tepsiye döner
        }

        /// <summary>Tarağın kılları ya da gövdesi parçanın görselinin üstünde mi?</summary>
        bool Over(int i, Vector2 tip) => Inside(i, tip) || Inside(i, tip - brushTip);

        bool Inside(int i, Vector2 p)
        {
            Vector2 half = pieces[i].rectTransform.sizeDelta / 2f + Vector2.one * reach;
            Vector2 d = p - Pet.tangles[i].position;
            return new Vector2(d.x / half.x, d.y / half.y).sqrMagnitude < 1f;
        }

        int Nearest(Vector2 tip)
        {
            int near = -1;
            for (int i = 0; i < progress.Length; i++)
                if (!IsCombed(i) && Over(i, tip) &&
                    (near < 0 || Vector2.Distance(tip, Focus(i)) < Vector2.Distance(tip, Focus(near)))) near = i;
            return near;
        }

        /// <summary>
        /// Taranacak parçayı seçer: tarak bir parçanın üstünde yavaşlayınca ya da biraz oyalanınca o parça seçilir,
        /// üstünden geçip gitmek taramaz. Tarak başka bir parçada oyalanırsa seçim ona geçer.
        /// </summary>
        void Update()
        {
            ShowHint();
            if (!touching) return;
            bool slow = Vector2.Distance(last, lastFrame) < 500f * Time.deltaTime;
            lastFrame = last;
            int near = Nearest(last);
            bool same = near >= 0 && near == candidate;
            candidate = near;
            slowTime = same && slow ? slowTime + Time.deltaTime : 0f;
            nearTime = same ? nearTime + Time.deltaTime : 0f;
            if (near < 0 || near == target) return;
            bool free = target < 0 || !Over(target, last);
            if (free ? slowTime >= 0.08f || nearTime >= 0.25f : nearTime >= 0.4f) target = near;
        }

        /// <summary>Bir süre tüy açılmazsa kalan parçalardan birinde parıltı yanıp söner.</summary>
        void ShowHint()
        {
            idleTime += Time.deltaTime;
            int next = progress == null ? -1 : System.Array.FindIndex(progress, p => p < 1f);
            float show = next < 0 ? 0f : Mathf.Clamp01((idleTime - 1.5f) * 2f);
            hint.color = new Color(1f, 1f, 1f, show * (0.65f + 0.35f * Mathf.Sin(Time.time * 5f)));
            if (next < 0) return;
            hint.rectTransform.anchoredPosition = Focus(next);
            hint.rectTransform.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(Time.time * 5f));
        }

        void Comb(Vector2 tip)
        {
            Vector2 move = touching ? tip - last : Vector2.zero;
            if (!touching) lastFrame = tip;
            touching = true;
            last = tip;

            // İleri geri hareket tarama demektir: seçim için beklemeye gerek yok
            if (move.sqrMagnitude > 9f)
            {
                if (target < 0 && Vector2.Dot(move, lastMove) < 0f) target = Nearest(tip);
                lastMove = move;
            }

            int near = target;
            if (near < 0 || !Over(near, tip)) return;
            int before = (int)(progress[near] * 3f);
            progress[near] = Mathf.Min(1f, progress[near] + Mathf.Min(move.magnitude, 80f) / combDistance);
            if (move.sqrMagnitude > 0f) idleTime = 0f;
            if ((int)(progress[near] * 3f) > before) Sfx.Play(Sound.Click);
            pieces[near].color = new Color(1f, 1f, 1f, 1f - 0.65f * progress[near]);
            if (!IsCombed(near)) return;
            combed++;
            Release();
            Stage.StartCoroutine(FadeOut(pieces[near]));
            Stage.Good(Focus(near), 7);
            Stage.topTray.SendHome();
        }

        static IEnumerator FadeOut(Image piece)
        {
            float from = piece.color.a;
            for (float t = 0; t < 0.35f; t += Time.deltaTime)
            {
                piece.color = new Color(1f, 1f, 1f, from * (1f - t / 0.35f));
                yield return null;
            }
            piece.gameObject.SetActive(false);
        }
    }
}