using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CozyVet
{
    /// <summary>Oyunun beyni: gün sayacı, Pati Puanı, günlük hedef, hasta sırası ve gün sonu döngüsü.</summary>
    public class ClinicManager : MonoBehaviour
    {
        [Header("Yöneticiler")]
        public SeatManager seats;
        public ExamManager exam;
        public TreatManager treats;
        public DecorManager decor;
        public RoomManager room;
        public UIManager ui;
        public ClinicDoor door;

        [Header("NavMesh hedef noktaları")]
        public Transform entrance;
        public Transform examDoor;
        public Transform counter;
        public Transform counterPet;

        [Header("Hastalar")]
        public PatientAgent ownerPrefab;
        public PetFollower petPrefab;
        public CharacterData[] owners;
        public CharacterData[] pets;
        public TreatmentCase[] cases;
        public ToolData[] tools;

        [Header("Denge")]
        public int baseGoal = 4;
        public int maxGoal = 6;
        public int treatmentReward = 150;
        public int treatBonus = 50;
        public Vector2 spawnInterval = new Vector2(4f, 8f);

        public SaveData Save { get; private set; }
        public int TreatedToday { get; private set; }
        public int Goal => Mathf.Min(maxGoal, baseGoal + (Save.day - 1) / 2);
        public int Level => 1 + Save.totalTreated / 4;
        public bool GoalReached => TreatedToday >= Goal;

        /// <summary>Muayenede ya da kasada işlemi süren hasta.</summary>
        public PatientAgent Active { get; private set; }
        public IReadOnlyList<PatientAgent> Waiting => waiting;
        public IReadOnlyList<PatientAgent> Present => present;

        readonly List<PatientAgent> waiting = new List<PatientAgent>(); // koltukta, geliş sırasıyla
        readonly List<PatientAgent> present = new List<PatientAgent>(); // klinikteki herkes
        int earnedToday;
        int lastCase = -1;
        bool dayRunning, startingDay;
        Coroutine spawner;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Save = SaveData.Load();
            Sfx.Enabled = Save.sound;
        }

        IEnumerator Start()
        {
            ui.Init(this);
            room.ApplySaved();
            yield return decor.RestoreSaved();
            yield return room.UpdateNavigation();
            if (Save.dayOver) OpenRoom(); // oyun düzenleme sırasında kapatılmıştı
            else StartDay();
            ui.FadeIn();
        }

        // ------------------------------------------------------------------ Gün döngüsü

        void StartDay()
        {
            TreatedToday = 0;
            earnedToday = 0;
            dayRunning = true;
            ui.SetDayMode(true);
            spawner = StartCoroutine(SpawnPatients());
            RefreshUI();
            ui.Toast($"Gün {Save.day} başladı! Hedef: {Goal} hasta");
        }

        /// <summary>Hedef tamamlanınca son çiftin çıkmasını kısa süre bekler, sonra gün kendiliğinden biter.</summary>
        IEnumerator FinishDay()
        {
            for (float t = 0; t < 9f && present.Count > 0; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.4f);
            EndDay();
        }

        /// <summary>Günü bitirir, özeti gösterir; ardından klinik düzenleme açılır.</summary>
        public void EndDay()
        {
            if (!dayRunning) return;
            dayRunning = false;
            Save.dayOver = true;
            Save.Save();
            StopCoroutine(spawner);
            decor.CancelPlacement();
            Sfx.Play(Sound.Success);
            ui.ShowInfo($"Gün {Save.day} bitti!",
                $"Tedavi edilen hasta: {TreatedToday}\nKazanılan Pati Puanı: {earnedToday}\nKlinik seviyesi: {Level}\nŞimdi kliniğini güzelleştirme zamanı!",
                "KLİNİĞİ DÜZENLE", OpenRoom);
        }

        void OpenRoom()
        {
            ClearPatients();
            RefreshUI();
            ui.SetDayMode(false);
            room.Open();
        }

        /// <summary>"GÜNÜ BAŞLAT" butonu.</summary>
        public void StartNextDay()
        {
            if (dayRunning || !room.IsOpen || startingDay) return;
            startingDay = true;
            ui.CloseWindows();
            ui.FadeThrough(NextDay);
        }

        void NextDay()
        {
            startingDay = false;
            room.Close();
            StartCoroutine(room.UpdateNavigation());
            Save.day++;
            Save.dayOver = false;
            Save.Save();
            StartDay();
        }

        void ClearPatients()
        {
            foreach (PatientAgent p in present)
            {
                Destroy(p.Pet.gameObject);
                Destroy(p.gameObject);
            }
            present.Clear();
            waiting.Clear();
            seats.ReleaseAll();
            door.ResetDoor();
        }

        public void ResetGame()
        {
            SaveData.Clear();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // ------------------------------------------------------------------ Hasta akışı

        IEnumerator SpawnPatients()
        {
            yield return new WaitForSeconds(1.2f);
            int spawned = 0;
            while (spawned < Goal) // hedef kadar hasta: hepsi iyileşince gün biter
            {
                if (seats.TryReserve(out Seat seat))
                {
                    Spawn(seat);
                    spawned++;
                    yield return new WaitForSeconds(UnityEngine.Random.Range(spawnInterval.x, spawnInterval.y));
                }
                else yield return new WaitForSeconds(0.5f);
            }
        }

        void Spawn(Seat seat)
        {
            CharacterData petData = PickAbsent(Array.FindAll(pets, p => Level >= p.unlockLevel));
            CharacterData ownerData = PickAbsent(owners);
            PatientAgent patient = Instantiate(ownerPrefab);
            PetFollower pet = Instantiate(petPrefab);
            present.Add(patient);
            patient.Begin(this, pet, ownerData, petData, PickCase(petData.species), seat);
        }

        /// <summary>Klinikte zaten bulunmayan bir karakter seçer; hepsi içerideyse rastgele birini.</summary>
        CharacterData PickAbsent(CharacterData[] list)
        {
            var absent = new List<CharacterData>(list);
            foreach (PatientAgent p in present)
            {
                absent.Remove(p.Body.Data);
                absent.Remove(p.Pet.Body.Data);
            }
            return absent.Count > 0 ? absent[UnityEngine.Random.Range(0, absent.Count)] : list[UnityEngine.Random.Range(0, list.Length)];
        }

        /// <summary>Hayvana uygun, mümkünse bir öncekinden farklı bir rahatsızlık seçer.</summary>
        TreatmentCase PickCase(Species species)
        {
            var options = new List<int>();
            for (int i = 0; i < cases.Length; i++)
                if (cases[i].Allows(species) && Owns(cases[i].tool)) options.Add(i);
            if (options.Count > 1) options.Remove(lastCase);
            lastCase = options[UnityEngine.Random.Range(0, options.Count)];
            return cases[lastCase];
        }

        public void OnPatientSeated(PatientAgent p)
        {
            waiting.Add(p);
            RefreshUI();
        }

        /// <summary>"SIRADAKİ HASTA" butonu: en uzun süredir bekleyen çifti muayeneye çağırır.</summary>
        public void CallNextPatient()
        {
            if (Active != null || waiting.Count == 0) return;
            Active = waiting[0];
            waiting.RemoveAt(0);
            Active.CallToExam();
            RefreshUI();
        }

        public void BeginExam(PatientAgent p)
        {
            decor.CancelPlacement();
            ui.CloseWindows();
            ui.FadeThrough(() => exam.Open(p, OnExamFinished));
        }

        void OnExamFinished()
        {
            ui.FadeThrough(() =>
            {
                exam.Close();
                int oldLevel = Level;
                TreatedToday++;
                Save.totalTreated++;
                Save.Save();
                RefreshUI();
                Active.FinishExam();
                if (Level > oldLevel) AnnounceLevel();
            });
        }

        public void OnPatientAtCounter(PatientAgent p)
        {
            AddPaws(treatmentReward);
            ui.FloatReward(p.Body.Position + new Vector2(0f, 2.5f), treatmentReward);
            treats.Offer(p, treatBonus);
        }

        public void OnPatientLeavingCounter(PatientAgent p)
        {
            Active = null;
            RefreshUI();
            if (!GoalReached) return;
            ui.Toast("Bugünkü bütün hastalar iyileşti!");
            StartCoroutine(FinishDay());
        }

        public void OnPatientLeft(PatientAgent p)
        {
            present.Remove(p);
            Destroy(p.Pet.gameObject);
            Destroy(p.gameObject);
        }

        // ------------------------------------------------------------------ Seviye ve araç kilitleri

        public ToolData Tool(ToolType type) => Array.Find(tools, t => t.type == type);
        public bool Owns(ToolType type) => Save.tools.Contains(type);
        public bool CanBuy(ToolData tool) => !Owns(tool.type) && Level >= tool.unlockLevel && Save.paws >= tool.price;

        /// <summary>Araç bu hayvan türündeki herhangi bir rahatsızlıkta işe yarıyor mu?</summary>
        public bool UsedFor(ToolType type, Species species) => Array.Exists(cases, c => c.tool == type && c.Allows(species));

        public bool BuyTool(ToolData tool)
        {
            if (!CanBuy(tool) || !TrySpend(tool.price)) return false;
            Save.tools.Add(tool.type);
            Save.Save();
            Sfx.Play(Sound.Success);
            if (exam.IsOpen) exam.RefreshTools();
            RefreshUI();
            ui.Toast($"Yeni tedavi açıldı: {tool.treatmentName}!");
            return true;
        }

        void AnnounceLevel()
        {
            var news = new List<string>();
            foreach (CharacterData pet in pets) if (pet.unlockLevel == Level) news.Add(pet.displayName + " hastalar");
            foreach (ToolData tool in tools) if (tool.unlockLevel == Level && !Owns(tool.type)) news.Add(tool.displayName + " (Rehber'de)");
            ui.Toast(news.Count == 0 ? $"Seviye {Level}!" : $"Seviye {Level}! Yeni: {string.Join(", ", news)}", 4f);
        }

        // ------------------------------------------------------------------ Pati Puanı

        public void AddPaws(int amount)
        {
            Save.paws += amount;
            earnedToday += amount;
            Save.Save();
            RefreshUI();
        }

        public bool TrySpend(int amount)
        {
            if (Save.paws < amount) return false;
            Save.paws -= amount;
            Save.Save();
            RefreshUI();
            return true;
        }

        public void RefreshUI() => ui.Refresh(Active == null && waiting.Count > 0);
    }
}
