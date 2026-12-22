using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CozyVet
{
    /// <summary>
    /// Mini oyunlardaki dokunulan ya da sürüklenen her nesne (tepsi, kase, alçı torbası...).
    /// Sürüklemede parmağın altında "hayalet" görsel gezer; bırakınca yerine geri döner.
    /// </summary>
    public class TouchItem : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        /// <summary>Görseller 2688 px'lik çizimlerden kesildi, tuval 1600 px: 1 tuval pikseli = 1,68 görsel pikseli.</summary>
        public const float ArtScale = 1.68f;

        public Image image;
        public Image ghost;
        [Tooltip("Konumların verildiği alan: muayene çerçevesi (merkezi 0,0)")]
        public RectTransform space;
        [Tooltip("Sıra bu nesnedeyken hafifçe büyüyüp küçülsün mü?")]
        public bool pulses = true;

        enum Mode { Off, Tap, Drag }
        Mode mode;
        Action<Vector2> tapped, moved;
        Func<Vector2, bool> dropped;
        Sprite idleSprite, awaySprite;
        bool hideWhenAway, isAway, dragging, flying;
        int pointer;
        Coroutine flight;

        /// <summary>Aletin ucu, hayalet görselin merkezine göre.</summary>
        public Vector2 Tip { get; private set; }
        public bool IsTapMode => mode == Mode.Tap;
        public bool IsDragMode => mode == Mode.Drag;

        public void Show(Sprite sprite)
        {
            image.sprite = sprite;
            image.rectTransform.sizeDelta = sprite.rect.size / ArtScale;
        }

        /// <summary>Etkileşimi kapatır; elde bir alet varsa yerine döner.</summary>
        public void Off()
        {
            mode = Mode.Off;
            image.raycastTarget = false;
            StopAllCoroutines();
            transform.localScale = Vector3.one;
            if (dragging || flying) { dragging = false; FlyHome(); }
            else if (ghost != null && !ghost.gameObject.activeSelf) Restore();
        }

        public void ResetItem()
        {
            dragging = flying = false;
            Off();
            PutBack();
        }

        public void ListenTap(Action<Vector2> onTap)
        {
            mode = Mode.Tap;
            tapped = onTap;
            Activate();
        }

        /// <param name="onDrop">Doğru yere bırakıldıysa true döner; alet orada kalır, PutBack ile döner.</param>
        public void ListenDrag(Sprite tool, float scale, Vector2 tip, Sprite away, bool hide,
                               Action<Vector2> onMove, Func<Vector2, bool> onDrop, bool flip = false)
        {
            PutBack();
            mode = Mode.Drag;
            Tip = tip;
            awaySprite = away;
            hideWhenAway = hide;
            moved = onMove;
            dropped = onDrop;
            ghost.sprite = tool;
            ghost.rectTransform.sizeDelta = tool.rect.size / ArtScale * scale;
            ghost.rectTransform.localScale = new Vector3(flip ? -1f : 1f, 1f, 1f);
            Activate();
        }

        void Activate()
        {
            image.raycastTarget = true;
            if (pulses) StartCoroutine(HintRoutine());
        }

        IEnumerator HintRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(1.2f);
                if (!dragging) yield return UIFx.Pulse(transform, 1.06f, 0.5f);
            }
        }

        // ------------------------------------------------------------------ Dokunma olayları

        Vector2 Local(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(space, e.position, e.pressEventCamera, out Vector2 p);
            return p;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (mode == Mode.Tap) tapped(Local(e));
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (mode != Mode.Drag || dragging) return;
            if (flight != null) StopCoroutine(flight);
            flying = false;
            dragging = true;
            pointer = e.pointerId;
            if (!isAway)
            {
                isAway = true;
                idleSprite = image.sprite;
                if (awaySprite != null) Show(awaySprite);
                if (hideWhenAway) image.color = Color.clear;
            }
            ghost.gameObject.SetActive(true);
            Sfx.Play(Sound.Click);
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!dragging || e.pointerId != pointer) return;
            ghost.rectTransform.anchoredPosition = Local(e);
            moved?.Invoke(ghost.rectTransform.anchoredPosition + Tip);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!dragging || e.pointerId != pointer) return;
            dragging = false;
            if (!dropped(ghost.rectTransform.anchoredPosition + Tip)) FlyHome();
        }

        // ------------------------------------------------------------------ Yerine dönme

        /// <summary>Bırakılan aletin ucunu verilen noktaya oturtur.</summary>
        public void SnapTip(Vector2 point) => ghost.rectTransform.anchoredPosition = point - Tip;

        /// <summary>Aleti oyuncunun elinden alıp yerine uçurur; yeniden sürüklenebilir.</summary>
        public void SendHome()
        {
            dragging = false;
            FlyHome();
        }

        public void FlyHome()
        {
            if (isActiveAndEnabled) flight = StartCoroutine(FlyRoutine());
            else PutBack();
        }

        IEnumerator FlyRoutine()
        {
            flying = true;
            RectTransform g = ghost.rectTransform;
            Vector2 from = g.anchoredPosition;
            Vector2 home = space.InverseTransformPoint(image.rectTransform.TransformPoint(image.rectTransform.rect.center));
            for (float t = 0; t < 0.22f; t += Time.deltaTime)
            {
                g.anchoredPosition = Vector2.Lerp(from, home, t / 0.22f);
                yield return null;
            }
            PutBack();
        }

        /// <summary>Aleti hemen yerine koyar.</summary>
        public void PutBack()
        {
            flying = false;
            if (ghost != null) ghost.gameObject.SetActive(false);
            Restore();
        }

        void Restore()
        {
            if (!isAway) return;
            isAway = false;
            image.color = Color.white;
            Show(idleSprite);
        }
    }
}