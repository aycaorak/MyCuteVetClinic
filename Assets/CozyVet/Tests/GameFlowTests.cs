using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CozyVet.Tests
{
    /// <summary>Oyunu baştan sona otomatik oynar. Window > General > Test Runner > PlayMode.</summary>
    public partial class GameFlowTests
    {
        ClinicManager clinic;
        string savedProgress;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            savedProgress = PlayerPrefs.GetString("CozyVet.Save", ""); // oyuncunun kaydını koru
            SaveData.Clear();
            UnityEngine.Random.InitState(7);
            yield return SceneManager.LoadSceneAsync("Clinic");
            clinic = UnityEngine.Object.FindAnyObjectByType<ClinicManager>();
            Time.timeScale = 2f;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (string.IsNullOrEmpty(savedProgress)) SaveData.Clear();
            else PlayerPrefs.SetString("CozyVet.Save", savedProgress);
        }

        static IEnumerator Until(Func<bool> condition, float seconds, string what)
        {
            float limit = Time.time + seconds;
            while (!condition())
            {
                if (Time.time > limit) Assert.Fail("Zaman aşımı: " + what);
                yield return null;
            }
        }

        // COZYVET_SHOTS tanımlıysa o klasöre ekran görüntüsü alır
        static IEnumerator Shot(string name)
        {
            string dir = Environment.GetEnvironmentVariable("COZYVET_SHOTS");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) yield break;
            Camera cam = Camera.main;
            var rt = new RenderTexture(1600, 900, 24);
            Rect rect = cam.rect;
            cam.rect = new Rect(0, 0, 1, 1);
            cam.targetTexture = rt;
            var scaler = UnityEngine.Object.FindAnyObjectByType<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; // 1600x900 hedefte birebir ölçek
            yield return null;
            foreach (Text text in UnityEngine.Object.FindObjectsByType<Text>()) text.SetAllDirty();
            yield return null;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cam.rect = rect;
            UnityEngine.Object.Destroy(tex);
            rt.Release();
        }

        IEnumerator PlayOnePatient(bool shots)
        {
            yield return Until(() => clinic.Waiting.Count > 0, 40, "hastanın oturması");
            if (shots) { yield return Until(() => clinic.Waiting.Count > 1, 40, "ikinci hasta"); yield return Shot("2_bekleme"); }
            clinic.ui.nextButton.onClick.Invoke();
            PatientAgent patient = clinic.Active;
            Assert.IsNotNull(patient, "Sıradaki hasta çağrılamadı");
            if (shots) { yield return new WaitForSeconds(1.8f); yield return Shot("3_muayeneye_yuruyus"); }
            yield return Until(() => clinic.exam.IsOpen, 25, "muayene odası");
            yield return new WaitForSeconds(0.9f);
            if (shots) yield return Shot("4_muayene");

            TreatmentCase c = clinic.exam.Case;
            ToolType wrong = c.tool == ToolType.Cimbiz ? ToolType.Tarak : ToolType.Cimbiz;
            clinic.exam.ApplyTool(wrong);
            Assert.AreEqual(TreatmentState.Wrong, clinic.exam.State);
            yield return new WaitForSeconds(0.5f);
            if (shots) yield return Shot("5_yanlis");
            clinic.exam.retryButton.onClick.Invoke();

            Assert.AreEqual(TreatmentState.Waiting, clinic.exam.State);
            clinic.exam.ApplyTool(c.tool);
            if (Stage.Find(c.tool) != null)
            {
                yield return Until(() => Stage.IsOpen, 5, "mini oyunun açılması");
                yield return new WaitForSeconds(0.8f);
                yield return Solve(c.tool, null);
                yield return Until(() => !Stage.IsOpen, 6, "muayene odasına dönüş");
                yield return new WaitForSeconds(0.45f);
            }
            if (shots) yield return Shot("6_dogru");
            yield return Until(() => clinic.exam.State != TreatmentState.Applying, 6, "uygulama");
            Assert.AreEqual(TreatmentState.Done, clinic.exam.State);
            int paws = clinic.Save.paws;
            clinic.exam.backButton.onClick.Invoke();
            yield return Until(() => clinic.treats.IsOffering, 30, "bankoya yürüyüş");
            yield return new WaitForSeconds(0.4f);
            if (shots) yield return Shot("7_kasa");
            Assert.AreEqual(paws + clinic.treatmentReward, clinic.Save.paws);
            clinic.treats.treatButton.onClick.Invoke();
            yield return new WaitForSeconds(0.95f);
            if (shots) yield return Shot("8_odul");
            yield return Until(() => clinic.Active == null, 10, "ödül");
            Assert.AreEqual(paws + clinic.treatmentReward + clinic.treatBonus, clinic.Save.paws);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator GunBastanSonaOynanir()
        {
            yield return new WaitForSeconds(3.2f);
            yield return Shot("1_giris");
            Assert.IsTrue(clinic.ui.dayGroup.activeSelf);
            for (int i = 0; i < clinic.Goal; i++) yield return PlayOnePatient(i == 0);
            Assert.IsTrue(clinic.GoalReached);
            yield return Until(() => clinic.ui.InfoOpen, 15, "günün kendiliğinden bitmesi");
            yield return new WaitForSeconds(0.5f);
            yield return Shot("9_gun_sonu");
            clinic.ui.infoButton.onClick.Invoke();
            Assert.IsTrue(clinic.room.IsOpen, "klinik düzenleme açılmalı");
            Assert.AreEqual(0, clinic.Present.Count);
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(1, clinic.Save.day, "yeni günü oyuncu başlatır");
            clinic.room.startButton.onClick.Invoke();
            yield return Until(() => clinic.Save.day == 2, 5, "yeni gün");
            yield return Until(() => clinic.Waiting.Count > 0, 30, "yeni günün hastası");
            Assert.AreEqual(2, clinic.Level, "4 hastadan sonra 2. seviye");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator CiftlerCikisKapisindanAyrilir()
        {
            yield return PlayOnePatient(false);
            int count = clinic.Present.Count;
            PatientAgent leaving = null;
            foreach (PatientAgent p in clinic.Present) if (p.State == PatientState.Exiting) leaving = p;
            Assert.IsNotNull(leaving);
            yield return Until(() => leaving == null, 25, "çıkış");
            Assert.Greater(count, 0);
        }

        static PointerEventData Pointer(Vector2 screen, GraphicRaycaster raycaster) => new PointerEventData(EventSystem.current)
        {
            position = screen,
            pointerPressRaycast = new RaycastResult { module = raycaster }
        };

        [UnityTest, Timeout(300000)]
        public IEnumerator AracSurukleBirakCalisir()
        {
            yield return Until(() => clinic.Waiting.Count > 0, 40, "hastanın oturması");
            clinic.CallNextPatient();
            yield return Until(() => clinic.exam.IsOpen, 25, "muayene odası");
            yield return new WaitForSeconds(1f);

            ExamManager exam = clinic.exam;
            Camera cam = Camera.main;
            var raycaster = UnityEngine.Object.FindAnyObjectByType<GraphicRaycaster>();
            ToolCard card = Array.Find(exam.tools, c => c.tool == exam.Case.tool);
            Vector2 start = RectTransformUtility.WorldToScreenPoint(cam, card.transform.position);
            Vector2 pet = RectTransformUtility.WorldToScreenPoint(cam, exam.dropZone.position);

            // Parmağın altında gerçekten kart olmalı (üstünü örten bir şey olmamalı)
            var hits = new System.Collections.Generic.List<RaycastResult>();
            raycaster.Raycast(Pointer(start, raycaster), hits);
            Assert.AreSame(card.gameObject, ExecuteEvents.GetEventHandler<IDragHandler>(hits[0].gameObject));

            // Boşluğa bırakınca hiçbir şey olmaz
            card.OnBeginDrag(Pointer(start, raycaster));
            card.OnDrag(Pointer(start + Vector2.up * 20, raycaster));
            card.OnEndDrag(Pointer(start, raycaster));
            Assert.AreEqual(TreatmentState.Waiting, exam.State);

            // Hayvanın üstüne bırakınca uygulanır
            card.OnBeginDrag(Pointer(start, raycaster));
            card.OnDrag(Pointer(pet, raycaster));
            yield return Shot("15_surukleme");
            card.OnEndDrag(Pointer(pet, raycaster));
            Assert.AreEqual(TreatmentState.Applying, exam.State);

            // Kilitli araç sürüklenemez, dokununca rehber açılır
            exam.StopAllCoroutines();
            clinic.ui.StopAllCoroutines();
            clinic.exam.Open(clinic.Active, () => { });
            clinic.ui.fader.alpha = 0f;
            ToolCard locked = Array.Find(exam.tools, t => t.tool == ToolType.Rontgen);
            Assert.IsTrue(locked.Locked);
            yield return Shot("16_kilitli_tepsi");
            locked.OnPointerClick(Pointer(start, raycaster));
            Assert.IsTrue(clinic.ui.guideWindow.activeSelf);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator DekorNavMeshiDinamikDegistirir()
        {
            clinic.Save.paws = 5000;
            clinic.ui.settingsButton.onClick.Invoke();
            yield return new WaitForSeconds(0.4f);
            yield return Shot("10_ayarlar");
            clinic.ui.navButton.onClick.Invoke();
            clinic.ui.settingsClose.onClick.Invoke();

            DecorManager decor = clinic.decor;
            Vector2 spot = new Vector2(-0.6f, -0.95f);
            Assert.IsTrue(NavMesh.SamplePosition(spot + Vector2.up * 0.1f, out _, 0.05f, NavMesh.AllAreas), "başta yürünebilir olmalı");

            // 1) Engel: NavMeshObstacle + carve
            decor.BeginPlacement(decor.items[0]);
            decor.MoveGhost(spot);
            yield return null;
            yield return Shot("12_yerlestirme");
            Assert.IsTrue(decor.confirmButton.interactable, "boş zemine konabilmeli");
            decor.confirmButton.onClick.Invoke();
            yield return Until(() => !decor.IsPlacing, 5, "yerleştirme");
            Assert.AreEqual(1, clinic.Save.decor.Count);
            Assert.IsFalse(NavMesh.SamplePosition(spot + Vector2.up * 0.1f, out _, 0.05f, NavMesh.AllAreas), "NavMesh'te delik açılmalı");

            // 2) Duvarın içine konamaz
            decor.BeginPlacement(decor.items[0]);
            decor.MoveGhost(new Vector2(0f, 2f));
            Assert.IsFalse(decor.confirmButton.interactable);
            decor.CancelPlacement();

            // 3) Yeni koltuk: NavMeshSurface yeniden pişirilir ve koltuk kullanıma girer
            int seats = clinic.seats.seats.Count;
            Vector2 seatSpot = new Vector2(-1f, -1.3f);
            decor.BeginPlacement(decor.items[2]);
            decor.MoveGhost(seatSpot);
            yield return Until(() => { decor.MoveGhost(seatSpot); return decor.confirmButton.interactable; }, 20, "koltuk için boş an");
            decor.confirmButton.onClick.Invoke();
            yield return Until(() => !decor.IsPlacing, 10, "koltuk yerleştirme");
            Assert.AreEqual(seats + 1, clinic.seats.seats.Count);
            Assert.IsFalse(NavMesh.SamplePosition(seatSpot + Vector2.up * 0.2f, out _, 0.05f, NavMesh.AllAreas), "koltuk engel olmalı");

            yield return Until(() => clinic.Waiting.Count >= 4, 90, "4 koltuğun dolması");
            yield return Shot("13_navmesh_4koltuk");
            clinic.ui.nextButton.onClick.Invoke();
            yield return new WaitForSeconds(1.6f);
            yield return Shot("14_rota");
            yield return Until(() => clinic.exam.IsOpen, 25, "dekor varken muayeneye ulaşma");
        }
    }
}
