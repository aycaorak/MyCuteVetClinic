using UnityEngine;

namespace CozyVet
{
    /// <summary>
    /// Bekleyen hayvanın yattığı sahne eşyası (yatak ya da kedi evi). Hayvan, yatağın arkası ile
    /// ön kenarının (front) arasına çizilir; böylece gerçekten içine yatmış görünür.
    /// Nesnenin konumu yatma noktasıdır, yatağın stili değişince RoomManager taşır.
    /// </summary>
    public class PetBed : MonoBehaviour
    {
        [Tooltip("Yatağın hayvanın önünde kalan kenarı")]
        public SpriteRenderer front;
        public float petScale = 0.9f;
        [Tooltip("Kedi evi: hayvanın gövdesi yerine başı bu noktaya gelir")]
        public bool showHead;

        public Vector2 RestPoint(CharacterData pet) =>
            (Vector2)transform.position - (showHead ? pet.headSpot * petScale : Vector2.zero);
    }
}
