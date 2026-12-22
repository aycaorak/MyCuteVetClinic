using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CozyVet
{
    /// <summary>Bir eşyanın tek bir stili (Sade / Modern / Süslü).</summary>
    [Serializable]
    public class RoomOption
    {
        public Sprite sprite;
        public Vector2 position;
        public Sprite glow;
        public Vector2 glowPosition;
        [Tooltip("Yataklar: ön kenar ve hayvanın yatma noktası")]
        public Sprite front;
        public Vector2 restPoint;
        [Tooltip("Yatak ve koltuklar: NavMesh engelinin bu stildeki alanı")]
        public Rect footprint;
        public Sprite thumbnail;
        public int price;
    }

    /// <summary>Klinikte görünümü değiştirilebilen tek bir eşya.</summary>
    [Serializable]
    public class RoomSlot
    {
        public string id;
        public string title;
        public Sprite icon;
        public SpriteRenderer target;
        [Tooltip("Eşyanın çevresindeki ışıma. Duvar ve zeminde yoktur, onlar renkle parlar.")]
        public SpriteRenderer glow;
        [Tooltip("Bekleyen hayvanların yattığı eşyalarda dolu")]
        public PetBed bed;
        [Tooltip("Not Walkable engel; boyutu seçilen stile göre değişir (boş olabilir)")]
        public BoxCollider obstacle;
        public RoomOption[] options;
    }

    /// <summary>
    /// Gün sonundaki klinik düzenleme: eşyaya dokun > çevresi parlasın > mini menüden stil seç.
    /// Her eşya kendi başına değişir, böylece stiller karıştırılabilir. Sade stiller baştan bizimdir.
    /// </summary>
    public class RoomManager : MonoBehaviour
    {
        public static readonly string[] StyleNames = { "Sade", "Modern", "Süslü" };

        public ClinicManager clinic;
        public UIManager ui;
        [Tooltip("Dokunma sırasına göre: öndeki eşya önce")]
        public RoomSlot[] slots;

        [Header("Dinamik NavMesh")]
        public ClinicNavigation navigation;

        [Header("Arayüz")]
        public PlacementPad pad;
        public GameObject bar;
        public Button startButton;
        public RoomPopup popup;
        public SpriteRenderer[] sparkles;

        public bool IsOpen => pad.gameObject.activeSelf;
        public RoomSlot Selected { get; private set; }
        /// <summary>Henüz alınmamış, yalnızca denenen stil (-1: yok).</summary>
        public int Preview { get; private set; } = -1;

        float[] sparkleTime;
        bool obstaclesChanged;

        void Awake()
        {
            sparkleTime = new float[sparkles.Length];
            for (int i = 0; i < sparkles.Length; i++)
            {
                sparkleTime[i] = -i * 0.25f;
                sparkles[i].color = Color.clear;
            }
            pad.Tapped += Tap;
            popup.Closed += Deselect;
            popup.Chosen += Choose;
            startButton.onClick.AddListener(() => { Sfx.Play(Sound.Click); clinic.StartNextDay(); });
            SetOpen(false);
        }

        // ------------------------------------------------------------------ Aç / kapat

        /// <summary>Kayıtlı stilleri sahneye uygular (oyun açılırken).</summary>
        public void ApplySaved()
        {
            foreach (RoomSlot slot in slots) Show(slot, Equipped(slot));
        }

        /// <summary>
        /// Yatak ve koltukların boyutu stile göre değişir. Engellerden biri değiştiyse
        /// NavMesh'i oyun sırasında yeniden pişirir (NavMeshSurface.UpdateNavMesh).
        /// </summary>
        public IEnumerator UpdateNavigation()
        {
            if (!obstaclesChanged) yield break;
            obstaclesChanged = false;
            yield return null;
            yield return navigation.Rebake();
        }

        public void Open()
        {
            SetOpen(true);
            StartCoroutine(UIFx.Pop((RectTransform)startButton.transform));
        }

        public void Close()
        {
            Deselect();
            SetOpen(false);
        }

        void SetOpen(bool open)
        {
            pad.gameObject.SetActive(open);
            bar.SetActive(open);
            popup.gameObject.SetActive(false);
            foreach (SpriteRenderer s in sparkles) s.gameObject.SetActive(open);
            foreach (RoomSlot slot in slots) if (slot.glow != null) slot.glow.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ Kayıt

        RoomChoice Choice(RoomSlot slot)
        {
            RoomChoice choice = clinic.Save.room.Find(c => c.slot == slot.id);
            if (choice == null) clinic.Save.room.Add(choice = new RoomChoice { slot = slot.id });
            return choice;
        }

        public int Equipped(RoomSlot slot) => Mathf.Clamp(Choice(slot).style, 0, slot.options.Length - 1);
        public bool Owns(RoomSlot slot, int style) => slot.options[style].price == 0 || Choice(slot).owned.Contains(style);

        // ------------------------------------------------------------------ Seçim

        /// <summary>Dünyadaki bir noktaya dokunuldu.</summary>
        public void Tap(Vector2 world)
        {
            RoomSlot slot = SlotAt(world);
            if (slot == null || slot == Selected) Deselect();
            else Select(slot);
        }

        public RoomSlot SlotAt(Vector2 world)
        {
            foreach (RoomSlot slot in slots)
                if (Hits(slot, world)) return slot;
            return null;
        }

        static bool Hits(RoomSlot slot, Vector2 p)
        {
            switch (slot.id)
            {
                case "masa": return p.y < -1.95f - p.x * p.x * 0.0153f;                       // bankonun kavisli arka kenarı
                case "zemin": return p.y < Mathf.Min(0.02f, 0.02f + (p.x + 3.38f) * 0.51f, 0.02f - (p.x - 3.22f) * 0.33f);
                case "duvar": return true;
                default:
                    Bounds b = slot.target.bounds;
                    return Mathf.Abs(p.x - b.center.x) < b.extents.x - 0.03f && Mathf.Abs(p.y - b.center.y) < b.extents.y - 0.03f;
            }
        }

        public void Select(RoomSlot slot)
        {
            Deselect();
            Selected = slot;
            Sfx.Play(Sound.Click);
            if (slot.glow != null) slot.glow.gameObject.SetActive(true);
            StartCoroutine(UIFx.Pulse(slot.target.transform, slot.glow != null ? 1.05f : 1.004f, 0.25f));
            popup.Open(this, slot);
        }

        public void Deselect()
        {
            if (Selected == null) return;
            RoomSlot slot = Selected;
            Selected = null;
            Preview = -1;
            Show(slot, Equipped(slot)); // alınmayan deneme geri döner
            slot.target.color = Color.white;
            slot.target.transform.localScale = Vector3.one;
            if (slot.glow != null) slot.glow.gameObject.SetActive(false);
            popup.gameObject.SetActive(false);
        }

        /// <summary>Karta dokunuldu: bizimse hemen tak; değilse önce dene, ikinci dokunuşta satın al.</summary>
        public void Choose(int style)
        {
            RoomSlot slot = Selected;
            if (slot == null) return;
            if (Owns(slot, style)) Equip(slot, style, Sound.Good);
            else if (Preview != style)
            {
                Preview = style;
                Show(slot, style);
                Sfx.Play(Sound.Click);
            }
            else if (clinic.TrySpend(slot.options[style].price))
            {
                Choice(slot).owned.Add(style);
                Equip(slot, style, Sound.Success);
                ui.BurstAt(UIManager.WorldToCanvas(popup.Focus), 12);
            }
            else
            {
                Sfx.Play(Sound.Bad);
                popup.Shake();
                ui.Toast("Yeterli Pati Puanın yok.");
            }
            popup.Refresh();
        }

        void Equip(RoomSlot slot, int style, Sound sound)
        {
            Preview = -1;
            Choice(slot).style = style;
            clinic.Save.Save();
            Show(slot, style);
            Sfx.Play(sound);
        }

        void Show(RoomSlot slot, int style)
        {
            RoomOption option = slot.options[style];
            if (slot == Selected && slot.target.sprite != option.sprite)
                StartCoroutine(UIFx.Pulse(slot.target.transform, slot.glow != null ? 1.05f : 1.004f, 0.25f));
            slot.target.sprite = option.sprite;
            slot.target.transform.position = option.position;
            if (slot.bed != null)
            {
                slot.bed.front.sprite = option.front;
                slot.bed.transform.position = option.restPoint;
            }
            if (slot.obstacle != null && (Vector2)slot.obstacle.size != option.footprint.size
                || slot.obstacle != null && (Vector2)slot.obstacle.transform.position != option.footprint.center)
            {
                slot.obstacle.transform.position = option.footprint.center;
                slot.obstacle.size = new Vector3(option.footprint.width, option.footprint.height, 1f);
                obstaclesChanged = true;
            }
            if (slot.glow == null) return;
            slot.glow.sprite = option.glow;
            slot.glow.transform.position = option.glowPosition;
        }

        // ------------------------------------------------------------------ Parıltılar

        void Update()
        {
            if (!IsOpen) return;
            if (Selected != null)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);
                if (Selected.glow != null) Selected.glow.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.65f, 1f, wave));
                else Selected.target.color = Color.Lerp(Color.white, new Color(1f, 0.9f, 0.62f), wave);
            }

            // Seçili eşyanın çevresinde, seçim yoksa rastgele eşyaların üstünde göz kırpan yıldızlar
            for (int i = 0; i < sparkles.Length; i++)
            {
                sparkleTime[i] += Time.deltaTime * (Selected != null ? 1.2f : 0.7f);
                if (sparkleTime[i] >= 1f)
                {
                    sparkleTime[i] = 0f;
                    sparkles[i].transform.position = SparklePoint(Selected);
                }
                float a = Mathf.Sin(Mathf.Clamp01(sparkleTime[i]) * Mathf.PI);
                sparkles[i].color = new Color(1f, 1f, 1f, sparkleTime[i] < 0f ? 0f : a);
                sparkles[i].transform.localScale = Vector3.one * (0.35f + 0.35f * a);
            }
        }

        static readonly List<RoomSlot> items = new List<RoomSlot>();

        Vector2 SparklePoint(RoomSlot slot)
        {
            bool around = slot != null;
            if (!around)
            {
                items.Clear();
                foreach (RoomSlot s in slots) if (s.glow != null && s.id != "masa") items.Add(s);
                slot = items[UnityEngine.Random.Range(0, items.Count)];
            }
            Bounds b = slot.target.bounds;
            Vector2 half = new Vector2(Mathf.Min(b.extents.x, 7f), Mathf.Min(b.extents.y, 3.5f));
            Vector2 offset = new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f));
            if (around) offset /= Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y), 0.01f); // kenarlara taşı
            else offset *= 0.6f;
            return (Vector2)b.center + Vector2.Scale(offset, half);
        }
    }
}
