using UnityEngine;
using UnityEngine.UI;

namespace DealGame
{
    public static class ExploreHudFactory
    {
        static readonly Color Panel = new Color(0.20f, 0.15f, 0.12f, 1f);
        static readonly Color Paper = new Color(0.95f, 0.89f, 0.78f, 1f);
        static readonly Color Ink = new Color(0.16f, 0.11f, 0.08f, 1f);
        static readonly Color Gold = new Color(0.80f, 0.64f, 0.36f, 1f);
        static readonly Color Map = new Color(0.78f, 0.74f, 0.64f, 1f);
        static readonly Color Pin = new Color(0.18f, 0.16f, 0.14f, 1f);
        static readonly Color JobBox = new Color(0.22f, 0.38f, 0.52f, 1f);
        static readonly Color[] JobColors =
        {
            new Color(0.92f, 0.52f, 0.22f, 1f),
            new Color(0.62f, 0.42f, 0.78f, 1f),
            new Color(0.42f, 0.72f, 0.88f, 1f),
        };

        public static GameObject Create(Font font)
        {
            return Create(font, false);
        }

        public static GameObject CreateCommissionHall(Font font)
        {
            return Create(font, true);
        }

        static GameObject Create(Font font, bool hall)
        {
            var panel = new GameObject(hall ? "CommissionHud" : "ExploreHud", typeof(RectTransform), typeof(ExploreHudView));
            var view = panel.GetComponent<ExploreHudView>();
            var root = panel.GetComponent<RectTransform>();
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(1920f, 1080f);

            view.mapRoot = PanelOf(root, "背景", Map, false);
            Stretch(view.mapRoot);
            if (hall)
            {
                AddCommission(view.mapRoot, font, "委托人1", "材料1", "工艺品1", new Vector2(-380f, 40f), new Color(0.45f, 0.45f, 0.45f, 1f));
                AddCommission(view.mapRoot, font, "委托人2", "材料2", "工艺品2", new Vector2(0f, 120f), new Color(0.30f, 0.48f, 0.75f, 1f));
                AddCommission(view.mapRoot, font, "委托人3", "材料3", "工艺品3", new Vector2(380f, 40f), new Color(0.78f, 0.62f, 0.28f, 1f));
            }
            else
            {
                AddHall(view.mapRoot, font, "委托点", new Vector2(-280f, 120f));
                AddShop(view.mapRoot, font, "低级商店", 0, new Vector2(300f, -60f));
                AddShop(view.mapRoot, font, "中级商店", 1, new Vector2(-80f, -240f));
                AddShop(view.mapRoot, font, "高级商店", 2, new Vector2(420f, 200f));
            }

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
                var slot = new GameObject("行动" + (i + 1), typeof(RectTransform), typeof(Image));
                slot.transform.SetParent(root, false);
                var image = slot.GetComponent<Image>();
                image.color = Color.white;
                image.sprite = view.actionFull;
                image.raycastTarget = false;
                image.preserveAspect = true;
                view.actionSlots[i] = image;
                Place(image.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f + i * 52f, -156f), new Vector2(40f, 52f));
            }

