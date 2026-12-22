using UnityEngine;
using UnityEngine.UI;

namespace CozyVet
{
    /// <summary>Tedavi Rehberi penceresindeki tek bir araç kartı (satın alma burada yapılır).</summary>
    public class ToolShopCard : MonoBehaviour
    {
        public Image picture;
        public Text title;
        public Text howTo;
        public Text state;
        public Button button;
        public Text price;

        public ToolData Tool { get; private set; }

        public void Set(ToolData tool)
        {
            Tool = tool;
            title.text = tool.treatmentName;
            howTo.text = tool.howTo;
            price.text = tool.price.ToString();
        }

        public void Refresh(ClinicManager clinic)
        {
            bool owned = clinic.Owns(Tool.type), levelOk = clinic.Level >= Tool.unlockLevel;
            picture.sprite = owned || Tool.lockedIcon == null ? Tool.icon : Tool.lockedIcon;
            button.gameObject.SetActive(!owned && levelOk);
            button.interactable = clinic.CanBuy(Tool);
            state.gameObject.SetActive(owned || !levelOk);
            state.text = owned ? "Açık" : $"Açılış: Seviye {Tool.unlockLevel}";
        }
    }
}