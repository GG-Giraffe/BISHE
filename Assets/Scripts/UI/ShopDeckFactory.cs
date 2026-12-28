using UnityEngine;
using UnityEngine.UI;

namespace DealGame
{
    public static class ShopDeckFactory
    {
        static readonly Color Dim = new Color(0.06f, 0.04f, 0.03f, 0.62f);
        static readonly Color Cover = new Color(0.42f, 0.26f, 0.16f, 1f);
        static readonly Color Paper = new Color(0.96f, 0.90f, 0.76f, 1f);
        static readonly Color Page = new Color(0.97f, 0.93f, 0.82f, 1f);
        static readonly Color Ink = new Color(0.16f, 0.11f, 0.08f, 1f);
        static readonly Color Gold = new Color(0.80f, 0.64f, 0.36f, 1f);
        static readonly Color Muted = new Color(0.73f, 0.64f, 0.52f, 1f);
        static readonly Color Slot = new Color(0.86f, 0.80f, 0.62f, 1f);
        static readonly Color Row = new Color(0.62f, 0.74f, 0.42f, 1f);
        static readonly Color Save = new Color(0.62f, 0.42f, 0.28f, 1f);
        static readonly Color Leave = new Color(0.42f, 0.70f, 0.56f, 1f);
        static readonly Color Title = new Color(0.86f, 0.70f, 0.32f, 1f);

        public static GameObject Create(Font font)
        {
            var overlay = new GameObject("组卡界面", typeof(RectTransform), typeof(ShopDeckView), typeof(ShopDeckBuilder));
            var view = overlay.GetComponent<ShopDeckView>();
            var root = overlay.GetComponent<RectTransform>();
            Stretch(root);

            var dimmer = PanelOf(root, "遮罩", Dim);
            Stretch(dimmer);

            var book = PanelOf(root, "组卡本", Cover);
            Place(book, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1640f, 900f));

            var avatars = PanelOf(book, "头像列", new Color(0.34f, 0.20f, 0.12f, 1f), false);
            avatars.anchorMin = new Vector2(0f, 0f);
            avatars.anchorMax = new Vector2(0f, 1f);
            avatars.pivot = new Vector2(0f, 0.5f);
            avatars.anchoredPosition = new Vector2(18f, 0f);
            avatars.sizeDelta = new Vector2(92f, -48f);
            Color[] faces =
            {
                new Color(0.55f, 0.82f, 0.78f, 1f),
                new Color(0.42f, 0.32f, 0.48f, 1f),
                new Color(0.86f, 0.62f, 0.46f, 1f),
                new Color(0.28f, 0.18f, 0.22f, 1f),
            };
            for (int i = 0; i < faces.Length; i++)
            {
                var face = PanelOf(avatars, "头像" + (i + 1), faces[i], false);
                Place(face, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f - i * 96f), new Vector2(72f, 72f));
            }

            var album = PanelOf(book, "收藏页", Page);
            album.anchorMin = new Vector2(0f, 0f);
            album.anchorMax = new Vector2(0.64f, 1f);
            album.offsetMin = new Vector2(122f, 24f);
            album.offsetMax = new Vector2(-18f, -24f);

