using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DealGame
{
    public class MarketShop : MonoBehaviour
    {
        public Text moneyText;
        public Button closeButton;
        public Button[] goodsButtons = new Button[3];
        public Image detailIcon;
        public Text detailName;
        public Text detailGrade;
        public Text detailBody;
        public Button addButton;
        public RectTransform cartRoot;
        public Text totalText;
        public Button buyButton;

        ExploreScreen host;
        Font font;
        int grade;
        int selected = -1;
        readonly List<CartLine> cart = new List<CartLine>();

        class CartLine
        {
            public string Name;
            public int Grade;
            public int Price;
        }

        public void Bind(ExploreScreen screen, Font uiFont)
        {
            host = screen;
            font = uiFont;
            if (font == null && host != null)
                font = host.UiFont();
            var texts = GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (font != null)
                    texts[i].font = font;
            }

            moneyText = FindText("资金");
            closeButton = FindButton("关闭");
            detailIcon = FindImage("图标");
            detailName = FindText("商品名");
            detailGrade = FindText("品质");
            detailBody = FindText("商品说明");
            addButton = FindButton("加入清单");
            totalText = FindText("总计");
            buyButton = FindButton("购买");
            var rows = transform.Find("清单/滚动/条目") as RectTransform;
            if (rows == null)
                rows = transform.Find("清单/条目") as RectTransform;
            cartRoot = rows;
            goodsButtons = new Button[3];
            for (int i = 0; i < 3; i++)
                goodsButtons[i] = FindButton("商品" + (i + 1));
            Wire(closeButton, Hide);
            Wire(addButton, AddSelected);
            Wire(buyButton, Buy);
            for (int i = 0; i < goodsButtons.Length; i++)
            {
                int index = i;
                Wire(goodsButtons[i], () => Select(index));
            }
        }

        public void Open(int shopGrade)
        {
            grade = shopGrade < 0 ? 0 : shopGrade > 2 ? 2 : shopGrade;
            selected = -1;
            cart.Clear();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Refresh();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        void Select(int index)
        {
            selected = index;
            Refresh();
        }

        void AddSelected()
        {
            if (selected < 0)
                return;
            cart.Add(new CartLine
            {
                Name = "材料" + (selected + 1),
                Grade = grade,
                Price = PriceOf(grade),
            });
            Refresh();
        }

        void RemoveAt(int index)
        {
            if (index < 0 || index >= cart.Count)
                return;
            cart.RemoveAt(index);
            Refresh();
        }

        int Total()
        {
            int sum = 0;
            for (int i = 0; i < cart.Count; i++)
                sum += cart[i].Price;
            return sum;
        }

        void Buy()
        {
            int total = Total();
            if (cart.Count == 0 || RunState.Money < total || RunState.Action < 1)
                return;
            RunState.Money -= total;
            RunState.NoteExpense(total);
            RunState.TrySpendAction(1);
            for (int i = 0; i < cart.Count; i++)
            {
                RunState.Materials.Add(new MaterialPiece
                {
                    Name = cart[i].Name,
                    Grade = cart[i].Grade,
                });
            }

            cart.Clear();
            selected = -1;
            if (host != null)
                host.RefreshStatus();
            Refresh();
        }

        void Refresh()
        {
            if (moneyText != null)
                moneyText.text = "资金  " + Mathf.Max(0, RunState.Money);
            for (int i = 0; i < 3; i++)
            {
                var button = goodsButtons[i];
                if (button == null)
                    continue;
                var label = button.GetComponentInChildren<Text>(true);
                if (label != null)
                    label.text = "材料" + (i + 1);
                var price = button.transform.Find("售价");
                if (price != null)
                {
                    var priceText = price.GetComponent<Text>();
                    if (priceText != null)
                        priceText.text = PriceOf(grade).ToString();
                }

                var image = button.targetGraphic as Image;
                if (image != null)
                    image.color = i == selected ? new Color(0.98f, 0.94f, 0.78f, 1f) : new Color(0.93f, 0.88f, 0.76f, 1f);
            }

            bool hasPick = selected >= 0;
            if (addButton != null)
                addButton.interactable = hasPick;
            if (detailIcon != null)
                detailIcon.color = ExploreHudFactory.GradeColor(grade);
            if (detailName != null)
                detailName.text = hasPick ? "材料" + (selected + 1) : "商品名称";
            if (detailGrade != null)
            {
                detailGrade.text = hasPick ? ExploreHudFactory.GradeName(grade) : string.Empty;
                detailGrade.color = ExploreHudFactory.GradeColor(grade);
            }

            if (detailBody != null)
                detailBody.text = hasPick ? GradeWord(grade) + "材料。售价 " + PriceOf(grade) + "。" : "点选货架上的材料。";
            RebuildCart();
            int total = Total();
            if (totalText != null)
                totalText.text = "总计  " + total;
            if (buyButton != null)
                buyButton.interactable = cart.Count > 0 && RunState.Money >= total && RunState.Action > 0;
        }

        void RebuildCart()
        {
            if (cartRoot == null)
                return;
            for (int i = cartRoot.childCount - 1; i >= 0; i--)
                DestroyImmediate(cartRoot.GetChild(i).gameObject);
            for (int i = 0; i < cart.Count; i++)
            {
                int index = i;
                var line = cart[i];
                var row = new GameObject("清单项", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                row.transform.SetParent(cartRoot, false);
                var rowImage = row.GetComponent<Image>();
                rowImage.color = new Color(0.86f, 0.8f, 0.68f, 1f);
                rowImage.raycastTarget = false;
                var layout = row.GetComponent<LayoutElement>();
                layout.minHeight = 64f;
                layout.preferredHeight = 64f;
                var name = MakeText(row.transform, line.Name + "  " + ExploreHudFactory.GradeName(line.Grade), 22, new Color(0.16f, 0.11f, 0.08f, 1f));
                Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(180f, 48f));
                var price = MakeText(row.transform, line.Price.ToString(), 22, new Color(0.45f, 0.32f, 0.12f, 1f));
                Place(price.rectTransform, new Vector2(1f, 0.5f), new Vector2(-108f, 0f), new Vector2(72f, 48f));
                var remove = MakeButton(row.transform, "去掉", "X", new Color(0.55f, 0.28f, 0.22f, 1f), Color.white);
                Place(remove.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(48f, 48f));
                remove.onClick.AddListener(() => RemoveAt(index));
            }
        }

        public static int PriceOf(int shopGrade)
        {
            if (shopGrade <= 0)
                return 20;
            if (shopGrade == 1)
                return 50;
            return 100;
        }

        static string GradeWord(int shopGrade)
        {
            if (shopGrade <= 0)
                return "低级";
            if (shopGrade == 1)
                return "中级";
            return "高级";
        }

        Text FindText(string objectName)
        {
            var named = FindDeep(objectName);
            return named != null ? named.GetComponent<Text>() : null;
        }

        Button FindButton(string objectName)
        {
            var named = FindDeep(objectName);
            return named != null ? named.GetComponent<Button>() : null;
        }

        Image FindImage(string objectName)
        {
            var named = FindDeep(objectName);
            return named != null ? named.GetComponent<Image>() : null;
        }

        Transform FindDeep(string objectName)
        {
            var all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == objectName)
                    return all[i];
            }

            return null;
        }

        static void Wire(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null || action == null)
                return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        Text MakeText(Transform parent, string value, int size, Color color)
        {
            var go = new GameObject("文本", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleLeft;
            text.color = color;
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        Button MakeButton(Transform parent, string objectName, string label, Color background, Color foreground)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = background;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var text = MakeText(go.transform, label, 22, foreground);
            text.alignment = TextAnchor.MiddleCenter;
            var rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return button;
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(anchor.x, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
