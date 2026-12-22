using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CozyVet
{
    /// <summary>Röntgen &amp; Alçı: röntgende kırığı bul, alçıyı karıştır, kanada dök.</summary>
    public class FractureGame : MiniGame
    {
        [Header("Tepsiler ve aletler")]
        public Sprite xrayTray, emptyTray, plasterTray;
        public Sprite xrayDevice;

        [Header("Çerçeve görselleri")]
        public Sprite wing, wingXray, wingPouring, wingBandaged;
        [Tooltip("Kırığın yeri. Oyuncuya ipucu verilmez.")]
        public Vector2 fractureSpot;
        public float fractureRadius = 45f;

        [Header("Alçı malzemeleri")]
        public TouchItem powder;
        public TouchItem bowl;
        public TouchItem spoon;
        public Image powderPouring;
        public Image stirring;
        public Sprite bowlEmpty, bowlPowder, bowlMixed;

        const int Steps = 6;

        protected override IEnumerator Run()
        {
            Stage.SetScene(wing);
            Stage.SetTrays(xrayTray, plasterTray);
            bowl.Show(bowlEmpty);
            foreach (TouchItem item in new[] { powder, bowl, spoon })
            {
                item.ResetItem();
                item.gameObject.SetActive(false);
            }
            powderPouring.gameObject.SetActive(false);
            stirring.gameObject.SetActive(false);

            // 1) Röntgen cihazı
            bool placed = false;
            Stage.Guide(1, Steps, "Röntgen cihazını kanadın üzerine sürükle.");
            Stage.topTray.ListenDrag(xrayDevice, 1f, Vector2.zero, emptyTray, false, null, p => placed = Stage.InFrame(p));
            yield return new WaitUntil(() => placed);
            Stage.topTray.Off();
            Stage.topTray.ghost.gameObject.SetActive(false); // cihaz artık sahne görselinin içinde
            Sfx.Play(Sound.Good);
            yield return Stage.CrossFade(wingXray);

            // 2) Kırığı bul
            bool found = false;
            Stage.Guide(2, Steps, "Kırık nerede? Bulduğun yere dokun.");
            Stage.frameTap.ListenTap(p =>
            {
                if (Vector2.Distance(p, fractureSpot) < fractureRadius) found = true;
                else if (!found) Stage.Missed(p, "Burada değil...");
            });
            yield return new WaitUntil(() => found);
            Stage.frameTap.Off();
            yield return Stage.Found(fractureSpot, "Kırık bulundu!");
            Stage.topTray.PutBack();
            yield return Stage.CrossFade(wing);

            // 3) Alçı malzemelerini çıkar
            bool tapped = false;
            Stage.Guide(3, Steps, "Tepsideki alçı malzemelerine dokun.");
            Stage.bottomTray.ListenTap(_ => tapped = true);
            yield return new WaitUntil(() => tapped);
            Stage.bottomTray.Off();
            Sfx.Play(Sound.Click);
            foreach (TouchItem item in new[] { powder, bowl, spoon })
            {
                yield return UIFx.Pop((RectTransform)item.transform, 0.18f);
            }

            // 4) Tozu dök (önce kaşığa dokunulursa küçük bir uyarı)
            tapped = false;
            Stage.Guide(4, Steps, "Alçı tozuna dokun, kaseye dökülsün.");
            powder.ListenTap(_ => tapped = true);
            var spoonRect = (RectTransform)spoon.transform;
            Vector2 spoonHome = spoonRect.anchoredPosition;
            spoon.pulses = false;
            spoon.ListenTap(_ => Stage.Oops(spoonRect, spoonHome));
            yield return new WaitUntil(() => tapped);
            powder.Off();
            spoon.Off();
            yield return Action(powder, powderPouring, bowlPowder);

            // 5) Karıştır
            tapped = false;
            Stage.Guide(5, Steps, "Kaşığa dokun, alçıyı karıştır.");
            spoon.pulses = true;
            spoon.ListenTap(_ => tapped = true);
            yield return new WaitUntil(() => tapped);
            spoon.Off();
            spoonRect.anchoredPosition = spoonHome;
            yield return Action(spoon, stirring, bowlMixed);

            // 6) Alçıyı kanada dök
            placed = false;
            Stage.Guide(6, Steps, "Kaseyi kanadın üzerine sürükle.");
            bowl.ListenDrag(bowlMixed, 1f, Vector2.zero, null, true, null, p => placed = Stage.InFrame(p) && p.y > -170f);
            yield return new WaitUntil(() => placed);
            bowl.Off();
            bowl.ghost.gameObject.SetActive(false);
            Sfx.Play(Sound.Good);
            yield return Stage.CrossFade(wingPouring, 0.25f);
            yield return new WaitForSeconds(1.1f);
            powder.gameObject.SetActive(false);
            spoon.gameObject.SetActive(false);
            bowl.gameObject.SetActive(false);
            yield return Stage.CrossFade(wingBandaged, 0.6f);
            Stage.Good(fractureSpot, 12);
            yield return Stage.HappyBounce();
        }

        /// <summary>Malzeme ile kaseyi gizleyip dökme/karıştırma görselini oynatır, sonra kaseyi yeni haliyle geri koyar.</summary>
        IEnumerator Action(TouchItem item, Image animated, Sprite bowlAfter)
        {
            RectTransform rect = animated.rectTransform;
            Vector2 home = rect.anchoredPosition;
            item.gameObject.SetActive(false);
            bowl.gameObject.SetActive(false);
            animated.gameObject.SetActive(true);
            Sfx.Play(Sound.Good);
            for (float t = 0; t < 1.5f; t += Time.deltaTime)
            {
                rect.anchoredPosition = home + new Vector2(Mathf.Sin(t * 14f) * 5f, Mathf.Cos(t * 14f) * 2f);
                yield return null;
            }
            rect.anchoredPosition = home;
            animated.gameObject.SetActive(false);
            bowl.Show(bowlAfter);
            item.gameObject.SetActive(true);
            bowl.gameObject.SetActive(true);
        }
    }
}