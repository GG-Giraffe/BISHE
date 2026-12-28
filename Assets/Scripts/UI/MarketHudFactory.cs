using UnityEngine;
using UnityEngine.UI;

namespace DealGame
{
    public static class MarketHudFactory
    {
        static readonly Color Backdrop = new Color(0.82f, 0.84f, 0.86f, 1f);
        static readonly Color Paper = new Color(0.95f, 0.91f, 0.82f, 1f);
        static readonly Color Stall = new Color(0.86f, 0.78f, 0.62f, 1f);
        static readonly Color Cart = new Color(0.93f, 0.86f, 0.72f, 1f);
        static readonly Color Slot = new Color(0.93f, 0.88f, 0.76f, 1f);
        static readonly Color Ink = new Color(0.16f, 0.11f, 0.08f, 1f);
        static readonly Color Gold = new Color(0.80f, 0.64f, 0.36f, 1f);
        static readonly Color Buy = new Color(0.55f, 0.72f, 0.42f, 1f);

        public static GameObject Create(Font font)
        {
            var rootGo = new GameObject("MarketHud", typeof(RectTransform));
            var root = rootGo.GetComponent<RectTransform>();
            root.sizeDelta = new Vector2(1920f, 1080f);

            var back = Panel(root, "背景", Backdrop, true);
            Stretch(back);

            var money = TextOf(root, "资金", 32, Ink, TextAnchor.MiddleRight);
            money.text = "资金  500";
            Place(money.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -28f), new Vector2(320f, 56f));

            var close = ButtonOf(root, "关闭", "关闭", new Color(0.42f, 0.24f, 0.2f, 1f), Paper, font, 26);
            Place(close.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -28f), new Vector2(140f, 56f));

            var stall = Panel(root, "货架", Stall, false);
            Place(stall, new Vector2(0.58f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 360f));
            for (int i = 0; i < 3; i++)
            {
                var goods = ButtonOf(stall, "商品" + (i + 1), "材料" + (i + 1), Slot, Ink, font, 26);
                Place(goods.GetComponent<RectTransform>(), new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.5f), new Vector2(-240f + i * 240f, 10f), new Vector2(200f, 220f));
                var goodsName = goods.transform.Find("商品" + (i + 1) + "文本") as RectTransform;
                if (goodsName != null)
                    Place(goodsName, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(180f, 56f));
                var price = TextOf(goods.transform, "售价", 24, new Color(0.45f, 0.32f, 0.12f, 1f), TextAnchor.MiddleCenter);
                price.text = "20";
                Place(price.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(160f, 40f));
            }

            var detail = Panel(root, "详情", Paper, false);
            Place(detail, new Vector2(0.58f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(760f, 220f));
            var icon = Panel(detail, "图标", new Color(0.75f, 0.75f, 0.75f, 1f), false);
            Place(icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(150f, 160f));
            var name = TextOf(detail, "商品名", 30, Ink, TextAnchor.MiddleLeft);
            name.text = "商品名称";
            Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(196f, -24f), new Vector2(280f, 44f));
            var quality = TextOf(detail, "品质", 18, new Color(0.45f, 0.45f, 0.45f, 1f), TextAnchor.MiddleLeft);
            quality.text = string.Empty;
            Place(quality.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(480f, -30f), new Vector2(80f, 36f));
            var body = TextOf(detail, "商品说明", 22, Ink, TextAnchor.UpperLeft);
            body.text = "点选货架上的材料。";
            Place(body.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(196f, -78f), new Vector2(320f, 80f));
            var add = ButtonOf(detail, "加入清单", "加入清单", Buy, Ink, font, 24);
            Place(add.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 20f), new Vector2(180f, 56f));

            var list = Panel(root, "清单", Cart, true);
            Place(list, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 10f), new Vector2(400f, 820f));
            var title = TextOf(list, "清单标题", 32, Ink, TextAnchor.MiddleCenter);
            title.text = "清单";
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(200f, 48f));
            var scrollGo = new GameObject("滚动", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollGo.transform.SetParent(list, false);
            var viewport = scrollGo.GetComponent<RectTransform>();
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(20f, 100f);
            viewport.offsetMax = new Vector2(-20f, -72f);
            var hit = scrollGo.GetComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0.01f);
            hit.raycastTarget = true;
            var rowsGo = new GameObject("条目", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            rowsGo.transform.SetParent(scrollGo.transform, false);
            var rows = rowsGo.GetComponent<RectTransform>();
            rows.anchorMin = new Vector2(0f, 1f);
            rows.anchorMax = new Vector2(1f, 1f);
            rows.pivot = new Vector2(0.5f, 1f);
            rows.anchoredPosition = Vector2.zero;
            rows.sizeDelta = new Vector2(0f, 0f);
            var layout = rowsGo.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 10f;
            layout.padding = new RectOffset(0, 0, 4, 4);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = rowsGo.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.content = rows;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            var total = TextOf(list, "总计", 26, Ink, TextAnchor.MiddleLeft);
            total.text = "总计  0";
            Place(total.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 28f), new Vector2(180f, 56f));
            var buy = ButtonOf(list, "购买", "购买", Gold, Ink, font, 26);
            Place(buy.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 24f), new Vector2(140f, 56f));
            return rootGo;
        }

        static RectTransform Panel(Transform parent, string name, Color color, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return go.GetComponent<RectTransform>();
        }

        static Text TextOf(Transform parent, string name, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = null;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.fontStyle = FontStyle.Bold;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        static Button ButtonOf(Transform parent, string name, string label, Color background, Color foreground, Font font, int size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = background;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var text = TextOf(go.transform, name + "文本", size, foreground, TextAnchor.MiddleCenter);
            text.font = font;
            text.text = label;
            Stretch(text.rectTransform);
            return button;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
