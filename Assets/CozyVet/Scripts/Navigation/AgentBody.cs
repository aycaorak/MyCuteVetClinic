using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace CozyVet
{
    public enum Pose { Idle, Sit }

    /// <summary>
    /// 2D NavMesh ajanının gövdesi: NavMeshAgent'ı XY düzleminde kullanır,
    /// hıza göre doğru görseli seçer, derinliğe göre ölçek ve çizim sırası verir.
    /// Sahip (PatientAgent) ve hayvan (PetFollower) bu bileşeni ortak kullanır.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class AgentBody : MonoBehaviour
    {
        /// <summary>Sahnedeki tüm ajanlar (yerleştirme kontrolü ve rota gösterimi için).</summary>
        public static readonly List<AgentBody> All = new List<AgentBody>();

        public SpriteRenderer visual;
        public SpriteRenderer shadow;
        public float baseSpeed = 1.9f;

        public CharacterData Data { get; private set; }
        public NavMeshAgent Agent { get; private set; }
        public Vector2 Position => transform.position;
        public bool IsMoving => Agent.enabled && Agent.velocity.sqrMagnitude > 0.02f;

        Pose pose;
        float alpha = 1f;
        float walkTime;
        float hopHeight;
        PetBed bed;      // içine yatılan yatak
        float bedBlend;  // 0: yerde, 1: yatakta
        float excitedUntil;

        void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            // 2D KURULUM: ajan XY düzleminde kalsın, Unity onu 3D'ye göre döndürmesin.
            Agent.updateRotation = false;
            Agent.updateUpAxis = false;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Init(CharacterData data, Vector2 position)
        {
            Data = data;
            visual.sprite = data.front;
            PlaceOnNavMesh(position);
            SetAlpha(0f);
        }

        /// <summary>Ajanı verilen noktaya en yakın NavMesh konumuna koyar ve etkinleştirir.</summary>
        public void PlaceOnNavMesh(Vector2 position)
        {
            Agent.enabled = false;
            transform.position = ClosestOnNavMesh(position);
            Agent.enabled = true;
            pose = Pose.Idle;
        }

        public static Vector3 ClosestOnNavMesh(Vector2 position, float maxDistance = 1.5f)
        {
            return NavMesh.SamplePosition(position, out NavMeshHit hit, maxDistance, NavMesh.AllAreas)
                ? hit.position
                : (Vector3)position;
        }

        /// <summary>NavMesh üzerinde hedefe yürür; hedefe varınca biter.</summary>
        public IEnumerator WalkTo(Vector2 target, float tolerance = 0.08f)
        {
            Vector3 goal = ClosestOnNavMesh(target);
            Agent.isStopped = false;
            Agent.stoppingDistance = 0.02f;
            Agent.SetDestination(goal);
            float stuck = 0f;

            while (true)
            {
                yield return null;
                if (Agent.pathPending) continue;
                float distance = Vector2.Distance(transform.position, goal);
                if (distance <= tolerance) break;

                // Kalabalıkta takılırsa rotayı yeniden hesapla; hedefin dibindeyse vardı say.
                stuck = Agent.velocity.sqrMagnitude < 0.01f ? stuck + Time.deltaTime : 0f;
                if (stuck > 1f)
                {
                    if (distance < 0.45f) break;
                    goal = ClosestOnNavMesh(target);
                    Agent.SetDestination(goal);
                    stuck = 0f;
                }
            }
            Agent.ResetPath();
        }

        /// <summary>NavMesh dışındaki koltuğa/mindere zıplayıp oturur.</summary>
        public IEnumerator HopAndSit(Vector2 seat, PetBed petBed = null)
        {
            Agent.enabled = false;
            bed = petBed;
            yield return Hop(seat, 0f, 1f);
            pose = Pose.Sit;
        }

        /// <summary>Koltuktan kalkıp NavMesh'e geri döner.</summary>
        public IEnumerator StandUp(Vector2 floor)
        {
            pose = Pose.Idle;
            Vector3 target = ClosestOnNavMesh(floor);
            yield return Hop(target, 1f, 0f);
            bed = null;
            PlaceOnNavMesh(target);
        }

        IEnumerator Hop(Vector2 target, float blendFrom, float blendTo)
        {
            Vector2 from = transform.position;
            const float duration = 0.35f;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                transform.position = Vector2.Lerp(from, target, k);
                hopHeight = Mathf.Sin(k * Mathf.PI) * 0.25f;
                bedBlend = Mathf.Lerp(blendFrom, blendTo, k);
                yield return null;
            }
            hopHeight = 0f;
            bedBlend = blendTo;
            transform.position = target;
        }

        public IEnumerator FadeTo(float target, float duration = 0.35f)
        {
            float from = alpha;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                SetAlpha(Mathf.Lerp(from, target, t / duration));
                yield return null;
            }
            SetAlpha(target);
        }

        void SetAlpha(float a)
        {
            alpha = a;
            visual.color = new Color(1, 1, 1, a);
            shadow.color = new Color(1, 1, 1, a);
        }

        /// <summary>Mutlulukla zıplama (kurabiye yiyince).</summary>
        public void Excite(float seconds) => excitedUntil = Time.time + seconds;

        /// <summary>Lobi görseli perspektifli: arkadaki karakter küçük, öndeki büyük görünür.</summary>
        public static float DepthScale(float y) => Mathf.Lerp(1.17f, 0.82f, Mathf.InverseLerp(-1.9f, -0.2f, y));

        public static int DepthOrder(float y) => Mathf.RoundToInt(-y * 100f);

        void LateUpdate()
        {
            if (Data == null) return;

            float scale = DepthScale(transform.position.y);
            bool inBed = bed != null && bedBlend > 0.5f;
            if (bed != null) scale = Mathf.Lerp(scale, bed.petScale, bedBlend);
            float bounce = hopHeight, tilt = 0f;

            if (pose == Pose.Sit)
            {
                visual.sprite = Data.sit;
                visual.flipX = false;
            }
            else if (IsMoving)
            {
                Agent.speed = baseSpeed * scale;
                walkTime += Time.deltaTime * 9f;
                visual.sprite = Data.walk;
                if (Mathf.Abs(Agent.velocity.x) > 0.15f)
                    visual.flipX = Agent.velocity.x > 0f == Data.walkFacesLeft;
                bounce += Mathf.Abs(Mathf.Sin(walkTime)) * 0.06f;
                tilt = Mathf.Sin(walkTime) * 3f;
            }
            else
            {
                visual.sprite = Data.front;
                visual.flipX = false;
            }

            if (Time.time < excitedUntil)
                bounce += Mathf.Abs(Mathf.Sin(Time.time * 10f)) * 0.22f;

            visual.transform.localScale = Vector3.one * scale;
            visual.transform.localPosition = new Vector3(0, bounce, 0);
            visual.transform.localRotation = Quaternion.Euler(0, 0, tilt);
            visual.sortingOrder = inBed ? bed.front.sortingOrder - 1 : DepthOrder(transform.position.y);
            shadow.enabled = !inBed;
            shadow.transform.localScale = new Vector3(scale * 0.9f, scale * 0.6f, 1f);
            shadow.sortingOrder = visual.sortingOrder - 1;
        }
    }
}
