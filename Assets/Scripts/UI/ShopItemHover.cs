using UnityEngine;
using UnityEngine.EventSystems;

namespace DealGame
{
    public class ShopItemHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public ShopScreen host;
        public string itemName;
        public int sellPrice;

        public void Bind(ShopScreen owner, string name, int price)
        {
            host = owner;
            itemName = name;
            sellPrice = price;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (host != null)
                host.ShowItemTip(itemName, sellPrice, transform as RectTransform);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (host != null)
                host.HideItemTip();
        }
    }
}
