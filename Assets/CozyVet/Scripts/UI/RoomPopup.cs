using System;
using UnityEngine;
using UnityEngine.UI;

namespace CozyVet
{
    /// <summary>Dokunulan eşyanın yanında açılan mini menü: üç stil kartı, fiyat ve satın alma.</summary>
    public class RoomPopup : MonoBehaviour
    {
        public RectTransform panel;
        public RectTransform arrow;
        public Image icon;
        public Text title;
        public Button closeButton;
        public RoomCard[] cards;

        public event Action Closed;
        public event Action<int> Chosen;

        /// <summary>Kutlama efektinin çıkacağı dünya noktası.</summary>
        public Vector2 Focus { get; private set; }

        RoomManager room;
        RoomSlot slot;
        bool wired;

        public void Open(RoomManager manager, RoomSlot roomSlot)
        {
            room = manager;
            slot = roomSlot;
            if (!wired)
            {
                wired = true;
                closeButton.onClick.AddListener(() => { Sfx.Play(Sound.Click); Closed?.Invoke(); });
                for (int i = 0; i < cards.Length; i++)
                {
                    int style = i;
                    cards[i].button.onClick.AddListener(() => Chosen?.Invoke(style));
                }
            }
            title.text = slot.title;
            icon.sprite = slot.icon;
            icon.rectTransform.anchoredPosition = new Vector2(-Mathf.Min(title.preferredWidth, title.rectTransform.rect.width) / 2f - 38f,
                icon.rectTransform.anchoredPosition.y);
            Refresh();
            Place();
            gameObject.SetActive(true);
            StartCoroutine(UIFx.Pop(panel, 0.2f));
        }

        public void Refresh()
        {
            for (int i = 0; i < cards.Length; i++)
                cards[i].Refresh(RoomManager.StyleNames[i], slot.options[i], room.Owns(slot, i),
                    room.Preview < 0 && room.Equipped(slot) == i, room.Preview == i, room.clinic.Save.paws);
        }

        public void Shake() => StartCoroutine(UIFx.Shake(panel, panel.anchoredPosition));

        /// <summary>Menüyü eşyanın üstüne, sığmazsa altına koyar; ekrandan taşmaz.</summary>
        void Place()
        {
            Vector2 half = panel.sizeDelta / 2f;
            const float gap = 26f, top = 330f, bottom = -440f;
            Bounds b = slot.target.bounds;
            Vector2 center = UIManager.WorldToCanvas(b.center), extents = b.extents * 100f;
            float y;
            bool above = true;
            if (slot.id == "duvar") { center = new Vector2(0f, 150f); y = bottom + half.y; above = false; }
            else if (slot.id == "zemin") { center = new Vector2(0f, -120f); y = top - half.y; }
            else
            {
                if (slot.id == "masa") center.x = -150f;
                y = center.y + extents.y + gap + half.y;
                if (y + half.y > top)
                {
                    above = false;
                    y = Mathf.Max(center.y - extents.y - gap - half.y, bottom + half.y);
                }
            }
            float x = Mathf.Clamp(center.x, -790f + half.x, 790f - half.x);
            panel.anchoredPosition = new Vector2(x, y);
            arrow.anchoredPosition = new Vector2(Mathf.Clamp(center.x - x, 50f - half.x, half.x - 50f), above ? -half.y - 8f : half.y + 12f);
            arrow.localRotation = Quaternion.Euler(0f, 0f, above ? 0f : 180f);
            arrow.gameObject.SetActive(slot.id != "duvar" && slot.id != "zemin");
            Focus = center / 100f;
        }
    }
}
