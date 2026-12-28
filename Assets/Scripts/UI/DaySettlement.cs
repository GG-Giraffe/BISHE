using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DealGame
{
    /// <summary>
    /// 行动力耗尽后从顶端降下当日收支，并画出近几天的收入和支出。
    /// </summary>
    public class DaySettlement : MonoBehaviour
    {
        const float ColumnPitch = 96f;
        const float ChartWidth = 880f;
        const float ChartHeight = 250f;

        static DaySettlement instance;

        RectTransform card;
        float drop;

        public static void PresentIfNeeded(Transform host)
        {
            if (!RunState.SettlementReady || instance != null)
                return;
            var canvas = host != null ? host.GetComponentInParent<Canvas>() : null;
            if (canvas == null)
                canvas = Object.FindObjectOfType<Canvas>();
            if (canvas == null)
                return;
            var root = new GameObject("每日结算", typeof(RectTransform));
            root.transform.SetParent(canvas.transform, false);
            root.transform.SetAsLastSibling();
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            instance = root.AddComponent<DaySettlement>();
            instance.Build(LoadFont());
        }

        void Build(Font font)
        {
            var dim = Image(transform, "遮罩", new Color(0.1f, 0.08f, 0.06f, 0.45f));
            Stretch(dim.rectTransform);

            var paper = Image(transform, "结算面板", new Color(0.94f, 0.89f, 0.78f, 1f));
            card = paper.rectTransform;
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(980f, 700f);
            card.anchoredPosition = new Vector2(0f, 860f);

            Text(card, "标题", font, 36, FontStyle.Bold, new Color(0.22f, 0.16f, 0.1f), TextAnchor.MiddleCenter,
                "第 " + RunState.Day + " 天结算", new Vector2(0f, 280f), new Vector2(800f, 56f));

            int income = RunState.IncomeToday;
            int expense = RunState.ExpenseToday;
            int net = income - expense;
            Text(card, "收入", font, 28, FontStyle.Normal, new Color(0.45f, 0.32f, 0.12f), TextAnchor.MiddleLeft,
                "收入    " + income, new Vector2(-180f, 200f), new Vector2(360f, 44f));
            Text(card, "支出", font, 28, FontStyle.Normal, new Color(0.45f, 0.24f, 0.16f), TextAnchor.MiddleLeft,
                "支出    " + expense, new Vector2(180f, 200f), new Vector2(360f, 44f));
            Text(card, "结余", font, 30, FontStyle.Bold, new Color(0.2f, 0.15f, 0.1f), TextAnchor.MiddleCenter,
                "结余    " + (net > 0 ? "+" : string.Empty) + net, new Vector2(0f, 140f), new Vector2(700f, 48f));

            Text(card, "图表标题", font, 22, FontStyle.Normal, new Color(0.35f, 0.28f, 0.2f), TextAnchor.MiddleLeft,
                "近几天", new Vector2(-380f, 78f), new Vector2(160f, 36f));
            Text(card, "图例", font, 18, FontStyle.Normal, new Color(0.45f, 0.34f, 0.18f), TextAnchor.MiddleRight,
                "金柱 收入    褐柱 支出", new Vector2(220f, 78f), new Vector2(420f, 36f));

            var chart = Image(card, "图表", new Color(0.86f, 0.8f, 0.68f, 1f));
            chart.rectTransform.anchoredPosition = new Vector2(0f, -70f);
            chart.rectTransform.sizeDelta = new Vector2(880f, 250f);
            DrawChart(chart.rectTransform, font);

            var button = Button(card, "下一天", font);
            button.onClick.AddListener(Confirm);
        }

        void DrawChart(RectTransform chart, Font font)
        {
            var history = new List<DayLedger>(RunState.DayHistory);
            var today = new DayLedger
            {
                Day = RunState.Day,
                Income = RunState.IncomeToday,
                Expense = RunState.ExpenseToday,
            };
            int peak = Mathf.Max(1, today.Income, today.Expense);
            for (int i = 0; i < history.Count; i++)
                peak = Mathf.Max(peak, history[i].Income, history[i].Expense);

            const float pad = 8f;
            float todayCenter = 0f;
            float viewLeft = -ChartWidth * 0.5f + pad;
            float viewRight = todayCenter - ColumnPitch * 0.5f;
            float viewWidth = Mathf.Max(ColumnPitch, viewRight - viewLeft);
            float viewCenter = (viewLeft + viewRight) * 0.5f;

            var viewportGo = new GameObject("历史", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
            viewportGo.transform.SetParent(chart, false);
            var viewport = viewportGo.GetComponent<RectTransform>();
            viewport.anchorMin = viewport.anchorMax = new Vector2(0.5f, 0.5f);
            viewport.pivot = new Vector2(0.5f, 0.5f);
            viewport.anchoredPosition = new Vector2(viewCenter, 0f);
            viewport.sizeDelta = new Vector2(viewWidth, ChartHeight);
            var hit = viewportGo.GetComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true;

            var contentGo = new GameObject("内容", typeof(RectTransform));
            contentGo.transform.SetParent(viewport, false);
            var content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = content.anchorMax = new Vector2(0f, 0.5f);
            content.pivot = new Vector2(0f, 0.5f);
            content.sizeDelta = new Vector2(Mathf.Max(1, history.Count) * ColumnPitch, ChartHeight);

            var incomeColor = new Color(0.72f, 0.55f, 0.22f, 0.75f);
            var expenseColor = new Color(0.55f, 0.32f, 0.22f, 0.75f);
            for (int i = 0; i < history.Count; i++)
                Column(content, history[i], peak, ColumnPitch * (i + 0.5f), font, incomeColor, expenseColor, false);

            float newestLocal = (todayCenter - ColumnPitch) - viewCenter;
            float baseX = -viewWidth * 0.5f + ColumnPitch * 0.5f;
            float scrollNewest = history.Count == 0 ? 0f : newestLocal - (baseX + (history.Count - 1) * ColumnPitch);
            float scrollOldest = 0f;
            var pan = viewportGo.AddComponent<ChartPan>();
            pan.content = content;
            pan.min = Mathf.Min(scrollOldest, scrollNewest);
            pan.max = Mathf.Max(scrollOldest, scrollNewest);
            pan.Set(scrollNewest);

            Column(chart, today, peak, todayCenter, font,
                new Color(0.72f, 0.55f, 0.22f, 1f),
                new Color(0.55f, 0.32f, 0.22f, 1f),
                true);
        }

        static void Column(Transform parent, DayLedger day, int peak, float x, Font font, Color income, Color expense, bool pinned)
        {
            var column = new GameObject((pinned ? "当天" : "第" + day.Day + "天"), typeof(RectTransform));
            column.transform.SetParent(parent, false);
            var columnRect = column.GetComponent<RectTransform>();
            columnRect.anchorMin = columnRect.anchorMax = new Vector2(pinned ? 0.5f : 0f, 0.5f);
            columnRect.pivot = new Vector2(0.5f, 0.5f);
            columnRect.anchoredPosition = new Vector2(x, 0f);
            columnRect.sizeDelta = new Vector2(ColumnPitch, 230f);
            Bar(columnRect, day.Income, peak, -18f, income);
            Bar(columnRect, day.Expense, peak, 18f, expense);
            Text(columnRect, "日期", font, 16, FontStyle.Normal, new Color(0.3f, 0.24f, 0.16f),
                TextAnchor.MiddleCenter, day.Day.ToString(), new Vector2(0f, -96f), new Vector2(80f, 28f));
        }

        static void Bar(RectTransform column, int value, int peak, float x, Color color)
        {
            float height = Mathf.Max(4f, 150f * value / peak);
            var bar = Image(column, value > 0 ? "柱" : "空柱", color);
            bar.raycastTarget = false;
            bar.rectTransform.pivot = new Vector2(0.5f, 0f);
            bar.rectTransform.anchoredPosition = new Vector2(x, -70f);
            bar.rectTransform.sizeDelta = new Vector2(28f, value > 0 ? height : 4f);
        }

        void Update()
        {
            if (card == null || drop >= 1f)
                return;
            drop += Time.unscaledDeltaTime / 0.42f;
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(drop), 3f);
            card.anchoredPosition = new Vector2(0f, Mathf.Lerp(860f, 0f, k));
        }

        void Confirm()
        {
            RunState.ConfirmSettlement();
            instance = null;
            Destroy(gameObject);
            var shop = FindObjectOfType<ShopScreen>();
            if (shop != null)
                shop.RefreshStatus();
            var explore = FindObjectOfType<ExploreScreen>();
            if (explore != null)
                explore.RefreshStatus();
        }

        void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }

        static Font LoadFont()
        {
            try
            {
                var font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 32);
                if (font != null)
                    return font;
            }
            catch (System.Exception)
            {
            }

            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static Image Image(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return image;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static Text Text(Transform parent, string name, Font font, int size, FontStyle style, Color color, TextAnchor anchor, string value, Vector2 pos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = sizeDelta;
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = anchor;
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        static Button Button(Transform parent, string label, Font font)
        {
            var image = Image(parent, label, new Color(0.28f, 0.2f, 0.12f, 1f));
            image.rectTransform.anchoredPosition = new Vector2(0f, -280f);
            image.rectTransform.sizeDelta = new Vector2(240f, 56f);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text(image.transform, "字", font, 24, FontStyle.Normal, new Color(0.95f, 0.9f, 0.8f),
                TextAnchor.MiddleCenter, label, Vector2.zero, new Vector2(220f, 48f));
            return button;
        }
    }

    /// <summary>
    /// 左右拖动历史收支。当天那一列不在这层里，所以不会跟着动。
    /// </summary>
    public class ChartPan : MonoBehaviour, IDragHandler
    {
        public RectTransform content;
        public float min;
        public float max;

        float scroll;

        public void Set(float value)
        {
            scroll = Mathf.Clamp(value, min, max);
            Apply();
        }

        public void OnDrag(PointerEventData eventData)
        {
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null && canvas.scaleFactor > 0.01f ? canvas.scaleFactor : 1f;
            scroll = Mathf.Clamp(scroll + eventData.delta.x / scale, min, max);
            Apply();
        }

        void Apply()
        {
            if (content != null)
                content.anchoredPosition = new Vector2(scroll, 0f);
        }
    }
}
