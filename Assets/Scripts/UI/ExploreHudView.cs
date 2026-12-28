using UnityEngine;
using UnityEngine.UI;

namespace DealGame
{
    public class ExploreHudView : MonoBehaviour
    {
        public Text dayText;
        public Text timeText;
        public Text moneyText;
        public Image[] actionSlots = new Image[4];
        public Sprite actionFull;
        public Sprite actionEmpty;
        public RectTransform actionFill;
        public Text actionText;
        public RectTransform bagFill;
        public Text bagText;
        public RectTransform mapRoot;
        public Button closeButton;
        public RectTransform detailRoot;
        public Text detailTitle;
        public Text detailBody;
        public RectTransform jobRow;
        public Button chooseButton;
        public Button closeDetailButton;
        public Button warehouseButton;
        public RectTransform inventoryRoot;
        public Text inventoryTitle;
        public Text inventoryCountText;
        public Button inventorySwitchButton;
        public Button inventoryCloseButton;
        public Button inventoryPrevButton;
        public Button inventoryNextButton;
    }
}