            view.detailRoot = PanelOf(root, "地点详情", Paper);
            Place(view.detailRoot, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 40f), new Vector2(430f, 700f));
            view.detailTitle = Label(view.detailRoot, font, "地点名称", 32, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            view.detailTitle.text = "1";
            Place(view.detailTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(320f, 48f));
            view.closeDetailButton = MakeButton(view.detailRoot, font, "关闭详情", "×", new Color(0.42f, 0.18f, 0.16f, 1f), Paper, 26);
            Place(view.closeDetailButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(48f, 48f));
            view.detailBody = Label(view.detailRoot, font, "地点介绍", 22, Ink, TextAnchor.UpperLeft, FontStyle.Normal);
            view.detailBody.text = "地点介绍占位，后面再改。";
            Place(view.detailBody.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -88f), new Vector2(382f, 120f));

            var jobBox = PanelOf(view.detailRoot, "委托列表", JobBox);
            Place(jobBox, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(382f, 430f));
            var jobCaption = Label(jobBox, font, "委托标题", 26, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            jobCaption.text = "委托工艺？";
            Place(jobCaption.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(280f, 40f));
            view.jobRow = new GameObject("委托条目", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
            view.jobRow.SetParent(jobBox, false);
            Place(view.jobRow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(350f, 350f));
            var layout = view.jobRow.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 12f;
            layout.padding = new RectOffset(0, 0, 8, 8);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            MakeJob(view.jobRow, font, "★★★    5:30", 0);
            MakeJob(view.jobRow, font, "★★      2:30", 1);
            MakeJob(view.jobRow, font, "★        1:00", 2);

            view.chooseButton = MakeButton(view.detailRoot, font, "选择委托", "选择委托", Gold, Ink, 26);
            Place(view.chooseButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 20f), new Vector2(188f, 56f));
            view.detailRoot.gameObject.SetActive(false);

            string back = hall ? "返回探索" : "返回店铺";
            view.closeButton = MakeButton(root, font, back, back, Panel, Paper, 26);
            Place(view.closeButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 28f), new Vector2(220f, 64f));
            BuildWarehouse(root, font, view);
            return panel;
        }

        static void BuildWarehouse(RectTransform root, Font font, ExploreHudView view)
        {
            view.warehouseButton = MakeButton(root, font, "仓库", "仓库", Panel, Paper, 26);
            Place(view.warehouseButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 108f), new Vector2(220f, 64f));

            var bar = PanelOf(root, "物品栏", Panel);
            view.inventoryRoot = bar;
            Place(bar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(1180f, 168f));
            bar.gameObject.SetActive(false);

            view.inventoryTitle = Label(bar, font, "物品栏标题", 22, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            view.inventoryTitle.text = "工艺品";
            Place(view.inventoryTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -8f), new Vector2(120f, 32f));

            view.inventoryCountText = Label(bar, font, "物品数量", 22, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            view.inventoryCountText.text = "0/24";
            Place(view.inventoryCountText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(96f, -8f), new Vector2(120f, 32f));

            view.inventorySwitchButton = MakeButton(bar, font, "切换仓库", "材料", Gold, Ink, 20);
            Place(view.inventorySwitchButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -6f), new Vector2(120f, 36f));
            view.inventoryCloseButton = MakeButton(bar, font, "关闭仓库", "×", new Color(0.42f, 0.24f, 0.2f, 1f), Paper, 24);
            CenterMark(view.inventoryCloseButton);
            Place(view.inventoryCloseButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(-12f, 8f), new Vector2(36f, 36f));

            view.inventoryPrevButton = MakeButton(bar, font, "上一页", "<", Gold, Ink, 28);
            Place(view.inventoryPrevButton.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, -8f), new Vector2(52f, 92f));
            view.inventoryNextButton = MakeButton(bar, font, "下一页", ">", Gold, Ink, 28);
            Place(view.inventoryNextButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, -8f), new Vector2(52f, 92f));

            const float slot = 104f;
            const float gap = 12f;
            const int pageSize = 8;
            float row = pageSize * slot + (pageSize - 1) * gap;
            float origin = -row * 0.5f + slot * 0.5f;
            for (int i = 0; i < pageSize; i++)
            {
                var cell = PanelOf(bar, "物品格" + (i + 1), new Color(0.93f, 0.86f, 0.74f, 1f));
                Place(cell, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(origin + i * (slot + gap), -8f), new Vector2(slot, 118f));
            }
        }

        public static RectTransform MakeJob(RectTransform parent, Font font, string text, int index = 0)
        {
            string stars = text;
            string time = string.Empty;
            if (!string.IsNullOrEmpty(text))
            {
                var parts = text.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    stars = parts[0];
                    time = parts[parts.Length - 1];
                }
            }

            var row = PanelOf(parent, "委托", new Color(0.08f, 0.14f, 0.20f, 1f));
            var layout = row.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = 78f;
            layout.preferredHeight = 78f;
            var blob = PanelOf(row, "工艺色", JobColors[index % JobColors.Length]);
            Place(blob, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(56f, 56f));
            var starText = Label(row, font, "星级", 24, Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            starText.text = stars;
            Place(starText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(84f, 0f), new Vector2(140f, 48f));
            var timeText = Label(row, font, "耗时", 24, Paper, TextAnchor.MiddleRight, FontStyle.Bold);
            timeText.text = time;
            Place(timeText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(110f, 48f));
            return row;
        }

        public static RectTransform MakeMaterialRow(RectTransform parent, Font font, string materialName, int grade)
        {
            var row = PanelOf(parent, "材料", new Color(0.93f, 0.88f, 0.76f, 1f));
            var layout = row.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = 64f;
            layout.preferredHeight = 64f;
            var line = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            line.childAlignment = TextAnchor.MiddleLeft;
            line.spacing = 8f;
            line.padding = new RectOffset(16, 16, 0, 0);
            line.childControlWidth = false;
            line.childControlHeight = true;
            line.childForceExpandWidth = false;
            line.childForceExpandHeight = false;
            var nameText = Label(row, font, "材料名", 26, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            nameText.text = materialName;
            var nameSize = nameText.gameObject.AddComponent<LayoutElement>();
            nameSize.preferredWidth = 120f;
            nameSize.preferredHeight = 48f;
            var gradeText = Label(row, font, "品质", 16, GradeColor(grade), TextAnchor.MiddleLeft, FontStyle.Bold);
            gradeText.text = GradeName(grade);
            var gradeSize = gradeText.gameObject.AddComponent<LayoutElement>();
            gradeSize.preferredWidth = 40f;
            gradeSize.preferredHeight = 36f;
            return row;
        }

        public static string GradeName(int grade)
        {
            if (grade <= 0)
                return "低";
            if (grade == 1)
                return "中";
            return "高";
        }

        public static Color GradeColor(int grade)
        {
            if (grade <= 0)
                return new Color(0.45f, 0.45f, 0.45f, 1f);
            if (grade == 1)
                return new Color(0.25f, 0.45f, 0.82f, 1f);
            return new Color(0.80f, 0.64f, 0.28f, 1f);
        }

        static void AddHall(RectTransform map, Font font, string title, Vector2 position)
        {
            var pin = PanelOf(map, title, Pin);
            Place(pin, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(168f, 72f));
            var label = Label(pin, font, title + "文本", 22, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.text = title;
            Stretch(label.rectTransform);
            var marker = pin.gameObject.AddComponent<ExploreMapMarker>();
            marker.title = title;
            marker.summary = "进入委托场景。";
            marker.hall = true;
            marker.jobs = new string[0];
        }

        static void AddCommission(RectTransform map, Font font, string title, string material, string craft, Vector2 position)
        {
            AddCommission(map, font, title, material, craft, position, Pin);
        }

        static void AddCommission(RectTransform map, Font font, string title, string material, string craft, Vector2 position, Color color)
        {
            var pin = PanelOf(map, title, color);
            Place(pin, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(168f, 72f));
            var label = Label(pin, font, title + "文本", 22, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.text = title;
            Stretch(label.rectTransform);
            var marker = pin.gameObject.AddComponent<ExploreMapMarker>();
            marker.title = title;
            marker.summary = "点击放入 3 个同等级的" + material + "，消耗 1 点行动力开始。低级倒计时 1，中级 2，高级 3。";
            marker.commission = true;
            marker.materialName = material;
            marker.craftName = craft;
            marker.jobs = new string[0];
        }

        static void AddShop(RectTransform map, Font font, string title, int grade, Vector2 position)
        {
            Color color = grade <= 0
                ? new Color(0.55f, 0.55f, 0.55f, 1f)
                : grade == 1
                    ? new Color(0.30f, 0.48f, 0.75f, 1f)
                    : new Color(0.78f, 0.62f, 0.28f, 1f);
            var pin = PanelOf(map, title, color);
            Place(pin, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(168f, 72f));
            var label = Label(pin, font, title + "文本", 22, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.text = title;
            Stretch(label.rectTransform);
            var marker = pin.gameObject.AddComponent<ExploreMapMarker>();
            marker.title = title;
            marker.shop = true;
            marker.shopGrade = grade;
            marker.jobs = new string[0];
        }

        static void AddScavenge(RectTransform map, Font font, string title, string material, Vector2 position)
        {
            var pin = PanelOf(map, title, new Color(0.36f, 0.48f, 0.28f, 1f));
            Place(pin, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(168f, 72f));
            var label = Label(pin, font, title + "文本", 22, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.text = title;
            Stretch(label.rectTransform);
            var marker = pin.gameObject.AddComponent<ExploreMapMarker>();
            marker.title = title;
            marker.summary = "可拾取 1-3 个" + material + "。";
            marker.scavenge = true;
            marker.materialName = material;
            marker.jobs = new string[0];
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

        static void CenterMark(Button button)
        {
            var text = button.GetComponentInChildren<Text>();
            text.fontStyle = FontStyle.Normal;
            text.alignByGeometry = true;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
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
