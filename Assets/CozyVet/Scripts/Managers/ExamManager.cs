using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CozyVet
{
    /// <summary>
    /// Muayene odası: sahibin ipucuna göre doğru aracı hayvana sürükle.
    /// Doğru araç, o tedavinin mini oyununu (MiniGameStage) açar.
    /// </summary>
    public class ExamManager : MonoBehaviour
    {
        [Header("Sahne")]
        public GameObject root;
        public Image ownerImage;
        public Image petImage;
        public RectTransform dropZone;
        public ToolCard[] tools;

        [Header("Diyalog ve geri bildirim")]
        public Text dialogue;
        public RectTransform bubble;
        public RectTransform correctBanner;
        public RectTransform wrongBanner;
        public Image questionMark;
        public Button retryButton;

        [Header("İlerleme")]
        public Text progressText;
        public Image progressFill;
        public Button backButton;

        public ClinicManager clinic;
        public MiniGameStage stage;
        public UIManager ui;

        public TreatmentState State { get; private set; }
        public TreatmentCase Case { get; private set; }
        public bool IsOpen => root.activeSelf;

        static readonly Color SlotIdle = new Color(1f, 1f, 1f, 0f);
        static readonly Color SlotGood = new Color(0.55f, 0.95f, 0.45f, 0.75f);
        static readonly Color SlotBad = new Color(1f, 0.45f, 0.42f, 0.75f);

        Species species;
        Action onFinished;
        CharacterData petData;
        Coroutine feedback;
        Vector2 petHome;

        void Awake()
        {
            petHome = petImage.rectTransform.anchoredPosition;
            backButton.onClick.AddListener(Leave);
            retryButton.onClick.AddListener(Retry);
            foreach (ToolCard card in tools) card.Init(this);
        }

        public void Open(PatientAgent patient, Action finished)
        {
            onFinished = finished;
            Case = patient.Case;
            species = patient.Pet.Body.Data.species;
            petData = patient.Pet.Body.Data;
            State = TreatmentState.Waiting;
            SetBig(ownerImage, patient.Body.Data.big, 520f / 269f);
            SetBig(petImage, patient.Pet.Body.Data.big, 300f / 164f);
            petImage.rectTransform.anchoredPosition = petHome;
            HideFeedback();
            foreach (ToolCard card in tools) card.SetHighlight(SlotIdle);
            RefreshTools();
            root.SetActive(true);
            Say(Case.ownerHint);
            SetProgress(false);
        }

        public void Close()
        {
            stage.Close();
            root.SetActive(false);
        }

        /// <summary>Araçların kilitli / soluk / açık görünümünü tazeler (satın alma sonrası da çağrılır).</summary>
        public void RefreshTools()
        {
            foreach (ToolCard card in tools)
                card.SetState(clinic.Tool(card.tool), clinic.Owns(card.tool), clinic.UsedFor(card.tool, species));
        }

        public void ShowLocked() => ui.ShowGuide();

        // Büyük görseller, sayfadaki orijinalin 2,4 katı; hepsini aynı oranla gösterip boy farkını korur.
        static void SetBig(Image image, Sprite sprite, float scale)
        {
            image.sprite = sprite;
            image.rectTransform.sizeDelta = sprite.rect.size / 2.4f * scale;
        }

        /// <summary>Araç hayvanın üzerine bırakılınca ToolCard çağırır.</summary>
        public void ApplyTool(ToolType tool)
        {
            if (State != TreatmentState.Waiting) return;
            if (!clinic.Owns(tool)) { ShowLocked(); return; }
            if (!clinic.UsedFor(tool, species))
            {
                ui.Toast($"{clinic.Tool(tool).displayName} bu hayvanda kullanılmıyor.");
                return;
            }
            if (feedback != null) StopCoroutine(feedback);
            feedback = StartCoroutine(Case.tool == tool ? CorrectRoutine(tool) : WrongRoutine(tool));
        }

        IEnumerator CorrectRoutine(ToolType tool)
        {
            State = TreatmentState.Applying;
            Sfx.Play(Sound.Good);
            CardOf(tool).SetHighlight(SlotGood);

            MiniGame game = stage.Find(tool);
            if (game != null)
            {
                Coroutine playing = null;
                yield return ui.FadeThrough(() => playing = StartCoroutine(stage.Play(game, petData, clinic.Level)));
                yield return playing;
                yield return ui.FadeThrough(stage.Close);
            }

            Sfx.Play(Sound.Success);
            Say(Case.successText);
            SetProgress(true);
            StartCoroutine(UIFx.Pop(correctBanner));
            ui.Burst(petImage.rectTransform.position, 18);
            yield return UIFx.Bounce(petImage.rectTransform, petHome, 4, 28f);
            yield return new WaitForSeconds(0.5f);

            correctBanner.gameObject.SetActive(false);
            State = TreatmentState.Done;
            backButton.interactable = true;
            while (State == TreatmentState.Done) yield return UIFx.Pulse(backButton.transform, 1.08f, 0.9f);
        }

        IEnumerator WrongRoutine(ToolType tool)
        {
            State = TreatmentState.Wrong;
            Sfx.Play(Sound.Bad);
            CardOf(tool).SetHighlight(SlotBad);
            Say(Case.wrongText);
            StartCoroutine(UIFx.Pop(wrongBanner));
            questionMark.gameObject.SetActive(true);
            retryButton.gameObject.SetActive(true);
            yield return UIFx.Shake(petImage.rectTransform, petHome);
            yield return new WaitForSeconds(3f);
            Retry(); // Oyuncu basmasa da devam eder: cozy oyun, ceza yok.
        }

        void Retry()
        {
            if (State != TreatmentState.Wrong) return;
            if (feedback != null) StopCoroutine(feedback);
            petImage.rectTransform.anchoredPosition = petHome;
            HideFeedback();
            foreach (ToolCard card in tools) card.SetHighlight(SlotIdle);
            Say(Case.ownerHint);
            State = TreatmentState.Waiting;
        }

        void Leave()
        {
            if (State != TreatmentState.Done) return;
            State = TreatmentState.Waiting;
            backButton.interactable = false;
            Sfx.Play(Sound.Click);
            onFinished();
        }

        void HideFeedback()
        {
            correctBanner.gameObject.SetActive(false);
            wrongBanner.gameObject.SetActive(false);
            questionMark.gameObject.SetActive(false);
            retryButton.gameObject.SetActive(false);
            backButton.interactable = false;
            backButton.transform.localScale = Vector3.one;
        }

        void Say(string text)
        {
            dialogue.text = text;
            StartCoroutine(UIFx.Pop(bubble));
        }

        void SetProgress(bool done)
        {
            progressText.text = done ? "Tedavi: 1/1" : "Tedavi: 0/1";
            progressFill.fillAmount = done ? 1f : 0f;
        }

        ToolCard CardOf(ToolType tool) => Array.Find(tools, t => t.tool == tool);
    }
}
