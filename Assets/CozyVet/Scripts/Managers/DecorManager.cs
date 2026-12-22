using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace CozyVet
{
    /// <summary>
    /// Dekor dükkânı ve yerleştirme. İki dinamik NavMesh yöntemi kullanır:
    ///  - Sıradan eşyalar: NavMeshObstacle + Carve (NavMesh'te anında delik açar)
    ///  - Yeni koltuklar:  NavMeshSurface.UpdateNavMesh (oyun sırasında yeniden bake)
    /// Ajanlar her iki durumda da rotalarını otomatik yeniler. Yolu tamamen kapatan yerleşim geri alınır.
    /// </summary>
    public class DecorManager : MonoBehaviour
    {
        public ClinicManager clinic;
        public UIManager ui;
        public ClinicNavigation navigation;
        public DecorItem[] items;

        [Header("Yerleştirme arayüzü")]
        public GameObject placementRoot;
        public PlacementPad pad;
        public Button confirmButton;
        public Button cancelButton;
        public SpriteRenderer ghost;

        public bool IsPlacing => placementRoot.activeSelf;

        DecorItem current;
        bool busy;

        void Awake()
        {
            placementRoot.SetActive(false);
            ghost.gameObject.SetActive(false);
            pad.Moved += MoveGhost;
            confirmButton.onClick.AddListener(Confirm);
            cancelButton.onClick.AddListener(CancelPlacement);
        }

        // ------------------------------------------------------------------ Yerleştirme akışı

        public void BeginPlacement(DecorItem item)
        {
            if (clinic.Save.paws < item.price)
            {
                ui.Toast("Yeterli Pati Puanın yok.");
                Sfx.Play(Sound.Bad);
                return;
            }
            current = item;
            ghost.sprite = item.sprite;
            ghost.gameObject.SetActive(true);
            placementRoot.SetActive(true);
            ui.Toast($"{item.title}: sürükleyip yerini seç");
            MoveGhost(new Vector2(-0.6f, -1.2f));
        }

        public void MoveGhost(Vector2 world)
        {
            if (current == null || busy) return;
            ghost.transform.position = world;
            ghost.transform.localScale = Vector3.one * ScaleFor(current, world.y);
            ghost.sortingOrder = AgentBody.DepthOrder(world.y);
            bool ok = CanPlace(current, world);
            ghost.color = ok ? new Color(0.75f, 1f, 0.75f, 0.85f) : new Color(1f, 0.45f, 0.45f, 0.7f);
            confirmButton.interactable = ok;
        }

        public void CancelPlacement()
        {
            if (busy) return;
            current = null;
            placementRoot.SetActive(false);
            ghost.gameObject.SetActive(false);
        }

        void Confirm()
        {
            if (current != null && !busy) StartCoroutine(PlaceRoutine(current, ghost.transform.position));
        }

        IEnumerator PlaceRoutine(DecorItem item, Vector2 position)
        {
            busy = true;
            confirmButton.interactable = false;
            GameObject placed = Create(item, position, out Seat seat);
            ghost.gameObject.SetActive(false);
            yield return ApplyToNavMesh(item);

            bool blocked = !AllRoutesOpen(seat);
            if (blocked)
            {
                placed.SetActive(false);
                Destroy(placed);
                yield return ApplyToNavMesh(item);
                ui.Toast("Burası yolu kapatıyor, başka bir yer dene.");
                Sfx.Play(Sound.Bad);
            }
            else if (!clinic.TrySpend(item.price))
            {
                placed.SetActive(false);
                Destroy(placed);
                yield return ApplyToNavMesh(item);
            }
            else
            {
                clinic.Save.decor.Add(new PlacedDecor { id = item.id, position = position });
                clinic.Save.Save();
                if (seat != null) clinic.seats.Register(seat);
                Sfx.Play(Sound.Coin);
                ui.Toast($"{item.title} yerleştirildi!");
            }

            busy = false;
            if (blocked)
            {
                ghost.gameObject.SetActive(true);
                MoveGhost(position);
            }
            else CancelPlacement();
        }

        IEnumerator ApplyToNavMesh(DecorItem item)
        {
            yield return null;
            if (item.isSeat) yield return navigation.Rebake();
            else yield return new WaitForSeconds(0.15f); // carve işlemi birkaç karede uygulanır
            yield return null;
        }

        // ------------------------------------------------------------------ Kurallar

        static float ScaleFor(DecorItem item, float y) => item.height / item.sprite.bounds.size.y * AgentBody.DepthScale(y);

        static bool CanPlace(DecorItem item, Vector2 p)
        {
            Vector2 half = item.footprint * 0.5f * AgentBody.DepthScale(p.y);
            for (int x = -1; x <= 1; x++)
                for (int y = 0; y <= 1; y++)
                    if (!NavMesh.SamplePosition(p + new Vector2(x * half.x, y * half.y * 2f), out _, 0.1f, NavMesh.AllAreas))
                        return false;

            foreach (AgentBody body in AgentBody.All)
            {
                Vector2 d = body.Position - (p + Vector2.up * half.y);
                if (Mathf.Abs(d.x) < half.x + 0.2f && Mathf.Abs(d.y) < half.y + 0.2f) return false;
            }
            return true;
        }

        bool AllRoutesOpen(Seat newSeat)
        {
            Vector2 start = clinic.entrance.position;
            if (!ClinicNavigation.IsReachable(start, clinic.examDoor.position)) return false;
            if (!ClinicNavigation.IsReachable(start, clinic.counter.position)) return false;
            foreach (Seat s in clinic.seats.seats)
                if (!ClinicNavigation.IsReachable(start, s.ownerApproach.position)) return false;
            return newSeat == null || ClinicNavigation.IsReachable(start, newSeat.ownerApproach.position);
        }

        // ------------------------------------------------------------------ Nesne oluşturma

        GameObject Create(DecorItem item, Vector2 position, out Seat seat)
        {
            float depth = AgentBody.DepthScale(position.y);
            var go = new GameObject("Dekor_" + item.id);
            go.transform.SetParent(navigation.transform, false);
            go.transform.SetPositionAndRotation(position, Quaternion.identity);

            var visual = new GameObject("Gorsel").AddComponent<SpriteRenderer>();
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = Vector3.one * ScaleFor(item, position.y);
            visual.sprite = item.sprite;
            visual.sortingOrder = AgentBody.DepthOrder(position.y);

            Vector3 size = new Vector3(item.footprint.x * depth, item.footprint.y * depth, 1f);
            Vector3 center = new Vector3(0f, size.y * 0.5f, 0f);

            seat = null;
            if (item.isSeat)
            {
                var box = go.AddComponent<BoxCollider>();
                box.size = size;
                box.center = center;
                var modifier = go.AddComponent<Unity.AI.Navigation.NavMeshModifier>();
                modifier.overrideArea = true;
                modifier.area = 1; // Not Walkable

                seat = go.AddComponent<Seat>();
                seat.ownerSit = Point(go, "Oturma", new Vector2(0f, -0.02f) * depth);
                seat.ownerApproach = Point(go, "Yaklasma", new Vector2(0f, -0.3f) * depth);
                seat.petRest = Point(go, "Hayvan", new Vector2(1.05f, -0.25f) * depth);
            }
            else
            {
                var obstacle = go.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.size = size;
                obstacle.center = center;
                obstacle.carving = true;
                obstacle.carveOnlyStationary = false;
            }
            return go;
        }

        static Transform Point(GameObject parent, string name, Vector2 offset)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent.transform, false);
            t.localPosition = offset;
            return t;
        }

        /// <summary>Kayıtlı eşyaları oyun açılırken geri koyar.</summary>
        public IEnumerator RestoreSaved()
        {
            bool rebake = false;
            foreach (PlacedDecor saved in clinic.Save.decor)
            {
                DecorItem item = Array.Find(items, i => i.id == saved.id);
                if (item == null) continue;
                Create(item, saved.position, out Seat seat);
                if (seat == null) continue;
                clinic.seats.Register(seat);
                rebake = true;
            }
            if (rebake)
            {
                yield return null;
                yield return navigation.Rebake();
            }
        }
    }
}
