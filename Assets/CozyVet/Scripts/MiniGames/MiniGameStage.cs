using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CozyVet
{
    /// <summary>
    /// Mini oyunların ortak sahnesi: ahşap çerçeve, yandaki iki tepsi, yönerge yazısı ve geri bildirim.
    /// Akış hep aynı: aç > adımlar > "tedavi tamam" > muayene odasına dön.
    /// </summary>
    public class MiniGameStage : MonoBehaviour
    {
        public GameObject root;
        [Tooltip("Çerçevenin içi. Bütün konumlar bunun merkezine göredir.")]
        public RectTransform frame;
        [Tooltip("Sahne görseli ve oyun parçaları; birlikte titrer ya da büyür")]
        public RectTransform world;
        public Image scene;
        public Image sceneFade;
        public TouchItem frameTap;
        public TouchItem topTray;
        public TouchItem bottomTray;
        [Tooltip("Üst tepsinin alt kenarı: iki tepsili ve tek büyük tepsili düzende")]
        public float topTrayY = 11.9f;
        public float singleTrayY = -125f;
        [Header("Bulundu efekti")]
        public Image ring;
        public Image flash;
        public RectTransform label;
        public Text labelText;
        public Sprite labelGood, labelBad;
        public RectTransform banner;
        public Text instruction;
        public MiniGame[] games;
        public UIManager ui;

        public MiniGame Current { get; private set; }
        public bool IsOpen => root.activeSelf;

        public MiniGame Find(ToolType tool) => Array.Find(games, g => g.tool == tool);

        public IEnumerator Play(MiniGame game, CharacterData pet, int level)
        {
            Current = game;
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            foreach (MiniGame g in games) g.gameObject.SetActive(g == game);
            ResetItems();
            sceneFade.gameObject.SetActive(false);

            yield return game.Play(this, pet, level);

            instruction.text = "Tedavi tamam!";
            StartCoroutine(UIFx.Pop(banner));
            yield return new WaitForSeconds(1f);
        }

        public void Close()
        {
            StopAllCoroutines();
            ResetItems();
            Current = null;
            root.SetActive(false);
        }

        void ResetItems()
        {
            frameTap.ResetItem();
            topTray.ResetItem();
            bottomTray.ResetItem();
            world.anchoredPosition = Vector2.zero;
            world.localScale = Vector3.one;
            ring.gameObject.SetActive(false);
            flash.gameObject.SetActive(false);
            label.gameObject.SetActive(false);
        }

        public void SetTrays(Sprite top, Sprite bottom)
        {
            PlaceTopTray(topTrayY);
            topTray.Show(top);
            bottomTray.gameObject.SetActive(true);
            bottomTray.Show(bottom);
        }

        /// <summary>İki tepsinin yerine tek büyük tepsi (tarak).</summary>
        public void SetSingleTray(Sprite tray)
        {
            PlaceTopTray(singleTrayY);
            topTray.Show(tray);
            bottomTray.gameObject.SetActive(false);
        }

        void PlaceTopTray(float y)
        {
            RectTransform rect = topTray.image.rectTransform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
        }

        /// <summary>Üstteki yönerge: "2/4  İbre yeşile gelince dokun!"</summary>
        public void Guide(int step, int total, string text)
        {
            instruction.text = $"{step}/{total}   {text}";
            StartCoroutine(UIFx.Pop(banner));
        }

        public void SetScene(Sprite sprite) => scene.sprite = sprite;

        /// <summary>Sahne görselini yumuşakça değiştirir.</summary>
        public IEnumerator CrossFade(Sprite sprite, float duration = 0.35f)
        {
            sceneFade.sprite = scene.sprite;
            sceneFade.gameObject.SetActive(true);
            scene.sprite = sprite;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                sceneFade.color = new Color(1f, 1f, 1f, 1f - t / duration);
                yield return null;
            }
            sceneFade.gameObject.SetActive(false);
        }

        public bool InFrame(Vector2 point) => frame.rect.Contains(point);

        public void Good(Vector2 point, int particles = 8)
        {
            Sfx.Play(Sound.Good);
            ui.Burst(frame.TransformPoint(point), particles);
        }

        /// <summary>Yanlış hamle: ceza yok, yalnızca küçük bir titreme.</summary>
        public void Oops(RectTransform target, Vector2 home)
        {
            Sfx.Play(Sound.Bad);
            StartCoroutine(UIFx.Shake(target, home));
        }

        /// <summary>Aranan şey bulundu: parlama, daralan halka, yıldızlar ve etiket.</summary>
        public IEnumerator Found(Vector2 point, string text)
        {
            StopTag();
            Sfx.Play(Sound.Success);
            RectTransform rect = ring.rectTransform;
            rect.anchoredPosition = point;
            ring.gameObject.SetActive(true);
            flash.gameObject.SetActive(true);
            for (float t = 0; t < 0.45f; t += Time.deltaTime)
            {
                float k = t / 0.45f, ease = 1f - (1f - k) * (1f - k);
                rect.localScale = Vector3.one * Mathf.Lerp(3.2f, 1f, ease);
                ring.color = new Color(1f, 1f, 1f, ease);
                flash.color = new Color(1f, 1f, 1f, 0.6f * (1f - k));
                yield return null;
            }
            flash.gameObject.SetActive(false);
            ui.Burst(frame.TransformPoint(point), 14);
            ShowTag(point, text, true);
            for (float t = 0; t < 1.6f; t += Time.deltaTime)
            {
                rect.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(t * 9f));
                world.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(Mathf.Min(1f, t * 2.5f) * Mathf.PI));
                yield return null;
            }
            world.localScale = Vector3.one;
            ring.gameObject.SetActive(false);
            StopTag();
        }

        /// <summary>Yanlış yere dokunuldu: titreme ve kısa bir yazı.</summary>
        public void Missed(Vector2 point, string text)
        {
            ShakeScene();
            StopTag();
            ShowTag(point, text, false);
            tagRoutine = StartCoroutine(HideTag());
        }

        Coroutine tagRoutine;

        void ShowTag(Vector2 point, string text, bool good)
        {
            label.GetComponent<Image>().sprite = good ? labelGood : labelBad;
            labelText.text = text;
            Rect area = frame.rect;
            Vector2 half = label.sizeDelta / 2f;
            float y = point.y + 105f + half.y > area.yMax ? point.y - 95f : point.y + 95f;
            label.anchoredPosition = new Vector2(Mathf.Clamp(point.x, area.xMin + half.x, area.xMax - half.x), y);
            StartCoroutine(UIFx.Pop(label));
            Canvas canvas = label.GetComponent<Canvas>(); // yazı, uçuşan kalplerin üstünde kalsın
            canvas.overrideSorting = true;
            canvas.sortingOrder = 2100;
        }

        IEnumerator HideTag()
        {
            yield return new WaitForSeconds(1.1f);
            label.gameObject.SetActive(false);
        }

        void StopTag()
        {
            if (tagRoutine != null) StopCoroutine(tagRoutine);
            tagRoutine = null;
            label.gameObject.SetActive(false);
        }

        public void ShakeScene() => Oops(world, Vector2.zero);

        public IEnumerator HappyBounce() => UIFx.Pulse(world, 1.03f, 0.5f);
    }
}