using System.Collections;
using UnityEngine;

namespace CozyVet
{
    /// <summary>
    /// TAKİPÇİ AJAN: Evcil hayvan, sahibinin Transform'unu küçük bir ofset ve
    /// stoppingDistance ile NavMesh üzerinde takip eder.
    /// </summary>
    [RequireComponent(typeof(AgentBody))]
    public class PetFollower : MonoBehaviour
    {
        public float followOffset = 0.75f;
        public float stoppingDistance = 0.15f;
        public float repathInterval = 0.12f;

        public AgentBody Body { get; private set; }

        Transform leader;
        AgentBody leaderBody;
        Vector2 heading = Vector2.right;
        float nextRepath;
        bool following;

        void Awake() => Body = GetComponent<AgentBody>();

        public void Follow(AgentBody owner)
        {
            leaderBody = owner;
            leader = owner.transform;
            following = true;
        }

        public void StopFollowing() => following = false;

        void Update()
        {
            if (!following || leader == null || !Body.Agent.isOnNavMesh || Time.time < nextRepath) return;
            nextRepath = Time.time + repathInterval;

            if (leaderBody.IsMoving) heading = leaderBody.Agent.velocity.normalized;

            // Sahibin hemen arkasındaki nokta
            Vector2 target = (Vector2)leader.position - heading * followOffset;
            Body.Agent.stoppingDistance = stoppingDistance;
            Body.Agent.SetDestination(AgentBody.ClosestOnNavMesh(target));
        }

        /// <summary>Takibi bırakıp koltuğun yanındaki yatağa gider ve içine yatar.</summary>
        public IEnumerator GoRest(Seat seat)
        {
            StopFollowing();
            yield return Body.WalkTo(seat.petRest.position);
            Vector2 target = seat.bed != null ? seat.bed.RestPoint(Body.Data) : Body.Position;
            yield return Body.HopAndSit(target, seat.bed);
        }
    }
}
