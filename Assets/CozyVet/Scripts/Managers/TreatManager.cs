using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CozyVet
{
    /// <summary>Kasadaki ödül mekaniği: bankodan hayvana kurabiye uzatılır, bonus Pati Puanı kazanılır.</summary>
    public class TreatManager : MonoBehaviour
    {
        public ClinicManager clinic;
        public UIManager ui;
        public Button treatButton;
        public RectTransform cookie;

        public bool IsOffering => treatButton.gameObject.activeSelf;

        PatientAgent patient;
        int bonus;
        Coroutine pulse;

        void Awake()
        {
            treatButton.onClick.AddListener(GiveTreat);
            treatButton.gameObject.SetActive(false);
            cookie.gameObject.SetActive(false);
        }

        public void Offer(PatientAgent p, int bonusPaws)
        {
            patient = p;
            bonus = bonusPaws;
            treatButton.gameObject.SetActive(true);
            ui.Say(p.Body.Position + new Vector2(-2.5f, 2.3f), "Çok teşekkür ederiz!", 2.5f);
            pulse = StartCoroutine(PulseForever());
        }

        IEnumerator PulseForever()
        {
            while (true) yield return UIFx.Pulse(treatButton.transform, 1.08f, 0.9f);
        }

        public void GiveTreat()
        {
            if (!IsOffering) return;
            StopCoroutine(pulse);
            treatButton.gameObject.SetActive(false);
            StartCoroutine(GiveRoutine());
        }

        IEnumerator GiveRoutine()
        {
            Sfx.Play(Sound.Click);
            AgentBody pet = patient.Pet.Body;
            Vector2 from = treatButton.GetComponent<RectTransform>().anchoredPosition;
            Vector2 to = UIManager.WorldToCanvas(pet.Position + new Vector2(0f, 0.6f));

            cookie.gameObject.SetActive(true);
            const float duration = 0.6f;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                cookie.anchoredPosition = Vector2.Lerp(from, to, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 130f;
                cookie.localRotation = Quaternion.Euler(0, 0, k * 360f);
                cookie.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, k);
                yield return null;
            }
            cookie.gameObject.SetActive(false);

            Sfx.Play(Sound.Coin);
            clinic.AddPaws(bonus);
            ui.FloatReward(pet.Position + new Vector2(1.75f, 0.75f), bonus);
            ui.BurstAt(to, 12);
            ui.Say(pet.Position + new Vector2(1f, 2.1f), pet.Data.happyWord, 2f);
            pet.Excite(1.6f);
            patient.ReceiveTreat();
        }
    }
}
