using UnityEngine;
using UnityEngine.UI;

namespace DealGame
{
    public static class BattleHudFactory
    {
        static readonly Color Panel = new Color(0.20f, 0.15f, 0.12f, 1f);
        static readonly Color Paper = new Color(0.95f, 0.89f, 0.78f, 1f);
        static readonly Color Ink = new Color(0.16f, 0.11f, 0.08f, 1f);
        static readonly Color Gold = new Color(0.80f, 0.64f, 0.36f, 1f);
        static readonly Color Cinnabar = new Color(0.55f, 0.16f, 0.14f, 1f);
        static readonly Color Muted = new Color(0.73f, 0.64f, 0.52f, 1f);
        const float HandCardHeight = 378f;
        const float HandCardGap = 20f;
        const float HandBottom = 20f;

        public static GameObject Create(Font font)
        {
            var panel = new GameObject("Battle", typeof(RectTransform), typeof(BattleHudView));
            var view = panel.GetComponent<BattleHudView>();
            var root = panel.GetComponent<RectTransform>();
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(1920f, 1080f);
            var host = panel.transform;

            view.artifactText = Label(host, font, "文玩名称", 48, Muted, TextAnchor.UpperLeft, FontStyle.Normal);
            Place(view.artifactText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -18f), new Vector2(700f, 64f));
            view.priceText = Label(host, font, "文玩价格", 56, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            view.priceText.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(view.priceText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(220f, -14f), new Vector2(240f, 72f));

            var bright = new Color(1f, 0.86f, 0.35f, 1f);
            view.priceRise = PanelOf(host, "PriceRise", bright);
            Place(view.priceRise, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(348f, -16f), new Vector2(88f, 40f));
            view.priceRise.GetComponent<Image>().raycastTarget = false;
            var riseInner = PanelOf(view.priceRise, "Inner", new Color(0.16f, 0.09f, 0.03f, 1f));
            Stretch(riseInner, 3f, 3f, 3f, 3f);
            riseInner.GetComponent<Image>().raycastTarget = false;
            view.priceRiseText = Label(riseInner, font, "涨价百分比", 26, bright, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(view.priceRiseText.rectTransform, 4f, 4f, 0f, 0f);
            view.priceRise.gameObject.SetActive(false);

            view.customerText = Label(host, font, "顾客名称", 40, Paper, TextAnchor.UpperLeft, FontStyle.Bold);
            Place(view.customerText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -64f), new Vector2(700f, 52f));
            var intentGo = new GameObject("Intent", typeof(RectTransform));
            intentGo.transform.SetParent(host, false);
            view.intentTerms = intentGo.GetComponent<RectTransform>();
            Place(view.intentTerms, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -124f), new Vector2(900f, 40f));

            view.customerShieldHit = PanelOf(host, "CustomerShield", new Color(0.16f, 0.34f, 0.52f, 1f));
            Place(view.customerShieldHit, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -166f), new Vector2(140f, 36f));
            view.customerShieldText = Label(view.customerShieldHit, font, "顾客护盾", 22, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Stretch(view.customerShieldText.rectTransform, 10f, 10f, 0f, 0f);
            view.customerShieldHit.gameObject.SetActive(false);

            BuildInterestBar(host, font, view);
            view.customerBuffRow = CreateBuffRow(host);
            Place(view.customerBuffRow, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -320f), new Vector2(1000f, 30f));

