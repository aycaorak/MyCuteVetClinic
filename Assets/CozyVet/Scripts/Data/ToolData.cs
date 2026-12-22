using UnityEngine;

namespace CozyVet
{
    /// <summary>Bir tedavi aracı: görselleri, açıldığı seviye ve satın alma fiyatı.</summary>
    [CreateAssetMenu(menuName = "Cozy Vet/Araç", fileName = "YeniArac")]
    public class ToolData : ScriptableObject
    {
        public ToolType type;
        public string displayName;
        public string treatmentName;
        [TextArea] public string howTo;
        public Sprite icon;
        [Tooltip("Boşsa araç kilitliyken normal ikon soluk gösterilir")]
        public Sprite lockedIcon;
        [Tooltip("Bu seviyeden önce satın alınamaz")]
        public int unlockLevel = 1;
        [Tooltip("0 ise oyuna açık başlar")]
        public int price;
    }
}