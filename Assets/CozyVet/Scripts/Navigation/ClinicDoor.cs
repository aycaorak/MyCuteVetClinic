using UnityEngine;

namespace CozyVet
{
    /// <summary>Giriş kapısı: içeri giren/çıkan biri varken açık kapı görselini gösterir.</summary>
    public class ClinicDoor : MonoBehaviour
    {
        public SpriteRenderer openDoor;
        int users;
        float closeAt;

        public void Open()
        {
            if (users == 0 && openDoor.color.a < 0.5f) Sfx.Play(Sound.Door);
            users++;
        }

        public void Close()
        {
            users = Mathf.Max(0, users - 1);
            closeAt = Time.time + 0.3f;
        }

        public void ResetDoor() => users = 0;

        void Update()
        {
            bool open = users > 0 || Time.time < closeAt;
            Color c = openDoor.color;
            c.a = Mathf.MoveTowards(c.a, open ? 1f : 0f, Time.deltaTime * 5f);
            openDoor.color = c;
        }
    }
}
