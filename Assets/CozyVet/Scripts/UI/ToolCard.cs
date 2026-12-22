using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CozyVet
{
    /// <summary>
    /// Masanın önündeki araç yuvası. Açık araç parmakla hayvanın üzerine sürüklenir,
    /// kilitli araca dokununca Tedavi Rehberi (satın alma) açılır.
    /// </summary>
    public class ToolCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public ToolType tool;
        public Image card;
        public Image picture;
        public RectTransform icon;

        public bool Locked { get; private set; }

        ExamManager exam;
        Transform iconParent;
        Vector2 iconHome;
        bool dragging;

        public void Init(ExamManager manager)
        {
            exam = manager;
            iconParent = icon.parent;
            iconHome = icon.anchoredPosition;
        }

        /// <param name="owned">Satın alınmış mı? Alınmadıysa asma kilitli görünür.</param>
        /// <param name="usable">Bu hayvanda kullanılabiliyor mu? Değilse soluk görünür.</param>
        public void SetState(ToolData data, bool owned, bool usable)
        {
            Locked = !owned;
            picture.sprite = owned || data.lockedIcon == null ? data.icon : data.lockedIcon;
            picture.color = owned && !usable ? new Color(0.75f, 0.75f, 0.75f, 0.5f) : Color.white;
        }

        public void SetHighlight(Color color) => card.color = color;

        public void OnPointerClick(PointerEventData e)
        {
            if (Locked && exam.State == TreatmentState.Waiting) exam.ShowLocked();
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (Locked || exam.State != TreatmentState.Waiting) return;
            dragging = true;
            icon.SetParent(exam.root.transform, true); // her şeyin üstünde çizilsin
            icon.localScale = Vector3.one * 1.5f;
            Sfx.Play(Sound.Click);
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!dragging) return;
            RectTransformUtility.ScreenPointToWorldPointInRectangle(icon, e.position, e.pressEventCamera, out Vector3 world);
            icon.position = world;
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!dragging) return;
            ReturnHome();
            if (RectTransformUtility.RectangleContainsScreenPoint(exam.dropZone, e.position, e.pressEventCamera))
                exam.ApplyTool(tool);
        }

        void OnDisable()
        {
            if (dragging) ReturnHome();
        }

        void ReturnHome()
        {
            dragging = false;
            icon.SetParent(iconParent, false);
            icon.localScale = Vector3.one;
            icon.anchoredPosition = iconHome;
        }
    }
}