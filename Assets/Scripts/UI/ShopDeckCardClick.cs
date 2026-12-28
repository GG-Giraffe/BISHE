using UnityEngine;
using UnityEngine.EventSystems;

namespace DealGame
{
    public class ShopDeckCardClick : MonoBehaviour, IPointerClickHandler
    {
        public ShopDeckBuilder host;
        public CardDefinition card;
        public bool removeOnly;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (host == null || card == null || eventData == null)
                return;
            if (eventData.button == PointerEventData.InputButton.Right)
            {
                host.Remove(card);
                return;
            }

            if (eventData.button != PointerEventData.InputButton.Left)
                return;
            if (removeOnly)
                host.Remove(card);
            else
                host.Add(card);
        }
    }
}
