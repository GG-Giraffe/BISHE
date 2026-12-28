using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DealGame
{
    public static class ShopNewsFactory
    {
        public const float TrayWidth = 920f;
        public const float RightGap = 148f;

        static readonly Color Tray = new Color(0.08f, 0.07f, 0.06f, 0.18f);
        static readonly Color Card = new Color(0.98f, 0.97f, 0.95f, 1f);
        static readonly Color Photo = new Color(0.82f, 0.78f, 0.72f, 1f);
        static readonly Color Avatar = new Color(0.70f, 0.66f, 0.60f, 1f);
        static readonly Color Ink = new Color(0.16f, 0.14f, 0.13f, 1f);
        static readonly Color Mute = new Color(0.46f, 0.44f, 0.42f, 1f);
        static readonly Color Heart = new Color(0.96f, 0.72f, 0.72f, 1f);

        public static GameObject Create(Font font)
        {
            var overlay = new GameObject("资讯界面", typeof(RectTransform), typeof(ShopNewsFeed));
            var feed = overlay.GetComponent<ShopNewsFeed>();
            Stretch(overlay.GetComponent<RectTransform>());

            var blank = PanelOf(overlay.transform, "空白", new Color(0f, 0f, 0f, 0f));
            Stretch(blank);
            blank.GetComponent<Image>().raycastTarget = true;

            var tray = PanelOf(overlay.transform, "资讯栏", Tray);
            tray.anchorMin = new Vector2(1f, 0f);
            tray.anchorMax = new Vector2(1f, 1f);
            tray.pivot = new Vector2(1f, 0.5f);
            tray.anchoredPosition = new Vector2(-RightGap, 0f);
            tray.sizeDelta = new Vector2(TrayWidth, 0f);
            feed.tray = tray;

            var scrollGo = new GameObject("滚动", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollGo.transform.SetParent(tray, false);
            var scrollImage = scrollGo.GetComponent<Image>();
            scrollImage.color = new Color(1f, 1f, 1f, 0.01f);
            scrollImage.raycastTarget = true;
            Stretch(scrollGo.GetComponent<RectTransform>(), 12f, 12f, 18f, 18f);
            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.inertia = true;
            scroll.decelerationRate = 0.14f;
            scroll.scrollSensitivity = 72f;
            feed.scroll = scroll;

            var content = new GameObject("内容", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            content.SetParent(scrollGo.transform, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 0f);
            var grid = content.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(428f, 518f);
            grid.spacing = new Vector2(16f, 16f);
            grid.padding = new RectOffset(8, 8, 4, 28);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperLeft;
            var fitter = content.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            scroll.viewport = scrollGo.GetComponent<RectTransform>();
            feed.content = content;
            feed.font = font;
            Fill(content, font);
            return overlay;
        }

        public static void Fill(RectTransform content, Font font)
        {
            if (content == null)
                return;
            for (int i = content.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(content.GetChild(i).gameObject);

            var picked = Pick();
            for (int i = 0; i < picked.Count; i++)
                MakeCard(content, font, i, picked[i]);

            var texts = content.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (font != null)
                    texts[i].font = font;
            }
        }

        static List<ShopNewsEntry> Pick()
        {
            var picked = new List<ShopNewsEntry>();
            var catalog = ShopNewsCatalog.Load();
            if (catalog == null || catalog.items == null || catalog.items.Count == 0)
            {
                for (int i = 0; i < 8; i++)
                    picked.Add(null);
                return picked;
            }

            var pool = new List<ShopNewsEntry>();
            for (int i = 0; i < catalog.items.Count; i++)
            {
                if (catalog.items[i] != null)
                    pool.Add(catalog.items[i]);
            }

            int want = catalog.showCount < 1 ? 4 : catalog.showCount;
            int take = Mathf.Min(want, pool.Count);
            for (int i = 0; i < take; i++)
            {
                int swap = Random.Range(i, pool.Count);
                var hold = pool[i];
                pool[i] = pool[swap];
                pool[swap] = hold;
                picked.Add(pool[i]);
            }

            return picked;
        }

        static RectTransform MakeCard(Transform parent, Font font, int index, ShopNewsEntry entry)
        {
            var card = PanelOf(parent, "资讯卡" + (index + 1), Card);

            var photo = PanelOf(card, "新闻图片", Photo);
            Place(photo, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(400f, 318f));
            photo.gameObject.AddComponent<ShopNewsSlot>().kind = ShopNewsSlot.Kind.Photo;
            ApplySprite(photo.GetComponent<Image>(), entry != null ? entry.photo : null);

            var title = Label(card, font, "标题", 22, Ink, TextAnchor.UpperLeft, FontStyle.Bold);
            title.text = entry != null && !string.IsNullOrEmpty(entry.title) ? entry.title : "标题";
            Place(title.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 58f), new Vector2(396f, 72f));

            var avatar = PanelOf(card, "头像图片", Avatar);
            Place(avatar, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 12f), new Vector2(40f, 40f));
            avatar.gameObject.AddComponent<ShopNewsSlot>().kind = ShopNewsSlot.Kind.Avatar;
            ApplySprite(avatar.GetComponent<Image>(), entry != null ? entry.avatar : null);

            var user = Label(card, font, "用户", 18, Mute, TextAnchor.MiddleLeft, FontStyle.Normal);
            user.text = entry != null && !string.IsNullOrEmpty(entry.user) ? entry.user : "用户";
            Place(user.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(64f, 12f), new Vector2(240f, 40f));

            var heart = Label(card, font, "喜欢", 28, Heart, TextAnchor.MiddleCenter, FontStyle.Normal);
            heart.text = "♡";
            Place(heart.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-12f, 10f), new Vector2(40f, 36f));
            return card;
        }

        static void ApplySprite(Image image, Sprite sprite)
        {
            if (image == null || sprite == null)
                return;
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
        }

        static RectTransform PanelOf(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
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
