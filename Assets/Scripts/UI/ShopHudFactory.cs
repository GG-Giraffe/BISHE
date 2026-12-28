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
        public const int WarehouseCapacity = 24;
        public const int WarehousePageSize = 8;

        public static GameObject Create(Font font)
        {
            var panel = new GameObject("ShopHud", typeof(RectTransform), typeof(ShopHudView));
            var view = panel.GetComponent<ShopHudView>();
            var root = panel.GetComponent<RectTransform>();
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(1920f, 1080f);

            view.dayText = Label(root, font, "天数", 58, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            view.dayText.text = "DAY 1";
            Place(view.dayText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -28f), new Vector2(360f, 72f));
            view.moneyText = Label(root, font, "资金", 28, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            view.moneyText.text = "资金    000000";
            Place(view.moneyText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -100f), new Vector2(360f, 40f));
            view.actionFull = Resources.Load<Sprite>(ActionMarks.FullPath);
            view.actionEmpty = Resources.Load<Sprite>(ActionMarks.EmptyPath);
            view.actionSlots = new Image[4];
            for (int i = 0; i < view.actionSlots.Length; i++)
            {
                view.actionSlots[i] = Picture(root, "行动" + (i + 1), Color.white);
                view.actionSlots[i].sprite = view.actionFull;
                Place(view.actionSlots[i].rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f + i * 52f, -156f), new Vector2(40f, 52f));
            }

            view.shopSlot = Picture(root, "商店", new Color(0.76f, 0.45f, 0.32f, 1f));
            Place(view.shopSlot.rectTransform, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 260f));
            view.shopSlot.gameObject.AddComponent<ShopSpotClick>().kind = ShopSpotClick.Kind.Shop;
            Caption(view.shopSlot.transform, font, "商店\n经营", 28);
            Layer(view.shopSlot.gameObject, 0);

            view.shelfSlot = Picture(root, "货架", new Color(0.62f, 0.44f, 0.26f, 1f));
            Place(view.shelfSlot.rectTransform, new Vector2(0.72f, 0.48f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 120f));
            view.shelfSlot.gameObject.AddComponent<ShopSpotClick>().kind = ShopSpotClick.Kind.Shelf;
            Caption(view.shelfSlot.transform, font, "货架\n仓库", 24);
            Layer(view.shelfSlot.gameObject, 3);
            view.shelfSlots = new RectTransform[3];
            for (int i = 0; i < view.shelfSlots.Length; i++)
                view.shelfSlots[i] = ShelfCell(view.shelfSlot.transform, i);

            view.boatSlot = Picture(root, "船", new Color(0.42f, 0.55f, 0.36f, 1f));
            Place(view.boatSlot.rectTransform, new Vector2(0.24f, 0.28f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 120f));
            view.boatSlot.gameObject.AddComponent<ShopSpotClick>().kind = ShopSpotClick.Kind.Boat;
            Caption(view.boatSlot.transform, font, "船\n探索", 24);
            Layer(view.boatSlot.gameObject, 10);

            view.newsSlot = Picture(root, "资讯", new Color(0.55f, 0.42f, 0.32f, 1f));
            Place(view.newsSlot.rectTransform, new Vector2(0.385f, 0.28f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 120f));
            view.newsSlot.gameObject.AddComponent<ShopSpotClick>().kind = ShopSpotClick.Kind.Mail;
            Caption(view.newsSlot.transform, font, "资讯", 24);
            view.newsSlot.gameObject.SetActive(false);

            view.deckButton = CornerButton(root, font, "卡组", new Vector2(1f, 0f), new Vector2(-28f, 28f));

            var bar = PanelOf(root, "物品栏", Panel);
            view.inventoryRoot = bar;
            Place(bar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(80f, 18f), new Vector2(1180f, 168f));
            bar.gameObject.SetActive(false);
            var title = Label(bar, font, "物品栏标题", 22, Muted, TextAnchor.MiddleLeft, FontStyle.Normal);
            title.text = "物品栏";
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -8f), new Vector2(120f, 28f));

            view.inventoryPrevButton = MakeButton(bar, font, "上一页", "<", Gold, Ink, 28);
            Place(view.inventoryPrevButton.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, -8f), new Vector2(52f, 92f));

            const float slot = 104f;
            const float gap = 12f;
            float row = WarehousePageSize * slot + (WarehousePageSize - 1) * gap;
            float origin = -row * 0.5f + slot * 0.5f;
            for (int i = 0; i < WarehousePageSize; i++)
            {
                var cell = PanelOf(bar, "物品格" + (i + 1), Slot);
                Place(cell, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(origin + i * (slot + gap), -8f), new Vector2(slot, 118f));
            }

            view.inventoryNextButton = MakeButton(bar, font, "下一页", ">", Gold, Ink, 28);
            Place(view.inventoryNextButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, -8f), new Vector2(52f, 92f));

            view.inventoryCloseButton = MakeButton(bar, font, "关闭仓库", "×", new Color(0.42f, 0.24f, 0.2f, 1f), Paper, 24);
            var closeMark = view.inventoryCloseButton.GetComponentInChildren<Text>();
            closeMark.fontStyle = FontStyle.Normal;
            closeMark.alignByGeometry = true;
            closeMark.horizontalOverflow = HorizontalWrapMode.Overflow;
            closeMark.verticalOverflow = VerticalWrapMode.Overflow;
            Place(view.inventoryCloseButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(-12f, 8f), new Vector2(36f, 36f));

            view.inventoryCountText = Label(bar, font, "物品数量", 22, Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            view.inventoryCountText.text = "0/" + WarehouseCapacity;
            Place(view.inventoryCountText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -8f), new Vector2(90f, 28f));
            return panel;
        }

        static Button CornerButton(Transform parent, Font font, string label, Vector2 anchor, Vector2 position)
        {
            var button = MakeButton(parent, font, label, label, Panel, Paper, 26);
            Place(button.GetComponent<RectTransform>(), anchor, anchor, position, new Vector2(108f, 108f));
            return button;
        }

        static RectTransform ShelfCell(Transform shelf, int index)
        {
            var cell = Picture(shelf, "上架" + (index + 1), new Color(0.96f, 0.91f, 0.78f, 1f));
            var rect = cell.rectTransform;
            rect.anchorMin = new Vector2(0.18f + index * 0.28f, 1f);
            rect.anchorMax = new Vector2(0.18f + index * 0.28f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -6f);
            rect.sizeDelta = new Vector2(52f, 48f);
            var drop = cell.gameObject.AddComponent<ShopDropSlot>();
            drop.shelf = true;
            drop.index = index;
            var mark = Label(cell.transform, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), "序号", 18, new Color(0.25f, 0.18f, 0.12f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            mark.text = (index + 1).ToString();
            Stretch(mark.rectTransform);
            return rect;
        }

        static void Caption(Transform parent, Font font, string text, int size)
        {
            var label = Label(parent, font, "说明", size, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.text = text;
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, size > 26 ? 72f : 64f);
        }

        static Image Picture(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            image.preserveAspect = true;
            return image;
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

        static void Layer(GameObject target, int order)
        {
            var layer = target.GetComponent<ShopLayerOrder>();
            if (layer == null)
                layer = target.AddComponent<ShopLayerOrder>();
            layer.order = order;
        }
    }
}
