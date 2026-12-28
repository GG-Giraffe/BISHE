using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DealGame
{
    /// <summary>
    /// 店铺入口。优先使用场景里已经摆好的界面，只填写日期、时间和金钱，并接上经营按钮。
    /// </summary>
    public class ShopScreen : MonoBehaviour
    {
        static readonly Color GuideTint = new Color(1f, 1f, 1f, 0.1f);
        public Sprite guideSprite;
        static readonly Color Paper = new Color(0.95f, 0.89f, 0.78f, 1f);
        static readonly Color Ink = new Color(0.16f, 0.11f, 0.08f, 1f);
        static readonly Color Gold = new Color(0.80f, 0.64f, 0.36f, 1f);

        static readonly string[] PlaceholderNames = { "核桃对", "竹节手串", "旧玉佩" };
        static readonly int[] PlaceholderPrices = { 100, 500, 80 };
        static readonly Color[] PlaceholderColors =
        {
            new Color(0.55f, 0.34f, 0.18f, 1f),
            new Color(0.42f, 0.52f, 0.28f, 1f),
            new Color(0.62f, 0.74f, 0.58f, 1f),
        };

        public SceneFlow flow;
        public ShopHudView view;
        ShopDeckBuilder deckBuilder;
        ShopNewsFeed newsFeed;
        RectTransform inventoryRoot;
        RectTransform itemTip;
        Text itemTipName;
        Text itemTipPrice;
        readonly RectTransform[] warehouseSlots = new RectTransform[ShopHudFactory.WarehousePageSize];
        GameObject emptyShelfTip;
        int warehousePage;

        [Tooltip("左上角显示的日期。")]
        public int day = 1;

        [Tooltip("左上角显示的时间。")]
        public string clock = "08:00";

        [Tooltip("左上角显示的金钱。")]
        public int money = 500;

        bool wired;

        void Awake()
        {
            if (flow == null)
                flow = GetComponent<SceneFlow>();
            if (flow == null)
                flow = gameObject.AddComponent<SceneFlow>();
            var camera = Camera.main;
            if (camera != null)
                camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            if (view == null)
                view = FindObjectOfType<ShopHudView>();
            if (view == null)
                CreateHud();
            Fill();
        }

        void Fill()
        {
            if (view == null || wired)
                return;
            wired = true;
            var font = LoadFont();
            var texts = view.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
                texts[i].font = font;
            RunState.Ensure(day, clock, money);
            TintBackdrop();
            BindSpots();
            BindShelf();
            RefreshStatus();
            Wire(view.deckButton, OpenDeck);
            BindWarehouse();
        }

        public void OpenBusiness()
        {
            if (!RunState.TryArmSale())
            {
                ShowEmptyShelf();
                return;
            }

            if (!RunState.TrySpendAction(1))
                return;
            if (flow != null)
                flow.StartBusiness();
        }

        public void RelocateGoods(bool fromShelf, int fromIndex, bool toShelf, int toIndex)
        {
            RunState.Relocate(fromShelf, fromIndex, toShelf, toIndex);
            RefreshWarehousePage();
            RefreshShelf();
        }

        public void PutOnShelf(int warehouseIndex)
        {
            int slot = -1;
            for (int i = 0; i < RunState.ShelfItems.Length; i++)
            {
                if (RunState.ShelfItems[i] == null)
                {
                    slot = i;
                    break;
                }
            }

            if (slot < 0)
                return;
            RelocateGoods(false, warehouseIndex, true, slot);
        }

        public void OpenExplore()
        {
            if (flow != null)
                flow.OpenExplore();
        }

        void BindSpots()
        {
            BindSpot(view.shopSlot, ShopSpotClick.Kind.Shop);
            BindSpot(view.shelfSlot, ShopSpotClick.Kind.Shelf);
            BindSpot(view.boatSlot, ShopSpotClick.Kind.Boat);
            if (view.newsSlot == null)
            {
                var named = view.transform.Find("资讯");
                if (named != null)
                    view.newsSlot = named.GetComponent<Image>();
            }
            BindSpot(view.newsSlot, ShopSpotClick.Kind.Mail);
        }

        void BindSpot(Image slot, ShopSpotClick.Kind kind)
        {
            if (slot == null)
                return;
            var click = slot.GetComponent<ShopSpotClick>();
            if (click == null)
                return;
            click.host = this;
            click.kind = kind;
        }

        public void RefreshStatus()
        {
            if (view.dayText != null)
                view.dayText.text = "DAY " + RunState.Day;
            if (view.moneyText != null)
                view.moneyText.text = "资金    " + Mathf.Max(0, RunState.Money).ToString("D6");
            ActionMarks.Apply(view.actionSlots, RunState.Action, ref view.actionFull, ref view.actionEmpty);
            DaySettlement.PresentIfNeeded(view != null ? view.transform : null);
        }

        void TintBackdrop()
        {
            Transform canvas = FindShopCanvas();
            if (canvas == null)
                return;

            Image backdrop = FindNamedImage(canvas, "背景");
            if (backdrop != null)
                backdrop.gameObject.SetActive(false);

            Image guide = FindNamedImage(canvas, "参考图");
            if (guide == null)
                guide = CreateGuide(canvas);
            if (guide == null)
                return;
            if (guideSprite != null)
                guide.sprite = guideSprite;
            guide.color = GuideTint;
            guide.preserveAspect = false;
            guide.raycastTarget = false;
            guide.transform.SetSiblingIndex(0);
        }

        Transform FindShopCanvas()
        {
            if (view != null)
            {
                var canvas = view.GetComponentInParent<Canvas>();
                if (canvas != null)
                    return canvas.transform;
            }

            var canvases = FindObjectsOfType<Canvas>(true);
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i] != null && canvases[i].gameObject.name == "店铺界面")
                    return canvases[i].transform;
            }

            return null;
        }

        static Image FindNamedImage(Transform canvas, string objectName)
        {
            if (canvas == null)
                return null;
            var found = canvas.Find(objectName);
            return found != null ? found.GetComponent<Image>() : null;
        }

        Image CreateGuide(Transform canvas)
        {
            var guide = new GameObject("参考图", typeof(RectTransform), typeof(Image));
            guide.transform.SetParent(canvas, false);
            Stretch(guide.GetComponent<RectTransform>());
            return guide.GetComponent<Image>();
        }

        public void ShowItemTip(string itemName, int price, RectTransform item)
        {
            if (item == null)
                return;
            EnsureItemTip();
            if (itemTipName != null)
                itemTipName.text = string.IsNullOrEmpty(itemName) ? "物品" : itemName;
            if (itemTipPrice != null)
                itemTipPrice.text = "售价  " + price;
            itemTip.gameObject.SetActive(true);
            itemTip.SetAsLastSibling();
            var corners = new Vector3[4];
            item.GetWorldCorners(corners);
            Vector3 top = (corners[1] + corners[2]) * 0.5f;
            itemTip.position = top + new Vector3(0f, 12f, 0f);
        }

        public void HideItemTip()
        {
            if (itemTip != null)
                itemTip.gameObject.SetActive(false);
        }

        void OpenDeck()
        {
            if (newsFeed != null)
                newsFeed.Close();
            if (deckBuilder == null)
            {
                var canvas = view != null ? view.GetComponentInParent<Canvas>() : FindObjectOfType<Canvas>();
                Transform parent = canvas != null ? canvas.transform : transform;
                deckBuilder = ShopDeckBuilder.Create(parent, LoadFont());
            }

            deckBuilder.Open();
        }

        public void ToggleNews()
        {
            if (newsFeed == null)
            {
                var canvas = view != null ? view.GetComponentInParent<Canvas>() : FindObjectOfType<Canvas>();
                Transform parent = canvas != null ? canvas.transform : transform;
                newsFeed = ShopNewsFeed.Create(parent, LoadFont());
            }

            if (newsFeed.IsOpen)
                return;
            if (inventoryRoot != null)
                inventoryRoot.gameObject.SetActive(false);
            HideItemTip();
            if (deckBuilder != null)
                deckBuilder.gameObject.SetActive(false);
            newsFeed.Open();
        }

        void BindWarehouse()
        {
            inventoryRoot = view != null ? view.inventoryRoot : null;
            if (inventoryRoot == null && view != null)
            {
                var named = view.transform.Find("物品栏");
                if (named != null)
                    inventoryRoot = named as RectTransform;
            }

            RunState.SeedGoods(PlaceholderNames, PlaceholderPrices, PlaceholderColors);
            if (inventoryRoot != null)
            {
                EnsureWarehouseSlots();
                warehousePage = 0;
                RefreshWarehousePage();
                inventoryRoot.gameObject.SetActive(false);
            }

            Wire(FindInventoryButton("上一页", view != null ? view.inventoryPrevButton : null), () => TurnWarehousePage(-1));
            Wire(FindInventoryButton("下一页", view != null ? view.inventoryNextButton : null), () => TurnWarehousePage(1));
            Wire(FindInventoryButton("关闭仓库", view != null ? view.inventoryCloseButton : null), ToggleWarehouse);
        }

        public void ToggleWarehouse()
        {
            if (inventoryRoot == null)
                return;
            bool show = !inventoryRoot.gameObject.activeSelf;
            inventoryRoot.gameObject.SetActive(show);
            if (show && newsFeed != null)
                newsFeed.Close();
            if (!show)
                HideItemTip();
        }

        void EnsureWarehouseSlots()
        {
            const float slotSize = 104f;
            const float gap = 12f;
            int pageSize = ShopHudFactory.WarehousePageSize;
            for (int i = 0; i < pageSize; i++)
            {
                Transform found = inventoryRoot.Find("物品格" + (i + 1));
                RectTransform cell;
                if (found != null)
                {
                    cell = found as RectTransform;
                }
                else
                {
                    var go = new GameObject("物品格" + (i + 1), typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(inventoryRoot, false);
                    go.GetComponent<Image>().color = new Color(0.93f, 0.86f, 0.74f, 1f);
                    cell = go.GetComponent<RectTransform>();
                }

                warehouseSlots[i] = cell;
            }

            float row = pageSize * slotSize + (pageSize - 1) * gap;
            float origin = -row * 0.5f + slotSize * 0.5f;
            for (int i = 0; i < pageSize; i++)
            {
                var cell = warehouseSlots[i];
                if (cell == null)
                    continue;
                cell.anchorMin = new Vector2(0.5f, 0.5f);
                cell.anchorMax = new Vector2(0.5f, 0.5f);
                cell.pivot = new Vector2(0.5f, 0.5f);
                cell.anchoredPosition = new Vector2(origin + i * (slotSize + gap), -8f);
                cell.sizeDelta = new Vector2(slotSize, 118f);
            }
        }

        void BindShelf()
        {
            if (view == null)
                return;
            if (view.shelfSlots == null || view.shelfSlots.Length < RunState.ShelfCapacity)
                view.shelfSlots = new RectTransform[RunState.ShelfCapacity];
            var shelf = view.shelfSlot != null ? view.shelfSlot.transform : null;
            for (int i = 0; i < RunState.ShelfCapacity; i++)
            {
                if (view.shelfSlots[i] == null && shelf != null)
                {
                    var found = shelf.Find("上架" + (i + 1)) as RectTransform;
                    view.shelfSlots[i] = found;
                }

                var slot = view.shelfSlots[i];
                if (slot == null)
                    continue;
                var drop = slot.GetComponent<ShopDropSlot>();
                if (drop == null)
                    drop = slot.gameObject.AddComponent<ShopDropSlot>();
                drop.shelf = true;
                drop.index = i;
            }

            RefreshShelf();
        }

        void RefreshShelf()
        {
            if (view == null || view.shelfSlots == null)
                return;
            for (int i = 0; i < view.shelfSlots.Length && i < RunState.ShelfItems.Length; i++)
            {
                var slot = view.shelfSlots[i];
                if (slot == null)
                    continue;
                ClearGoods(slot);
                if (RunState.ShelfItems[i] != null)
                    PlaceGoods(slot, RunState.ShelfItems[i], true, i);
            }
        }

        void ShowEmptyShelf()
        {
            if (emptyShelfTip == null)
            {
                var canvas = view != null ? view.GetComponentInParent<Canvas>() : FindObjectOfType<Canvas>();
                Transform parent = canvas != null ? canvas.transform : transform;
                var font = LoadFont();
                var panel = new GameObject("货架为空", typeof(RectTransform), typeof(Image));
                panel.transform.SetParent(parent, false);
                var rect = panel.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(520f, 160f);
                panel.GetComponent<Image>().color = Paper;
                var label = new GameObject("提示", typeof(RectTransform), typeof(Text));
                label.transform.SetParent(panel.transform, false);
                var text = label.GetComponent<Text>();
                text.font = font;
                text.fontSize = 32;
                text.fontStyle = FontStyle.Bold;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = Ink;
                text.text = "当前货架为空";
                text.raycastTarget = false;
                var textRect = label.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = Vector2.zero;
                textRect.offsetMax = Vector2.zero;
                var button = panel.AddComponent<Button>();
                button.targetGraphic = panel.GetComponent<Image>();
                button.onClick.AddListener(() => panel.SetActive(false));
                emptyShelfTip = panel;
            }

            emptyShelfTip.SetActive(true);
            emptyShelfTip.transform.SetAsLastSibling();
        }

        void TurnWarehousePage(int delta)
        {
            int pages = ShopHudFactory.WarehouseCapacity / ShopHudFactory.WarehousePageSize;
            int next = warehousePage + delta;
            if (next < 0 || next >= pages)
                return;
            warehousePage = next;
            RefreshWarehousePage();
        }

        void RefreshWarehousePage()
        {
            HideItemTip();
            int pageSize = ShopHudFactory.WarehousePageSize;
            int start = warehousePage * pageSize;
            for (int i = 0; i < pageSize; i++)
            {
                var slot = warehouseSlots[i];
                if (slot == null)
                    continue;
                ClearGoods(slot);
                var drop = slot.GetComponent<ShopDropSlot>();
                if (drop == null)
                    drop = slot.gameObject.AddComponent<ShopDropSlot>();
                drop.shelf = false;
                drop.index = start + i;
                if (drop.index < RunState.WarehouseItems.Length && RunState.WarehouseItems[drop.index] != null)
                    PlaceGoods(slot, RunState.WarehouseItems[drop.index], false, drop.index);
            }

            int filled = 0;
            for (int i = 0; i < RunState.WarehouseItems.Length; i++)
            {
                if (RunState.WarehouseItems[i] != null)
                    filled++;
            }

            if (view != null && view.inventoryCountText != null)
                view.inventoryCountText.text = filled + "/" + ShopHudFactory.WarehouseCapacity;

            int pages = ShopHudFactory.WarehouseCapacity / ShopHudFactory.WarehousePageSize;
            var prev = FindInventoryButton("上一页", view != null ? view.inventoryPrevButton : null);
            var next = FindInventoryButton("下一页", view != null ? view.inventoryNextButton : null);
            if (prev != null)
                prev.interactable = warehousePage > 0;
            if (next != null)
                next.interactable = warehousePage < pages - 1;
        }

        Button FindInventoryButton(string objectName, Button assigned)
        {
            if (assigned != null)
                return assigned;
            if (inventoryRoot == null)
                return null;
            var named = inventoryRoot.Find(objectName);
            return named != null ? named.GetComponent<Button>() : null;
        }

        static void ClearGoods(RectTransform slot)
        {
            for (int i = slot.childCount - 1; i >= 0; i--)
            {
                var child = slot.GetChild(i);
                if (child.name != "货物")
                    continue;
                DestroyImmediate(child.gameObject);
            }
        }

        void PlaceGoods(RectTransform slot, GoodsItem entry, bool fromShelf, int index)
        {
            if (slot == null || entry == null)
                return;
            var icon = new GameObject("货物", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(slot, false);
            var rect = icon.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.12f, 0.12f);
            rect.anchorMax = new Vector2(0.88f, 0.88f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            GoodsCatalog.Paint(icon.GetComponent<Image>(), entry);
            var hover = icon.AddComponent<ShopItemHover>();
            hover.Bind(this, entry.Name, entry.Price);
            var drag = icon.AddComponent<ShopGoodsDrag>();
            drag.host = this;
            drag.fromShelf = fromShelf;
            drag.fromIndex = index;
        }

        void EnsureItemTip()
        {
            if (itemTip != null)
                return;
            var canvas = view != null ? view.GetComponentInParent<Canvas>() : FindObjectOfType<Canvas>();
            Transform parent = canvas != null ? canvas.transform : transform;
            var font = LoadFont();
            var panel = new GameObject("物品说明", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            var image = panel.GetComponent<Image>();
            image.color = Paper;
            image.raycastTarget = false;
            itemTip = panel.GetComponent<RectTransform>();
            itemTip.sizeDelta = new Vector2(180f, 72f);
            itemTip.pivot = new Vector2(0.5f, 0f);
            itemTipName = MakeTipLabel(itemTip, font, "名称", 22, Ink, TextAnchor.MiddleCenter);
            PlaceTipLabel(itemTipName.rectTransform, new Vector2(0f, 12f), new Vector2(160f, 32f));
            itemTipPrice = MakeTipLabel(itemTip, font, "售价", 20, Gold, TextAnchor.MiddleCenter);
            PlaceTipLabel(itemTipPrice.rectTransform, new Vector2(0f, -16f), new Vector2(160f, 28f));
            itemTip.gameObject.SetActive(false);
        }

        static Text MakeTipLabel(Transform parent, Font font, string objectName, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.fontStyle = FontStyle.Bold;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        static void PlaceTipLabel(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        void CreateHud()
        {
            var font = LoadFont();
            var canvasGo = new GameObject("店铺界面", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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

            var root = canvasGo.GetComponent<RectTransform>();
            var guideGo = new GameObject("参考图", typeof(RectTransform), typeof(Image));
            guideGo.transform.SetParent(root, false);
            var guide = guideGo.GetComponent<Image>();
            guide.color = GuideTint;
            guide.raycastTarget = false;
            if (guideSprite != null)
                guide.sprite = guideSprite;
            Stretch(guideGo.GetComponent<RectTransform>());

            var prefab = Resources.Load<GameObject>("Deal/ShopHud");
            var panel = prefab != null ? Instantiate(prefab) : ShopHudFactory.Create(font);
            panel.name = "ShopHud";
            panel.transform.SetParent(root, false);
            Stretch(panel.GetComponent<RectTransform>());
            var texts = panel.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
                texts[i].font = font;
            view = panel.GetComponent<ShopHudView>();
        }

        static void Wire(Button button, UnityAction action)
        {
            if (button == null || action == null)
                return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static Font LoadFont()
        {
            string[] prefer =
            {
                "Microsoft YaHei",
                "微软雅黑",
                "SimHei",
                "黑体",
            };
            var installed = Font.GetOSInstalledFontNames();
            for (int i = 0; i < prefer.Length; i++)
            {
                if (System.Array.Exists(installed, name => name == prefer[i]))
                    return Font.CreateDynamicFontFromOSFont(prefer[i], 32);
            }

            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
