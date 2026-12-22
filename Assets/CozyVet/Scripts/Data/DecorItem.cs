using UnityEngine;

namespace CozyVet
{
    /// <summary>Dükkândan alınıp kliniğe yerleştirilen eşya. Yeni eşya: Create > Cozy Vet > Dekor.</summary>
    [CreateAssetMenu(menuName = "Cozy Vet/Dekor", fileName = "YeniDekor")]
    public class DecorItem : ScriptableObject
    {
        public string id;
        public string title;
        public int price;
        public Sprite sprite;
        [Tooltip("Dünya birimi cinsinden yükseklik")]
        public float height = 1.5f;
        [Tooltip("Zeminde kapladığı alan; NavMesh bu alanı engel sayar")]
        public Vector2 footprint = new Vector2(0.6f, 0.3f);
        [Tooltip("İşaretliyse yeni bir bekleme koltuğu olur")]
        public bool isSeat;
    }
}
