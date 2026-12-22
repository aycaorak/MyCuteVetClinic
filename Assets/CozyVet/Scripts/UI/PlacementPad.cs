using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CozyVet
{
    /// <summary>Dekor yerleştirirken ve klinik düzenlerken dokunma/sürüklemeyi dünya konumuna çeviren görünmez katman.</summary>
    public class PlacementPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerClickHandler
    {
        public event Action<Vector2> Moved;
        public event Action<Vector2> Tapped;

        public void OnPointerDown(PointerEventData e) => Report(e);
        public void OnDrag(PointerEventData e) => Report(e);

        public void OnPointerClick(PointerEventData e)
        {
            Camera cam = e.pressEventCamera;
            if (cam != null) Tapped?.Invoke(cam.ScreenToWorldPoint(e.position));
        }

        void Report(PointerEventData e)
        {
            Camera cam = e.pressEventCamera;
            if (cam != null) Moved?.Invoke(cam.ScreenToWorldPoint(e.position));
        }
    }
}
