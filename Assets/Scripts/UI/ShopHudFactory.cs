using UnityEngine;
using UnityEngine.UI;

namespace DealGame
{
    public static class ShopHudFactory
    {
        static readonly Color Panel = new Color(0.20f, 0.15f, 0.12f, 1f);
        static readonly Color Paper = new Color(0.95f, 0.89f, 0.78f, 1f);
        static readonly Color Ink = new Color(0.16f, 0.11f, 0.08f, 1f);
        static readonly Color Gold = new Color(0.80f, 0.64f, 0.36f, 1f);
        static readonly Color Muted = new Color(0.73f, 0.64f, 0.52f, 1f);
        static readonly Color Slot = new Color(0.93f, 0.86f, 0.74f, 1f);
        const int InventorySlots = 7;

        public static GameObject Create(Font font)
        {
            var panel = new GameObject("ShopHud", typeof(RectTransform), typeof(ShopHudView));
            var view = panel.GetComponent<ShopHudView>();
            var root = panel.GetComponent<RectTransform>();
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(1920f, 1080f);

            var date = PanelOf(root, "日期", Paper);
            Place(date, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(118f, 118f));
            var dayCaption = Label(date, font, "日期标题", 18, Muted, TextAnchor.MiddleCenter, FontStyle.Normal);
            dayCaption.text = "日期";
            Place(dayCaption.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(90f, 24f));
            view.dayText = Label(date, font, "日期数字", 54, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            view.dayText.text = "1";
            Place(view.dayText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(100f, 68f));

            var stats = PanelOf(root, "时间金钱", Panel);
            Place(stats, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(162f, -24f), new Vector2(240f, 118f));
            view.timeText = Label(stats, font, "时间", 32, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            view.timeText.text = "08:00";
            Place(view.timeText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(208f, 46f));
            view.moneyText = Label(stats, font, "金钱", 28, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            view.moneyText.text = "0";
            Place(view.moneyText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 12f), new Vector2(208f, 42f));

            view.deckButton = CornerButton(root, font, "卡组", new Vector2(1f, 1f), new Vector2(-28f, -24f));
            view.warehouseButton = CornerButton(root, font, "仓库", new Vector2(1f, 1f), new Vector2(-28f, -148f));
            view.infoButton = CornerButton(root, font, "资讯", new Vector2(1f, 1f), new Vector2(-28f, -272f));
            view.businessButton = CornerButton(root, font, "经营", new Vector2(0f, 0f), new Vector2(28f, 334f));
            view.exploreButton = CornerButton(root, font, "探索", new Vector2(0f, 0f), new Vector2(28f, 210f));

            var bar = PanelOf(root, "物品栏", Panel);
            Place(bar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(80f, 18f), new Vector2(1180f, 168f));
            var title = Label(bar, font, "物品栏标题", 22, Muted, TextAnchor.MiddleLeft, FontStyle.Normal);
            title.text = "物品栏";
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -8f), new Vector2(120f, 28f));

            var previous = MakeButton(bar, font, "上一页", "<", Gold, Ink, 28);
            Place(previous.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, -8f), new Vector2(52f, 92f));

            const float slot = 112f;
            const float gap = 14f;
            float row = InventorySlots * slot + (InventorySlots - 1) * gap;
            float origin = -row * 0.5f + slot * 0.5f;
            for (int i = 0; i < InventorySlots; i++)
            {
                var cell = PanelOf(bar, "物品格" + (i + 1), Slot);
                Place(cell, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(origin + i * (slot + gap), -8f), new Vector2(slot, 118f));
            }

            var next = MakeButton(bar, font, "下一页", ">", Gold, Ink, 28);
            Place(next.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, -8f), new Vector2(52f, 92f));

            view.inventoryCountText = Label(bar, font, "物品数量", 22, Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            view.inventoryCountText.text = "0/" + InventorySlots;
            Place(view.inventoryCountText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -8f), new Vector2(90f, 28f));
            return panel;
        }

        static Button CornerButton(Transform parent, Font font, string label, Vector2 anchor, Vector2 position)
        {
            var pivot = anchor;
            var button = MakeButton(parent, font, label, label, Panel, Paper, 26);
            Place(button.GetComponent<RectTransform>(), anchor, pivot, position, new Vector2(108f, 108f));
            return button;
        }

        static RectTransform PanelOf(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go.GetComponent<RectTransform>();
        }

        static Text Label(Transform parent, Font font, string objectName, int size, Color color, TextAnchor anchor, FontStyle style)
        {
            var go = new GameObject(string.IsNullOrEmpty(objectName) ? "文本" : objectName, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.supportRichText = false;
            return text;
        }

        static Button MakeButton(Transform parent, Font font, string objectName, string label, Color background, Color foreground, int size)
        {
            var go = new GameObject(string.IsNullOrEmpty(objectName) ? "按钮" : objectName, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = background;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var text = Label(go.transform, font, objectName + "文本", size, foreground, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(text.rectTransform);
            text.text = label;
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
