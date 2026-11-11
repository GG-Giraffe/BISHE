using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DealGame
{
    /// <summary>
    /// 挂在教学场景里。进入该场景会跳过组牌，并按下面的字段走完第一笔交易。
    /// 开局耐心保持 13 时，第三回合会正好从 3 开始，画面上不会跳数。
    /// </summary>
    public class TutorialLesson : MonoBehaviour
    {
        public static TutorialLesson Active { get; private set; }

        [Tooltip("教学开始时的顾客耐心。要让第三回合开始时正好等于下面的数值，这里请保持 13：第一回合三张牌扣 3、结束扣 1；第二回合护盾扣 1、三张压力牌各扣 1、结束扣 2。")]
        public int startingPatience = 13;

        [Tooltip("第三回合开始时的顾客耐心。")]
        public int roundThreePatience = 3;

        [Tooltip("第一回合顾客要打出的压力。")]
        public int firstPressure = 8;

        [Tooltip("第二回合顾客要打出的压力。和下面的护盾相同，就会把护盾正好打成 0。")]
        public int secondPressure = 3;

        [Tooltip("教学里「考虑考虑」提供的护盾。正式卡牌仍是原来的数值。")]
        public int lessonShield = 3;

        [Tooltip("第一回合和第三回合使用的兴趣牌。留空则临时生成一张 +8 兴趣的牌。")]
        public CardDefinition goodsCard;

        [Tooltip("第三回合放在手牌左侧的两张牌。留空则临时生成一张让下一张兴趣翻倍的牌。")]
        public CardDefinition coaxCard;

        DealApp app;
        bool started;
        bool inputLocked;
        bool onlyConsider;
        bool watchPatience;
        bool finishLocked;
        bool waitingEndTurn;
        bool endTurnRequested;
        bool captionClicked;
        bool showcaseClicked;

        CardDefinition goodsRuntime;
        CardDefinition considerRuntime;
        CardDefinition pressureRuntime;
        CardDefinition coaxRuntime;
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();

        RectTransform overlay;
        GameObject captionRoot;
        Text captionText;
        GameObject showcaseRoot;
        Text note;
        RectTransform noteTarget;
        readonly List<GuideArrow> arrows = new List<GuideArrow>();

        sealed class GuideArrow
        {
            public RectTransform mark;
            public RectTransform from;
            public RectTransform to;
            public bool atTarget;
            public float lift;
        }

        void OnEnable()
        {
            Active = this;
        }

        void OnDisable()
        {
            if (Active == this)
                Active = null;
        }

        void OnDestroy()
        {
            for (int i = 0; i < owned.Count; i++)
            {
                if (owned[i] != null)
                    Destroy(owned[i]);
            }
        }

        public void Begin(DealApp host)
        {
            if (started || host == null)
                return;
            started = true;
            app = host;
            PrepareCards();
            app.BeginScriptedBattle();
            if (app.Engine == null)
                return;

            app.Engine.ForcePatience(Mathf.Max(0, startingPatience));
            app.Engine.ForceIntent(IntentType.ApplyPressure, Mathf.Max(0, firstPressure));
            app.Engine.ReplaceHand(Repeat(goodsRuntime, 3));
            app.TutorialCardBlock = BlockCard;
            app.ScriptedEndTurn = SwallowEndTurn;
            app.RefreshBattleView();
            BuildOverlay();
            inputLocked = true;
            StartCoroutine(Run());
        }

        void PrepareCards()
        {
            if (goodsCard != null)
            {
                goodsRuntime = Instantiate(goodsCard);
                goodsRuntime.description = "提升八点兴趣值";
                owned.Add(goodsRuntime);
            }
            else
            {
                EffectDefinition interest = OwnEffect("获得兴趣", EffectType.GainInterest);
                goodsRuntime = OwnCard("都是好货", "提升八点兴趣值", false, 1);
                goodsRuntime.effects.Add(Bind(interest, 8));
            }

            int shield = lessonShield < 1 ? 1 : lessonShield;
            EffectDefinition shieldEffect = OwnEffect("获得护盾", EffectType.GainShield);
            considerRuntime = OwnCard("考虑考虑", "获得" + shield + "点护盾", false, 1);
            considerRuntime.effects.Add(Bind(shieldEffect, shield));

            EffectDefinition lose = OwnEffect("减少耐心", EffectType.LosePatience);
            pressureRuntime = OwnCard("不耐烦", "顾客的耐心减1", true, 0);
            pressureRuntime.effects.Add(Bind(lose, 1));

            if (coaxCard != null)
            {
                coaxRuntime = coaxCard;
                return;
            }

            EffectDefinition times = OwnEffect("下张兴趣翻倍", EffectType.DoubleNextInterest);
            coaxRuntime = OwnCard("循循善诱", "下一张牌产生的兴趣翻倍", false, 1);
            coaxRuntime.effects.Add(Bind(times, 2));
        }

        IEnumerator Run()
        {
            yield return ShowCaption("尝试将第一件文玩卖出去吧！", 52, 2.2f);
            yield return PlayUntilStuck(true);

            yield return WaitEndTurn(true);
            if (Ended())
                yield break;
            yield return CustomerBeat(true, false, secondPressure);

            yield return ShowCaption("你的回合", 64, 1.2f);
            app.Engine.ScriptOpenPlayerTurn();
            app.Engine.ReplaceHand(null);
            app.RefreshBattleView();
            yield return ShowPressureIntro();
            app.Engine.ReplaceHand(RoundTwoHand());
            onlyConsider = true;
            app.RefreshBattleView();
            yield return PlayUntilStuck(false);
            onlyConsider = false;

            yield return ShowCaption("结束回合时，手中的压力牌会先结算。", 40, 2.2f);
            yield return WaitEndTurn(false);
            if (Ended())
                yield break;
            yield return CustomerBeat(false, true, secondPressure);

            yield return ShowCaption("你的回合", 64, 1.2f);
            app.Engine.ScriptOpenPlayerTurn();
            app.Engine.ForcePatience(Mathf.Max(0, roundThreePatience));
            var roundThree = new List<CardDefinition>();
            roundThree.Add(coaxRuntime);
            roundThree.Add(coaxRuntime);
            roundThree.Add(goodsRuntime);
            roundThree.Add(goodsRuntime);
            app.Engine.ReplaceHand(roundThree);
            app.RefreshBattleView();

            watchPatience = true;
            while (!Ended() && app.Engine.State.Patience > 1 && PlayableCount() > 0)
                yield return null;
            watchPatience = false;
            finishLocked = true;
            app.TutorialAllowsEndTurn = false;
            app.RefreshBattleView();
            StartCoroutine(FlashPatience());
            yield return ShowCaption("耐心变为0时，顾客会离开且不购买文玩！", 40, 2.8f);
            yield return ShowCaption("来结束第一次交易吧！", 52, 1.8f);

            app.TutorialAllowsEndDeal = true;
            app.RefreshBattleView();
            yield return null;
            ShowPointArrow(app.EndDealRect, false);
            StartCoroutine(Highlight(app.EndDealRect));
            while (!Ended())
                yield return null;
            ClearArrows();
            if (overlay != null)
                overlay.gameObject.SetActive(false);
        }

        IEnumerator PlayUntilStuck(bool explainInterest)
        {
            bool toldInterest = false;
            int stages = CountStages();
            while (!Ended() && PlayableCount() > 0)
            {
                yield return null;
                ShowPlayArrows();
                int hand = app.Engine.State.Hand.Count;
                int patience = app.Engine.State.Patience;
                yield return new WaitUntil(() => Ended() || app.Engine.State.Hand.Count != hand || app.Engine.State.Patience != patience);
                ClearArrows();
                if (!explainInterest || Ended())
                    continue;

                if (!toldInterest)
                {
                    toldInterest = true;
                    yield return ShowCaption("兴趣上升后，上面的兴趣条会跟着变长。", 40, 2.2f);
                    yield return Pulse(app.InterestBarRect);
                }

                int now = CountStages();
                if (now > stages)
                {
                    stages = now;
                    string stage = app.Engine.ReadInterest().CurrentStage;
                    if (string.IsNullOrEmpty(stage))
                        stage = "新阶段";
                    yield return ShowCaption("兴趣进入「" + stage + "」，星星亮起，文玩价格上涨。", 40, 2.6f);
                    yield return Pulse(app.StarRow, app.PriceRect, app.InterestStageRect);
                }
            }

            ClearArrows();
        }

        IEnumerator WaitEndTurn(bool patienceNote)
        {
            endTurnRequested = false;
            waitingEndTurn = true;
            app.TutorialAllowsEndTurn = true;
            app.RefreshBattleView();
            yield return null;
            ShowPointArrow(app.EndTurnRect, patienceNote);
            yield return new WaitUntil(() => endTurnRequested || Ended());
            waitingEndTurn = false;
            app.TutorialAllowsEndTurn = false;
            ClearArrows();
            if (Ended())
                yield break;
            app.Engine.ScriptClosePlayerTurn();
            app.RefreshBattleView();
        }

        IEnumerator CustomerBeat(bool pressurePunch, bool shieldBreak, int nextPressure)
        {
            yield return ShowCaption("顾客的回合", 64, 1.25f);
            yield return Flash(app.IntentRect, 1.15f);
            int shieldBefore = app.Engine.State.PlayerShield;
            if (shieldBreak && shieldBefore > 0)
            {
                app.ShowShieldReadout(shieldBefore);
                yield return Flash(app.ShieldRect, 0.45f);
            }

            app.Engine.ScriptRunCustomerTurn();
            if (nextPressure >= 0)
                app.Engine.ForceIntent(IntentType.ApplyPressure, nextPressure);
            if (shieldBreak)
            {
                app.ShowShieldReadout(app.Engine.State.PlayerShield);
                yield return Flash(app.ShieldRect, 0.75f);
            }

            app.RefreshBattleView();
            if (pressurePunch)
                yield return Flash(app.PressureRect, 0.9f);
        }

        IEnumerator ShowCaption(string message, int size, float seconds)
        {
            inputLocked = true;
            ClearArrows();
            if (captionText != null)
            {
                captionText.fontSize = size;
                captionText.text = message;
            }

            if (captionRoot != null)
                captionRoot.SetActive(true);
            if (overlay != null)
                overlay.SetAsLastSibling();
            captionClicked = false;
            float elapsed = 0f;
            while (elapsed < seconds && !captionClicked)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (captionRoot != null)
                captionRoot.SetActive(false);
            inputLocked = false;
        }

        IEnumerator ShowPressureIntro()
        {
            inputLocked = true;
            ClearArrows();
            if (showcaseRoot == null)
            {
                inputLocked = false;
                yield break;
            }

            showcaseRoot.SetActive(true);
            if (overlay != null)
                overlay.SetAsLastSibling();
            showcaseClicked = false;
            while (!showcaseClicked)
                yield return null;
            if (showcaseRoot != null)
                showcaseRoot.SetActive(false);
            inputLocked = false;
        }

        IEnumerator Flash(RectTransform rect, float seconds)
        {
            if (rect == null)
                yield break;
            Vector3 origin = rect.localScale;
            float elapsed = 0f;
            float duration = Mathf.Max(0.55f, seconds);
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float scale = 1f + 0.12f * Mathf.Sin(elapsed / duration * Mathf.PI);
                rect.localScale = origin * scale;
                yield return null;
            }

            rect.localScale = origin;
        }

        IEnumerator Pulse(params RectTransform[] rects)
        {
            if (rects == null || rects.Length == 0)
                yield break;
            var origins = new Vector3[rects.Length];
            for (int i = 0; i < rects.Length; i++)
                origins[i] = rects[i] != null ? rects[i].localScale : Vector3.one;
            float elapsed = 0f;
            while (elapsed < 0.9f)
            {
                elapsed += Time.deltaTime;
                float scale = 1f + 0.1f * Mathf.Sin(elapsed / 0.9f * Mathf.PI);
                for (int i = 0; i < rects.Length; i++)
                {
                    if (rects[i] != null)
                        rects[i].localScale = origins[i] * scale;
                }

                yield return null;
            }

            for (int i = 0; i < rects.Length; i++)
            {
                if (rects[i] != null)
                    rects[i].localScale = origins[i];
            }
        }

        IEnumerator FlashPatience()
        {
            Text text = app.PatienceLabel;
            if (text == null)
                yield break;
            Color origin = text.color;
            while (!Ended())
            {
                float blend = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.time * 2.2f));
                text.color = Color.Lerp(origin, new Color(0.9f, 0.18f, 0.14f, 1f), blend);
                yield return null;
            }

            text.color = origin;
        }

        IEnumerator Highlight(RectTransform rect)
        {
            if (rect == null)
                yield break;
            Vector3 origin = rect.localScale;
            while (!Ended())
            {
                float scale = 1f + 0.08f * Mathf.Abs(Mathf.Sin(Time.time * 2.2f));
                rect.localScale = origin * scale;
                yield return null;
            }

            rect.localScale = origin;
        }

        bool SwallowEndTurn()
        {
            if (waitingEndTurn)
            {
                waitingEndTurn = false;
                endTurnRequested = true;
                app.TutorialAllowsEndTurn = false;
            }

            return true;
        }

        string BlockCard(CardDefinition card)
        {
            if (finishLocked || (watchPatience && app.Engine != null && app.Engine.State.Patience <= 1))
                return "请点击结束交易";
            if (inputLocked)
                return "请先看完提示";
            if (onlyConsider && (card == null || card.displayName != considerRuntime.displayName))
                return "先打出考虑考虑";
            return null;
        }

        bool Ended()
        {
            return app == null || app.Engine == null || app.Engine.State.DealEnded;
        }

        int PlayableCount()
        {
            int count = 0;
            int hand = app.Engine.State.Hand.Count;
            for (int i = 0; i < hand; i++)
            {
                if (app.CanPlayHandCard(i))
                    count++;
            }

            return count;
        }

        int CountStages()
        {
            int count = 0;
            List<bool> flags = app.Engine.State.StageTriggered;
            for (int i = 0; i < flags.Count; i++)
            {
                if (flags[i])
                    count++;
            }

            return count;
        }

        List<CardDefinition> RoundTwoHand()
        {
            var list = Repeat(pressureRuntime, 3);
            list.Add(considerRuntime);
            return list;
        }

        static List<CardDefinition> Repeat(CardDefinition card, int count)
        {
            var list = new List<CardDefinition>();
            for (int i = 0; i < count; i++)
                list.Add(card);
            return list;
        }

        void LateUpdate()
        {
            if (overlay == null)
                return;
            for (int i = arrows.Count - 1; i >= 0; i--)
            {
                GuideArrow arrow = arrows[i];
                if (arrow.mark == null || arrow.to == null || (arrow.from == null && !arrow.atTarget))
                {
                    if (arrow.mark != null)
                        Destroy(arrow.mark.gameObject);
                    arrows.RemoveAt(i);
                    continue;
                }

                PlaceArrow(arrow);
            }

            if (note != null && note.gameObject.activeSelf && noteTarget != null)
            {
                Vector2 top = LocalPoint(noteTarget, new Vector2(0.5f, 1f));
                note.rectTransform.anchoredPosition = top + new Vector2(0f, 136f);
                Color color = note.color;
                color.a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 2.2f));
                note.color = color;
            }
        }

        void ShowPlayArrows()
        {
            ClearArrows();
            if (app.HandContent == null || app.PlayZone == null || app.Engine == null)
                return;
            int count = app.Engine.State.Hand.Count;
            if (app.HandContent.childCount != count)
                return;
            for (int i = 0; i < count; i++)
            {
                if (!app.CanPlayHandCard(i))
                    continue;
                AddArrow(app.HandContent.GetChild(i) as RectTransform, app.PlayZone, false);
            }

            overlay.SetAsLastSibling();
        }

        void ShowPointArrow(RectTransform target, bool patienceNote)
        {
            ClearArrows();
            if (target == null)
                return;
            AddArrow(null, target, true, patienceNote ? 46f : 188f);
            if (patienceNote && note != null)
            {
                note.text = "耐心 -1";
                noteTarget = target;
                note.gameObject.SetActive(true);
            }

            overlay.SetAsLastSibling();
        }

        void AddArrow(RectTransform from, RectTransform to, bool atTarget, float lift = 188f)
        {
            Text text = NewText(overlay, "→", 72, new Color(1f, 0.82f, 0.35f, 1f));
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(110f, 110f);
            arrows.Add(new GuideArrow { mark = rect, from = from, to = to, atTarget = atTarget, lift = lift });
        }

        void PlaceArrow(GuideArrow arrow)
        {
            Vector2 dest = LocalPoint(arrow.to, arrow.atTarget ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0.5f));
            Vector2 origin = arrow.from != null
                ? LocalPoint(arrow.from, new Vector2(0.5f, 1f))
                : dest + new Vector2(0f, arrow.lift);
            Vector2 tip = arrow.from != null ? Vector2.Lerp(origin, dest, 0.62f) : origin;
            Vector2 delta = dest - tip;
            Vector2 direction = delta.sqrMagnitude > 1f ? delta.normalized : Vector2.down;
            float bob = Mathf.Sin(Time.time * 2.2f) * 6f;
            arrow.mark.anchoredPosition = tip + direction * bob;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            arrow.mark.localRotation = Quaternion.Euler(0f, 0f, angle);
            Text text = arrow.mark.GetComponent<Text>();
            if (text != null)
            {
                Color color = text.color;
                color.a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 2.4f));
                text.color = color;
            }
        }

        Vector2 LocalPoint(RectTransform rect, Vector2 normalized)
        {
            if (rect == null)
                return Vector2.zero;
            Vector3 world = rect.TransformPoint(new Vector3(
                Mathf.Lerp(rect.rect.xMin, rect.rect.xMax, normalized.x),
                Mathf.Lerp(rect.rect.yMin, rect.rect.yMax, normalized.y),
                0f));
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, screen, null, out Vector2 local);
            return local;
        }

        void ClearArrows()
        {
            for (int i = 0; i < arrows.Count; i++)
            {
                if (arrows[i].mark != null)
                    Destroy(arrows[i].mark.gameObject);
            }

            arrows.Clear();
            if (note != null)
                note.gameObject.SetActive(false);
            noteTarget = null;
        }

        void BuildOverlay()
        {
            if (app.UiRoot == null)
                return;
            var rootGo = new GameObject("教学提示", typeof(RectTransform));
            rootGo.transform.SetParent(app.UiRoot, false);
            overlay = rootGo.GetComponent<RectTransform>();
            overlay.pivot = new Vector2(0.5f, 0.5f);
            Stretch(overlay);

            captionRoot = Panel("中央字幕", new Vector2(1180f, 280f), new Color(0.08f, 0.06f, 0.05f, 0.94f), true);
            captionText = NewText(captionRoot.transform, string.Empty, 48, new Color(0.97f, 0.92f, 0.8f, 1f));
            Stretch(captionText.rectTransform, 48f, 48f, 36f, 64f);
            Text hint = NewText(captionRoot.transform, "点击继续", 22, new Color(0.80f, 0.64f, 0.36f, 1f));
            hint.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            hint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            hint.rectTransform.pivot = new Vector2(0.5f, 0f);
            hint.rectTransform.anchoredPosition = new Vector2(0f, 18f);
            hint.rectTransform.sizeDelta = new Vector2(240f, 36f);
            captionRoot.SetActive(false);

            showcaseRoot = Panel("压力说明", new Vector2(1080f, 640f), new Color(0.1f, 0.075f, 0.06f, 0.96f), false);
            Text title = NewText(showcaseRoot.transform, "精神压力", 48, new Color(0.97f, 0.92f, 0.8f, 1f));
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -28f);
            title.rectTransform.sizeDelta = new Vector2(900f, 70f);
            Text body = NewText(showcaseRoot.transform, "这三张是压力牌，不能打出，点开可以查看内容。\n回合结束时结算，每张让顾客的耐心减 1，然后消失。\n每有 1 点压力，抽牌时抽到压力牌的几率提高 10%。", 30, new Color(0.93f, 0.86f, 0.72f, 1f));
            body.fontStyle = FontStyle.Normal;
            body.rectTransform.anchorMin = body.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            body.rectTransform.pivot = new Vector2(0.5f, 1f);
            body.rectTransform.anchoredPosition = new Vector2(0f, -120f);
            body.rectTransform.sizeDelta = new Vector2(920f, 180f);
            for (int i = 0; i < 3; i++)
                BuildPreviewCard(showcaseRoot.transform, i);
            Button confirm = MakeButton(showcaseRoot.transform, "收回手牌");
            RectTransform confirmRect = confirm.GetComponent<RectTransform>();
            confirmRect.anchorMin = confirmRect.anchorMax = new Vector2(0.5f, 0f);
            confirmRect.pivot = new Vector2(0.5f, 0f);
            confirmRect.anchoredPosition = new Vector2(0f, 36f);
            confirmRect.sizeDelta = new Vector2(280f, 72f);
            confirm.onClick.AddListener(() => showcaseClicked = true);
            showcaseRoot.SetActive(false);

            note = NewText(overlay, "耐心 -1", 36, new Color(0.95f, 0.32f, 0.26f, 1f));
            note.rectTransform.anchorMin = note.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            note.rectTransform.sizeDelta = new Vector2(240f, 56f);
            note.gameObject.SetActive(false);
        }

        void BuildPreviewCard(Transform parent, int index)
        {
            var go = new GameObject("压力牌", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.93f, 0.87f, 0.76f, 1f);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(250f, 170f);
            rect.anchoredPosition = new Vector2((index - 1) * 290f, -40f);
            Text label = NewText(go.transform, pressureRuntime.displayName + "\n\n" + pressureRuntime.description, 28, new Color(0.16f, 0.11f, 0.08f, 1f));
            Stretch(label.rectTransform, 16f, 16f, 16f, 16f);
        }

        GameObject Panel(string name, Vector2 size, Color color, bool clickCaption)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(overlay, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            if (!clickCaption)
                return go;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => captionClicked = true);
            return go;
        }

        Button MakeButton(Transform parent, string label)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = new Color(0.80f, 0.64f, 0.36f, 1f);
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            Text text = NewText(go.transform, label, 32, new Color(0.16f, 0.11f, 0.08f, 1f));
            Stretch(text.rectTransform);
            return button;
        }

        Text NewText(Transform parent, string value, int size, Color color)
        {
            var go = new GameObject("文本", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = app != null ? app.UiFont : null;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.fontStyle = FontStyle.Bold;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        EffectDefinition OwnEffect(string effectName, EffectType type)
        {
            var effect = ScriptableObject.CreateInstance<EffectDefinition>();
            effect.displayName = effectName;
            effect.effectType = type;
            owned.Add(effect);
            return effect;
        }

        CardDefinition OwnCard(string cardName, string description, bool pressure, int cost)
        {
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            card.displayName = cardName;
            card.description = description;
            card.isPressureCard = pressure;
            card.patienceCost = cost;
            owned.Add(card);
            return card;
        }

        static EffectBinding Bind(EffectDefinition effect, int magnitude)
        {
            return new EffectBinding
            {
                effect = effect,
                magnitude = magnitude,
                target = BuffTarget.Player,
                stacks = 1,
                duration = 1
            };
        }

        static void Stretch(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}
