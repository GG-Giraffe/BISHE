using UnityEngine;
using UnityEngine.EventSystems;

namespace DealGame
{
    public class ShopSpotClick : MonoBehaviour, IPointerClickHandler
    {
        public enum Kind
        {
            Shop,
            Boat,
            Shelf,
            Mail
        }

        public ShopScreen host;
        public Kind kind;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (host == null)
                return;
            switch (kind)
            {
                case Kind.Shop:
                    host.OpenBusiness();
                    break;
                case Kind.Boat:
                    host.OpenExplore();
                    break;
                case Kind.Shelf:
                    host.ToggleWarehouse();
                    break;
                case Kind.Mail:
                    host.ToggleNews();
                    break;
            }
        }
    }
}
