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
        const float HandCardWidth = 270f;
        const float HandCardHeight = 378f;
        const float HandCardGap = 20f;
        const float HandBottom = 20f;
        const string ShieldKeywordBody = "抵御与其数值相等的压力，护盾降至0时移除，玩家回合开始时玩家护盾清零。";
        const string CustomerShieldNoteBody = "护盾会抵御与其数值相等的兴趣值，护盾降至0时移除，顾客回合开始时顾客护盾清零。";
        const string PressureNoteBody = "每有 1 点压力，抽牌时抽到压力牌的几率提高 10%。";

        [Tooltip("场景里的牌局界面。留空则运行时再生成。")]
        public BattleHudView hudView;

        Font font;
        BattleSetup setup;
        ContentGraph ownedGraph;
        BattleEngine engine;
        readonly System.Random random = new System.Random();

        GameObject draftRoot;
        GameObject battleRoot;
        GameObject zoomRoot;
        GameObject pileRoot;
        GameObject resultRoot;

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
        Text artifactText;
        Text priceText;
        RectTransform priceRise;
        Text priceRiseText;
        Text customerText;
        RectTransform intentTerms;
        Text customerShieldText;
        RectTransform customerShieldHit;
        Text interestStageText;
        Text interestNextText;
        RectTransform interestFill;
        Text interestRatioText;
        RectTransform interestMarkup;
        Text interestMarkupText;
        RectTransform interestStarRow;
        readonly List<bool> stageLights = new List<bool>();
        RectTransform customerBuffRow;
        Text patienceText;
        Text shieldText;
        Text pressureText;
        RectTransform patienceHit;
        RectTransform shieldHit;
        RectTransform pressureHit;
        BuffDefinition shieldKeyword;
        RectTransform playerBuffRow;
        Text endTurnLabel;
        Button endTurnButton;
        Button endDealButton;
        Button deckButton;
        Button discardButton;
        bool scriptedLesson;
        public bool TutorialAllowsEndTurn = true;
        public bool TutorialAllowsEndDeal = true;
        public bool TutorialAllowsPiles = true;
        public Func<CardDefinition, string> TutorialCardBlock;
        public Func<bool> ScriptedEndTurn;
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
        RectTransform zoomKeywordRoot;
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

        Text resultTitle;
        Text resultBody;
        Text resultDelta;
        Button continueBusinessButton;
        RectTransform resultBackButton;
        bool saleResolved;
        string settledName;
        readonly List<CardDefinition> lastPlayedDeck = new List<CardDefinition>();
        RectTransform zoomCardFrame;
        RectTransform hoverCard;
        bool cardDragging;
        bool handScrolling;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            if (FindObjectOfType<DealApp>() != null || FindObjectOfType<ShopScreen>() != null || FindObjectOfType<ExploreScreen>() != null)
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
            shieldKeyword = ScriptableObject.CreateInstance<BuffDefinition>();
            shieldKeyword.displayName = "护盾";
            shieldKeyword.description = ShieldKeywordBody;
            Build();
            if (TutorialLesson.Active != null)
            {
                TutorialLesson.Active.Begin(this);
                return;
            }

            if (TryStartPreparedDeck())
                return;

            ShowDraft();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                QuitGame();
            TrackCardHover();
        }

        void TrackCardHover()
        {
            if (cardDragging || hoverCard == null || zoomRoot == null || !zoomRoot.activeSelf)
                return;
            Vector2 pos = Input.mousePosition;
            if (HandCardAt(pos) != null)
                return;
            if (ScreenContains(zoomCardFrame, pos))
                return;
            if (zoomKeywordRoot != null && zoomKeywordRoot.gameObject.activeSelf && ScreenContains(zoomKeywordRoot, pos))
                return;
            EndCardHover();
        }

        static bool ScreenContains(RectTransform rect, Vector2 screen)
        {
            return rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, screen, null);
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
            if (shieldKeyword != null)
                Destroy(shieldKeyword);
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
            battleRoot.SetActive(false);
            zoomRoot.SetActive(false);
            pileRoot.SetActive(false);
            resultRoot.SetActive(false);
            if (draftCards.Count == 0)
                RebuildDraft();
            RefreshDraft();
        }

        bool TryStartPreparedDeck()
        {
            if (!RunState.Session)
                return false;
            var cards = RunState.CopyDeck();
            if (cards.Count == 0)
                cards = DefaultStarterDeck();
            if (cards.Count == 0)
                return false;
            StartPreparedDeal(cards);
            return true;
        }

        List<CardDefinition> DefaultStarterDeck()
        {
            var cards = new List<CardDefinition>();
            var choices = setup != null ? setup.cardChoices : null;
            if (choices == null)
                return cards;
            for (int i = 0; i < choices.Count; i++)
            {
                var card = choices[i];
                if (card == null || card.isPressureCard || !card.isStarter)
                    continue;
                cards.Add(card);
            }

            return cards;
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

        void StartDeal()
        {
            HideBuffTip();
            if (setup == null || setup.rules == null)
            {
                if (draftHint != null)
                    draftHint.text = "对局配置缺少全局规则。";
                return;
            }

            if (DraftTotal() <= 0)
                return;
            StartPreparedDeal(ChosenCards());
        }

        void RememberDeck(IList<CardDefinition> cards)
        {
            lastPlayedDeck.Clear();
            if (cards == null)
                return;
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null && !cards[i].isPressureCard)
                    lastPlayedDeck.Add(cards[i]);
            }
        }

        void StartPreparedDeal(List<CardDefinition> cards)
        {
            HideBuffTip();
            CloseZoom();
            ClosePile();
            RememberDeck(cards);
            scriptedLesson = false;
            engine = new BattleEngine(setup, random);
            engine.SetChosenDeck(cards);
            saleResolved = false;
            settledName = string.Empty;
            var sale = RunState.CurrentSale();
            engine.Begin(0, sale != null ? sale.Price : -1);
            if (draftRoot != null)
                draftRoot.SetActive(false);
            if (resultRoot != null)
                resultRoot.SetActive(false);
            if (zoomRoot != null)
                zoomRoot.SetActive(false);
            if (pileRoot != null)
                pileRoot.SetActive(false);
            if (battleRoot != null)
                battleRoot.SetActive(true);
            RefreshBattle();
        }

        void ContinueBusiness()
        {
            if (!RunState.TryArmSale())
                return;
            var cards = lastPlayedDeck.Count > 0 ? new List<CardDefinition>(lastPlayedDeck) : RunState.CopyDeck();
            if (cards.Count == 0)
                cards = DefaultStarterDeck();
            if (cards.Count == 0)
            {
                ShowDraft();
                return;
            }

            StartPreparedDeal(cards);
        }

        void ReturnToShop()
        {
            var flow = FindObjectOfType<SceneFlow>();
            if (flow == null)
                flow = gameObject.AddComponent<SceneFlow>();
            flow.OpenShop();
        }

        public void BeginScriptedBattle()
        {
            scriptedLesson = true;
            TutorialAllowsEndTurn = false;
            TutorialAllowsEndDeal = false;
            TutorialAllowsPiles = false;
            HideBuffTip();
            engine = new BattleEngine(setup, random);
            engine.HoldPatienceDefeat = true;
            engine.SetChosenDeck(null);
            engine.Begin(0, -1);
            if (draftRoot != null)
                draftRoot.SetActive(false);
            if (battleRoot != null)
                battleRoot.SetActive(true);
            if (zoomRoot != null)
                zoomRoot.SetActive(false);
            if (pileRoot != null)
                pileRoot.SetActive(false);
            if (resultRoot != null)
                resultRoot.SetActive(false);
            if (endDealButton != null)
                endDealButton.gameObject.SetActive(false);
        }

        public void RefreshBattleView()
        {
            RefreshBattle();
        }

        public void ShowShieldReadout(int amount)
        {
            if (shieldHit != null)
                shieldHit.gameObject.SetActive(true);
            if (shieldText != null)
                shieldText.text = "护盾 " + amount;
        }

        void RefreshBattle()
        {
            if (engine == null)
                return;
            HideBuffTip();
            var state = engine.State;
            var artifact = setup.artifact;
            var customer = setup.customer;
            var sale = RunState.CurrentSale();
            artifactText.text = sale != null ? sale.Name : (artifact != null ? artifact.displayName : "文玩");
            RefreshPrice(state);
            customerText.text = customer != null ? customer.displayName : "顾客";
            FillTermText(intentTerms, "意图：" + engine.IntentText, 900f, 28, Gold, null, default, true, true);
            RefreshCustomerShield(state);
            RefreshInterest();
            RebuildStatusRow(customerBuffRow, BuffTarget.Customer);
            RefreshPlayerStats();
            RebuildStatusRow(playerBuffRow, BuffTarget.Player);
            endTurnLabel.text = "结束回合  耐心-" + engine.EndTurnCost;
            deckCountText.text = "牌库\n" + state.Draw.Count;
            discardCountText.text = "弃牌\n" + state.Discard.Count;
            bool live = !state.DealEnded;
            bool allowEnd = !scriptedLesson || TutorialAllowsEndTurn;
            bool allowDeal = !scriptedLesson || TutorialAllowsEndDeal;
            bool allowPiles = !scriptedLesson || TutorialAllowsPiles;
            endTurnButton.interactable = live && allowEnd;
            if (endDealButton != null)
            {
                endDealButton.gameObject.SetActive(allowDeal);
                endDealButton.interactable = live && allowDeal;
            }

            if (deckButton != null)
                deckButton.interactable = live && allowPiles;
            if (discardButton != null)
                discardButton.interactable = live && allowPiles;
            RebuildHand();
            if (zoomRoot.activeSelf)
                RefreshZoom();
            if (state.DealEnded)
                ShowResult();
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
            bool showMarkup = view.HasStageMarkup;
            interestMarkup.gameObject.SetActive(showMarkup);
            if (showMarkup)
                interestMarkupText.text = FormatStageMarkup(view.StageMarkup);

            engine.CopyStageLights(stageLights);
            for (int i = interestStarRow.childCount - 1; i >= 0; i--)
                DestroyImmediate(interestStarRow.GetChild(i).gameObject);
            var dim = new Color(0.55f, 0.42f, 0.30f, 1f);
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

        void RefreshCustomerShield(BattleState state)
        {
            if (customerShieldHit == null || state == null)
                return;
            bool show = state.CustomerShield > 0;
            customerShieldHit.gameObject.SetActive(show);
            if (!show)
                return;
            customerShieldText.text = "护盾 " + state.CustomerShield;
        }

        void RefreshPrice(BattleState state)
        {
            if (priceText == null || state == null)
                return;
            priceText.text = state.CurrentPrice.ToString();
            bool showRise = state.StageMarkupPercent > 0.001f;
            if (priceRise == null)
                return;
            priceRise.gameObject.SetActive(showRise);
            if (!showRise || priceRiseText == null)
                return;
            priceRiseText.text = FormatStageMarkup(state.StageMarkupPercent);
            priceRiseText.alignment = TextAnchor.MiddleCenter;
            priceRiseText.fontSize = 26;
            var priceRect = priceText.rectTransform;
            if (priceRise.parent != priceRect.parent)
                return;
            float priceHeight = priceRect.rect.height;
            if (priceHeight < 1f)
                priceHeight = priceRect.sizeDelta.y;
            float textWidth = priceText.preferredWidth;
            if (textWidth < 1f)
                textWidth = priceRect.rect.width > 1f ? priceRect.rect.width : priceRect.sizeDelta.x;
            float badgeWidth = Mathf.Max(72f, priceRiseText.preferredWidth + 16f);
            float badgeHeight = 40f;
            priceRise.sizeDelta = new Vector2(badgeWidth, badgeHeight);
            priceRise.anchorMin = priceRect.anchorMin;
            priceRise.anchorMax = priceRect.anchorMax;
            priceRise.pivot = new Vector2(0f, 0.5f);
            float boxWidth = priceRect.rect.width > 1f ? priceRect.rect.width : priceRect.sizeDelta.x;
            float left = priceRect.anchoredPosition.x - boxWidth * priceRect.pivot.x;
            float centerY = priceRect.anchoredPosition.y - priceHeight * (priceRect.pivot.y - 0.5f) - 10f;
            priceRise.anchoredPosition = new Vector2(left + textWidth + 10f, centerY);
        }

        static string FormatStageMarkup(float percent)
        {
            double rounded = Math.Round(percent, 1, MidpointRounding.AwayFromZero);
            bool whole = Math.Abs(rounded - Math.Round(rounded, MidpointRounding.AwayFromZero)) < 0.001;
            string number = whole
                ? ((int)Math.Round(rounded, MidpointRounding.AwayFromZero)).ToString()
                : rounded.ToString("0.0");
            return rounded > 0 ? "+" + number + "%" : number + "%";
        }

        void RebuildHand()
        {
            EndCardHover();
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
                image.color = pressure ? Color.black : Paper;
                image.raycastTarget = true;
                if (pressure)
                {
                    var face = PanelOf(cardGo.transform, "Face", PressurePaper);
                    Stretch(face, 8f, 8f, 8f, 8f);
                    face.GetComponent<Image>().raycastTarget = false;
                }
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
            if (hoverCard != null)
                PlaceZoomOver(hoverCard);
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
            FillTermText(zoomTermRoot, description, 480f, 24, Ink, accent, BuffBlue, false);
            bool pressure = card != null && card.isPressureCard;
            RefreshZoomKeywords(description, pressure);
            if (zoomCardFrame != null)
            {
                var frameImage = zoomCardFrame.GetComponent<Image>();
                if (frameImage != null)
                    frameImage.color = pressure ? Color.black : Gold;
            }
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
                    zoomHint.text = "把牌拖到上方区域打出";
            }
        }

        void CloseZoom()
        {
            zoomIndex = -1;
            hoverCard = null;
            if (zoomRoot != null)
                zoomRoot.SetActive(false);
            HideBuffTip();
        }

        public bool CardDragging => cardDragging;
        public bool HandScrolling => handScrolling;

        public void SetHandScrolling(bool scrolling)
        {
            handScrolling = scrolling;
            if (scrolling)
                EndCardHover();
        }

        public void BeginCardHover(int index, RectTransform card)
        {
            if (cardDragging || handScrolling || card == null || card == hoverCard)
                return;
            hoverCard = card;
            ShowZoom(index);
        }

        RectTransform HandCardAt(Vector2 screen)
        {
            if (handContent == null)
                return null;
            for (int i = 0; i < handContent.childCount; i++)
            {
                var card = handContent.GetChild(i) as RectTransform;
                if (ScreenContains(card, screen))
                    return card;
            }

            return null;
        }

        public void EndCardHover()
        {
            if (hoverCard == null && (zoomRoot == null || !zoomRoot.activeSelf))
                return;
            CloseZoom();
        }

        void PlaceZoomOver(RectTransform card)
        {
            if (zoomCardFrame == null || card == null || zoomRoot == null)
                return;
            var panel = (RectTransform)zoomRoot.transform;
            var corners = new Vector3[4];
            card.GetWorldCorners(corners);
            Vector3 bottom = (corners[0] + corners[3]) * 0.5f;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, bottom);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, screen, null, out Vector2 local))
                return;

            const float cardWidth = 576f;
            const float cardHeight = 716f;
            zoomCardFrame.anchorMin = new Vector2(0.5f, 0.5f);
            zoomCardFrame.anchorMax = new Vector2(0.5f, 0.5f);
            zoomCardFrame.pivot = new Vector2(0.5f, 0f);
            Rect area = panel.rect;
            float top = local.y + cardHeight;
            if (top > area.yMax - 12f)
                local.y -= top - (area.yMax - 12f);
            if (local.y < area.yMin + 12f)
                local.y = area.yMin + 12f;
            float half = cardWidth * 0.5f;
            local.x = Mathf.Clamp(local.x, area.xMin + half + 12f, area.xMax - half - 12f);
            zoomCardFrame.anchoredPosition = local;
            zoomCardFrame.sizeDelta = new Vector2(cardWidth, cardHeight);
            PlaceZoomKeywords(local, cardWidth, cardHeight, area);
        }

        void PlaceZoomKeywords(Vector2 cardBottom, float cardWidth, float cardHeight, Rect area)
        {
            if (zoomKeywordRoot == null)
                return;
            const float gap = 22f;
            float keywordWidth = zoomKeywordRoot.sizeDelta.x;
            if (keywordWidth < 10f)
                keywordWidth = 360f;
            float centerY = cardBottom.y + cardHeight * 0.5f;
            float right = cardBottom.x + cardWidth * 0.5f + gap;
            zoomKeywordRoot.anchorMin = new Vector2(0.5f, 0.5f);
            zoomKeywordRoot.anchorMax = new Vector2(0.5f, 0.5f);
            if (right + keywordWidth > area.xMax - 12f)
            {
                zoomKeywordRoot.pivot = new Vector2(1f, 0.5f);
                zoomKeywordRoot.anchoredPosition = new Vector2(cardBottom.x - cardWidth * 0.5f - gap, centerY);
            }
            else
            {
                zoomKeywordRoot.pivot = new Vector2(0f, 0.5f);
                zoomKeywordRoot.anchoredPosition = new Vector2(right, centerY);
            }
        }

        void RefreshZoomKeywords(string description, bool pressure)
        {
            if (zoomKeywordRoot == null)
                return;
            for (int i = zoomKeywordRoot.childCount - 1; i >= 0; i--)
                DestroyImmediate(zoomKeywordRoot.GetChild(i).gameObject);

            var found = KeywordsIn(description);
            if (found.Count == 0 && !pressure)
            {
                zoomKeywordRoot.gameObject.SetActive(false);
                return;
            }

            zoomKeywordRoot.gameObject.SetActive(true);
            const float blockWidth = 360f;
            float y = 0f;
            if (pressure)
            {
                y = AddKeywordCard(zoomKeywordRoot, "压力卡牌",
                    "因压力而抽取的卡牌，会占用议价卡牌的卡位且无法打出。", y, blockWidth);
            }

            for (int i = 0; i < found.Count; i++)
            {
                BuffDefinition buff = found[i];
                string title = string.IsNullOrEmpty(buff.displayName) ? "未命名效果" : buff.displayName;
                string body = string.IsNullOrEmpty(buff.description) ? "还没有写说明。" : buff.description;
                y = AddKeywordCard(zoomKeywordRoot, title, body, y, blockWidth);
            }

            zoomKeywordRoot.sizeDelta = new Vector2(blockWidth, Mathf.Max(0f, y - 12f));
        }

        float AddKeywordCard(RectTransform parent, string title, string body, float y, float blockWidth)
        {
            const float textWidth = 320f;
            float bodyHeight = WrappedHeight(body, 20, textWidth);
            float blockHeight = 52f + bodyHeight + 18f;
            var frame = PanelOf(parent, title, Gold);
            frame.anchorMin = new Vector2(0f, 1f);
            frame.anchorMax = new Vector2(0f, 1f);
            frame.pivot = new Vector2(0f, 1f);
            frame.anchoredPosition = new Vector2(0f, -y);
            frame.sizeDelta = new Vector2(blockWidth, blockHeight);
            var paper = PanelOf(frame, "Paper", Paper);
            Stretch(paper, 3f, 3f, 3f, 3f);
            var titleLabel = Label(paper, 22, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            titleLabel.text = title;
            Place(titleLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -12f), new Vector2(textWidth, 34f));
            var bodyLabel = Label(paper, 20, Ink, TextAnchor.UpperLeft, FontStyle.Normal);
            bodyLabel.text = body;
            bodyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyLabel.verticalOverflow = VerticalWrapMode.Overflow;
            Place(bodyLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -52f), new Vector2(textWidth, bodyHeight));
            return y + blockHeight + 12f;
        }

        List<BuffDefinition> KeywordsIn(string description)
        {
            var found = new List<BuffDefinition>();
            if (string.IsNullOrEmpty(description))
                return found;
            var buffs = CollectBuffs();
            int index = 0;
            while (index < description.Length)
            {
                BuffDefinition buff = MatchBuffAt(description, index, buffs);
                if (buff == null)
                {
                    index++;
                    continue;
                }

                if (!found.Contains(buff))
                    found.Add(buff);
                index += string.IsNullOrEmpty(buff.displayName) ? 1 : buff.displayName.Length;
            }

            return found;
        }

        float WrappedHeight(string value, int size, float width)
        {
            float lineHeight = size + 8f;
            if (string.IsNullOrEmpty(value))
                return lineHeight;
            int lines = 1;
            float x = 0f;
            for (int i = 0; i < value.Length; i++)
            {
                char character = value[i];
                if (character == '\n' || character == '\r')
                {
                    lines++;
                    x = 0f;
                    if (character == '\r' && i + 1 < value.Length && value[i + 1] == '\n')
                        i++;
                    continue;
                }

                float charWidth = MeasureText(character.ToString(), size, FontStyle.Normal);
                if (x > 0f && x + charWidth > width)
                {
                    lines++;
                    x = charWidth;
                    continue;
                }

                x += charWidth;
            }

            return lines * lineHeight;
        }

        public void ShowBuffTip(BuffDefinition buff, RectTransform source)
        {
            if (buff == null)
                return;
            string title = string.IsNullOrEmpty(buff.displayName) ? "未命名效果" : buff.displayName;
            string body = string.IsNullOrEmpty(buff.description) ? "还没有写说明。" : buff.description;
            ShowNote(title, body, source);
        }

        void RefreshPlayerStats()
        {
            if (patienceText == null || engine == null)
                return;
            var state = engine.State;
            patienceText.text = "剩余耐心 " + state.Patience;
            pressureText.text = "压力 " + state.Pressure;
            bool showShield = state.PlayerShield > 0;
            shieldHit.gameObject.SetActive(showShield);
            if (showShield)
                shieldText.text = "护盾 " + state.PlayerShield;
        }

        void BindNote(RectTransform target, string title, string body)
        {
            if (target == null)
                return;
            var hover = target.GetComponent<NoteHover>();
            if (hover == null)
                hover = target.gameObject.AddComponent<NoteHover>();
            hover.Bind(this, title, body);
            var image = target.GetComponent<Image>();
            if (image != null)
                image.raycastTarget = true;
        }

        public void ShowNote(string title, string body, RectTransform source)
        {
            if (buffTipRoot == null || source == null || uiRoot == null)
                return;

            buffTipTitle.text = string.IsNullOrEmpty(title) ? "说明" : title;
            buffTipBody.text = string.IsNullOrEmpty(body) ? "还没有写说明。" : body;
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

            bool onCard = zoomCardFrame != null && (source == zoomCardFrame || source.IsChildOf(zoomCardFrame));
            PlaceBuffTip(onCard ? zoomCardFrame : source, onCard);
        }

        void PlaceBuffTip(RectTransform anchor, bool besideCard)
        {
            var corners = new Vector3[4];
            anchor.GetWorldCorners(corners);
            Vector3 right = (corners[2] + corners[3]) * 0.5f;
            Vector3 left = (corners[0] + corners[1]) * 0.5f;
            Vector3 top = (corners[1] + corners[2]) * 0.5f;
            float scale = uiRoot.lossyScale.y;
            if (scale < 0.01f)
                scale = 0.01f;
            float gap = 18f * scale;
            float width = buffTipRect.sizeDelta.x;
            float height = buffTipRect.sizeDelta.y;
            Rect area = uiRoot.rect;

            if (besideCard)
            {
                buffTipRect.pivot = new Vector2(0f, 0.5f);
                buffTipRect.position = right + new Vector3(gap, 0f, 0f);
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, buffTipRect.position);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(uiRoot, screen, null, out Vector2 local);
                if (local.x + width > area.xMax - 12f)
                {
                    buffTipRect.pivot = new Vector2(1f, 0.5f);
                    buffTipRect.position = left - new Vector3(gap, 0f, 0f);
                    screen = RectTransformUtility.WorldToScreenPoint(null, buffTipRect.position);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(uiRoot, screen, null, out local);
                }

                float halfH = height * 0.5f;
                local.y = Mathf.Clamp(local.y, area.yMin + halfH + 12f, area.yMax - halfH - 12f);
                if (buffTipRect.pivot.x < 0.5f)
                    local.x = Mathf.Clamp(local.x, area.xMin + 12f, area.xMax - width - 12f);
                else
                    local.x = Mathf.Clamp(local.x, area.xMin + width + 12f, area.xMax - 12f);
                buffTipRect.anchorMin = new Vector2(0.5f, 0.5f);
                buffTipRect.anchorMax = new Vector2(0.5f, 0.5f);
                buffTipRect.anchoredPosition = local;
                return;
            }

            buffTipRect.pivot = new Vector2(0.5f, 0f);
            buffTipRect.position = top + new Vector3(0f, gap, 0f);
            Vector2 above = RectTransformUtility.WorldToScreenPoint(null, buffTipRect.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(uiRoot, above, null, out Vector2 spot);
            float half = width * 0.5f;
            spot.x = Mathf.Clamp(spot.x, area.xMin + half + 12f, area.xMax - half - 12f);
            spot.y = Mathf.Clamp(spot.y, area.yMin + 12f, area.yMax - height - 12f);
            buffTipRect.anchorMin = new Vector2(0.5f, 0.5f);
            buffTipRect.anchorMax = new Vector2(0.5f, 0.5f);
            buffTipRect.anchoredPosition = spot;
        }

        public void HideBuffTip()
        {
            if (buffTipRoot != null)
                buffTipRoot.SetActive(false);
        }

        public RectTransform DragLayer => dragLayer;
        public bool DragBlocked => !string.IsNullOrEmpty(dragBlockReason);
        public BattleEngine Engine => engine;
        public Font UiFont => font;
        public RectTransform UiRoot => uiRoot;
        public RectTransform HandContent => handContent;
        public RectTransform PlayZone => playZone;
        public RectTransform EndTurnRect => endTurnButton != null ? endTurnButton.GetComponent<RectTransform>() : null;
        public RectTransform EndDealRect => endDealButton != null ? endDealButton.GetComponent<RectTransform>() : null;
        public RectTransform PatienceRect => patienceHit;
        public Text PatienceLabel => patienceText;
        public RectTransform PressureRect => pressureHit;
        public RectTransform ShieldRect => shieldHit;
        public RectTransform IntentRect => intentTerms;
        public RectTransform StarRow => interestStarRow;
        public RectTransform PriceRect => priceText != null ? priceText.rectTransform : null;
        public RectTransform InterestStageRect => interestStageText != null ? interestStageText.rectTransform : null;
        public RectTransform InterestBarRect => interestFill != null ? interestFill.parent as RectTransform : null;

        public bool CanPlayHandCard(int index)
        {
            return string.IsNullOrEmpty(PlayBlockReason(index));
        }

        public void OpenHandCard(int index)
        {
            ShowZoom(index);
        }

        public void BeginCardDrag(int index)
        {
            cardDragging = true;
            EndCardHover();
            dragBlockReason = PlayBlockReason(index);
            UpdatePlayZone(true, false);
        }

        public void EndCardDrag()
        {
            cardDragging = false;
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
            ReturnCardToHand(card, home, sibling);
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
                engine.PlayCard(index);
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
            if (TutorialCardBlock != null)
            {
                string lesson = TutorialCardBlock(card);
                if (!string.IsNullOrEmpty(lesson))
                    return lesson;
            }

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
            if (pileRoot != null)
                pileRoot.SetActive(false);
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
                AddStatusChip(row, buff.Definition, " " + life);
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

        void FillTermText(RectTransform host, string description, float maxWidth, int size, Color color, string accent = null, Color accentColor = default, bool hoverLinks = true, bool customerKeywords = false)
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
                string noteTitle = null;
                string noteBody = null;
                string term = null;
                if (customerKeywords && (buff == null || buff == shieldKeyword) && TryCustomerKeyword(description, index, out term, out noteTitle, out noteBody))
                    buff = null;
                if (buff != null || term != null)
                {
                    FlushRun();
                    if (term == null)
                        term = buff.displayName;
                    float width = MeasureText(term, size, style);
                    if (x > 0f && x + width > maxWidth)
                        NewLine();
                    Color linkColor = customerKeywords ? BuffBlueOnDark : BuffBlue;
                    PlaceTermRun(host, term, buff, x, y, width, lineHeight, size, linkColor, style, hoverLinks, noteTitle, noteBody);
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

        static bool TryCustomerKeyword(string text, int index, out string term, out string title, out string body)
        {
            term = null;
            title = null;
            body = null;
            if (text == null || index < 0)
                return false;
            if (index + 2 <= text.Length && string.Compare(text, index, "护盾", 0, 2, StringComparison.Ordinal) == 0)
            {
                term = "护盾";
                title = "护盾";
                body = CustomerShieldNoteBody;
                return true;
            }

            if (index + 2 <= text.Length && string.Compare(text, index, "压力", 0, 2, StringComparison.Ordinal) == 0)
            {
                term = "压力";
                title = "精神压力";
                body = PressureNoteBody;
                return true;
            }

            return false;
        }

        void PlaceTermRun(RectTransform host, string value, BuffDefinition buff, float x, float y, float width, float lineHeight, int size, Color color, FontStyle style, bool hoverLinks = true, string noteTitle = null, string noteBody = null)
        {
            bool link = hoverLinks && (buff != null || !string.IsNullOrEmpty(noteTitle));
            string linkName = buff != null ? buff.displayName : noteTitle;
            var go = new GameObject(link ? linkName : "Text", typeof(RectTransform));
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
            if (buff != null)
            {
                var hover = go.AddComponent<BuffTermHover>();
                hover.Bind(this, buff);
                return;
            }

            var note = go.AddComponent<NoteHover>();
            note.Bind(this, noteTitle, noteBody);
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
            AddBuff(list, shieldKeyword);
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
            if (ScriptedEndTurn != null && ScriptedEndTurn())
                return;
            CloseZoom();
            ClosePile();
            engine.EndTurn();
            RefreshBattle();
        }

        void OnEndDeal()
        {
            if (engine == null)
                return;
            CloseZoom();
            ClosePile();
            engine.EndDeal();
            RefreshBattle();
        }

        void ShowResult()
        {
            var state = engine.State;
            if (!saleResolved)
            {
                saleResolved = true;
                var sold = RunState.CurrentSale();
                settledName = sold != null ? sold.Name : string.Empty;
                bool soldDeal = state.EndReason != "耐心耗尽";
                if (soldDeal)
                {
                    RunState.Money += state.CurrentPrice;
                    RunState.NoteIncome(state.CurrentPrice);
                }
                RunState.CompleteSale(soldDeal);
            }

            resultTitle.text = state.EndReason;
            resultBody.text = (string.IsNullOrEmpty(settledName) ? string.Empty : settledName + "\n") + "成交价格  " + state.CurrentPrice;
            resultDelta.text = string.Empty;
            bool more = RunState.HasShelfItem();
            if (continueBusinessButton != null)
                continueBusinessButton.gameObject.SetActive(more);
            if (resultBackButton != null)
                resultBackButton.anchoredPosition = new Vector2(more ? 150f : 0f, 40f);
            resultRoot.SetActive(true);
        }

        void Build()
        {
            var canvas = FindObjectOfType<Canvas>();
            GameObject canvasGo;
            if (canvas != null)
            {
                canvasGo = canvas.gameObject;
            }
            else
            {
                canvasGo = new GameObject("牌局界面", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvasGo.transform.SetParent(transform, false);
                canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }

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
            if (root.Find("背景") == null && root.Find("Background") == null)
            {
                var background = PanelOf(root, "背景", InkBg);
                Stretch(background, 0f, 0f, 0f, 0f);
                background.GetComponent<Image>().raycastTarget = false;
            }

            draftRoot = BuildDraft(root);
            battleRoot = BuildBattle(root);
            zoomRoot = BuildZoom(root);
            pileRoot = BuildPile(root);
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
            draftNextButton = MakeButton(host, "开始交易", Gold, Ink, 28, StartDeal);
            Place(draftNextButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(180f, 36f), new Vector2(280f, 64f));
            return panel.gameObject;
        }

        GameObject BuildBattle(RectTransform root)
        {
            var view = hudView != null ? hudView : FindObjectOfType<BattleHudView>();
            GameObject panel;
            if (view != null)
            {
                panel = view.gameObject;
            }
            else
            {
                var prefab = Resources.Load<GameObject>("Deal/BattleHud");
                panel = prefab != null ? Instantiate(prefab) : BattleHudFactory.Create(font);
                panel.name = "BattleHud";
                panel.transform.SetParent(root, false);
                view = panel.GetComponent<BattleHudView>();
            }

            if (panel.transform.parent != root)
                panel.transform.SetParent(root, false);
            Stretch(panel.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            var texts = panel.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
                texts[i].font = font;
            hudView = view;
            BindBattle(view);
            return panel;
        }

        void BindBattle(BattleHudView view)
        {
            artifactText = view.artifactText;
            priceText = view.priceText;
            priceRise = view.priceRise;
            priceRiseText = view.priceRiseText;
            customerText = view.customerText;
            intentTerms = view.intentTerms;
            customerShieldHit = view.customerShieldHit;
            customerShieldText = view.customerShieldText;
            interestStageText = view.interestStageText;
            interestNextText = view.interestNextText;
            interestFill = view.interestFill;
            interestRatioText = view.interestRatioText;
            interestMarkup = view.interestMarkup;
            interestMarkupText = view.interestMarkupText;
            interestStarRow = view.interestStarRow;
            customerBuffRow = view.customerBuffRow;
            patienceHit = view.patienceHit;
            patienceText = view.patienceText;
            shieldHit = view.shieldHit;
            shieldText = view.shieldText;
            pressureHit = view.pressureHit;
            pressureText = view.pressureText;
            playerBuffRow = view.playerBuffRow;
            endTurnButton = view.endTurnButton;
            endTurnLabel = view.endTurnLabel;
            endDealButton = view.endDealButton;
            deckButton = view.deckButton;
            discardButton = view.discardButton;
            deckCountText = view.deckCountText;
            discardCountText = view.discardCountText;
            handContent = view.handContent;
            handViewport = view.handViewport;
            handScroll = view.handScroll;
            playZone = view.playZone;
            playZoneImage = view.playZoneImage;
            playZoneLabel = view.playZoneLabel;
            dragLayer = view.dragLayer;

            Wire(endTurnButton, OnEndTurn);
            Wire(endDealButton, OnEndDeal);
            Wire(view.deckButton, () => OpenPile(false));
            Wire(view.discardButton, () => OpenPile(true));
            BindNote(view.interestBlock, "兴趣", "提高顾客兴趣来填满兴趣值栏，以提高文玩售价。");
            BindNote(customerShieldHit, "护盾", CustomerShieldNoteBody);
            BindNote(patienceHit, "耐心", "如果耐心降至 0，顾客将不购买文玩并离开。");
            BindNote(shieldHit, "护盾", ShieldKeywordBody);
            BindNote(pressureHit, "精神压力", PressureNoteBody);
            BindNote(view.deckButton != null ? view.deckButton.GetComponent<RectTransform>() : null, "牌库", "你牌库中的剩余卡牌。");
            BindNote(view.discardButton != null ? view.discardButton.GetComponent<RectTransform>() : null, "弃牌", "已经废弃的卡牌。牌库中无牌时，弃牌会重新进入牌库。");
            UpdatePlayZone(false, false);
        }

        static void Wire(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null)
                return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        GameObject BuildZoom(RectTransform root)
        {
            var panel = new GameObject("Zoom", typeof(RectTransform), typeof(CanvasGroup));
            panel.transform.SetParent(root, false);
            Stretch(panel.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            var group = panel.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var dim = PanelOf(panel.transform, "Dim", new Color(0f, 0f, 0f, 0.55f));
            Stretch(dim, 0f, 0f, 0f, 0f);
            dim.GetComponent<Image>().raycastTarget = false;

            var frame = PanelOf(panel.transform, "Frame", Gold);
            zoomCardFrame = frame;
            Place(frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(576f, 716f));
            var card = PanelOf(frame, "Card", Paper);
            zoomCardImage = card.GetComponent<Image>();
            Stretch(card, 8f, 8f, 8f, 8f);
            zoomTitle = Label(card, 36, Ink, TextAnchor.UpperCenter, FontStyle.Bold);
            Place(zoomTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(480f, 56f));
            zoomTermRoot = new GameObject("Body", typeof(RectTransform)).GetComponent<RectTransform>();
            zoomTermRoot.SetParent(card, false);
            Place(zoomTermRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(480f, 340f));

            zoomKeywordRoot = new GameObject("Keywords", typeof(RectTransform)).GetComponent<RectTransform>();
            zoomKeywordRoot.SetParent(panel.transform, false);
            zoomKeywordRoot.anchorMin = new Vector2(0.5f, 0.5f);
            zoomKeywordRoot.anchorMax = new Vector2(0.5f, 0.5f);
            zoomKeywordRoot.pivot = new Vector2(0f, 0.5f);
            zoomKeywordRoot.anchoredPosition = new Vector2(576f * 0.5f + 22f, 0f);
            zoomKeywordRoot.sizeDelta = new Vector2(360f, 0f);
            zoomKeywordRoot.gameObject.SetActive(false);
            zoomCost = Label(card, 26, Cinnabar, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(zoomCost.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 156f), new Vector2(480f, 36f));
            zoomHint = Label(card, 22, new Color(0.38f, 0.28f, 0.20f, 1f), TextAnchor.MiddleCenter, FontStyle.Normal);
            zoomHint.text = "把牌拖到上方区域打出";
            Place(zoomHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(480f, 32f));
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
            continueBusinessButton = MakeButton(window, "继续经营", Gold, Ink, 26, ContinueBusiness);
            Place(continueBusinessButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-150f, 40f), new Vector2(250f, 68f));
            var backShop = MakeButton(window, "返回店铺", Cinnabar, Paper, 26, ReturnToShop);
            resultBackButton = backShop.GetComponent<RectTransform>();
            Place(resultBackButton, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(150f, 40f), new Vector2(250f, 68f));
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
