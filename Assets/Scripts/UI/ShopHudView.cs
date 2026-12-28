using UnityEngine;
using UnityEngine.UI;

namespace DealGame
{
    public class ShopHudView : MonoBehaviour
    {
        public Text dayText;
        public Text moneyText;
        public Image[] actionSlots = new Image[4];
        public Sprite actionFull;
        public Sprite actionEmpty;
        public Image shopSlot;
        public Image shelfSlot;
        public RectTransform[] shelfSlots = new RectTransform[3];
        public Image boatSlot;
        public Image newsSlot;
        public Button deckButton;
        public RectTransform inventoryRoot;
        public Text inventoryCountText;
        public Button inventoryPrevButton;
        public Button inventoryNextButton;
        public Button inventoryCloseButton;
    }
}
