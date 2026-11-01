using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DealGame
{
    public class DealApp : MonoBehaviour
    {
        static readonly Color InkBg = new Color(0.11f, 0.086f, 0.07f, 1f);
        static readonly Color Panel = new Color(0.20f, 0.15f, 0.12f, 1f);
        static readonly Color Paper = new Color(0.95f, 0.89f, 0.78f, 1f);
        static readonly Color Ink = new Color(0.16f, 0.11f, 0.08f, 1f);
        static readonly Color Gold = new Color(0.80f, 0.64f, 0.36f, 1f);
        static readonly Color Cinnabar = new Color(0.55f, 0.16f, 0.14f, 1f);
        static readonly Color Muted = new Color(0.73f, 0.64f, 0.52f, 1f);
        static readonly Color BuffBlue = new Color(0.16f, 0.40f, 0.82f, 1f);
        static readonly Color BuffBlueOnDark = new Color(0.55f, 0.76f, 1f, 1f);
        static readonly Color PressurePaper = new Color(0.62f, 0.62f, 0.64f, 1f);
        const float HandCardWidth = 300f;
        const float HandCardHeight = 420f;
        const float HandCardGap = 20f;
        const float HandBottom = 20f;

        Font font;
        BattleSetup setup;
        ContentGraph ownedGraph;
        BattleEngine engine;
        readonly System.Random random = new System.Random();

        GameObject draftRoot;
        GameObject markupRoot;
        GameObject battleRoot;
        GameObject zoomRoot;
        GameObject pileRoot;
        GameObject glossaryRoot;
        GameObject resultRoot;

        Text markupTitle;
        Text markupBody;
        Text markupCost;
        Text markupPreview;
        Text markupHint;
        Button confirmButton;
        Button draftNextButton;
        Text draftTitle;
        Text draftHint;
        Text draftCountText;
        RectTransform draftContent;
        readonly List<CardDefinition> draftCards = new List<CardDefinition>();
        readonly List<int> draftCounts = new List<int>();
        readonly List<Text> draftCountLabels = new List<Text>();
        readonly List<Button> draftMinusButtons = new List<Button>();
        readonly List<Button> draftPlusButtons = new List<Button>();
        RectTransform markupChoices;
        readonly List<MarkupButton> markupButtons = new List<MarkupButton>();
        int selectedMarkup = int.MinValue;
        int previewPsyche;
        bool hasPreview;

        Text artifactText;
        Text customerText;
        Text intentText;
        Text customerStatsText;
        Text interestStageText;
        Text interestNextText;
        RectTransform interestFill;
        Text interestRatioText;
        RectTransform interestStarRow;
        readonly List<bool> stageLights = new List<bool>();
        RectTransform customerBuffRow;
        Text priceCaptionText;
        Text priceText;
        Text costBarText;
        Text listBarText;
        RectTransform priceFill;
        RectTransform costMark;
        Text logText;
        Text playerStatsText;
        RectTransform playerBuffRow;
        Text endTurnLabel;
        Button endTurnButton;
        Button endDealButton;
        Text deckCountText;
        Text discardCountText;
        RectTransform handContent;
        RectTransform handViewport;
        ScrollRect handScroll;
        RectTransform dragLayer;
        RectTransform playZone;
        Image playZoneImage;
        Text playZoneLabel;
        string dragBlockReason;

        Image zoomCardImage;
        Text zoomTitle;
        RectTransform zoomTermRoot;
        Text zoomCost;
        Text zoomHint;
        int zoomIndex = -1;

        RectTransform uiRoot;
        GameObject buffTipRoot;
        RectTransform buffTipRect;
        Text buffTipTitle;
        Text buffTipBody;

        Text pileTitle;
        Text pileDetail;
        RectTransform pileContent;
        bool pileIsDiscard;
        RectTransform glossaryContent;

        Text resultTitle;
        Text resultBody;
        Text resultDelta;

        struct MarkupButton
        {
            public int Percent;
            public Image Image;
            public Text Label;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            if (FindObjectOfType<DealApp>() != null)
                return;
            var host = new GameObject("文玩交易");
            host.AddComponent<DealApp>();
        }

        void Awake()
        {
            setup = Resources.Load<BattleSetup>("Deal/BattleSetup");
            if (setup == null)
            {
                ownedGraph = SampleContent.CreateInMemory();
                setup = ownedGraph.Setup;
            }

            font = LoadFont();
            Build();
            ShowDraft();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                QuitGame();
        }

        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnDestroy()
        {
            if (ownedGraph == null)
                return;
            for (int i = 0; i < ownedGraph.Assets.Count; i++)
            {
                if (ownedGraph.Assets[i] != null)
                    Destroy(ownedGraph.Assets[i]);
            }
        }

        void ShowDraft()
        {
            HideBuffTip();
            engine = null;
            draftRoot.SetActive(true);
            markupRoot.SetActive(false);
            battleRoot.SetActive(false);
            zoomRoot.SetActive(false);
            pileRoot.SetActive(false);
            glossaryRoot.SetActive(false);
            resultRoot.SetActive(false);
            if (draftCards.Count == 0)
                RebuildDraft();
            RefreshDraft();
        }

        int CopyLimit => setup != null && setup.rules != null ? setup.rules.CopyLimit : 4;
        int DeckLimit => setup != null && setup.rules != null ? setup.rules.DeckLimit : 20;

        void RebuildDraft()
        {
            for (int i = draftContent.childCount - 1; i >= 0; i--)
                DestroyImmediate(draftContent.GetChild(i).gameObject);
            draftCards.Clear();
            draftCounts.Clear();
            draftCountLabels.Clear();
            draftMinusButtons.Clear();
            draftPlusButtons.Clear();

            var choices = setup != null ? setup.cardChoices : null;
            if (choices != null)
            {
                for (int i = 0; i < choices.Count; i++)
                    AddDraftCard(choices[i]);
            }

            if (draftCards.Count == 0 && setup != null && setup.deck != null && setup.deck.entries != null)
            {
                for (int i = 0; i < setup.deck.entries.Count; i++)
                {
                    DeckEntry entry = setup.deck.entries[i];
                    if (entry != null)
                        AddDraftCard(entry.card);
                }
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(draftContent);
        }

        void AddDraftCard(CardDefinition card)
        {
            if (card == null || card.isPressureCard || !card.isStarter || draftCards.Contains(card))
                return;
            int index = draftCards.Count;
            draftCards.Add(card);
            draftCounts.Add(0);

            var row = PanelOf(draftContent, card.displayName, Panel);
            var element = row.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 156f;
            element.minHeight = 156f;

            var name = Label(row, 28, Paper, TextAnchor.UpperLeft, FontStyle.Bold);
            name.text = card.displayName;
            Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -12f), new Vector2(760f, 40f));
            var body = Label(row, 20, Muted, TextAnchor.UpperLeft, FontStyle.Normal);
            body.text = card.description ?? string.Empty;
            body.verticalOverflow = VerticalWrapMode.Truncate;
            Place(body.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -52f), new Vector2(760f, 96f));

            var minus = MakeButton(row, "-", Cinnabar, Paper, 28, () => ChangeDraft(index, -1));
            Place(minus.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-168f, 0f), new Vector2(64f, 64f));
            var count = Label(row, 32, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            count.text = "0";
            Place(count.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-96f, 0f), new Vector2(56f, 64f));
            var plus = MakeButton(row, "+", Gold, Ink, 28, () => ChangeDraft(index, 1));
            Place(plus.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(64f, 64f));
            draftMinusButtons.Add(minus);
            draftCountLabels.Add(count);
            draftPlusButtons.Add(plus);
        }

        void ChangeDraft(int index, int delta)
        {
            if (index < 0 || index >= draftCounts.Count || delta == 0)
                return;
            int next = draftCounts[index] + delta;
            if (next < 0 || next > CopyLimit)
                return;
            int total = DraftTotal() - draftCounts[index] + next;
            if (total > DeckLimit)
                return;
            draftCounts[index] = next;
            RefreshDraft();
        }

        int DraftTotal()
        {
            int total = 0;
            for (int i = 0; i < draftCounts.Count; i++)
                total += draftCounts[i];
            return total;
        }

        void RefreshDraft()
        {
            int total = DraftTotal();
            int copyLimit = CopyLimit;
            int deckLimit = DeckLimit;
            draftTitle.text = "组建牌库";
            draftHint.text = draftCards.Count == 0
                ? "没有可选择的牌。请在对局配置的开局可选卡牌里放入牌。"
                : "每种最多 " + copyLimit + " 张，牌库最多一共 " + deckLimit + " 张。压力牌会在交易里出现，不用放进牌库。";
            draftCountText.text = "已选  " + total + " / " + deckLimit;
            draftCountText.color = total > 0 ? Gold : Cinnabar;
            draftNextButton.interactable = total > 0 && total <= deckLimit && draftCards.Count > 0;
            bool room = total < deckLimit;
            for (int i = 0; i < draftCounts.Count; i++)
            {
                draftCountLabels[i].text = draftCounts[i].ToString();
                draftMinusButtons[i].interactable = draftCounts[i] > 0;
                draftPlusButtons[i].interactable = room && draftCounts[i] < copyLimit;
            }
        }

        List<CardDefinition> ChosenCards()
        {
            var cards = new List<CardDefinition>();
            for (int i = 0; i < draftCards.Count; i++)
            {
                for (int n = 0; n < draftCounts[i]; n++)
                    cards.Add(draftCards[i]);
            }

            return cards;
        }

        void ShowMarkup()
        {
            HideBuffTip();
            engine = null;
            hasPreview = false;
            selectedMarkup = int.MinValue;
            draftRoot.SetActive(false);
            markupRoot.SetActive(true);
            battleRoot.SetActive(false);
            zoomRoot.SetActive(false);
            pileRoot.SetActive(false);
            glossaryRoot.SetActive(false);
            resultRoot.SetActive(false);
            var artifact = setup != null ? setup.artifact : null;
            markupTitle.text = artifact != null && !string.IsNullOrEmpty(artifact.displayName)
                ? artifact.displayName
                : "未设置文玩";
            markupBody.text = artifact != null ? artifact.description : "在内容编辑器的文玩页填写介绍。";
            int cost = artifact != null ? artifact.costPrice : 0;
            markupCost.text = "成本价  " + cost;
            markupHint.text = ownedGraph != null
                ? "正在使用内置示例。菜单「文玩交易 / 生成示例资产」之后，修改会在下次试打生效。"
                : "牌库 " + DraftTotal() + " 张。先选择加价百分比。";
            RebuildMarkupChoices();
            RefreshMarkup();
        }

        void RebuildMarkupChoices()
        {
            for (int i = markupChoices.childCount - 1; i >= 0; i--)
                DestroyImmediate(markupChoices.GetChild(i).gameObject);
            markupButtons.Clear();

            var percents = setup != null && setup.rules != null ? setup.rules.markupPercents : null;
            if (percents == null || percents.Count == 0)
                percents = new List<int> { 50 };

            for (int i = 0; i < percents.Count; i++)
            {
                int percent = percents[i];
                var button = MakeButton(markupChoices, "+" + percent + "%", Panel, Paper, 28, () => SelectMarkup(percent));
                var layout = button.gameObject.AddComponent<LayoutElement>();
                layout.preferredWidth = 220f;
                layout.preferredHeight = 72f;
                markupButtons.Add(new MarkupButton
                {
                    Percent = percent,
                    Image = button.GetComponent<Image>(),
                    Label = button.GetComponentInChildren<Text>(),
                });
            }
        }

        void SelectMarkup(int percent)
        {
            selectedMarkup = percent;
            int cost = setup.artifact != null ? setup.artifact.costPrice : 0;
            var customer = setup.customer;
            int min = customer != null ? customer.discountMinPercent : 40;
            int max = customer != null ? customer.discountMaxPercent : 70;
            previewPsyche = PriceMath.Psyche(cost, min, max, random);
            hasPreview = true;
            RefreshMarkup();
        }

        void RefreshMarkup()
        {
            for (int i = 0; i < markupButtons.Count; i++)
            {
                bool on = hasPreview && markupButtons[i].Percent == selectedMarkup;
                markupButtons[i].Image.color = on ? Cinnabar : Panel;
            }

            confirmButton.interactable = hasPreview;
            if (!hasPreview)
            {
                markupPreview.text = "选择一个加价百分比后，这里显示标价和心理价。";
                return;
            }

            int cost = setup.artifact != null ? setup.artifact.costPrice : 0;
            int list = PriceMath.List(cost, selectedMarkup);
            string below = previewPsyche < cost ? "（低于成本价）" : string.Empty;
            markupPreview.text = "加价  +" + selectedMarkup + "%\n标价  " + list + "\n心理预期  " + previewPsyche + below;
        }

        void ConfirmDeal()
        {
            if (!hasPreview || setup == null || setup.rules == null)
            {
                markupPreview.text = "对局配置缺少全局规则。";
                return;
            }

            if (DraftTotal() <= 0)
            {
                markupPreview.text = "牌库还是空的。返回改牌，至少放 1 张。";
                return;
            }
            engine = new BattleEngine(setup, random);
            engine.SetChosenDeck(ChosenCards());
            string log = engine.Begin(selectedMarkup, previewPsyche);
            markupRoot.SetActive(false);
            battleRoot.SetActive(true);
            SetLog(string.IsNullOrEmpty(log) ? "交易开始。" : log);
            RefreshBattle();
        }

        void RefreshBattle()
        {
            if (engine == null)
                return;
            HideBuffTip();
            var state = engine.State;
            var artifact = setup.artifact;
            var customer = setup.customer;
            artifactText.text = artifact != null ? artifact.displayName : "文玩";
            customerText.text = customer != null ? customer.displayName : "顾客";
            intentText.text = "意图：" + engine.IntentText;
            customerStatsText.text = "护盾 " + state.CustomerShield;
            RefreshInterest();
            RebuildStatusRow(customerBuffRow, BuffTarget.Customer);
            RefreshPriceBar(state);
            playerStatsText.text = "剩余耐心 " + state.Patience
                + "      护盾 " + state.PlayerShield
                + "      压力 " + state.Pressure;
            RebuildStatusRow(playerBuffRow, BuffTarget.Player);
            endTurnLabel.text = "结束回合  -" + engine.EndTurnCost;
            deckCountText.text = "牌库\n" + state.Draw.Count;
            discardCountText.text = "弃牌\n" + state.Discard.Count;
            bool live = !state.DealEnded;
            endTurnButton.interactable = live;
            endDealButton.interactable = live;
            RebuildHand();
            if (zoomRoot.activeSelf)
                RefreshZoom();
            if (state.DealEnded)
                ShowResult();
        }

        void BuildInterestBar(Transform host)
        {
            interestStageText = Label(host, 22, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(interestStageText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -204f), new Vector2(210f, 28f));
            interestNextText = Label(host, 18, Muted, TextAnchor.MiddleLeft, FontStyle.Normal);
            Place(interestNextText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -234f), new Vector2(210f, 24f));

            var track = PanelOf(host, "InterestTrack", new Color(0.08f, 0.06f, 0.05f, 1f));
            Place(track, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(268f, -206f), new Vector2(420f, 28f));
            track.GetComponent<Image>().raycastTarget = false;
            var fill = PanelOf(track, "InterestFill", Gold);
            interestFill = fill;
            Stretch(interestFill, 0f, 0f, 0f, 0f);
            interestFill.GetComponent<Image>().raycastTarget = false;

            interestRatioText = Label(host, 22, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(interestRatioText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(700f, -206f), new Vector2(140f, 28f));

            var stars = new GameObject("InterestStars", typeof(RectTransform));
            stars.transform.SetParent(host, false);
            interestStarRow = stars.GetComponent<RectTransform>();
            Place(interestStarRow, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(268f, -242f), new Vector2(420f, 34f));
        }

        void RefreshInterest()
        {
            if (interestFill == null || engine == null)
                return;
            InterestProgress view = engine.ReadInterest();
            interestStageText.text = string.IsNullOrEmpty(view.CurrentStage) ? "随便看看" : view.CurrentStage;
            if (view.Complete || string.IsNullOrEmpty(view.NextStage))
                interestNextText.text = view.Cap <= 0 && string.IsNullOrEmpty(view.NextStage) ? "无阶段" : "阶段已满";
            else
                interestNextText.text = "下一阶段 " + view.NextStage;

            int cap = view.Cap < 0 ? 0 : view.Cap;
            int current = view.Current < 0 ? 0 : view.Current;
            float span = cap <= 0 ? 1f : cap;
            float amount = current <= 0 ? 0f : current / span;
            if (amount > 1f)
                amount = 1f;
            interestFill.anchorMin = Vector2.zero;
            interestFill.anchorMax = new Vector2(amount, 1f);
            interestFill.offsetMin = Vector2.zero;
            interestFill.offsetMax = Vector2.zero;
            interestRatioText.text = cap > 0 ? current + "/" + cap : current.ToString();

            engine.CopyStageLights(stageLights);
            for (int i = interestStarRow.childCount - 1; i >= 0; i--)
                DestroyImmediate(interestStarRow.GetChild(i).gameObject);
            var dim = new Color(0.32f, 0.25f, 0.20f, 1f);
            for (int i = 0; i < stageLights.Count; i++)
            {
                var star = Label(interestStarRow, 28, stageLights[i] ? Gold : dim, TextAnchor.MiddleCenter, FontStyle.Normal);
                star.text = "★";
                var rect = star.rectTransform;
                rect.anchorMin = new Vector2(0f, 0.5f);
                rect.anchorMax = new Vector2(0f, 0.5f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.sizeDelta = new Vector2(30f, 32f);
                rect.anchoredPosition = new Vector2(i * 36f, 0f);
            }
        }

        void RefreshPriceBar(BattleState state)
        {
            int list = state.ListPrice;
            int cost = state.CostPrice;
            int psyche = state.PsychePrice;
            float span = list <= 0 ? 1f : list;
            float fill = psyche <= 0 ? 0f : psyche / span;
            if (fill > 1f)
                fill = 1f;
            float mark = cost <= 0 ? 0f : cost / span;
            if (mark > 1f)
                mark = 1f;

            priceText.text = psyche.ToString();
            costBarText.text = "成本 " + cost;
            listBarText.text = "标价 " + list;
            priceFill.anchorMin = Vector2.zero;
            priceFill.anchorMax = new Vector2(fill, 1f);
            priceFill.offsetMin = Vector2.zero;
            priceFill.offsetMax = Vector2.zero;
            priceFill.GetComponent<Image>().color = psyche < cost ? new Color(0.55f, 0.42f, 0.24f, 1f) : Gold;
            costMark.anchorMin = new Vector2(mark, 0f);
            costMark.anchorMax = new Vector2(mark, 1f);
            costMark.anchoredPosition = Vector2.zero;
        }

        void RebuildHand()
        {
            for (int i = handContent.childCount - 1; i >= 0; i--)
                DestroyImmediate(handContent.GetChild(i).gameObject);

            var hand = engine.State.Hand;
            for (int i = 0; i < hand.Count; i++)
            {
                int index = i;
                CardInstance card = hand[i];
                CardDefinition def = card.Definition;
                bool pressure = def != null && def.isPressureCard;
                string name = def != null ? def.displayName : "空牌";
                string cost = pressure ? "压力" : (def != null ? engine.PlayCost(def) + " 耐心" : "");
                string interestLine = InterestFace(def);
                var cardGo = new GameObject("HandCard", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                cardGo.transform.SetParent(handContent, false);
                var image = cardGo.GetComponent<Image>();
                image.color = pressure ? PressurePaper : Paper;
                image.raycastTarget = true;
                var cardRect = cardGo.GetComponent<RectTransform>();
                cardRect.sizeDelta = new Vector2(HandCardWidth, HandCardHeight);
                var layout = cardGo.GetComponent<LayoutElement>();
                layout.preferredWidth = HandCardWidth;
                layout.preferredHeight = HandCardHeight;
                layout.minWidth = HandCardWidth;
                layout.minHeight = HandCardHeight;
                var label = Label(cardGo.transform, 48, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                label.supportRichText = true;
                label.text = string.IsNullOrEmpty(interestLine) ? name + "\n\n" + cost : name + "\n\n" + interestLine + "\n\n" + cost;
                label.alignment = TextAnchor.MiddleCenter;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Truncate;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 18;
                label.resizeTextMaxSize = 64;
                Stretch(label.rectTransform, 18f, 18f, 24f, 24f);
                cardGo.AddComponent<HandCardDrag>().Bind(this, index, handScroll);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(handContent);
            float preferred = LayoutUtility.GetPreferredWidth(handContent);
            float viewWidth = handViewport.rect.width;
            if (viewWidth < 10f)
                viewWidth = 1400f;
            bool center = preferred <= viewWidth;
            handContent.anchorMin = new Vector2(center ? 0.5f : 0f, 0.5f);
            handContent.anchorMax = new Vector2(center ? 0.5f : 0f, 0.5f);
            handContent.pivot = new Vector2(center ? 0.5f : 0f, 0.5f);
            handContent.anchoredPosition = Vector2.zero;
        }

        void ShowZoom(int index)
        {
            if (engine == null || index < 0 || index >= engine.State.Hand.Count)
                return;
            pileRoot.SetActive(false);
            zoomIndex = index;
            zoomRoot.SetActive(true);
            RefreshZoom();
        }

        void RefreshZoom()
        {
            if (zoomIndex < 0 || engine == null || zoomIndex >= engine.State.Hand.Count)
            {
                zoomRoot.SetActive(false);
                return;
            }

            CardDefinition card = engine.State.Hand[zoomIndex].Definition;
            zoomTitle.text = card != null ? card.displayName : "空牌";
            string description = card != null ? card.description : string.Empty;
            string accent = BoostInterestText(card, ref description);
            FillTermText(zoomTermRoot, description, 480f, 24, Ink, accent, BuffBlue);
            bool pressure = card != null && card.isPressureCard;
            if (zoomCardImage != null)
                zoomCardImage.color = pressure ? PressurePaper : Paper;
            int playCost = engine.PlayCost(card);
            bool affordable = card != null && !pressure && playCost <= engine.State.Patience && !engine.State.DealEnded;
            if (pressure)
                zoomCost.text = "回合结束时结算，不消耗耐心";
            else if (card != null && card.freeIfFirstThisTurn && playCost == 0 && card.patienceCost > 0)
                zoomCost.text = "需要耐心  0（本回合第一张）";
            else
                zoomCost.text = "需要耐心  " + playCost;
            zoomCost.color = affordable || pressure ? Gold : Cinnabar;
            if (zoomHint != null)
            {
                if (pressure)
                    zoomHint.text = "压力牌不能拖出，回合结束时自动结算";
                else if (!affordable)
                    zoomHint.text = "耐心不足，暂时不能打出";
                else
                    zoomHint.text = "关闭后，把牌拖到上方区域打出";
            }
        }

        void CloseZoom()
        {
            zoomIndex = -1;
            zoomRoot.SetActive(false);
            HideBuffTip();
        }

        public void ShowBuffTip(BuffDefinition buff, RectTransform source)
        {
            if (buff == null || buffTipRoot == null || source == null || uiRoot == null)
                return;

            buffTipTitle.text = string.IsNullOrEmpty(buff.displayName) ? "未命名效果" : buff.displayName;
            buffTipBody.text = string.IsNullOrEmpty(buff.description) ? "还没有写说明。" : buff.description;
            buffTipRect.anchorMin = new Vector2(0.5f, 0.5f);
            buffTipRect.anchorMax = new Vector2(0.5f, 0.5f);
            buffTipRect.pivot = new Vector2(0.5f, 0f);
            buffTipRect.sizeDelta = new Vector2(440f, 120f);
            buffTipRoot.SetActive(true);
            var bodyRect = buffTipBody.rectTransform;
            bodyRect.anchorMin = new Vector2(0.5f, 1f);
            bodyRect.anchorMax = new Vector2(0.5f, 1f);
            bodyRect.pivot = new Vector2(0.5f, 1f);
            bodyRect.sizeDelta = new Vector2(400f, 28f);
            float bodyHeight = Mathf.Max(28f, buffTipBody.preferredHeight);
            bodyRect.sizeDelta = new Vector2(400f, bodyHeight);
            bodyRect.anchoredPosition = new Vector2(0f, -52f);
            buffTipRect.sizeDelta = new Vector2(440f, 52f + bodyHeight + 18f);
            buffTipRoot.transform.SetAsLastSibling();

            var corners = new Vector3[4];
            source.GetWorldCorners(corners);
            Vector3 top = (corners[1] + corners[2]) * 0.5f;
            Vector3 bottom = (corners[0] + corners[3]) * 0.5f;
            float scale = uiRoot.lossyScale.y;
            if (scale < 0.01f)
                scale = 0.01f;
            float gap = 8f * scale;
            float height = buffTipRect.sizeDelta.y;
            buffTipRect.pivot = new Vector2(0.5f, 0f);
            buffTipRect.position = top + new Vector3(0f, gap, 0f);
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, buffTipRect.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(uiRoot, screen, null, out Vector2 local);
            Rect area = uiRoot.rect;
            if (local.y + height > area.yMax - 12f)
            {
                buffTipRect.pivot = new Vector2(0.5f, 1f);
                buffTipRect.position = bottom - new Vector3(0f, gap, 0f);
                screen = RectTransformUtility.WorldToScreenPoint(null, buffTipRect.position);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(uiRoot, screen, null, out local);
            }

            float half = buffTipRect.sizeDelta.x * 0.5f;
            local.x = Mathf.Clamp(local.x, area.xMin + half + 12f, area.xMax - half - 12f);
            if (buffTipRect.pivot.y < 0.5f)
                local.y = Mathf.Clamp(local.y, area.yMin + 12f, area.yMax - height - 12f);
            else
                local.y = Mathf.Clamp(local.y, area.yMin + height + 12f, area.yMax - 12f);
            buffTipRect.anchorMin = new Vector2(0.5f, 0.5f);
            buffTipRect.anchorMax = new Vector2(0.5f, 0.5f);
            buffTipRect.anchoredPosition = local;
        }

        public void HideBuffTip()
        {
            if (buffTipRoot != null)
                buffTipRoot.SetActive(false);
        }

        public RectTransform DragLayer => dragLayer;
        public bool DragBlocked => !string.IsNullOrEmpty(dragBlockReason);

        public void OpenHandCard(int index)
        {
            ShowZoom(index);
        }

        public void BeginCardDrag(int index)
        {
            dragBlockReason = PlayBlockReason(index);
            UpdatePlayZone(true, false);
        }

        public void SetPlayZoneHot(bool hot)
        {
            UpdatePlayZone(true, hot);
        }

        public bool CardInPlayZone(RectTransform card, Vector2 pointer, Camera camera)
        {
            if (playZone == null)
                return false;
            if (RectTransformUtility.RectangleContainsScreenPoint(playZone, pointer, camera))
                return true;
            if (card == null)
                return false;
            return ScreenRect(card, camera).Overlaps(ScreenRect(playZone, camera));
        }

        static Rect ScreenRect(RectTransform rect, Camera camera)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            Vector2 max = min;
            for (int i = 1; i < 4; i++)
            {
                Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corners[i]);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        public void ReturnCardToHand(GameObject card, Transform home, int sibling)
        {
            UpdatePlayZone(false, false);
            if (card == null)
                return;
            card.transform.localScale = Vector3.one;
            var layout = card.GetComponent<LayoutElement>();
            if (layout != null)
                layout.ignoreLayout = false;
            if (home == null)
            {
                Destroy(card);
                if (engine != null && battleRoot != null && battleRoot.activeSelf)
                    RefreshBattle();
                return;
            }

            card.transform.SetParent(home, false);
            int last = Mathf.Max(0, home.childCount - 1);
            card.transform.SetSiblingIndex(Mathf.Clamp(sibling, 0, last));
            if (handContent != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(handContent);
        }

        public void CancelBlockedPlay(GameObject card, Transform home, int sibling)
        {
            string reason = dragBlockReason;
            ReturnCardToHand(card, home, sibling);
            if (!string.IsNullOrEmpty(reason))
                SetLog(reason);
        }

        public void CompleteCardPlay(int index, GameObject dragged)
        {
            if (dragged != null)
            {
                dragged.SetActive(false);
                Destroy(dragged);
            }

            UpdatePlayZone(false, false);
            CloseZoom();
            ClosePile();
            if (engine != null && index >= 0 && index < engine.State.Hand.Count)
                SetLog(engine.PlayCard(index));
            if (engine != null && battleRoot != null && battleRoot.activeSelf)
                RefreshBattle();
        }

        string PlayBlockReason(int index)
        {
            if (engine == null || index < 0 || index >= engine.State.Hand.Count)
                return "没有这张牌";
            if (engine.State.DealEnded)
                return "交易已结束";
            CardDefinition card = engine.State.Hand[index].Definition;
            if (card == null)
                return "这张牌是空的";
            if (card.isPressureCard)
                return "压力牌不能打出";
            if (engine.PlayCost(card) > engine.State.Patience)
                return "耐心不足，不能打出";
            return null;
        }

        void UpdatePlayZone(bool dragging, bool hot)
        {
            if (playZoneImage == null || playZoneLabel == null)
                return;
            if (!dragging)
            {
                dragBlockReason = null;
                playZoneImage.color = new Color(Gold.r, Gold.g, Gold.b, 0f);
                playZoneLabel.text = "把牌拖到这里打出";
                playZoneLabel.color = Muted;
                return;
            }

            if (!string.IsNullOrEmpty(dragBlockReason))
            {
                playZoneImage.color = hot
                    ? new Color(Cinnabar.r, Cinnabar.g, Cinnabar.b, 0.42f)
                    : new Color(Cinnabar.r, Cinnabar.g, Cinnabar.b, 0.18f);
                playZoneLabel.text = dragBlockReason;
                playZoneLabel.color = Paper;
                return;
            }

            playZoneImage.color = hot
                ? new Color(Gold.r, Gold.g, Gold.b, 0.40f)
                : new Color(Gold.r, Gold.g, Gold.b, 0.16f);
            playZoneLabel.text = hot ? "松手打出" : "拖到这里打出";
            playZoneLabel.color = Paper;
        }

        void OpenPile(bool discardPile)
        {
            if (engine == null)
                return;
            HideBuffTip();
            CloseZoom();
            pileIsDiscard = discardPile;
            pileTitle.text = discardPile ? "弃牌区" : "牌库";
            pileRoot.SetActive(true);
            RebuildPile();
        }

        void RebuildPile()
        {
            for (int i = pileContent.childCount - 1; i >= 0; i--)
                DestroyImmediate(pileContent.GetChild(i).gameObject);

            var pile = pileIsDiscard ? engine.State.Discard : engine.State.Draw;
            pileDetail.text = pile.Count == 0 ? "这里没有牌。" : "点一张牌查看描述。";
            for (int n = pile.Count - 1; n >= 0; n--)
            {
                int index = n;
                CardDefinition card = pile[index].Definition;
                string name = card != null ? card.displayName : "空牌";
                bool pressure = card != null && card.isPressureCard;
                var button = MakeButton(pileContent, name, pressure ? PressurePaper : Paper, Ink, 22, () => ShowPileCard(index));
                var layout = button.gameObject.AddComponent<LayoutElement>();
                layout.preferredHeight = 64f;
                layout.minHeight = 64f;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(pileContent);
        }

        void ShowPileCard(int index)
        {
            var pile = pileIsDiscard ? engine.State.Discard : engine.State.Draw;
            if (index < 0 || index >= pile.Count)
                return;
            CardDefinition card = pile[index].Definition;
            string name = card != null ? card.displayName : "空牌";
            string description = card != null ? card.description : string.Empty;
            pileDetail.text = string.IsNullOrEmpty(description)
                ? name + "\n\n只能查看，不能打出。"
                : name + "\n\n" + description + "\n\n只能查看，不能打出。";
        }

        void ClosePile()
        {
            pileRoot.SetActive(false);
        }

        void ShowGlossary()
        {
            HideBuffTip();
            CloseZoom();
            ClosePile();
            glossaryRoot.SetActive(true);
            RebuildGlossary();
        }

        void CloseGlossary()
        {
            glossaryRoot.SetActive(false);
        }

        void RebuildGlossary()
        {
            for (int i = glossaryContent.childCount - 1; i >= 0; i--)
                DestroyImmediate(glossaryContent.GetChild(i).gameObject);

            var buffs = CollectBuffs();
            for (int i = 0; i < buffs.Count; i++)
            {
                BuffDefinition buff = buffs[i];
                var row = PanelOf(glossaryContent, buff.displayName, new Color(0.16f, 0.12f, 0.09f, 1f));
                var element = row.gameObject.AddComponent<LayoutElement>();
                element.preferredHeight = 108f;
                element.minHeight = 108f;
                var name = Label(row, 26, Gold, TextAnchor.UpperLeft, FontStyle.Bold);
                name.text = string.IsNullOrEmpty(buff.displayName) ? "未命名效果" : buff.displayName;
                Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -10f), new Vector2(760f, 36f));
                var body = Label(row, 22, Paper, TextAnchor.UpperLeft, FontStyle.Normal);
                body.text = string.IsNullOrEmpty(buff.description) ? "还没有写说明。" : buff.description;
                Place(body.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -48f), new Vector2(760f, 52f));
            }

            if (buffs.Count == 0)
            {
                var empty = Label(glossaryContent, 24, Muted, TextAnchor.UpperLeft, FontStyle.Normal);
                empty.text = "还没有可查看的效果。";
                var element = empty.gameObject.AddComponent<LayoutElement>();
                element.preferredHeight = 48f;
                element.minHeight = 48f;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(glossaryContent);
        }

        void RebuildStatusRow(RectTransform row, BuffTarget target)
        {
            if (row == null)
                return;
            HideBuffTip();
            for (int i = row.childCount - 1; i >= 0; i--)
                DestroyImmediate(row.GetChild(i).gameObject);
            if (engine == null)
                return;

            var buffs = engine.State.Buffs;
            for (int i = 0; i < buffs.Count; i++)
            {
                ActiveBuff buff = buffs[i];
                if (buff.Target != target || buff.Definition == null)
                    continue;
                string life = buff.Permanent ? "永久" : buff.Remaining + "回合";
                AddStatusChip(row, buff.Definition, "×" + buff.Stacks + " " + life);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(row);
        }

        void AddStatusChip(RectTransform row, BuffDefinition buff, string suffix)
        {
            var go = new GameObject(string.IsNullOrEmpty(buff.displayName) ? "状态" : buff.displayName, typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(row, false);
            var image = go.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = true;
            string name = string.IsNullOrEmpty(buff.displayName) ? "未命名" : buff.displayName;
            float nameWidth = Mathf.Max(1f, MeasureText(name, 20, FontStyle.Normal));
            float suffixWidth = Mathf.Max(1f, MeasureText(suffix, 20, FontStyle.Normal));
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(nameWidth + suffixWidth, 28f);
            var chipElement = go.AddComponent<LayoutElement>();
            chipElement.preferredHeight = 28f;
            chipElement.preferredWidth = nameWidth + suffixWidth;
            var layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var nameGo = new GameObject("Name", typeof(RectTransform), typeof(LayoutElement));
            nameGo.transform.SetParent(go.transform, false);
            var nameLabel = Label(nameGo.transform, 20, BuffBlueOnDark, TextAnchor.MiddleLeft, FontStyle.Normal);
            nameLabel.text = name;
            nameLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            nameLabel.verticalOverflow = VerticalWrapMode.Overflow;
            Stretch(nameLabel.rectTransform, 0f, 0f, 0f, 0f);
            var nameElement = nameGo.GetComponent<LayoutElement>();
            nameElement.preferredWidth = nameWidth;
            nameElement.preferredHeight = 28f;

            var suffixLabel = Label(go.transform, 20, Muted, TextAnchor.MiddleLeft, FontStyle.Normal);
            suffixLabel.text = suffix;
            suffixLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            suffixLabel.verticalOverflow = VerticalWrapMode.Overflow;
            var suffixElement = suffixLabel.gameObject.AddComponent<LayoutElement>();
            suffixElement.preferredWidth = suffixWidth;
            suffixElement.preferredHeight = 28f;

            var hover = go.AddComponent<BuffTermHover>();
            hover.Bind(this, buff);
        }

        string InterestFace(CardDefinition card)
        {
            int interest = BattleEngine.InterestAmount(card);
            if (interest <= 0 || engine == null)
                return string.Empty;
            int times = engine.NextInterestTimes;
            if (times > 1)
                return "兴趣 <color=" + ColorHex(BuffBlue) + ">" + (interest * times) + "</color>";
            return "兴趣 " + interest;
        }

        string BoostInterestText(CardDefinition card, ref string description)
        {
            int interest = BattleEngine.InterestAmount(card);
            if (interest <= 0 || engine == null || engine.NextInterestTimes <= 1 || string.IsNullOrEmpty(description))
                return null;
            string digits = interest.ToString();
            int at = IndexOfWholeNumber(description, digits);
            if (at < 0)
                return null;
            string boosted = (interest * engine.NextInterestTimes).ToString();
            description = description.Substring(0, at) + boosted + description.Substring(at + digits.Length);
            return boosted;
        }

        static int IndexOfWholeNumber(string text, string digits)
        {
            int start = 0;
            while (start < text.Length)
            {
                int at = text.IndexOf(digits, start, StringComparison.Ordinal);
                if (at < 0)
                    return -1;
                bool left = at > 0 && char.IsDigit(text[at - 1]);
                int end = at + digits.Length;
                bool right = end < text.Length && char.IsDigit(text[end]);
                if (!left && !right)
                    return at;
                start = at + 1;
            }

            return -1;
        }

        static string ColorHex(Color color)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}",
                Mathf.RoundToInt(color.r * 255f),
                Mathf.RoundToInt(color.g * 255f),
                Mathf.RoundToInt(color.b * 255f));
        }

        void FillTermText(RectTransform host, string description, float maxWidth, int size, Color color, string accent = null, Color accentColor = default)
        {
            if (host == null)
                return;
            HideBuffTip();
            for (int i = host.childCount - 1; i >= 0; i--)
                DestroyImmediate(host.GetChild(i).gameObject);
            if (string.IsNullOrEmpty(description))
                return;

            var buffs = CollectBuffs();
            float lineHeight = size + 10f;
            float x = 0f;
            float y = 0f;
            var run = new StringBuilder();
            float runWidth = 0f;
            FontStyle style = FontStyle.Normal;

            void NewLine()
            {
                x = 0f;
                y += lineHeight;
            }

            void FlushRun()
            {
                if (run.Length == 0)
                    return;
                PlaceTermRun(host, run.ToString(), null, x, y, runWidth, lineHeight, size, color, style);
                x += runWidth;
                run.Length = 0;
                runWidth = 0f;
            }

            int index = 0;
            while (index < description.Length)
            {
                char character = description[index];
                if (character == '\n' || character == '\r')
                {
                    FlushRun();
                    NewLine();
                    if (character == '\r' && index + 1 < description.Length && description[index + 1] == '\n')
                        index++;
                    index++;
                    continue;
                }

                if (!string.IsNullOrEmpty(accent)
                    && index + accent.Length <= description.Length
                    && string.Compare(description, index, accent, 0, accent.Length, StringComparison.Ordinal) == 0
                    && (index == 0 || !char.IsDigit(description[index - 1]))
                    && (index + accent.Length >= description.Length || !char.IsDigit(description[index + accent.Length])))
                {
                    FlushRun();
                    float accentWidth = MeasureText(accent, size, style);
                    if (x > 0f && x + accentWidth > maxWidth)
                        NewLine();
                    PlaceTermRun(host, accent, null, x, y, accentWidth, lineHeight, size, accentColor, style);
                    x += accentWidth;
                    index += accent.Length;
                    accent = null;
                    continue;
                }

                BuffDefinition buff = MatchBuffAt(description, index, buffs);
                if (buff != null)
                {
                    FlushRun();
                    string term = buff.displayName;
                    float width = MeasureText(term, size, style);
                    if (x > 0f && x + width > maxWidth)
                        NewLine();
                    PlaceTermRun(host, term, buff, x, y, width, lineHeight, size, BuffBlue, style);
                    x += width;
                    index += term.Length;
                    continue;
                }

                float charWidth = MeasureText(character.ToString(), size, style);
                if (run.Length > 0 && x + runWidth + charWidth > maxWidth)
                {
                    FlushRun();
                    NewLine();
                }
                else if (run.Length == 0 && x > 0f && x + charWidth > maxWidth)
                {
                    NewLine();
                }

                run.Append(character);
                runWidth += charWidth;
                index++;
            }

            FlushRun();
        }

        void PlaceTermRun(RectTransform host, string value, BuffDefinition buff, float x, float y, float width, float lineHeight, int size, Color color, FontStyle style)
        {
            bool link = buff != null;
            var go = new GameObject(link ? buff.displayName : "Text", typeof(RectTransform));
            if (link)
            {
                var hit = go.AddComponent<Image>();
                hit.color = new Color(0f, 0f, 0f, 0f);
                hit.raycastTarget = true;
            }

            go.transform.SetParent(host, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(Mathf.Max(1f, width), lineHeight);
            var label = Label(go.transform, size, color, TextAnchor.MiddleLeft, style);
            label.text = value;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            Stretch(label.rectTransform, 0f, 0f, 0f, 0f);
            if (!link)
                return;

            var hover = go.AddComponent<BuffTermHover>();
            hover.Bind(this, buff);
        }

        static BuffDefinition MatchBuffAt(string text, int index, List<BuffDefinition> buffs)
        {
            BuffDefinition best = null;
            int bestLength = 0;
            if (buffs == null)
                return null;
            for (int i = 0; i < buffs.Count; i++)
            {
                BuffDefinition buff = buffs[i];
                if (buff == null)
                    continue;
                string name = buff.displayName;
                if (string.IsNullOrEmpty(name) || name.Length < 2 || name.Length <= bestLength)
                    continue;
                if (index + name.Length > text.Length)
                    continue;
                if (string.Compare(text, index, name, 0, name.Length, StringComparison.Ordinal) != 0)
                    continue;
                best = buff;
                bestLength = name.Length;
            }

            return best;
        }

        float MeasureText(string value, int size, FontStyle style)
        {
            if (string.IsNullOrEmpty(value) || font == null)
                return 0f;
            font.RequestCharactersInTexture(value, size, style);
            float width = 0f;
            for (int i = 0; i < value.Length; i++)
            {
                if (!font.GetCharacterInfo(value[i], out CharacterInfo info, size, style))
                {
                    width += size;
                    continue;
                }

                width += info.advance;
            }

            return width;
        }

        List<BuffDefinition> CollectBuffs()
        {
            var list = new List<BuffDefinition>();
            if (setup == null)
                return list;
            AddBuffs(list, setup.buffGlossary);
            if (setup.cardChoices != null)
            {
                for (int i = 0; i < setup.cardChoices.Count; i++)
                    AddCardBuffs(list, setup.cardChoices[i]);
            }

            if (setup.deck != null && setup.deck.entries != null)
            {
                for (int i = 0; i < setup.deck.entries.Count; i++)
                {
                    DeckEntry entry = setup.deck.entries[i];
                    if (entry != null)
                        AddCardBuffs(list, entry.card);
                }
            }

            if (setup.pressurePool != null && setup.pressurePool.entries != null)
            {
                for (int i = 0; i < setup.pressurePool.entries.Count; i++)
                {
                    PressureEntry entry = setup.pressurePool.entries[i];
                    if (entry != null)
                        AddCardBuffs(list, entry.card);
                }
            }

            if (setup.customer != null && setup.customer.intents != null)
            {
                for (int i = 0; i < setup.customer.intents.Count; i++)
                {
                    IntentEntry intent = setup.customer.intents[i];
                    if (intent != null)
                        AddBuff(list, intent.buff);
                }
            }

            return list;
        }

        static void AddCardBuffs(List<BuffDefinition> list, CardDefinition card)
        {
            if (card == null || card.effects == null)
                return;
            for (int i = 0; i < card.effects.Count; i++)
            {
                EffectBinding binding = card.effects[i];
                if (binding != null)
                    AddBuff(list, binding.buff);
            }
        }

        static void AddBuffs(List<BuffDefinition> list, List<BuffDefinition> source)
        {
            if (source == null)
                return;
            for (int i = 0; i < source.Count; i++)
                AddBuff(list, source[i]);
        }

        static void AddBuff(List<BuffDefinition> list, BuffDefinition buff)
        {
            if (buff != null && !list.Contains(buff))
                list.Add(buff);
        }

        void OnEndTurn()
        {
            if (engine == null)
                return;
            CloseZoom();
            ClosePile();
            SetLog(engine.EndTurn());
            RefreshBattle();
        }

        void OnEndDeal()
        {
            if (engine == null)
                return;
            CloseZoom();
            ClosePile();
            SetLog(engine.EndDeal());
            RefreshBattle();
        }

        void ShowResult()
        {
            var state = engine.State;
            resultTitle.text = state.EndReason;
            resultBody.text = "成本价  " + state.CostPrice
                + "\n标价  " + state.ListPrice
                + "\n心理预期  " + state.PsychePrice;
            int delta = state.CurrentPrice - state.CostPrice;
            string sign = delta > 0 ? "+" : string.Empty;
            resultDelta.text = "与成本价相差  " + sign + delta;
            resultRoot.SetActive(true);
        }

        void SetLog(string message)
        {
            logText.text = message ?? string.Empty;
        }

        void Build()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (FindObjectOfType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(transform, false);
            }

            var camera = Camera.main;
            if (camera != null)
                camera.backgroundColor = InkBg;

            uiRoot = canvasGo.GetComponent<RectTransform>();
            var root = uiRoot;
            var background = PanelOf(root, "Background", InkBg);
            Stretch(background, 0f, 0f, 0f, 0f);
            background.GetComponent<Image>().raycastTarget = false;

            draftRoot = BuildDraft(root);
            markupRoot = BuildMarkup(root);
            battleRoot = BuildBattle(root);
            zoomRoot = BuildZoom(root);
            pileRoot = BuildPile(root);
            glossaryRoot = BuildGlossary(root);
            resultRoot = BuildResult(root);
            BuildBuffTip(root);
        }

        RectTransform CreateBuffRow(Transform parent)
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

        void BuildBuffTip(RectTransform root)
        {
            var frame = PanelOf(root, "BuffTip", Gold);
            buffTipRect = frame;
            buffTipRoot = frame.gameObject;
            Place(frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(440f, 120f));
            frame.GetComponent<Image>().raycastTarget = false;
            var paper = PanelOf(frame, "Paper", Paper);
            Stretch(paper, 3f, 3f, 3f, 3f);
            paper.GetComponent<Image>().raycastTarget = false;
            buffTipTitle = Label(paper, 22, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(buffTipTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -12f), new Vector2(400f, 34f));
            buffTipBody = Label(paper, 20, Ink, TextAnchor.UpperLeft, FontStyle.Normal);
            buffTipBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            buffTipBody.verticalOverflow = VerticalWrapMode.Overflow;
            Place(buffTipBody.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(400f, 28f));
            buffTipRoot.SetActive(false);
        }

        GameObject BuildDraft(RectTransform root)
        {
            var panel = PanelOf(root, "Draft", InkBg);
            Stretch(panel, 0f, 0f, 0f, 0f);
            var host = panel.transform;

            draftTitle = Label(host, 48, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            draftTitle.text = "组建牌库";
            Place(draftTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(800f, 64f));
            draftHint = Label(host, 22, Muted, TextAnchor.UpperCenter, FontStyle.Normal);
            Place(draftHint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(1200f, 64f));

            var scroll = CreateVerticalScroll(host, out draftContent);
            scroll.anchorMin = new Vector2(0.5f, 0f);
            scroll.anchorMax = new Vector2(0.5f, 1f);
            scroll.pivot = new Vector2(0.5f, 0.5f);
            scroll.anchoredPosition = Vector2.zero;
            scroll.sizeDelta = new Vector2(1080f, -380f);

            draftCountText = Label(host, 28, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(draftCountText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-180f, 36f), new Vector2(280f, 64f));
            draftNextButton = MakeButton(host, "去选加价", Gold, Ink, 28, ShowMarkup);
            Place(draftNextButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(180f, 36f), new Vector2(280f, 64f));
            return panel.gameObject;
        }

        GameObject BuildMarkup(RectTransform root)
        {
            var panel = PanelOf(root, "Markup", InkBg);
            Stretch(panel, 0f, 0f, 0f, 0f);
            var host = panel.transform;

            markupTitle = Label(host, 64, Paper, TextAnchor.UpperCenter, FontStyle.Bold);
            Place(markupTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(1200f, 90f));

            markupBody = Label(host, 26, Muted, TextAnchor.UpperCenter, FontStyle.Normal);
            Place(markupBody.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(1100f, 140f));

            markupCost = Label(host, 32, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(markupCost.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -340f), new Vector2(800f, 50f));

            var choiceGo = new GameObject("Choices", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            choiceGo.transform.SetParent(host, false);
            markupChoices = choiceGo.GetComponent<RectTransform>();
            Place(markupChoices, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -430f), new Vector2(1200f, 80f));
            var row = choiceGo.GetComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 18f;
            row.childControlWidth = false;
            row.childControlHeight = false;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            choiceGo.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            markupPreview = Label(host, 30, Paper, TextAnchor.UpperCenter, FontStyle.Normal);
            Place(markupPreview.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -560f), new Vector2(800f, 160f));

            var back = MakeButton(host, "返回改牌", Panel, Paper, 26, ShowDraft);
            Place(back.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-190f, -760f), new Vector2(240f, 76f));
            confirmButton = MakeButton(host, "开始交易", Gold, Ink, 30, ConfirmDeal);
            Place(confirmButton.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(190f, -760f), new Vector2(320f, 76f));

            markupHint = Label(host, 20, Muted, TextAnchor.LowerCenter, FontStyle.Normal);
            Place(markupHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(1400f, 40f));
            return panel.gameObject;
        }

        GameObject BuildBattle(RectTransform root)
        {
            var panel = new GameObject("Battle", typeof(RectTransform));
            panel.transform.SetParent(root, false);
            Stretch(panel.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            var host = panel.transform;

            var glossaryButton = MakeButton(host, "效果说明", Panel, Paper, 22, ShowGlossary);
            Place(glossaryButton.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(148f, 40f));

            artifactText = Label(host, 22, Muted, TextAnchor.UpperLeft, FontStyle.Normal);
            Place(artifactText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(180f, -18f), new Vector2(560f, 36f));
            customerText = Label(host, 40, Paper, TextAnchor.UpperLeft, FontStyle.Bold);
            Place(customerText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -64f), new Vector2(700f, 52f));
            intentText = Label(host, 28, Gold, TextAnchor.UpperLeft, FontStyle.Normal);
            Place(intentText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -124f), new Vector2(900f, 40f));
            customerStatsText = Label(host, 24, Paper, TextAnchor.UpperLeft, FontStyle.Normal);
            Place(customerStatsText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -168f), new Vector2(360f, 32f));
            BuildInterestBar(host);
            customerBuffRow = CreateBuffRow(host);
            Place(customerBuffRow, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -312f), new Vector2(1000f, 30f));

            priceCaptionText = Label(host, 22, Muted, TextAnchor.MiddleLeft, FontStyle.Normal);
            priceCaptionText.text = "心理预期";
            Place(priceCaptionText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-520f, -28f), new Vector2(160f, 36f));
            priceText = Label(host, 36, Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            Place(priceText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -28f), new Vector2(280f, 40f));

            var track = PanelOf(host, "PriceTrack", new Color(0.08f, 0.06f, 0.05f, 1f));
            Place(track, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -78f), new Vector2(520f, 32f));
            var fill = PanelOf(track, "PriceFill", Gold);
            priceFill = fill;
            Stretch(priceFill, 0f, 0f, 0f, 0f);
            priceFill.GetComponent<Image>().raycastTarget = false;
            var mark = PanelOf(track, "CostMark", Paper);
            costMark = mark;
            costMark.anchorMin = new Vector2(0.5f, 0f);
            costMark.anchorMax = new Vector2(0.5f, 1f);
            costMark.pivot = new Vector2(0.5f, 0.5f);
            costMark.sizeDelta = new Vector2(4f, 14f);
            costMark.anchoredPosition = Vector2.zero;
            mark.GetComponent<Image>().raycastTarget = false;

            costBarText = Label(host, 20, Muted, TextAnchor.UpperLeft, FontStyle.Normal);
            Place(costBarText.rectTransform, new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(-568f, -114f), new Vector2(240f, 28f));
            listBarText = Label(host, 20, Muted, TextAnchor.UpperRight, FontStyle.Normal);
            Place(listBarText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -114f), new Vector2(240f, 28f));

            logText = Label(host, 22, Paper, TextAnchor.UpperLeft, FontStyle.Normal);
            Place(logText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -348f), new Vector2(1400f, 72f));

            float aboveHand = HandBottom + HandCardHeight + 16f;
            playerStatsText = Label(host, 26, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(playerStatsText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(190f, aboveHand + 44f), new Vector2(760f, 48f));
            playerBuffRow = CreateBuffRow(host);
            Place(playerBuffRow, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(190f, aboveHand), new Vector2(760f, 32f));

            endTurnButton = MakeButton(host, "结束回合", Gold, Ink, 26, OnEndTurn);
            Place(endTurnButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-360f, aboveHand + 4f), new Vector2(250f, 68f));
            endTurnLabel = endTurnButton.GetComponentInChildren<Text>();
            endDealButton = MakeButton(host, "结束交易", Cinnabar, Paper, 26, OnEndDeal);
            Place(endDealButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, aboveHand + 4f), new Vector2(250f, 68f));

            var deckButton = MakeButton(host, "牌库", Panel, Paper, 24, () => OpenPile(false));
            Place(deckButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 28f), new Vector2(140f, 160f));
            deckCountText = deckButton.GetComponentInChildren<Text>();

            var discardButton = MakeButton(host, "弃牌", Panel, Paper, 24, () => OpenPile(true));
            Place(discardButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 28f), new Vector2(140f, 160f));
            discardCountText = discardButton.GetComponentInChildren<Text>();

            var scroll = CreateHorizontalScroll(host, out handContent, out handViewport);
            handScroll = scroll.GetComponent<ScrollRect>();
            var scrollRect = scroll.GetComponent<RectTransform>();
            scrollRect.anchorMin = new Vector2(0f, 0f);
            scrollRect.anchorMax = new Vector2(1f, 0f);
            scrollRect.pivot = new Vector2(0.5f, 0f);
            scrollRect.offsetMin = new Vector2(186f, HandBottom);
            scrollRect.offsetMax = new Vector2(-186f, HandBottom + HandCardHeight);

            playZone = PanelOf(host, "PlayZone", new Color(Gold.r, Gold.g, Gold.b, 0f));
            Place(playZone, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, HandBottom + HandCardHeight + 100f), new Vector2(920f, 160f));
            playZoneImage = playZone.GetComponent<Image>();
            playZoneImage.raycastTarget = false;
            playZoneLabel = Label(playZone, 30, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(playZoneLabel.rectTransform, 16f, 16f, 16f, 16f);
            UpdatePlayZone(false, false);

            dragLayer = PanelOf(host, "DragLayer", new Color(1f, 1f, 1f, 0f));
            Stretch(dragLayer, 0f, 0f, 0f, 0f);
            dragLayer.GetComponent<Image>().raycastTarget = false;
            return panel;
        }

        GameObject BuildZoom(RectTransform root)
        {
            var panel = new GameObject("Zoom", typeof(RectTransform));
            panel.transform.SetParent(root, false);
            Stretch(panel.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            var dim = MakeButton(panel.transform, string.Empty, new Color(0f, 0f, 0f, 0.55f), Paper, 1, CloseZoom);
            Stretch(dim.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            dim.GetComponentInChildren<Text>().text = string.Empty;

            var frame = PanelOf(panel.transform, "Frame", Gold);
            Place(frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(576f, 716f));
            var card = PanelOf(frame, "Card", Paper);
            zoomCardImage = card.GetComponent<Image>();
            Stretch(card, 8f, 8f, 8f, 8f);
            zoomTitle = Label(card, 36, Ink, TextAnchor.UpperCenter, FontStyle.Bold);
            Place(zoomTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(480f, 56f));
            zoomTermRoot = new GameObject("Body", typeof(RectTransform)).GetComponent<RectTransform>();
            zoomTermRoot.SetParent(card, false);
            Place(zoomTermRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(480f, 340f));
            zoomCost = Label(card, 26, Cinnabar, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(zoomCost.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 156f), new Vector2(480f, 36f));
            zoomHint = Label(card, 22, new Color(0.38f, 0.28f, 0.20f, 1f), TextAnchor.MiddleCenter, FontStyle.Normal);
            zoomHint.text = "关闭后，把牌拖到上方区域打出";
            Place(zoomHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(480f, 32f));
            var close = MakeButton(card, "关闭", Panel, Paper, 28, CloseZoom);
            Place(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(220f, 64f));
            panel.SetActive(false);
            return panel;
        }

        GameObject BuildPile(RectTransform root)
        {
            var panel = new GameObject("Pile", typeof(RectTransform));
            panel.transform.SetParent(root, false);
            Stretch(panel.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            var dim = MakeButton(panel.transform, string.Empty, new Color(0f, 0f, 0f, 0.55f), Paper, 1, ClosePile);
            Stretch(dim.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            dim.GetComponentInChildren<Text>().text = string.Empty;

            var window = PanelOf(panel.transform, "Window", Panel);
            Place(window, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1100f, 680f));
            pileTitle = Label(window, 32, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(pileTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -16f), new Vector2(400f, 48f));
            var close = MakeButton(window, "关闭", Cinnabar, Paper, 24, ClosePile);
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -18f), new Vector2(140f, 48f));

            var listScroll = CreateVerticalScroll(window, out pileContent);
            var listRect = listScroll.GetComponent<RectTransform>();
            listRect.anchorMin = new Vector2(0f, 0f);
            listRect.anchorMax = new Vector2(0f, 1f);
            listRect.pivot = new Vector2(0f, 0.5f);
            listRect.offsetMin = new Vector2(24f, 24f);
            listRect.offsetMax = new Vector2(444f, -80f);

            pileDetail = Label(window, 26, Paper, TextAnchor.UpperLeft, FontStyle.Normal);
            var detailRect = pileDetail.rectTransform;
            detailRect.anchorMin = new Vector2(0f, 0f);
            detailRect.anchorMax = new Vector2(1f, 1f);
            detailRect.offsetMin = new Vector2(470f, 28f);
            detailRect.offsetMax = new Vector2(-28f, -84f);
            panel.SetActive(false);
            return panel;
        }

        GameObject BuildGlossary(RectTransform root)
        {
            var panel = new GameObject("Glossary", typeof(RectTransform));
            panel.transform.SetParent(root, false);
            Stretch(panel.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            var dim = MakeButton(panel.transform, string.Empty, new Color(0f, 0f, 0f, 0.55f), Paper, 1, CloseGlossary);
            Stretch(dim.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            dim.GetComponentInChildren<Text>().text = string.Empty;

            var window = PanelOf(panel.transform, "Window", Panel);
            Place(window, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 640f));
            var title = Label(window, 32, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.text = "效果说明";
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -16f), new Vector2(400f, 48f));
            var close = MakeButton(window, "关闭", Cinnabar, Paper, 24, CloseGlossary);
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -18f), new Vector2(140f, 48f));

            var scroll = CreateVerticalScroll(window, out glossaryContent);
            var scrollRect = scroll.GetComponent<RectTransform>();
            scrollRect.anchorMin = Vector2.zero;
            scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = new Vector2(24f, 24f);
            scrollRect.offsetMax = new Vector2(-24f, -80f);
            panel.SetActive(false);
            return panel;
        }

        GameObject BuildResult(RectTransform root)
        {
            var panel = new GameObject("Result", typeof(RectTransform));
            panel.transform.SetParent(root, false);
            Stretch(panel.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            var dim = PanelOf(panel.transform, "Dim", new Color(0f, 0f, 0f, 0.62f));
            Stretch(dim, 0f, 0f, 0f, 0f);
            var window = PanelOf(panel.transform, "Window", Paper);
            Place(window, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 520f));
            resultTitle = Label(window, 36, Ink, TextAnchor.UpperCenter, FontStyle.Bold);
            Place(resultTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(560f, 60f));
            resultBody = Label(window, 28, Ink, TextAnchor.UpperCenter, FontStyle.Normal);
            Place(resultBody.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(520f, 180f));
            resultDelta = Label(window, 26, Cinnabar, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(resultDelta.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(520f, 40f));
            var again = MakeButton(window, "再来一局", Gold, Ink, 28, ShowDraft);
            Place(again.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(280f, 68f));
            panel.SetActive(false);
            return panel;
        }

        RectTransform CreateHorizontalScroll(Transform parent, out RectTransform content, out RectTransform viewport)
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

        RectTransform CreateVerticalScroll(Transform parent, out RectTransform content)
        {
            var go = new GameObject("PileScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.18f);
            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewportGo.transform.SetParent(go.transform, false);
            var viewport = viewportGo.GetComponent<RectTransform>();
            Stretch(viewport, 8f, 8f, 8f, 8f);
            viewportGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            viewportGo.GetComponent<Mask>().showMaskGraphic = false;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(viewport, false);
            content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 0f);
            var layout = contentGo.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.padding = new RectOffset(8, 8, 8, 8);
            contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = go.GetComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return go.GetComponent<RectTransform>();
        }

        RectTransform PanelOf(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go.GetComponent<RectTransform>();
        }

        Text Label(Transform parent, int size, Color color, TextAnchor anchor, FontStyle style)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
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

        Button MakeButton(Transform parent, string label, Color background, Color foreground, int size, UnityAction onClick)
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
            if (onClick != null)
                button.onClick.AddListener(onClick);
            var text = Label(go.transform, size, foreground, TextAnchor.MiddleCenter, FontStyle.Bold);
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

        static Font LoadFont()
        {
            string[] prefer =
            {
                "Microsoft YaHei",
                "微软雅黑",
                "SimHei",
                "黑体",
                "DengXian",
                "等线",
                "PingFang SC",
                "Noto Sans CJK SC",
            };
            var installed = Font.GetOSInstalledFontNames();
            for (int i = 0; i < prefer.Length; i++)
            {
                if (Array.Exists(installed, name => name == prefer[i]))
                    return Font.CreateDynamicFontFromOSFont(prefer[i], 32);
            }

            if (installed.Length > 0)
                return Font.CreateDynamicFontFromOSFont(installed[0], 32);
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
