using UnityEngine;

namespace CozyVet
{
    /// <summary>Bir bekleme koltuğu: oturma noktası, NavMesh üzerindeki yaklaşma noktası ve hayvanın yeri.</summary>
    public class Seat : MonoBehaviour
    {
        public Transform ownerSit;
        public Transform ownerApproach;
        [Tooltip("Hayvanın yatağa atlamadan önce durduğu NavMesh noktası")]
        public Transform petRest;
        [Tooltip("Hayvanın yattığı sahne eşyası (boşsa yere uzanır)")]
        public PetBed bed;

        public bool Occupied { get; set; }
    }
}
