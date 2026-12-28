using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DealGame
{
    public class ShopGoodsDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public ShopScreen host;
        public bool fromShelf;
        public int fromIndex;

        RectTransform ghost;
        Canvas canvas;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (host == null || eventData == null)
                return;
            if (eventData.button != PointerEventData.InputButton.Right)
                return;
            if (fromShelf)
                return;
            host.PutOnShelf(fromIndex);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (host == null || eventData == null)
                return;
            if (eventData.button != PointerEventData.InputButton.Left)
                return;
            canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
                return;
            var source = transform as RectTransform;
            var go = new GameObject("拖动", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            go.transform.SetAsLastSibling();
            var image = go.GetComponent<Image>();
            var mine = GetComponent<Image>();
            image.color = mine != null ? mine.color : Color.white;
            image.raycastTarget = false;
            ghost = go.GetComponent<RectTransform>();
            ghost.sizeDelta = source != null ? source.rect.size : new Vector2(72f, 72f);
            ghost.position = source != null ? source.position : eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (ghost != null)
                ghost.position = eventData.position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (ghost == null)
                return;
            ShopDropSlot target = null;
            if (EventSystem.current != null)
            {
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(eventData, hits);
                for (int i = 0; i < hits.Count; i++)
                {
                    target = hits[i].gameObject.GetComponentInParent<ShopDropSlot>();
                    if (target != null)
                        break;
                }
            }

            if (host != null && target != null)
                host.RelocateGoods(fromShelf, fromIndex, target.shelf, target.index);
            if (ghost != null)
                Destroy(ghost.gameObject);
        }
    }
}
