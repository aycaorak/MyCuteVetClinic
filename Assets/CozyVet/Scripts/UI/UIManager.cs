using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CozyVet
{
    /// <summary>Üst HUD, alt butonlar, pencereler, konuşma balonları ve ekran geçişleri.</summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Üst HUD")]
        public Text dayText;
        public Text levelText;
        public Image levelFill;
        public Text goalText;
        public Image goalFill;
        public Text goalPercent;
        public Text pawsText;
        public RectTransform pawsPlate;
        public Button settingsButton;

        [Header("Lobi butonları")]
        public Button nextButton;
        public Sprite nextOn, nextOff;
        [Tooltip("Klinik düzenlenirken gizlenen gündüz butonları")]
        public GameObject dayGroup;
        [Tooltip("Tedavi Rehberi: gündüz de klinik düzenlenirken de açılır")]
        public Button bookButton;

        [Header("Bilgi penceresi")]
        public GameObject infoWindow;
        public Text infoTitle;
        public Text infoBody;
        public Button infoButton;
        public Text infoButtonText;

        [Header("Tedavi Rehberi (araç satın alma)")]
        public GameObject guideWindow;
        public Button guideClose;
        public ToolShopCard[] guideCards;
        [Tooltip("Alınabilecek yeni araç varsa Rehber butonunda parlar")]
        public GameObject guideAlert;

        [Header("Ayarlar penceresi")]
        public GameObject settingsWindow;
        public Button settingsClose;
        public Button soundButton;
        public Text soundText;
        public Button navButton;
        public Text navText;
        public Button resetButton;
        public Text resetText;
        public NavDebugView navDebug;

        [Header("Efektler")]
        public RectTransform effects;
        public Sprite[] burstSprites;
        public RectTransform sayBubble;
        public Text sayText;
        public RectTransform floatTemplate;
        public RectTransform toast;
        public Text toastText;
        public CanvasGroup toastGroup;
        public CanvasGroup fader;

        ClinicManager clinic;
        Action infoAction;
        Coroutine sayRoutine, toastRoutine;
        int shownPaws;
        bool resetArmed;

        public bool InfoOpen => infoWindow.activeSelf;

        public void Init(ClinicManager manager)
        {
            clinic = manager;
            shownPaws = clinic.Save.paws;
            pawsText.text = shownPaws.ToString("N0");

            OnClick(nextButton, clinic.CallNextPatient);
            OnClick(settingsButton, OpenSettings);
            OnClick(settingsClose, () => settingsWindow.SetActive(false));
            OnClick(bookButton, ShowGuide);
            OnClick(guideClose, () => guideWindow.SetActive(false));
            OnClick(infoButton, CloseInfo);
            OnClick(soundButton, ToggleSound);
            OnClick(navButton, () => { navDebug.SetVisible(!navDebug.Visible); RefreshSettings(); });
            OnClick(resetButton, ResetPressed);

            for (int i = 0; i < guideCards.Length; i++)
            {
                ToolShopCard card = guideCards[i];
                card.Set(clinic.tools[i]);
                OnClick(card.button, () => { if (clinic.BuyTool(card.Tool)) RefreshGuide(); });
            }

        }

        static void OnClick(Button button, Action action) =>
            button.onClick.AddListener(() => { Sfx.Play(Sound.Click); action(); });

        // ------------------------------------------------------------------ HUD

        /// <summary>true: hastalı gün, false: gün sonu klinik düzenleme.</summary>
        public void SetDayMode(bool day) => dayGroup.SetActive(day);

        public void Refresh(bool canCall)
        {
            dayText.text = $"GÜN {clinic.Save.day}";
            levelText.text = $"Seviye {clinic.Level}";
            levelFill.fillAmount = (clinic.Save.totalTreated % 4) / 4f;

            float ratio = Mathf.Clamp01((float)clinic.TreatedToday / clinic.Goal);
            goalText.text = $"HEDEF: {clinic.TreatedToday}/{clinic.Goal} HASTA";
            goalFill.fillAmount = ratio;
            goalPercent.text = $"%{Mathf.RoundToInt(ratio * 100f)}";

            guideAlert.SetActive(Array.Exists(clinic.tools, clinic.CanBuy));
            SetButton(nextButton, canCall, nextOn, nextOff);
        }

        static void SetButton(Button button, bool on, Sprite active, Sprite inactive)
        {
            button.interactable = on;
            button.image.sprite = on ? active : inactive;
        }

        void Update()
        {
            if (clinic == null) return;
            // Çağrılacak hasta varken kapıdaki buton hafifçe nefes alır
            nextButton.transform.localScale = Vector3.one * (nextButton.interactable ? 1f + 0.035f * Mathf.Sin(Time.time * 4f) : 1f);
            if (shownPaws == clinic.Save.paws) return;
            int step = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(clinic.Save.paws - shownPaws) * 0.12f));
            shownPaws = (int)Mathf.MoveTowards(shownPaws, clinic.Save.paws, step);
            pawsText.text = shownPaws.ToString("N0");
        }

        // ------------------------------------------------------------------ Pencereler

        public void ShowInfo(string title, string body, string button, Action onClose)
        {
            CloseWindows();
            infoTitle.text = title;
            infoBody.text = body;
            infoButtonText.text = button;
            infoAction = onClose;
            infoWindow.SetActive(true);
            StartCoroutine(UIFx.Pop((RectTransform)infoWindow.transform.GetChild(0)));
        }

        void CloseInfo()
        {
            infoWindow.SetActive(false);
            Action action = infoAction;
            infoAction = null;
            action?.Invoke();
        }

        public void CloseWindows()
        {
            infoWindow.SetActive(false);
            settingsWindow.SetActive(false);
            guideWindow.SetActive(false);
            toast.gameObject.SetActive(false);
        }

        void OpenSettings()
        {
            CloseWindows();
            resetArmed = false;
            RefreshSettings();
            settingsWindow.SetActive(true);
            StartCoroutine(UIFx.Pop((RectTransform)settingsWindow.transform.GetChild(0)));
        }

        void RefreshSettings()
        {
            soundText.text = Sfx.Enabled ? "Ses: Açık" : "Ses: Kapalı";
            navText.text = navDebug.Visible ? "AI rotalarını gizle" : "AI rotalarını göster";
            resetText.text = resetArmed ? "Emin misin? Tekrar bas" : "Oyunu sıfırla";
        }

        void ToggleSound()
        {
            Sfx.Enabled = clinic.Save.sound = !Sfx.Enabled;
            clinic.Save.Save();
            RefreshSettings();
        }

        void ResetPressed()
        {
            if (resetArmed) clinic.ResetGame();
            resetArmed = true;
            RefreshSettings();
        }

        /// <summary>Tedavi Rehberi: tedavilerin nasıl yapıldığı ve yeni araçları satın alma.</summary>
        public void ShowGuide()
        {
            CloseWindows();
            clinic.room.Deselect(); // düzenleme sırasında açıldıysa mini menü kapanır
            RefreshGuide();
            guideWindow.SetActive(true);
            StartCoroutine(UIFx.Pop((RectTransform)guideWindow.transform.GetChild(0)));
        }

        void RefreshGuide()
        {
            foreach (ToolShopCard card in guideCards) card.Refresh(clinic);
        }

        // ------------------------------------------------------------------ Efektler

        /// <summary>Dünya konumu, ekran merkezine göre kanvas konumuna (1 birim = 100 px).</summary>
        public static Vector2 WorldToCanvas(Vector2 world) => world * 100f;

        public void Say(Vector2 world, string text, float seconds)
        {
            if (sayRoutine != null) StopCoroutine(sayRoutine);
            sayRoutine = StartCoroutine(SayRoutine(world, text, seconds));
        }

        IEnumerator SayRoutine(Vector2 world, string text, float seconds)
        {
            sayText.text = text;
            sayBubble.anchoredPosition = WorldToCanvas(world);
            yield return UIFx.Pop(sayBubble);
            yield return new WaitForSeconds(seconds);
            sayBubble.gameObject.SetActive(false);
        }

        public void Toast(string text, float seconds = 2.2f)
        {
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine(text, seconds));
        }

        IEnumerator ToastRoutine(string text, float seconds)
        {
            toastText.text = text;
            toastGroup.alpha = 1f;
            yield return UIFx.Pop(toast);
            yield return new WaitForSeconds(seconds);
            yield return UIFx.Fade(toastGroup, 0f, 0.3f);
            toast.gameObject.SetActive(false);
        }

        /// <summary>"+150" yazısı yükselir ve Pati Puanı sayacına uçar.</summary>
        public void FloatReward(Vector2 world, int amount)
        {
            Sfx.Play(Sound.Coin);
            StartCoroutine(FloatRoutine(WorldToCanvas(world), amount));
        }

        IEnumerator FloatRoutine(Vector2 from, int amount)
        {
            RectTransform item = Instantiate(floatTemplate, floatTemplate.parent);
            item.GetComponentInChildren<Text>().text = "+" + amount;
            item.anchoredPosition = from;
            yield return UIFx.Pop(item);
            yield return new WaitForSeconds(0.7f);
            Vector3 start = item.position;
            for (float t = 0; t < 0.5f; t += Time.deltaTime)
            {
                float k = t / 0.5f;
                item.position = Vector3.Lerp(start, pawsPlate.position, k * k);
                item.localScale = Vector3.one * Mathf.Lerp(1f, 0.4f, k);
                yield return null;
            }
            Destroy(item.gameObject);
            yield return UIFx.Pulse(pawsPlate, 1.12f, 0.3f);
        }

        /// <summary>Kalp, nota ve yıldız patlaması (UI dünya konumunda).</summary>
        public void Burst(Vector3 uiPosition, int count) => BurstAt(effects.InverseTransformPoint(uiPosition), count);

        public void BurstAt(Vector2 canvasPosition, int count)
        {
            for (int i = 0; i < count; i++) StartCoroutine(Particle(canvasPosition, i, count));
        }

        IEnumerator Particle(Vector2 origin, int index, int count)
        {
            var go = new GameObject("Efekt", typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(effects, false);
            var image = go.GetComponent<Image>();
            image.sprite = burstSprites[index % burstSprites.Length];
            image.raycastTarget = false;
            image.preserveAspect = true;
            rect.sizeDelta = Vector2.one * UnityEngine.Random.Range(34f, 58f);

            float angle = (index + UnityEngine.Random.value) / count * Mathf.PI * 2f;
            Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * UnityEngine.Random.Range(180f, 330f) + Vector2.up * 160f;
            Vector2 position = origin;
            const float life = 1.1f;
            for (float t = 0; t < life; t += Time.deltaTime)
            {
                velocity += Vector2.down * 380f * Time.deltaTime;
                position += velocity * Time.deltaTime;
                rect.anchoredPosition = position;
                image.color = new Color(1, 1, 1, Mathf.Clamp01((life - t) * 3f));
                yield return null;
            }
            Destroy(go);
        }

        public void FadeIn() => StartCoroutine(FadeInRoutine());

        IEnumerator FadeInRoutine()
        {
            yield return UIFx.Fade(fader, 0f, 0.4f);
            fader.blocksRaycasts = false;
        }

        /// <summary>Yumuşak geçiş: ekran kararır, işlem yapılır, ekran açılır.</summary>
        public Coroutine FadeThrough(Action middle) => StartCoroutine(FadeThroughRoutine(middle));

        IEnumerator FadeThroughRoutine(Action middle)
        {
            fader.blocksRaycasts = true;
            yield return UIFx.Fade(fader, 1f, 0.35f);
            middle();
            yield return new WaitForSeconds(0.1f);
            yield return FadeInRoutine();
        }
    }
}
