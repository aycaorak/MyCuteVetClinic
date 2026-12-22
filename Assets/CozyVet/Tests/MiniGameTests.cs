using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CozyVet.Tests
{
    /// <summary>Mini oyunları gerçek dokunma ve sürükleme olaylarıyla oynar.</summary>
    public partial class GameFlowTests
    {
        MiniGameStage Stage => clinic.exam.stage;

        // ------------------------------------------------------------------ Parmak

        PointerEventData Finger(Vector2 framePoint)
        {
            Vector3 world = Stage.frame.TransformPoint(framePoint);
            return Pointer(RectTransformUtility.WorldToScreenPoint(Camera.main, world), UnityEngine.Object.FindAnyObjectByType<GraphicRaycaster>());
        }

        Vector2 Center(TouchItem item) =>
            Stage.frame.InverseTransformPoint(item.image.rectTransform.TransformPoint(item.image.rectTransform.rect.center));

        /// <summary>Parmağın altındaki en üst nesne gerçekten bu mu?</summary>
        void AssertReachable(TouchItem item, Vector2 point)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(Finger(point), hits);
            Assert.IsNotEmpty(hits, item.name + " dokunulamıyor");
            Assert.AreSame(item.gameObject, hits[0].gameObject, item.name + " başka bir şeyin altında kalıyor");
        }

        IEnumerator Tap(TouchItem item, Vector2 point)
        {
            yield return Until(() => item.IsTapMode, 8, item.name + " dokunma sırası");
            AssertReachable(item, point);
            item.OnPointerDown(Finger(point));
        }

        /// <summary>Aletin ucunu verilen noktalardan geçirip son noktada bırakır.</summary>
        IEnumerator Drag(TouchItem item, params Vector2[] tips)
        {
            yield return Until(() => item.IsDragMode, 8, item.name + " sürükleme sırası");
            Vector2 at = Center(item);
            AssertReachable(item, at);
            item.OnBeginDrag(Finger(at));
            foreach (Vector2 tip in tips)
            {
                Vector2 target = tip - item.Tip;
                for (int k = 1; k <= 6; k++) { item.OnDrag(Finger(Vector2.Lerp(at, target, k / 6f))); yield return null; }
                at = target;
                yield return new WaitForSeconds(0.25f); // parmak kısa bir an durur
            }
            item.OnEndDrag(Finger(at));
        }

        // ------------------------------------------------------------------ Çözümler

        IEnumerator Solve(ToolType tool, string shot)
        {
            if (tool == ToolType.Cimbiz) yield return SolveSplinter(shot);
            else if (tool == ToolType.AtesOlcer) yield return SolveFever(shot);
            else if (tool == ToolType.Tarak) yield return SolveComb(shot);
            else yield return SolveFracture(shot);
        }

        IEnumerator SolveComb(string shot)
        {
            var game = (CombGame)Stage.Current;
            yield return Snap(shot, "1_bas");
            for (int i = 0; i < 5; i++)
            {
                Vector2 at = game.Focus(i), side = new Vector2(38, 14);
                if (i == 0)
                {
                    yield return Drag(Stage.topTray, at); // yalnızca bırakmak yetmez, taramak gerekir
                    Assert.IsFalse(game.IsCombed(0));
                    yield return new WaitForSeconds(0.4f);
                }
                Coroutine drag = clinic.exam.StartCoroutine(Drag(Stage.topTray, at, at + side, at - side, at + side, at - side, at + side));
                if (i == 1) { yield return new WaitForSeconds(0.7f); yield return Snap(shot, "2_tarama"); }
                yield return drag;
                Assert.IsTrue(game.IsCombed(i), "tüy açılmalı");
                for (int j = i + 1; j < 5; j++) Assert.IsFalse(game.IsCombed(j), "tek sürüklemede tek parça açılmalı");
                yield return new WaitForSeconds(0.4f);
                if (i == 2) yield return Snap(shot, "3_yarim");
            }
            yield return new WaitForSeconds(0.8f);
            yield return Snap(shot, "4_son");
        }

        IEnumerator Snap(string shot, string step)
        {
            if (shot != null) yield return Shot($"{shot}_{step}");
        }

        IEnumerator SolveSplinter(string shot)
        {
            var game = (SplinterGame)Stage.Current;
            yield return Snap(shot, "1_bas");
            for (int i = 0; i < 3; i++)
            {
                Vector2 at = game.SplinterPosition(i), direction = game.splinterOffsets[i].normalized;
                if (i == 0)
                {
                    // Yarıda bırakılan kıymık yerine oturur
                    yield return Drag(Stage.topTray, at, at + direction * 50f);
                    Assert.AreEqual(at, game.splinters[0].rectTransform.anchoredPosition);
                    Assert.IsFalse(game.wounds[0].gameObject.activeSelf);
                    yield return new WaitForSeconds(0.4f);
                }
                yield return Drag(Stage.topTray, at, at + direction * 130f);
                Assert.IsTrue(game.wounds[i].gameObject.activeSelf, "kıymık çıkmalı");
                if (i == 1) yield return Snap(shot, "2_cekme");
                yield return new WaitForSeconds(0.5f);
            }
            for (int i = 0; i < 3; i++)
            {
                if (i == 1) yield return Snap(shot, "3_bant");
                yield return Drag(Stage.bottomTray, ((RectTransform)game.wounds[i].transform).anchoredPosition + new Vector2(8, 8));
                Assert.IsTrue(game.bands[i].gameObject.activeSelf, "bant yapışmalı");
                yield return new WaitForSeconds(0.35f);
            }
            yield return Snap(shot, "4_son");
        }

        IEnumerator SolveFever(string shot)
        {
            var game = (FeverGame)Stage.Current;
            yield return Snap(shot, "1_bas");
            yield return Until(() => Stage.topTray.IsDragMode, 8, "ateş ölçer");
            Stage.topTray.OnBeginDrag(Finger(Center(Stage.topTray)));
            Stage.topTray.OnDrag(Finger(Feeding.thermometerSpot - Stage.topTray.Tip));
            yield return Snap(shot, "1b_elde");
            Stage.topTray.OnEndDrag(Finger(Feeding.thermometerSpot - Stage.topTray.Tip));

            // Yeşil dışında dokunmak ölçümü bitirmez
            yield return Until(() => Stage.frameTap.IsTapMode && !game.InGreen, 8, "bar");
            yield return Tap(Stage.frameTap, new Vector2(100, -200));
            yield return new WaitForSeconds(0.7f);
            Assert.IsTrue(Stage.frameTap.IsTapMode, "yanlış anda ölçüm bitmemeli");
            yield return Until(() => game.InGreen, 8, "yeşil bölge");
            yield return Tap(Stage.frameTap, new Vector2(100, -200));
            yield return new WaitForSeconds(0.2f);
            yield return Snap(shot, "2_olcum");

            yield return Tap(Stage.bottomTray, Center(Stage.bottomTray));
            yield return new WaitForSeconds(0.4f);
            Assert.AreSame(game.syrupOpen, Stage.bottomTray.image.sprite);
            yield return Tap(Stage.bottomTray, Center(Stage.bottomTray));
            yield return new WaitForSeconds(0.4f);
            Assert.AreSame(game.syrupPouring, Stage.bottomTray.image.sprite);
            yield return Snap(shot, "3_dokme");
            yield return Until(() => Stage.bottomTray.IsDragMode, 5, "dolu kaşık");

            // Ağızdan uzağa bırakılan kaşık tepsiye döner
            yield return Drag(Stage.bottomTray, new Vector2(230, -230));
            yield return new WaitForSeconds(0.4f);
            Assert.AreSame(game.syrupFull, Stage.bottomTray.image.sprite);
            yield return Drag(Stage.bottomTray, Feeding.mouthSpot + new Vector2(20, -10));
            yield return new WaitForSeconds(0.2f);
            yield return Snap(shot, "4_kasik");
            yield return Until(() => Stage.bottomTray.image.sprite == game.syrupClosed, 5, "şişenin eski haline dönmesi");
        }

        CharacterData Feeding => playing != null ? playing : clinic.Active.Pet.Body.Data;
        CharacterData playing;

        IEnumerator SolveFracture(string shot)
        {
            var game = (FractureGame)Stage.Current;
            yield return Snap(shot, "1_bas");
            yield return Drag(Stage.topTray, new Vector2(80, 80));
            yield return Tap(Stage.frameTap, new Vector2(-200, -200));
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(Stage.frameTap.IsTapMode, "sağlam yere dokununca devam etmeli");
            Assert.IsTrue(Stage.label.gameObject.activeSelf, "yanlış yer yazısı");
            yield return Snap(shot, "2_rontgen");
            yield return Tap(Stage.frameTap, game.fractureSpot);
            yield return new WaitForSeconds(1.1f);
            Assert.IsTrue(Stage.ring.gameObject.activeSelf && Stage.label.gameObject.activeSelf, "kırık bulundu efekti");
            yield return Snap(shot, "2b_bulundu");
            yield return Tap(Stage.bottomTray, Center(Stage.bottomTray));
            yield return Until(() => game.powder.IsTapMode, 5, "malzemeler");
            yield return Tap(game.spoon, Center(game.spoon)); // sıra tozda: yalnız titrer
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(game.powder.IsTapMode);
            yield return Snap(shot, "3_malzeme");
            yield return Tap(game.powder, Center(game.powder));
            yield return new WaitForSeconds(0.5f);
            yield return Snap(shot, "4_toz");
            yield return Until(() => game.spoon.IsTapMode, 5, "kaşık");
            yield return Tap(game.spoon, Center(game.spoon));
            yield return new WaitForSeconds(0.5f);
            yield return Snap(shot, "5_karistirma");
            yield return Until(() => game.bowl.IsDragMode, 5, "kase");
            yield return Snap(shot, "6_karisim");
            yield return Drag(game.bowl, game.fractureSpot);
            yield return new WaitForSeconds(0.8f);
            yield return Snap(shot, "7_dokme");
            yield return Until(() => Stage.scene.sprite == game.wingBandaged, 6, "sargı");
            yield return new WaitForSeconds(1f);
            yield return Snap(shot, "8_son");
        }

        // ------------------------------------------------------------------ Testler

        IEnumerator OpenDirect(ToolType tool, Species species)
        {
            yield return new WaitForSeconds(0.6f);
            clinic.StopAllCoroutines();
            playing = Array.Find(clinic.pets, p => p.species == species);
            clinic.exam.root.SetActive(true);
            directDone = false;
            IEnumerator Run()
            {
                yield return Stage.Play(Stage.Find(tool), playing, 3);
                directDone = true;
            }
            clinic.StartCoroutine(Run());
            yield return new WaitForSeconds(0.5f);
        }

        bool directDone;

        IEnumerator PlayDirect(ToolType tool, Species species)
        {
            yield return OpenDirect(tool, species);
            yield return Solve(tool, $"mg_{tool}_{species}");
            yield return Until(() => directDone, 6, "mini oyunun bitişi");
            Stage.Close();
            Assert.IsFalse(Stage.IsOpen);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Kiymik([Values] Species species) => PlayDirect(ToolType.Cimbiz, species);

        [UnityTest, Timeout(120000)]
        public IEnumerator Ates([Values] Species species) => PlayDirect(ToolType.AtesOlcer, species);

        [UnityTest, Timeout(120000)]
        public IEnumerator Tarama([Values(Species.Kedi, Species.Kopek, Species.Tavsan)] Species species) => PlayDirect(ToolType.Tarak, species);

        /// <summary>Tarağı tam ortaya getirmeyen ve yanlış tüyde oyalanan oyuncu da tarayabilmeli.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator TaramaKenardanDaCalisir([Values(Species.Kedi, Species.Kopek, Species.Tavsan)] Species species)
        {
            yield return OpenDirect(ToolType.Tarak, species);
            var game = (CombGame)Stage.Current;
            yield return new WaitForSeconds(2.4f);
            Assert.Greater(game.hint.color.a, 0.2f, "ipucu parlamalı");
            yield return Shot("mg_Tarak_ipucu_" + species);

            // Parmak (tarağın ortası) tüyün kenarında, durmadan hızlı hızlı tarar
            for (int i = 0; i < 5; i++)
            {
                if (game.IsCombed(i)) continue;
                yield return Until(() => Stage.topTray.IsDragMode, 8, "tarak");
                Vector2 half = game.pieces[i].rectTransform.sizeDelta / 2f;
                Vector2 edge = playing.tangles[i].position + new Vector2(half.x * (playing.tangles[i].position.x > 0f ? 0.7f : -0.7f), 0f);
                TouchItem tray = Stage.topTray;
                tray.OnBeginDrag(Finger(Center(tray)));
                if (i == 0) // önce yanlış tüyde oyalan
                    for (float t = 0; t < 0.6f; t += Time.deltaTime) { tray.OnDrag(Finger(game.Focus(3) - tray.Tip)); yield return null; }
                int before = Count(game);
                for (int k = 0; k < 60 && Count(game) == before; k++)
                {
                    tray.OnDrag(Finger(edge + new Vector2(k % 4 < 2 ? 22 : -22, k % 2 * 8)));
                    yield return null;
                }
                Assert.AreEqual(before + 1, Count(game), "kenardan tarayınca da açılmalı: " + i);
                tray.OnEndDrag(Finger(edge));
                yield return new WaitForSeconds(0.4f);
                if (!game.IsCombed(i)) i--; // komşu tüy önce açıldıysa bunu yeniden tara
            }
            Assert.AreEqual(5, Count(game));
        }

        static int Count(CombGame game)
        {
            int n = 0;
            for (int i = 0; i < 5; i++) if (game.IsCombed(i)) n++;
            return n;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Alci() => PlayDirect(ToolType.Rontgen, Species.Kus);

        [UnityTest, Timeout(300000)]
        public IEnumerator KilitlerSeviyeVePuanlaAcilir()
        {
            // 1. seviye: yalnız kedi ve köpek gelir, yalnız cımbız ve tarak vakaları çıkar
            yield return Until(() => clinic.Present.Count >= 3, 60, "üç hasta");
            foreach (PatientAgent p in clinic.Present)
            {
                Assert.AreEqual(1, p.Pet.Body.Data.unlockLevel);
                Assert.IsTrue(clinic.Owns(p.Case.tool));
            }

            ToolData fever = clinic.Tool(ToolType.AtesOlcer), xray = clinic.Tool(ToolType.Rontgen);
            clinic.Save.paws = 5000;
            Assert.IsFalse(clinic.BuyTool(fever), "seviye yetmeden alınamaz");
            clinic.ui.bookButton.onClick.Invoke();
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(clinic.ui.guideCards[1].button.gameObject.activeSelf);
            yield return Shot("17_rehber_seviye1");

            clinic.Save.totalTreated = 4; // 2. seviye
            clinic.Save.paws = 299;
            Assert.IsFalse(clinic.BuyTool(fever), "puan yetmeden alınamaz");
            clinic.Save.paws = 350;
            clinic.RefreshUI();
            Assert.IsTrue(clinic.ui.guideAlert.activeSelf);
            clinic.ui.bookButton.onClick.Invoke();
            yield return new WaitForSeconds(0.4f);
            yield return Shot("18_rehber_seviye2");
            clinic.ui.guideCards[1].button.onClick.Invoke();
            Assert.IsTrue(clinic.Owns(ToolType.AtesOlcer));
            Assert.AreEqual(50, clinic.Save.paws);
            Assert.IsFalse(clinic.BuyTool(fever), "aynı araç iki kez alınamaz");
            Assert.IsFalse(clinic.BuyTool(xray));
            Assert.IsTrue(SaveData.Load().tools.Contains(ToolType.AtesOlcer), "satın alma kaydedilmeli");
            yield return new WaitForSeconds(0.4f);
            yield return Shot("19_satin_alindi");

            Assert.IsTrue(clinic.UsedFor(ToolType.Rontgen, Species.Kus));
            Assert.IsFalse(clinic.UsedFor(ToolType.Rontgen, Species.Kedi));
        }

        [Test]
        public void EskiKayitBozulmaz()
        {
            PlayerPrefs.SetString("CozyVet.Save", "{\"day\":3,\"paws\":740,\"totalTreated\":9,\"sound\":true,\"decor\":[]}");
            SaveData old = SaveData.Load();
            Assert.AreEqual(740, old.paws);
            CollectionAssert.AreEquivalent(new[] { ToolType.Cimbiz, ToolType.Tarak }, old.tools);
            Assert.IsNotNull(old.room);
            Assert.IsFalse(old.dayOver);
        }
    }
}