            var hint = Label(album, font, "操作说明", 20, Muted, TextAnchor.MiddleLeft, FontStyle.Normal);
            hint.text = "左键加入卡组，右键移出";
            Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(520f, 32f));

            var albumScroll = CreateScroll(album, out view.albumGrid);
            Stretch(albumScroll, 20f, 20f, 56f, 20f);
            var grid = view.albumGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(240f, 312f);
            grid.spacing = new Vector2(18f, 18f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.padding = new RectOffset(8, 8, 8, 8);
            var albumFitter = view.albumGrid.gameObject.AddComponent<ContentSizeFitter>();
            albumFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            albumFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var binder = PanelOf(book, "书脊", new Color(0.78f, 0.70f, 0.52f, 1f), false);
            binder.anchorMin = new Vector2(0.64f, 0.18f);
            binder.anchorMax = new Vector2(0.67f, 0.82f);
            binder.offsetMin = Vector2.zero;
            binder.offsetMax = Vector2.zero;
            for (int i = 0; i < 4; i++)
            {
                var ring = PanelOf(binder, "环" + (i + 1), Cover, false);
                Place(ring, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f - i * 110f), new Vector2(28f, 28f));
            }

            var deckPage = PanelOf(book, "卡组页", Paper);
            deckPage.anchorMin = new Vector2(0.67f, 0f);
            deckPage.anchorMax = new Vector2(1f, 1f);
            deckPage.offsetMin = new Vector2(8f, 24f);
            deckPage.offsetMax = new Vector2(-24f, -24f);

            var titlePlate = PanelOf(deckPage, "卡组标题底", Title);
            Place(titlePlate, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 18f), new Vector2(220f, 56f));
            var title = Label(titlePlate, font, "卡组标题", 28, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.text = "卡组";
            Stretch(title.rectTransform);

            var deckScroll = CreateScroll(deckPage, out view.deckList);
            Stretch(deckScroll, 20f, 20f, 56f, 168f);
            var list = view.deckList.gameObject.AddComponent<VerticalLayoutGroup>();
            list.childAlignment = TextAnchor.UpperCenter;
            list.spacing = 10f;
            list.padding = new RectOffset(4, 4, 4, 4);
            list.childControlWidth = true;
            list.childControlHeight = true;
            list.childForceExpandWidth = true;
            list.childForceExpandHeight = false;
            var listFitter = view.deckList.gameObject.AddComponent<ContentSizeFitter>();
            listFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            listFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var countBar = PanelOf(deckPage, "数量底", new Color(0.86f, 0.78f, 0.62f, 1f));
            countBar.anchorMin = new Vector2(0f, 0f);
            countBar.anchorMax = new Vector2(1f, 0f);
            countBar.pivot = new Vector2(0f, 0f);
            countBar.offsetMin = new Vector2(24f, 88f);
            countBar.offsetMax = new Vector2(-148f, 128f);
            view.countFill = PanelOf(countBar, "数量填充", Title, false);
            view.countFill.anchorMin = Vector2.zero;
            view.countFill.anchorMax = new Vector2(0f, 1f);
            view.countFill.offsetMin = Vector2.zero;
            view.countFill.offsetMax = Vector2.zero;
            view.countText = Label(countBar, font, "卡组数量", 24, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            view.countText.text = "0/20";
            Stretch(view.countText.rectTransform);

            view.clearButton = MakeButton(deckPage, font, "清空", "清空", Slot, Ink, 22);
            Place(view.clearButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 88f), new Vector2(112f, 40f));

            view.saveButton = MakeButton(deckPage, font, "保存", "保存", Save, Paper, 26);
            Place(view.saveButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 20f), new Vector2(180f, 56f));
            view.leaveButton = MakeButton(deckPage, font, "离开", "离开", Leave, Ink, 26);
            Place(view.leaveButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 20f), new Vector2(180f, 56f));
            return overlay;
        }

        public static RectTransform MakeAlbumCard(RectTransform parent, Font font, CardDefinition card, Color color)
        {
            var frame = PanelOf(parent, card != null ? card.displayName : "空槽", color);
            var element = frame.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = 240f;
            element.preferredHeight = 312f;
            element.minWidth = 240f;
            element.minHeight = 312f;
            if (card == null)
            {
                var mark = PanelOf(frame, "问号底", new Color(0.72f, 0.66f, 0.46f, 1f), false);
                Place(mark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88f, 88f));
                var question = Label(mark, font, "问号", 48, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
                question.text = "?";
                Stretch(question.rectTransform);
                return frame;
            }

            var cost = PanelOf(frame, "费用", Gold);
            Place(cost, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -12f), new Vector2(44f, 44f));
            var costText = Label(cost, font, "费用数字", 22, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            costText.text = card.patienceCost.ToString();
            Stretch(costText.rectTransform);
            var name = Label(frame, font, "名称", 26, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            name.text = card.displayName;
            Place(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(200f, 48f));
            var body = Label(frame, font, "介绍", 18, Ink, TextAnchor.UpperCenter, FontStyle.Normal);
            body.text = string.IsNullOrEmpty(card.description) ? "文字功能介绍" : card.description;
            Place(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(200f, 96f));
            return frame;
        }

        public static RectTransform MakeDeckRow(RectTransform parent, Font font, CardDefinition card, int count)
        {
            var row = PanelOf(parent, card != null ? card.displayName : "卡", Row);
            var element = row.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 56f;
            element.preferredHeight = 56f;
            var cost = PanelOf(row, "费用", Gold);
            Place(cost, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(36f, 36f));
            var costText = Label(cost, font, "费用数字", 18, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            costText.text = card != null ? card.patienceCost.ToString() : "0";
            Stretch(costText.rectTransform);
            var name = Label(row, font, "名称", 22, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            name.text = card != null ? card.displayName : "名称";
            Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(220f, 40f));
            var copies = Label(row, font, "数量", 22, Ink, TextAnchor.MiddleRight, FontStyle.Bold);
            copies.text = "x" + count;
            Place(copies.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(64f, 40f));
            return row;
        }

        static RectTransform CreateScroll(RectTransform parent, out RectTransform content)
        {
            var scrollGo = new GameObject("滚动", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollGo.transform.SetParent(parent, false);
            var image = scrollGo.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.04f);
            image.raycastTarget = true;
            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            content = new GameObject("内容", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(scrollGo.transform, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 0f);
            scroll.content = content;
            scroll.viewport = scrollGo.GetComponent<RectTransform>();
            return scrollGo.GetComponent<RectTransform>();
        }

        static RectTransform PanelOf(Transform parent, string name, Color color, bool raycast = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast && color.a > 0.01f;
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

        static void Stretch(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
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
