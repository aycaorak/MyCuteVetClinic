using UnityEngine;
using UnityEngine.UI;

namespace CozyVet
{
    /// <summary>Mini menüdeki tek stil kartı.</summary>
    public class RoomCard : MonoBehaviour
    {
        public Button button;
        public Image frame;
        public Sprite normalFrame, activeFrame;
        public Image picture;
        public Text title;
        [Tooltip("Para simgesi ve fiyat")]
        public GameObject priceRow;
        public Text price;
        public Text owned;
        [Tooltip("Denenen stilde çıkan yeşil 'SATIN AL' etiketi")]
        public GameObject buyTag;
        public GameObject selectedRibbon;

        static readonly Color Brown = new Color(0.40f, 0.22f, 0.13f), Red = new Color(0.80f, 0.25f, 0.20f);

        public void Refresh(string style, RoomOption option, bool isOwned, bool equipped, bool preview, int paws)
        {
            title.text = style;
            picture.sprite = option.thumbnail;
            frame.sprite = equipped || preview ? activeFrame : normalFrame;
            selectedRibbon.SetActive(equipped);
            owned.gameObject.SetActive(isOwned);
            owned.text = equipped ? "Kullanılıyor" : "Sende var";
            priceRow.SetActive(!isOwned);
            price.text = option.price.ToString("N0");
            price.color = paws >= option.price ? Brown : Red;
            buyTag.SetActive(preview);
        }
    }
}
