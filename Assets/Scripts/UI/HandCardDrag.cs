using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DealGame
{
    public class HandCardDrag : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        DealApp app;
        ScrollRect scroll;
        int index;
        bool gestureChosen;
        bool playDragging;
        bool scrollDragging;
        bool enteredZone;
        Transform homeParent;
        int homeSibling;
        Vector2 grabOffset;
        Vector2 dragSize;
        RectTransform rect;

        public void Bind(DealApp owner, int cardIndex, ScrollRect handScroll)
        {
            app = owner;
            index = cardIndex;
            scroll = handScroll;
            rect = (RectTransform)transform;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (playDragging || scrollDragging || app == null || app.CardDragging || app.HandScrolling)
                return;
            app.BeginCardHover(index, rect);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;
            gestureChosen = false;
            playDragging = false;
            scrollDragging = false;
            enteredZone = false;
            if (scroll != null)
                scroll.StopMovement();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || app == null)
                return;

            if (!gestureChosen)
            {
                Vector2 delta = eventData.position - eventData.pressPosition;
                float threshold = 18f;
                if (EventSystem.current != null)
                    threshold = Mathf.Max(threshold, EventSystem.current.pixelDragThreshold);
                if (delta.magnitude < threshold)
                    return;
                gestureChosen = true;
                if (delta.y > Mathf.Abs(delta.x))
                    BeginPlayDrag(eventData);
                else
                    BeginScrollDrag(eventData);
            }

            if (playDragging)
                Follow(eventData);
            else if (scrollDragging && scroll != null)
                scroll.OnDrag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (scrollDragging && scroll != null)
                scroll.OnEndDrag(eventData);

            if (playDragging && app != null)
            {
                bool play = app.CardInPlayZone(rect, eventData.position, eventData.pressEventCamera);
                Transform parent = homeParent;
                int sibling = homeSibling;
                int cardIndex = index;
                playDragging = false;
                if (play && app.DragBlocked)
                {
                    app.CancelBlockedPlay(gameObject, parent, sibling);
                }
                else if (play)
                {
                    app.CompleteCardPlay(cardIndex, gameObject);
                }
                else
                {
                    app.ReturnCardToHand(gameObject, parent, sibling);
                }
            }

            playDragging = false;
            if (scrollDragging && app != null)
                app.SetHandScrolling(false);
            scrollDragging = false;
            if (app != null)
                app.EndCardDrag();
        }

        void BeginScrollDrag(PointerEventData eventData)
        {
            scrollDragging = true;
            if (app != null)
                app.SetHandScrolling(true);
            if (scroll != null)
                scroll.OnBeginDrag(eventData);
        }

        void BeginPlayDrag(PointerEventData eventData)
        {
            playDragging = true;
            homeParent = transform.parent;
            homeSibling = transform.GetSiblingIndex();
            dragSize = rect.rect.size;
            if (dragSize.x < 10f || dragSize.y < 10f)
                dragSize = new Vector2(270f, 378f);

            var layout = GetComponent<LayoutElement>();
            if (layout != null)
                layout.ignoreLayout = true;

            Vector3 world = rect.position;
            RectTransform layer = app.DragLayer;
            transform.SetParent(layer, true);
            if (homeParent is RectTransform homeRect)
                LayoutRebuilder.ForceRebuildLayoutImmediate(homeRect);

            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = dragSize;
            rect.position = world;
            transform.SetAsLastSibling();

            Camera cam = eventData.pressEventCamera;
            if (layer != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, eventData.position, cam, out Vector2 pointerLocal))
                grabOffset = rect.anchoredPosition - pointerLocal;
            else
                grabOffset = Vector2.zero;

            app.BeginCardDrag(index);
            Follow(eventData);
        }

        void Follow(PointerEventData eventData)
        {
            RectTransform layer = app.DragLayer;
            if (layer == null)
                return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, eventData.position, eventData.pressEventCamera, out Vector2 pointerLocal))
                rect.anchoredPosition = pointerLocal + grabOffset;
            bool hot = app.CardInPlayZone(rect, eventData.position, eventData.pressEventCamera);
            if (hot)
                enteredZone = true;
            rect.localScale = Vector3.one * (hot ? 1.06f : 1.03f);
            app.SetPlayZoneHot(hot);
        }
    }
}
