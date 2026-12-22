using UnityEngine;

namespace CozyVet
{
    /// <summary>Tek bir karışık tüy parçası. Konumlar çerçevenin merkezine göredir.</summary>
    [System.Serializable]
    public struct Tangle
    {
        public Sprite sprite;
        [Tooltip("Görselin merkezi")]
        public Vector2 position;
        [Tooltip("Tarağın sürtüleceği yer")]
        public Vector2 focus;
    }

    /// <summary>Bir sahibin ya da hayvanın görselleri. Yeni karakter: Create > Cozy Vet > Karakter.</summary>
    [CreateAssetMenu(menuName = "Cozy Vet/Karakter", fileName = "YeniKarakter")]
    public class CharacterData : ScriptableObject
    {
        public string displayName;
        public bool isPet;
        public Species species;
        public Sprite front;
        public Sprite walk;
        public Sprite sit;
        [Tooltip("Yatan hayvanın baş merkezi (görselin alt ortasına göre, birim)")]
        public Vector2 headSpot;
        [Tooltip("Muayene odasındaki yakın çekim görseli")]
        public Sprite big;
        [Tooltip("Yürüme görseli sola mı bakıyor?")]
        public bool walkFacesLeft;
        [Tooltip("Ödül alınca söylediği söz (hayvanlar için)")]
        public string happyWord;

        [Header("Hayvanlar için: açılma seviyesi ve mini oyunlar")]
        [Tooltip("Bu seviyeden önce kliniğe gelmez")]
        public int unlockLevel = 1;
        public Sprite pawScene;
        public Sprite feverScene;
        [Tooltip("Patideki yaralar (çerçevenin merkezine göre)")]
        public Vector2[] woundSpots;
        public Vector2 thermometerSpot;
        public Vector2 mouthSpot;
        [Tooltip("Taranmış hali (tarama başında) ve parıltılı bitiş hali")]
        public Sprite combScene;
        public Sprite combDoneScene;
        [Tooltip("Taranmış halin üstüne binen karışık tüy parçaları")]
        public Tangle[] tangles;
    }
}
