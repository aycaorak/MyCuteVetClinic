using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CozyVet.Tests
{
    /// <summary>Gün sonu klinik düzenlemesini gerçek dokunma noktalarıyla dener.</summary>
    public partial class GameFlowTests
    {
        RoomManager Room => clinic.room;
        RoomSlot Slot(string id) => Array.Find(Room.slots, s => s.id == id);

        /// <summary>Eşyanın görünen, başka eşyanın örtmediği bir noktası.</summary>
        Vector2 PointOn(string id)
        {
            switch (id)
            {
                case "duvar": return new Vector2(0f, 2.6f);
                case "zemin": return new Vector2(0f, -1.1f);
                case "masa": return new Vector2(-1f, -3.2f);
                default: return Slot(id).target.bounds.center;
            }
        }

        void TapRoom(Vector2 world)
        {
            var raycaster = UnityEngine.Object.FindAnyObjectByType<GraphicRaycaster>();
            PointerEventData finger = Pointer(Camera.main.WorldToScreenPoint(world), raycaster);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(finger, hits);
            Assert.IsNotEmpty(hits, world + " dokunulamıyor");
            Assert.AreSame(Room.pad.gameObject, hits[0].gameObject, world + " başka bir şeyin altında");
            Room.pad.OnPointerClick(finger);
        }

        IEnumerator OpenRoom()
        {
            yield return new WaitForSeconds(0.8f);
            clinic.EndDay();
            Assert.IsTrue(clinic.ui.InfoOpen, "gün bitti bilgisi");
            clinic.ui.infoButton.onClick.Invoke();
            Assert.IsTrue(Room.IsOpen);
            Assert.IsFalse(clinic.ui.dayGroup.activeSelf, "gündüz butonları gizlenmeli");
            yield return new WaitForSeconds(2.4f);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator HerEsyaDokununcaMenusunuAcar()
        {
            yield return OpenRoom();
            yield return Shot("oda_0_bos");
            foreach (RoomSlot slot in Room.slots)
            {
                TapRoom(PointOn(slot.id));
                Assert.IsNotNull(Room.Selected, slot.id);
                Assert.AreEqual(slot.id, Room.Selected.id);
                Assert.IsTrue(slot.glow == null || slot.glow.gameObject.activeSelf, "eşya parlamalı");
                yield return new WaitForSeconds(0.5f);

                // Menü ekrandan taşmaz ve dokunulan eşyayı örtmez
                RectTransform panel = Room.popup.panel;
                Vector2 half = panel.sizeDelta / 2f, at = panel.anchoredPosition;
                Assert.LessOrEqual(Mathf.Abs(at.x) + half.x, 800f, slot.id);
                Assert.LessOrEqual(Mathf.Abs(at.y) + half.y, 450f, slot.id);
                yield return Shot("oda_menu_" + slot.id);
                Room.popup.closeButton.onClick.Invoke();
                Assert.IsNull(Room.Selected);
                Assert.IsFalse(Room.popup.gameObject.activeSelf);
            }
        }

        /// <summary>Tedavi Rehberi gün sonunda da açılır ve oradan tedavi alınabilir.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator RehberGunSonundaDaAcilir()
        {
            clinic.Save.totalTreated = 4;
            yield return OpenRoom();
            clinic.Save.paws = 1000;
            TapRoom(PointOn("bilgisayar"));
            Assert.IsNotNull(Room.Selected);
            Room.popup.closeButton.onClick.Invoke();

            var book = (RectTransform)clinic.ui.bookButton.transform;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(Pointer(RectTransformUtility.WorldToScreenPoint(Camera.main, book.position),
                UnityEngine.Object.FindAnyObjectByType<GraphicRaycaster>()), hits);
            Assert.AreSame(book.gameObject, hits[0].gameObject, "kitaba dokunulabilmeli");
            yield return Shot("oda_rehber_butonu");

            TapRoom(PointOn("yatak_sol"));
            clinic.ui.bookButton.onClick.Invoke();
            Assert.IsNull(Room.Selected, "mini menü kapanmalı");
            yield return new WaitForSeconds(0.4f);
            clinic.ui.guideCards[1].button.onClick.Invoke();
            Assert.IsTrue(clinic.Owns(ToolType.AtesOlcer));
            yield return new WaitForSeconds(0.4f);
            yield return Shot("oda_rehber");
            clinic.ui.guideClose.onClick.Invoke();
            Assert.IsFalse(clinic.ui.guideWindow.activeSelf);
            Assert.IsTrue(Room.IsOpen);
            Room.startButton.onClick.Invoke();
            yield return Until(() => !Room.IsOpen, 5, "yeni gün");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator EsyalarAyriAyriSatinAlinirVeKaydedilir()
        {
            yield return OpenRoom();
            RoomSlot computer = Slot("bilgisayar");
            Button modern = Room.popup.cards[1].button, fancy = Room.popup.cards[2].button;
            clinic.Save.paws = 700;

            // İlk dokunuş dener, para gitmez; kapatınca eski haline döner
            TapRoom(PointOn("bilgisayar"));
            modern.onClick.Invoke();
            Assert.AreSame(computer.options[1].sprite, computer.target.sprite);
            Assert.AreEqual(700, clinic.Save.paws);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("oda_deneme");
            Room.popup.closeButton.onClick.Invoke();
            Assert.AreSame(computer.options[0].sprite, computer.target.sprite, "alınmayan deneme geri dönmeli");
            Assert.IsFalse(Room.Owns(computer, 1));

            // İkinci dokunuş satın alır
            TapRoom(PointOn("bilgisayar"));
            modern.onClick.Invoke();
            modern.onClick.Invoke();
            Assert.AreEqual(100, clinic.Save.paws);
            Assert.IsTrue(Room.Owns(computer, 1));
            Assert.AreEqual(1, Room.Equipped(computer));
            yield return new WaitForSeconds(0.4f);
            yield return Shot("oda_alindi");

            // Puan yetmezse alınmaz
            fancy.onClick.Invoke();
            fancy.onClick.Invoke();
            Assert.AreEqual(100, clinic.Save.paws);
            Assert.IsFalse(Room.Owns(computer, 2));

            // Eldeki stiller arasında geçiş ücretsiz
            Room.popup.cards[0].button.onClick.Invoke();
            Assert.AreEqual(0, Room.Equipped(computer));
            modern.onClick.Invoke();
            Assert.AreEqual(100, clinic.Save.paws);
            Room.popup.closeButton.onClick.Invoke();

            // Karışık kombinasyon: diğer eşyalar etkilenmez
            clinic.Save.paws = 20000;
            for (int i = 1; i < Room.slots.Length; i++)
            {
                int style = i % 3;
                TapRoom(PointOn(Room.slots[i].id));
                Room.popup.cards[style].button.onClick.Invoke();
                if (style > 0) Room.popup.cards[style].button.onClick.Invoke();
                Room.popup.closeButton.onClick.Invoke();
            }
            for (int i = 1; i < Room.slots.Length; i++) Assert.AreEqual(i % 3, Room.Equipped(Room.slots[i]));
            Assert.AreEqual(1, Room.Equipped(Slot("bilgisayar")));
            yield return new WaitForSeconds(0.5f);
            yield return Shot("oda_karisik");

            // Oyun kapatılıp açılınca düzenleme ekranına ve aynı eşyalara dönülür
            yield return SceneManager.LoadSceneAsync("Clinic");
            clinic = UnityEngine.Object.FindAnyObjectByType<ClinicManager>();
            yield return Until(() => Room.IsOpen, 5, "düzenlemeye dönüş");
            for (int i = 1; i < Room.slots.Length; i++)
                Assert.AreSame(Room.slots[i].options[i % 3].sprite, Room.slots[i].target.sprite);

            // Günü oyuncu başlatır
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(1, clinic.Save.day);
            Room.startButton.onClick.Invoke();
            Room.startButton.onClick.Invoke(); // çift dokunuş iki gün atlatmaz
            yield return Until(() => !Room.IsOpen, 5, "yeni gün");
            Assert.AreEqual(2, clinic.Save.day);
            Assert.IsTrue(clinic.ui.dayGroup.activeSelf);
            Assert.IsFalse(SaveData.Load().dayOver);
            yield return Until(() => clinic.Waiting.Count > 1, 60, "yeni günün hastaları");
            yield return Shot("oda_yeni_gun");
        }

        /// <summary>Bekleyen hayvanlar sahnedeki yatakların içine yatar; zemin değişince NavMesh yeniden pişer.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator HayvanlarYataklaraYatar([Values(0, 1, 2)] int style)
        {
            clinic.Save.totalTreated = 8; // 3. seviye: bütün türler gelsin
            foreach (RoomSlot slot in Room.slots) clinic.Save.room.Find(c => c.slot == slot.id).style = style;
            Room.ApplySaved();
            yield return Room.UpdateNavigation();
            Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(new Vector2(1.8f, -1.2f), out _, 0.05f, UnityEngine.AI.NavMesh.AllAreas),
                "minderler kalktı, yeri yürünebilir olmalı");

            yield return Until(() => clinic.Waiting.Count == 3, 60, "üç koltuğun dolması");
            yield return null;
            foreach (Seat seat in clinic.seats.seats)
            {
                PatientAgent owner = null;
                foreach (PatientAgent p in clinic.Waiting)
                    if (Vector2.Distance(p.Body.Position, seat.ownerSit.position) < 0.05f) owner = p;
                Assert.IsNotNull(owner, seat.name);
                AgentBody pet = owner.Pet.Body;
                Assert.Less(Vector2.Distance(pet.Position, seat.bed.RestPoint(pet.Data)), 0.02f, "hayvan kendi yatağında olmalı");
                Assert.AreEqual(seat.bed.front.sortingOrder - 1, pet.visual.sortingOrder);
            }
            yield return Shot("yatak_" + style);

            // Çağrılınca yataktan kalkıp muayeneye yürüyebilmeli
            clinic.ui.nextButton.onClick.Invoke();
            yield return new WaitForSeconds(1.6f);
            Assert.IsTrue(clinic.Active.Pet.Body.Agent.isOnNavMesh);
            yield return Shot("yatak_kalkti_" + style);
            yield return Until(() => clinic.exam.IsOpen, 25, "muayene odası");
        }

        /// <summary>Eşyanın stili değişince NavMesh engeli de değişir ve yürüme alanı oyun sırasında yenilenir.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator EsyaDegisinceNavMeshYenilenir()
        {
            RoomSlot bed = System.Array.Find(Room.slots, s => s.id == "yatak_sag");
            float[] edge = new float[3];
            for (int style = 0; style < 3; style++)
            {
                clinic.Save.room.Find(c => c.slot == bed.id).style = style;
                Room.ApplySaved();
                yield return Room.UpdateNavigation();
                // Yatağın solundan sağa doğru yürünebilen son nokta
                for (float x = 1.9f; x < 3f; x += 0.01f)
                    if (UnityEngine.AI.NavMesh.SamplePosition(new Vector2(x, -0.48f), out _, 0.015f, UnityEngine.AI.NavMesh.AllAreas)) edge[style] = x;
            }
            Debug.Log($"yatak kenari {edge[0]} {edge[1]} {edge[2]}");
            Assert.Greater(edge[0], 1.9f);
            Assert.Less(edge[2], edge[0] - 0.05f, "süslü yatak daha geniş, yürüme alanı daralmalı");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator StillerSahneyeOturur()
        {
            yield return OpenRoom();
            for (int style = 0; style < 3; style++)
            {
                foreach (RoomSlot slot in Room.slots)
                {
                    RoomChoice choice = clinic.Save.room.Find(c => c.slot == slot.id);
                    choice.style = style;
                }
                Room.ApplySaved();
                foreach (RoomSlot slot in Room.slots) Assert.AreSame(slot.options[style].sprite, slot.target.sprite);
                yield return Shot("oda_stil_" + style);
            }
            clinic.door.Open(); // açık kapı görseli her duvarla uyumlu mu?
            yield return new WaitForSeconds(0.6f);
            yield return Shot("oda_kapi_acik");
        }
    }
}
