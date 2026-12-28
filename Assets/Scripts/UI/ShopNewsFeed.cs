using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DealGame
{
    public class ShopNewsFeed : MonoBehaviour, IPointerClickHandler
    {
        public RectTransform tray;
        public ScrollRect scroll;
        public RectTransform content;
        public Font font;

        bool wantOpen;
        float shown;

        public bool IsOpen => wantOpen;

        public static ShopNewsFeed Create(Transform canvas, Font font)
        {
            var overlay = ShopNewsFactory.Create(font);
            overlay.transform.SetParent(canvas, false);
            var root = overlay.GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            overlay.transform.SetAsLastSibling();
            var feed = overlay.GetComponent<ShopNewsFeed>();
            feed.font = font;
            feed.CloseNow();
            return feed;
        }

        public void Open()
        {
            wantOpen = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ShopNewsFactory.Fill(content, font);
            if (scroll != null)
                scroll.verticalNormalizedPosition = 1f;
            ApplyTray(shown);
        }

        public void Close()
        {
            wantOpen = false;
            if (!gameObject.activeSelf)
                return;
            if (shown <= 0.01f)
                CloseNow();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!wantOpen || eventData == null)
                return;
            var hit = eventData.pointerCurrentRaycast.gameObject;
            if (hit != null && tray != null && hit.transform.IsChildOf(tray))
                return;
            Close();
        }

        void Update()
        {
            float target = wantOpen ? 1f : 0f;
            if (Mathf.Approximately(shown, target))
            {
                if (!wantOpen)
                    CloseNow();
                return;
            }

            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 5.2f);
            ApplyTray(shown);
            if (!wantOpen && shown <= 0.01f)
                CloseNow();
        }

        void ApplyTray(float amount)
        {
            if (tray == null)
                return;
            float width = ShopNewsFactory.TrayWidth;
            float gap = ShopNewsFactory.RightGap;
            tray.anchoredPosition = new Vector2(Mathf.Lerp(width + 24f, -gap, amount), 0f);
        }

        void CloseNow()
        {
            wantOpen = false;
            shown = 0f;
            ApplyTray(0f);
            gameObject.SetActive(false);
        }
    }
}