            float aboveHand = HandBottom + HandCardHeight + 16f;
            view.patienceHit = PanelOf(host, "Patience", new Color(0.45f, 0.24f, 0.16f, 1f));
            Place(view.patienceHit, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(190f, aboveHand + 44f), new Vector2(180f, 48f));
            view.patienceText = Label(view.patienceHit, font, "耐心", 40, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(view.patienceText.rectTransform, 12f, 12f, 0f, 0f);

            view.shieldHit = PanelOf(host, "Shield", new Color(0.16f, 0.34f, 0.52f, 1f));
            Place(view.shieldHit, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(390f, aboveHand + 44f), new Vector2(160f, 48f));
            view.shieldText = Label(view.shieldHit, font, "玩家护盾", 26, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Stretch(view.shieldText.rectTransform, 12f, 12f, 0f, 0f);
            view.shieldHit.gameObject.SetActive(false);

            view.pressureHit = PanelOf(host, "Pressure", new Color(0.36f, 0.22f, 0.40f, 1f));
            Place(view.pressureHit, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(580f, aboveHand + 44f), new Vector2(160f, 48f));
            view.pressureText = Label(view.pressureHit, font, "压力", 36, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(view.pressureText.rectTransform, 12f, 12f, 0f, 0f);

            view.playerBuffRow = CreateBuffRow(host);
            Place(view.playerBuffRow, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(190f, aboveHand), new Vector2(760f, 32f));

            view.endTurnButton = MakeButton(host, font, "结束回合", Gold, Ink, 26);
            Place(view.endTurnButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-360f, aboveHand + 4f), new Vector2(250f, 68f));
            view.endTurnLabel = view.endTurnButton.GetComponentInChildren<Text>();
            view.endDealButton = MakeButton(host, font, "结束交易", Cinnabar, Paper, 26);
            Place(view.endDealButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, aboveHand + 4f), new Vector2(250f, 68f));

            view.deckButton = MakeButton(host, font, "牌库", Panel, Paper, 24);
            Place(view.deckButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 28f), new Vector2(140f, 160f));
            view.deckCountText = view.deckButton.GetComponentInChildren<Text>();
            view.discardButton = MakeButton(host, font, "弃牌", Panel, Paper, 24);
            Place(view.discardButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 28f), new Vector2(140f, 160f));
            view.discardCountText = view.discardButton.GetComponentInChildren<Text>();

            var scroll = CreateHorizontalScroll(host, out view.handContent, out view.handViewport);
            view.handScroll = scroll.GetComponent<ScrollRect>();
            var scrollRect = scroll.GetComponent<RectTransform>();
            scrollRect.anchorMin = new Vector2(0f, 0f);
            scrollRect.anchorMax = new Vector2(1f, 0f);
            scrollRect.pivot = new Vector2(0.5f, 0f);
            scrollRect.offsetMin = new Vector2(186f, HandBottom);
            scrollRect.offsetMax = new Vector2(-186f, HandBottom + HandCardHeight);

            view.playZone = PanelOf(host, "PlayZone", new Color(Gold.r, Gold.g, Gold.b, 0f));
            Place(view.playZone, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, HandBottom + HandCardHeight + 100f), new Vector2(920f, 160f));
            view.playZoneImage = view.playZone.GetComponent<Image>();
            view.playZoneImage.raycastTarget = false;
            view.playZoneLabel = Label(view.playZone, font, "出牌提示", 30, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(view.playZoneLabel.rectTransform, 16f, 16f, 16f, 16f);
            view.playZoneLabel.text = "把牌拖到这里打出";

            view.dragLayer = PanelOf(host, "DragLayer", new Color(1f, 1f, 1f, 0f));
            Stretch(view.dragLayer, 0f, 0f, 0f, 0f);
            view.dragLayer.GetComponent<Image>().raycastTarget = false;
            return panel;
        }

        static void BuildInterestBar(Transform host, Font font, BattleHudView view)
        {
            view.interestBlock = PanelOf(host, "InterestBlock", new Color(0.30f, 0.21f, 0.13f, 1f));
            Place(view.interestBlock, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -204f), new Vector2(840f, 100f));

            view.interestStageText = Label(view.interestBlock, font, "当前兴趣阶段", 22, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(view.interestStageText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -10f), new Vector2(210f, 28f));
            view.interestNextText = Label(view.interestBlock, font, "下一兴趣阶段", 18, Muted, TextAnchor.MiddleLeft, FontStyle.Normal);
            Place(view.interestNextText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -40f), new Vector2(210f, 24f));

            var track = PanelOf(view.interestBlock, "InterestTrack", new Color(0.08f, 0.06f, 0.05f, 1f));
            Place(track, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(236f, -12f), new Vector2(360f, 28f));
            track.GetComponent<Image>().raycastTarget = false;
            view.interestFill = PanelOf(track, "InterestFill", Gold);
            Stretch(view.interestFill, 0f, 0f, 0f, 0f);
            view.interestFill.GetComponent<Image>().raycastTarget = false;

            view.interestRatioText = Label(view.interestBlock, font, "兴趣数值", 22, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(view.interestRatioText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(608f, -12f), new Vector2(96f, 28f));

            var bright = new Color(1f, 0.86f, 0.35f, 1f);
            view.interestMarkup = PanelOf(view.interestBlock, "StageMarkup", bright);
            Place(view.interestMarkup, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(712f, -8f), new Vector2(112f, 36f));
            view.interestMarkup.GetComponent<Image>().raycastTarget = false;
            var markupInner = PanelOf(view.interestMarkup, "Inner", new Color(0.16f, 0.09f, 0.03f, 1f));
            Stretch(markupInner, 3f, 3f, 3f, 3f);
            markupInner.GetComponent<Image>().raycastTarget = false;
            view.interestMarkupText = Label(markupInner, font, "阶段涨价", 22, bright, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(view.interestMarkupText.rectTransform, 4f, 4f, 0f, 0f);
            view.interestMarkup.gameObject.SetActive(false);

            var stars = new GameObject("InterestStars", typeof(RectTransform));
            stars.transform.SetParent(view.interestBlock, false);
            view.interestStarRow = stars.GetComponent<RectTransform>();
            Place(view.interestStarRow, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(236f, -48f), new Vector2(420f, 34f));
        }

        static RectTransform CreateBuffRow(Transform parent)
        {
            var go = new GameObject("BuffRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(parent, false);
            var layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.spacing = 18f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return go.GetComponent<RectTransform>();
        }

        static RectTransform CreateHorizontalScroll(Transform parent, out RectTransform content, out RectTransform viewport)
        {
            var go = new GameObject("HandScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewportGo.transform.SetParent(go.transform, false);
            viewport = viewportGo.GetComponent<RectTransform>();
            Stretch(viewport, 0f, 0f, 0f, 0f);
            viewportGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            viewportGo.GetComponent<Mask>().showMaskGraphic = false;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(viewport, false);
            content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0.5f, 0.5f);
            content.anchorMax = new Vector2(0.5f, 0.5f);
            content.pivot = new Vector2(0.5f, 0.5f);
            content.sizeDelta = new Vector2(0f, HandCardHeight);
            var layout = contentGo.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = HandCardGap;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.padding = new RectOffset(8, 8, 0, 0);
            contentGo.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = go.GetComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            return go.GetComponent<RectTransform>();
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

        static Button MakeButton(Transform parent, Font font, string label, Color background, Color foreground, int size)
        {
            var go = new GameObject(string.IsNullOrEmpty(label) ? "Button" : label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = background;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.96f, 0.88f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.7f);
            button.colors = colors;
            var text = Label(go.transform, font, label + "文本", size, foreground, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(text.rectTransform, 8f, 8f, 6f, 6f);
            text.text = label;
            return button;
        }

        static void Stretch(RectTransform rect, float left, float right, float top, float bottom)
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
