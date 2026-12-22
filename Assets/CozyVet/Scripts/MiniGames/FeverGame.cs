using System.Collections;
using UnityEngine;

namespace CozyVet
{
    /// <summary>Ateş &amp; Şurup: ateş ölçeri yerleştir, doğru anda dokun, şurubu hazırlayıp kaşıkla içir.</summary>
    public class FeverGame : MiniGame
    {
        [Header("Tepsiler ve aletler")]
        public Sprite thermometerTray, emptyTray;
        public Sprite syrupClosed, syrupOpen, syrupPouring, syrupFull, syrupNoSpoon;
        public Sprite thermometer, spoon;
        public Vector2 thermometerTip, spoonTip;

        [Header("Zamanlama barı")]
        public RectTransform bar;
        public RectTransform marker;
        [Tooltip("İbrenin merkezden en fazla uzaklığı ve yeşil bölgenin yarı genişliği")]
        public float travel = 205f;
        public float greenHalf = 89f;
        public float mouthRadius = 110f;

        const int Steps = 4;

        /// <summary>İbre şu an yeşil bölgede mi?</summary>
        public bool InGreen => Mathf.Abs(marker.anchoredPosition.x) <= greenHalf;

        protected override IEnumerator Run()
        {
            Stage.SetScene(Pet.feverScene);
            Stage.SetTrays(thermometerTray, syrupClosed);
            bar.gameObject.SetActive(false);

            // 1) Ateş ölçeri hayvana götür
            bool placed = false;
            Stage.Guide(1, Steps, "Ateş ölçeri hayvana sürükle.");
            Stage.topTray.ListenDrag(thermometer, 1f, thermometerTip, emptyTray, false, null, tip => placed = Stage.InFrame(tip));
            yield return new WaitUntil(() => placed);
            Stage.topTray.Off();
            Stage.topTray.SnapTip(Pet.thermometerSpot);
            Sfx.Play(Sound.Click);

            // 2) Doğru anda dokun
            yield return Measure();
            Stage.topTray.FlyHome();

            // 3) Şurup: ilk dokunuş kapağı açar, ikincisi kaşığa döker
            int taps = 0;
            Stage.Guide(3, Steps, "Şurup şişesine dokun, kapağını aç.");
            Stage.bottomTray.ListenTap(_ => taps++);
            yield return new WaitUntil(() => taps >= 1);
            Sfx.Play(Sound.Click);
            Stage.bottomTray.Show(syrupOpen);
            Stage.Guide(3, Steps, "Bir daha dokun, şurubu kaşığa dök.");
            yield return new WaitUntil(() => taps >= 2);
            Stage.bottomTray.Off();
            Stage.bottomTray.Show(syrupPouring);
            Sfx.Play(Sound.Good);
            yield return new WaitForSeconds(1.3f);
            Stage.bottomTray.Show(syrupFull);

            // 4) Kaşığı ağzına götür
            bool fed = false;
            Stage.Guide(4, Steps, "Kaşığı ağzına götür.");
            Stage.bottomTray.ListenDrag(spoon, 1f, spoonTip, syrupNoSpoon, false, null,
                tip => fed = Vector2.Distance(tip, Pet.mouthSpot) < mouthRadius);
            yield return new WaitUntil(() => fed);
            Stage.bottomTray.Off();
            Stage.bottomTray.SnapTip(Pet.mouthSpot);
            yield return new WaitForSeconds(0.7f);
            Stage.bottomTray.PutBack();
            Stage.bottomTray.Show(syrupClosed);
            Stage.Good(Pet.mouthSpot);
            yield return Stage.HappyBounce();
        }

        IEnumerator Measure()
        {
            bool tapped = false;
            float phase = -Mathf.PI / 2f; // soldan başlar
            float speed = Mathf.Min(3f, 1.8f + 0.12f * Level); // seviye arttıkça biraz hızlanır
            Vector2 barHome = bar.anchoredPosition;
            marker.anchoredPosition = new Vector2(-travel, 0f);
            Stage.Guide(2, Steps, "Kemik yeşile gelince dokun!");
            Stage.StartCoroutine(UIFx.Pop(bar));
            yield return new WaitForSeconds(0.4f);
            Stage.frameTap.ListenTap(_ => tapped = true);
            while (true)
            {
                // Önce dokunuşu değerlendir: oyuncunun ekranda gördüğü konum geçerli olsun
                if (tapped)
                {
                    tapped = false;
                    if (InGreen) break;
                    Stage.Guide(2, Steps, "Az kaldı! Yeşili bekle ve tekrar dokun.");
                    Sfx.Play(Sound.Bad);
                    yield return UIFx.Shake(bar, barHome);
                    tapped = false;
                }
                yield return null;
                phase += Time.deltaTime * speed;
                if (!tapped) marker.anchoredPosition = new Vector2(Mathf.Sin(phase) * travel, 0f);
            }
            Stage.frameTap.Off();
            Stage.Guide(2, Steps, "Harika, ateşi ölçüldü!");
            Stage.Good(barHome + marker.anchoredPosition);
            yield return new WaitForSeconds(0.8f);
            bar.gameObject.SetActive(false);
        }
    }
}