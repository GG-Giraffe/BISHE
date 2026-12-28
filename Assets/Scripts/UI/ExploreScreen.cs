using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DealGame
{
    public class ExploreScreen : MonoBehaviour
    {
        static readonly Color InkBg = new Color(0.11f, 0.086f, 0.07f, 1f);
        static readonly Color Gold = new Color(0.80f, 0.64f, 0.36f, 1f);
        static readonly Color Ink = new Color(0.16f, 0.11f, 0.08f, 1f);
        static readonly Color Dead = new Color(0.12f, 0.12f, 0.12f, 1f);
        static readonly Color DeadText = new Color(0.35f, 0.35f, 0.35f, 1f);
        static readonly Color JobIdle = new Color(0.08f, 0.14f, 0.20f, 1f);
        static readonly Color JobPicked = new Color(0.80f, 0.64f, 0.36f, 1f);
        static readonly string[] PlaceholderNames = { "核桃对", "竹节手串", "旧玉佩" };
        static readonly int[] PlaceholderPrices = { 100, 500, 80 };
        static readonly Color[] PlaceholderColors =
        {
            new Color(0.55f, 0.34f, 0.18f, 1f),
            new Color(0.42f, 0.52f, 0.28f, 1f),
            new Color(0.62f, 0.74f, 0.58f, 1f),
        };

        public SceneFlow flow;
        public ExploreHudView view;
        public int day = 1;
        public string clock = "08:00";
        public int money = 500;
        public int action = 4;
        public int actionMax = 4;
        public int bag;
        public int bagMax = 10;
        public bool commissionHall;

        Font font;
        bool wired;
        ExploreMapMarker currentSpot;
        string selectedJob;
        GameObject craftNotice;
        Coroutine noticeRoutine;
        MarketShop market;
        bool showCrafts = true;
        int warehousePage;
        readonly RectTransform[] warehouseSlots = new RectTransform[8];

        void Awake()
        {
            Setup();
            if (Application.isPlaying)
                Wire();
        }

        public void RefreshStatus()
        {
            Fill();
            RefreshCountdowns();
            PresentCrafts();
            RefreshWarehouseIfOpen();
        }

        public void OpenSpot(ExploreMapMarker marker)
        {
            if (view == null || marker == null)
                return;
            if (marker.home || marker.title == "家")
            {
                HideDetail();
                if (flow != null)
                    flow.OpenShop();
                return;
            }

            if (marker.hall)
            {
                HideDetail();
                if (flow != null)
                    flow.OpenCommission();
                return;
            }

            if (marker.shop)
            {
                HideDetail();
                currentSpot = marker;
                EnsureMarket();
                if (market != null)
                    market.Open(marker.shopGrade);
                return;
            }

            if (market != null)
                market.Hide();
            currentSpot = marker;
            selectedJob = marker.scavenge || marker.commission ? null : FirstOpenJob(marker);
            if (view.detailTitle != null)
                view.detailTitle.text = marker.title;
            if (view.detailBody != null)
                view.detailBody.text = marker.summary;
            if (marker.commission)
                ShowCommission(marker);
            else
            {
                SetJobCaption(marker.scavenge ? "获得材料" : "委托工艺？");
                if (marker.scavenge)
                    ClearJobRows();
                else
                    RebuildJobs();
            }
            if (view.detailRoot != null)
                view.detailRoot.gameObject.SetActive(true);
            if (marker.commission || marker.scavenge)
                OpenMaterialBag();
            RefreshChooseButton();
        }

        void EnsureMarket()
        {
            if (market != null || view == null)
                return;
            var prefab = Resources.Load<GameObject>("Deal/MarketHud");
            var panel = prefab != null ? Instantiate(prefab) : MarketHudFactory.Create(UiFont());
            panel.name = "MarketHud";
            panel.transform.SetParent(view.transform, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            market = panel.GetComponent<MarketShop>();
            if (market == null)
                market = panel.AddComponent<MarketShop>();
            market.Bind(this, UiFont());
            panel.SetActive(false);
        }

        void OpenMaterialBag()
        {
            if (view == null || view.inventoryRoot == null)
                return;
            showCrafts = false;
            warehousePage = 0;
            view.inventoryRoot.gameObject.SetActive(true);
            RefreshWarehouse();
        }

        public void SelectJob(string job)
        {
            if (currentSpot == null || string.IsNullOrEmpty(job))
                return;
            if (RunState.SpotTaken(currentSpot.title))
                return;
            selectedJob = job;
            RebuildJobs();
            RefreshChooseButton();
        }

        void Setup()
        {
            if (flow == null)
                flow = GetComponent<SceneFlow>();
            if (flow == null)
                flow = gameObject.AddComponent<SceneFlow>();
            if (view == null)
                view = FindObjectOfType<ExploreHudView>();
            if (view == null)
                CreateHud();
            TintBackdrop();
            BindMarkers();
            Fill();
        }

        void CreateHud()
        {
            font = LoadFont();
            var canvas = FindObjectOfType<Canvas>();
            RectTransform root;
            if (canvas != null)
            {
                root = canvas.GetComponent<RectTransform>();
            }
            else
            {
                var canvasGo = new GameObject("探索界面", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvasGo.transform.SetParent(transform, false);
                canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                root = canvasGo.GetComponent<RectTransform>();
                var background = new GameObject("背景", typeof(RectTransform), typeof(Image));
                background.transform.SetParent(root, false);
                background.GetComponent<Image>().color = InkBg;
                background.GetComponent<Image>().raycastTarget = false;
                Stretch(background.GetComponent<RectTransform>());
            }

            if (FindObjectOfType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(transform, false);
            }

            var prefab = commissionHall ? null : Resources.Load<GameObject>("Deal/ExploreHud");
            var panel = commissionHall
                ? ExploreHudFactory.CreateCommissionHall(font)
                : prefab != null ? Instantiate(prefab) : ExploreHudFactory.Create(font);
            panel.name = "ExploreHud";
            panel.transform.SetParent(root, false);
            Stretch(panel.GetComponent<RectTransform>());
            var texts = panel.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
                texts[i].font = font;
            view = panel.GetComponent<ExploreHudView>();
        }

        void BindMarkers()
        {
            if (view == null)
                return;
            var markers = view.GetComponentsInChildren<ExploreMapMarker>(true);
            for (int i = 0; i < markers.Length; i++)
            {
                markers[i].host = this;
                EnsureCountdown(markers[i]);
            }

            RefreshCountdowns();
        }

        public Font UiFont()
        {
            if (font == null)
                font = LoadFont();
            return font;
        }

        public void PlaceHeldMaterial(MaterialPiece piece)
        {
            if (currentSpot == null || !currentSpot.commission)
            {
                if (view != null && view.detailBody != null)
                    view.detailBody.text = commissionHall ? "先点开一个委托人，再点材料放入。" : "先点开一个委托点，再点材料放入。";
                return;
            }

            DropMaterial(currentSpot, piece);
        }

        public void DropMaterial(ExploreMapMarker marker, MaterialPiece piece)
        {
            if (marker == null || !marker.commission)
                return;
            string reason;
            if (!RunState.TryLoadMaterial(marker.title, marker.materialName, piece, out reason))
            {
                OpenSpot(marker);
                if (view != null && view.detailBody != null && !string.IsNullOrEmpty(reason))
                    view.detailBody.text = reason;
                return;
            }

            OpenSpot(marker);
            RefreshWarehouseIfOpen();
            RefreshCountdowns();
            PresentCrafts();
            Fill();
        }

        public void ReturnMaterial(string point, MaterialPiece piece)
        {
            if (!RunState.TryReturnMaterial(point, piece))
                return;
            if (currentSpot != null && currentSpot.title == point)
                ShowCommission(currentSpot);
            RefreshWarehouseIfOpen();
            RefreshChooseButton();
        }

        void Fill()
        {
            if (view == null)
                return;
            var camera = Camera.main;
            if (camera != null)
                camera.backgroundColor = InkBg;
            if (Application.isPlaying && RunState.Session)
            {
                Apply(RunState.Day, RunState.Clock, RunState.Money, RunState.Action, RunState.ActionMax, RunState.Bag, RunState.BagMax);
                DaySettlement.PresentIfNeeded(view != null ? view.transform : null);
                return;
            }

            Apply(day, clock, money, action, actionMax, bag, bagMax);
        }

        void Apply(int showDay, string showClock, int showMoney, int showAction, int showActionMax, int showBag, int showBagMax)
        {
            if (view.dayText != null)
                view.dayText.text = "DAY " + showDay;
            if (view.timeText != null)
                view.timeText.text = string.IsNullOrEmpty(showClock) ? string.Empty : showClock;
            if (view.moneyText != null)
                view.moneyText.text = showMoney.ToString();
            SetFill(view.actionFill, showAction, showActionMax);
            if (view.actionText != null)
                view.actionText.text = showAction.ToString();
            SetFill(view.bagFill, showBag, showBagMax);
            if (view.bagText != null)
                view.bagText.text = showBag + "/" + (showBagMax < 1 ? 1 : showBagMax);
            PaintActions(showAction);
            RefreshChooseButton();
        }

        void Wire()
        {
            if (wired || view == null)
                return;
            wired = true;
            font = LoadFont();
            var texts = view.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
                texts[i].font = font;
            RunState.Ensure(day, clock, money, action, actionMax, bag, bagMax);
            RunState.SeedGoods(PlaceholderNames, PlaceholderPrices, PlaceholderColors);
            Fill();
            if (flow != null)
            {
                if (commissionHall)
                    WireButton(view.closeButton, flow.OpenExplore);
                else
                    WireButton(view.closeButton, flow.OpenShop);
            }
            WireButton(view.closeDetailButton, HideDetail);
            WireButton(view.chooseButton, TakeJob);
            WireButton(view.warehouseButton, ToggleWarehouse);
            WireButton(view.inventorySwitchButton, SwitchWarehouseKind);
            var closeWarehouse = view.inventoryCloseButton;
            if (closeWarehouse == null && view.inventoryRoot != null)
            {
                var named = view.inventoryRoot.Find("关闭仓库");
                if (named != null)
                    closeWarehouse = named.GetComponent<Button>();
            }
            WireButton(closeWarehouse, CloseWarehouse);
            WireButton(view.inventoryPrevButton, () => TurnWarehousePage(-1));
            WireButton(view.inventoryNextButton, () => TurnWarehousePage(1));
            if (view.inventoryRoot != null)
                view.inventoryRoot.gameObject.SetActive(false);
            TintBackdrop();
            RefreshChooseButton();
            HideDetail();
        }

        void TintBackdrop()
        {
            Transform canvas = FindExploreCanvas();
            if (canvas == null)
                return;

            Image backdrop = FindNamedImage(canvas, "背景");
            if (backdrop != null && backdrop.transform.parent == canvas)
                backdrop.gameObject.SetActive(false);

            var camera = Camera.main;
            if (camera != null)
                camera.backgroundColor = new Color(0f, 0f, 0f, 0f);

            Image guide = FindNamedImage(canvas, "参考图");
            if (guide == null && view != null && view.mapRoot != null)
                guide = FindNamedImage(view.mapRoot, "参考图");
            if (guide != null)
                guide.gameObject.SetActive(false);
        }

        Transform FindExploreCanvas()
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
                if (canvases[i] != null && canvases[i].gameObject.name == "探索界面")
                    return canvases[i].transform;
            }

            return null;
        }

        static Image FindNamedImage(Transform parent, string objectName)
        {
            if (parent == null)
                return null;
            var found = parent.Find(objectName);
            return found != null ? found.GetComponent<Image>() : null;
        }

        void CloseWarehouse()
        {
            if (view != null && view.inventoryRoot != null)
                view.inventoryRoot.gameObject.SetActive(false);
        }

        void ToggleWarehouse()
        {
            if (view == null || view.inventoryRoot == null)
                return;
            bool show = !view.inventoryRoot.gameObject.activeSelf;
            view.inventoryRoot.gameObject.SetActive(show);
            if (show)
                RefreshWarehouse();
        }

        void SwitchWarehouseKind()
        {
            showCrafts = !showCrafts;
            warehousePage = 0;
            RefreshWarehouse();
        }

        void TurnWarehousePage(int delta)
        {
            int pages = WarehousePageCount();
            int next = warehousePage + delta;
            if (next < 0 || next >= pages)
                return;
            warehousePage = next;
            RefreshWarehouse();
        }

        int WarehousePageCount()
        {
            const int pageSize = 8;
            if (showCrafts)
                return RunState.WarehouseCapacity / pageSize;
            int count = RunState.Materials.Count;
            return Mathf.Max(1, (count + pageSize - 1) / pageSize);
        }

        void RefreshWarehouse()
        {
            if (view == null || view.inventoryRoot == null)
                return;
            RunState.FlushCrafts();
            PresentCrafts();
            EnsureWarehouseSlots();
            if (font == null)
                font = LoadFont();
            if (view.inventoryTitle != null)
                view.inventoryTitle.text = showCrafts ? "工艺品" : "材料";
            if (view.inventorySwitchButton != null)
            {
                var switchLabel = view.inventorySwitchButton.GetComponentInChildren<Text>(true);
                if (switchLabel != null)
                    switchLabel.text = showCrafts ? "材料" : "工艺品";
            }

            const int pageSize = 8;
            int pages = WarehousePageCount();
            if (warehousePage >= pages)
                warehousePage = pages - 1;
            if (warehousePage < 0)
                warehousePage = 0;
            int start = warehousePage * pageSize;
            for (int i = 0; i < pageSize; i++)
            {
                var slot = warehouseSlots[i];
                if (slot == null)
                    continue;
                ClearSlot(slot);
                int index = start + i;
                if (showCrafts)
                {
                    if (index < RunState.WarehouseItems.Length && RunState.WarehouseItems[index] != null)
                        PlaceCraft(slot, RunState.WarehouseItems[index]);
                }
                else if (index < RunState.Materials.Count && RunState.Materials[index] != null)
                {
                    PlaceMaterial(slot, RunState.Materials[index]);
                }
            }

            if (view.inventoryCountText != null)
            {
                if (showCrafts)
                {
                    int filled = 0;
                    for (int i = 0; i < RunState.WarehouseItems.Length; i++)
                    {
                        if (RunState.WarehouseItems[i] != null)
                            filled++;
                    }

                    view.inventoryCountText.text = filled + "/" + RunState.WarehouseCapacity;
                }
                else
                {
                    view.inventoryCountText.text = RunState.Materials.Count.ToString();
                }
            }

            if (view.inventoryPrevButton != null)
                view.inventoryPrevButton.interactable = warehousePage > 0;
            if (view.inventoryNextButton != null)
                view.inventoryNextButton.interactable = warehousePage < pages - 1;
        }

        void EnsureWarehouseSlots()
        {
            if (view == null || view.inventoryRoot == null)
                return;
            for (int i = 0; i < warehouseSlots.Length; i++)
            {
                if (warehouseSlots[i] != null)
                    continue;
                var found = view.inventoryRoot.Find("物品格" + (i + 1)) as RectTransform;
                warehouseSlots[i] = found;
            }
        }

        static void ClearSlot(RectTransform slot)
        {
            for (int i = slot.childCount - 1; i >= 0; i--)
            {
                if (slot.GetChild(i).name == "货物")
                    DestroyImmediate(slot.GetChild(i).gameObject);
            }
        }

        void PlaceCraft(RectTransform slot, GoodsItem entry)
        {
            var icon = new GameObject("货物", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(slot, false);
            var rect = icon.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.12f, 0.28f);
            rect.anchorMax = new Vector2(0.88f, 0.88f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var craftImage = icon.GetComponent<Image>();
            GoodsCatalog.Paint(craftImage, entry);
            craftImage.raycastTarget = false;
            var name = SlotLabel(icon.transform, entry.Name, 16, Ink, TextAnchor.MiddleLeft);
            var nameRect = name.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0f);
            nameRect.anchorMax = new Vector2(0f, 0f);
            nameRect.pivot = new Vector2(0f, 1f);
            nameRect.anchoredPosition = new Vector2(0f, -2f);
            nameRect.sizeDelta = new Vector2(entry.Grade >= 0 ? 62f : 88f, 22f);
            if (entry.Grade >= 0)
            {
                var grade = SlotLabel(icon.transform, ExploreHudFactory.GradeName(entry.Grade), 12, ExploreHudFactory.GradeColor(entry.Grade), TextAnchor.MiddleLeft);
                var gradeRect = grade.rectTransform;
                gradeRect.anchorMin = new Vector2(0f, 0f);
                gradeRect.anchorMax = new Vector2(0f, 0f);
                gradeRect.pivot = new Vector2(0f, 1f);
                gradeRect.anchoredPosition = new Vector2(64f, -4f);
                gradeRect.sizeDelta = new Vector2(24f, 18f);
            }
        }

        void PlaceMaterial(RectTransform slot, MaterialPiece piece)
        {
            var row = new GameObject("货物", typeof(RectTransform), typeof(Image));
            row.transform.SetParent(slot, false);
            var hit = row.GetComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0.01f);
            hit.raycastTarget = true;
            var click = row.AddComponent<ExploreMaterialClick>();
            click.host = this;
            click.piece = piece;
            var rect = row.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(4f, 6f);
            rect.offsetMax = new Vector2(-4f, -6f);
            var name = SlotLabel(row.transform, piece.Name, 20, Ink, TextAnchor.MiddleCenter);
            var nameRect = name.rectTransform;
            nameRect.anchorMin = new Vector2(0.5f, 0.5f);
            nameRect.anchorMax = new Vector2(0.5f, 0.5f);
            nameRect.pivot = new Vector2(0.5f, 0.5f);
            nameRect.anchoredPosition = new Vector2(0f, 14f);
            nameRect.sizeDelta = new Vector2(92f, 28f);
            var grade = SlotLabel(row.transform, ExploreHudFactory.GradeName(piece.Grade), 14, ExploreHudFactory.GradeColor(piece.Grade), TextAnchor.MiddleCenter);
            var gradeRect = grade.rectTransform;
            gradeRect.anchorMin = new Vector2(0.5f, 0.5f);
            gradeRect.anchorMax = new Vector2(0.5f, 0.5f);
            gradeRect.pivot = new Vector2(0.5f, 0.5f);
            gradeRect.anchoredPosition = new Vector2(0f, -16f);
            gradeRect.sizeDelta = new Vector2(48f, 24f);
        }

        Text SlotLabel(Transform parent, string value, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject("文本", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font != null ? font : LoadFont();
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = anchor;
            text.color = color;
            text.text = value;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        void TakeJob()
        {
            if (currentSpot == null)
                return;
            if (currentSpot.scavenge)
            {
                TakeScavenge();
                return;
            }

            if (currentSpot.commission)
            {
                TakeCommission();
                return;
            }

            string job = selectedJob;
            if (string.IsNullOrEmpty(job) || RunState.SpotTaken(currentSpot.title))
                job = FirstOpenJob(currentSpot);
            if (string.IsNullOrEmpty(job) || !RunState.TryTakeJob(currentSpot.title, job))
            {
                RefreshChooseButton();
                return;
            }

            selectedJob = FirstOpenJob(currentSpot);
            RebuildJobs();
            Fill();
        }

        string FirstOpenJob(ExploreMapMarker marker)
        {
            if (marker == null || marker.jobs == null || RunState.SpotTaken(marker.title))
                return null;
            for (int i = 0; i < marker.jobs.Length; i++)
            {
                string job = marker.jobs[i];
                if (!string.IsNullOrEmpty(job))
                    return job;
            }

            return null;
        }

        void TakeScavenge()
        {
            if (currentSpot == null || !RunState.TrySpendAction(1))
            {
                RefreshChooseButton();
                return;
            }

            var found = RunState.GatherMaterials(currentSpot.materialName);
            if (view.detailBody != null)
                view.detailBody.text = "本次获得 " + found.Count + " 个" + currentSpot.materialName + "。";
            ShowMaterials(found);
            Fill();
            RefreshCountdowns();
            PresentCrafts();
            RefreshWarehouseIfOpen();
        }

        void TakeCommission()
        {
            if (currentSpot == null || !currentSpot.commission)
                return;
            var work = RunState.CommissionFor(currentSpot.title);
            if (work.Countdown > 0)
                return;
            if (!RunState.TryBeginCommission(currentSpot.title, currentSpot.craftName))
            {
                RefreshChooseButton();
                ShowCommission(currentSpot);
                return;
            }

            ShowCommission(currentSpot);
            Fill();
            RefreshCountdowns();
            PresentCrafts();
            RefreshWarehouseIfOpen();
        }

        void ShowCommission(ExploreMapMarker marker)
        {
            if (marker == null)
                return;
            var work = RunState.CommissionFor(marker.title);
            SetJobCaption(work.Countdown > 0 ? "制作中" : "已放入 " + work.Loaded.Count + "/3");
            if (view.detailBody != null)
            {
                if (work.Pending != null)
                    view.detailBody.text = "仓库已满，" + work.Pending.Name + "还没放进去。";
                else if (work.Countdown > 0)
                    view.detailBody.text = "剩余工作时间" + work.Countdown + "（消耗1行动点倒计时-1）";
                else
                    view.detailBody.text = "点击仓库里的" + marker.materialName + "放入。消耗3个同等级材料可开始委托。点击材料可取回。";
            }

            ClearJobRows();
            if (font == null)
                font = LoadFont();
            if (work.Countdown <= 0)
            {
                for (int i = 0; i < work.Loaded.Count; i++)
                {
                    var piece = work.Loaded[i];
                    if (piece == null || view.jobRow == null)
                        continue;
                    var row = ExploreHudFactory.MakeMaterialRow(view.jobRow, font, piece.Name, piece.Grade);
                    var click = row.gameObject.AddComponent<ExploreStagedClick>();
                    click.host = this;
                    click.point = marker.title;
                    click.piece = piece;
                }
            }
        }

        void EnsureCountdown(ExploreMapMarker marker)
        {
            if (marker == null || !marker.commission || marker.transform.Find("倒计时") != null)
                return;
            if (font == null)
                font = LoadFont();
            var go = new GameObject("倒计时", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(marker.transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 6f);
            rect.sizeDelta = new Vector2(80f, 36f);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = 28;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Gold;
            text.raycastTarget = false;
            go.SetActive(false);
        }

        void RefreshCountdowns()
        {
            if (view == null)
                return;
            var markers = view.GetComponentsInChildren<ExploreMapMarker>(true);
            for (int i = 0; i < markers.Length; i++)
            {
                var marker = markers[i];
                if (marker == null || !marker.commission)
                    continue;
                EnsureCountdown(marker);
                var label = marker.transform.Find("倒计时");
                if (label == null)
                    continue;
                var work = RunState.CommissionFor(marker.title);
                bool show = work.Countdown > 0;
                label.gameObject.SetActive(show);
                if (!show)
                    continue;
                var text = label.GetComponent<Text>();
                if (text != null)
                    text.text = work.Countdown.ToString();
            }
        }

        void PresentCrafts()
        {
            RunState.FlushCrafts();
            if (RunState.FreshCrafts.Count == 0)
                return;
            var lines = new List<GoodsItem>(RunState.FreshCrafts);
            RunState.FreshCrafts.Clear();
            ShowCraftNotice(lines);
        }

        void ShowCraftNotice(List<GoodsItem> items)
        {
            if (view == null || items == null || items.Count == 0)
                return;
            if (craftNotice != null)
                Destroy(craftNotice);
            if (font == null)
                font = LoadFont();
            var panel = new GameObject("获得工艺品", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(view.transform, false);
            panel.transform.SetAsLastSibling();
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 2f / 3f);
            rect.anchorMax = new Vector2(0.5f, 2f / 3f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(460f, 56f + items.Count * 36f);
            panel.GetComponent<Image>().color = new Color(0.45f, 0.45f, 0.45f, 0.72f);
            panel.GetComponent<Image>().raycastTarget = false;
            var column = panel.AddComponent<VerticalLayoutGroup>();
            column.childAlignment = TextAnchor.MiddleCenter;
            column.spacing = 2f;
            column.padding = new RectOffset(12, 12, 8, 8);
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var row = new GameObject("一行", typeof(RectTransform));
                row.transform.SetParent(panel.transform, false);
                var line = row.AddComponent<HorizontalLayoutGroup>();
                line.childAlignment = TextAnchor.MiddleCenter;
                line.spacing = 8f;
                line.childControlWidth = false;
                line.childControlHeight = true;
                line.childForceExpandWidth = false;
                var name = SlotLabel(row.transform, "获得" + item.Name, 26, Ink, TextAnchor.MiddleCenter);
                var nameSize = name.gameObject.AddComponent<LayoutElement>();
                nameSize.preferredWidth = 220f;
                nameSize.preferredHeight = 36f;
                var grade = SlotLabel(row.transform, ExploreHudFactory.GradeName(item.Grade), 16, ExploreHudFactory.GradeColor(item.Grade), TextAnchor.MiddleCenter);
                var gradeSize = grade.gameObject.AddComponent<LayoutElement>();
                gradeSize.preferredWidth = 36f;
                gradeSize.preferredHeight = 28f;
            }

            craftNotice = panel;
            if (noticeRoutine != null)
                StopCoroutine(noticeRoutine);
            noticeRoutine = StartCoroutine(HideCraftNotice());
        }

        System.Collections.IEnumerator HideCraftNotice()
        {
            yield return new WaitForSeconds(3f);
            if (craftNotice != null)
                Destroy(craftNotice);
            craftNotice = null;
            noticeRoutine = null;
        }

        void RefreshWarehouseIfOpen()
        {
            if (view != null && view.inventoryRoot != null && view.inventoryRoot.gameObject.activeSelf)
                RefreshWarehouse();
        }

        void ShowMaterials(List<MaterialPiece> found)
        {
            ClearJobRows();
            if (font == null)
                font = LoadFont();
            if (found == null || view == null || view.jobRow == null)
                return;
            for (int i = 0; i < found.Count; i++)
            {
                var piece = found[i];
                if (piece == null)
                    continue;
                ExploreHudFactory.MakeMaterialRow(view.jobRow, font, piece.Name, piece.Grade);
            }
        }

        void ClearJobRows()
        {
            if (view == null || view.jobRow == null)
                return;
            for (int i = view.jobRow.childCount - 1; i >= 0; i--)
                DestroyImmediate(view.jobRow.GetChild(i).gameObject);
        }

        void SetJobCaption(string text)
        {
            if (view == null || view.detailRoot == null)
                return;
            var caption = view.detailRoot.Find("委托列表/委托标题");
            if (caption == null)
                return;
            var label = caption.GetComponent<Text>();
            if (label != null)
                label.text = text;
        }

        bool CanTakeHere()
        {
            if (currentSpot != null && currentSpot.scavenge)
                return RunState.Action > 0;
            if (currentSpot != null && currentSpot.commission)
            {
                var work = RunState.CommissionFor(currentSpot.title);
                if (work.Countdown > 0)
                    return false;
                return work.Loaded.Count >= 3 && RunState.Action > 0;
            }

            return RunState.Action > 0 && FirstOpenJob(currentSpot) != null;
        }

        void RefreshChooseButton()
        {
            if (view == null || view.chooseButton == null)
                return;
            bool working = currentSpot != null && currentSpot.commission && RunState.CommissionFor(currentSpot.title).Countdown > 0;
            view.chooseButton.gameObject.SetActive(!working);
            bool can = CanTakeHere();
            view.chooseButton.interactable = can;
            var block = view.chooseButton.colors;
            block.normalColor = Color.white;
            block.disabledColor = Dead;
            block.fadeDuration = 0f;
            view.chooseButton.colors = block;
            var image = view.chooseButton.targetGraphic as Graphic;
            if (image != null)
                image.color = can ? Gold : Dead;
            var label = view.chooseButton.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                if (currentSpot != null && currentSpot.scavenge)
                    label.text = "拾荒";
                else if (currentSpot != null && currentSpot.commission)
                {
                    var work = RunState.CommissionFor(currentSpot.title);
                    label.text = "确定委托";
                }
                else
                    label.text = "选择委托";
                label.color = can ? Ink : DeadText;
            }
        }

        void HideDetail()
        {
            currentSpot = null;
            selectedJob = null;
            if (view != null && view.detailRoot != null)
                view.detailRoot.gameObject.SetActive(false);
        }

        void RebuildJobs()
        {
            if (view == null || view.jobRow == null)
                return;
            for (int i = view.jobRow.childCount - 1; i >= 0; i--)
                DestroyImmediate(view.jobRow.GetChild(i).gameObject);

            if (font == null)
                font = LoadFont();
            if (currentSpot == null || currentSpot.jobs == null)
                return;
            for (int i = 0; i < currentSpot.jobs.Length; i++)
            {
                string job = currentSpot.jobs[i];
                var row = ExploreHudFactory.MakeJob(view.jobRow, font, job, i);
                var click = row.gameObject.AddComponent<ExploreJobClick>();
                click.host = this;
                click.job = job;
                bool taken = RunState.SpotTaken(currentSpot.title);
                bool picked = !taken && job == selectedJob;
                PaintJob(row, taken, picked);
            }
        }

        static void PaintJob(RectTransform row, bool taken, bool picked)
        {
            if (row == null)
                return;
            var image = row.GetComponent<Image>();
            if (image != null)
                image.color = taken ? Dead : (picked ? JobPicked : JobIdle);
            var texts = row.GetComponentsInChildren<Text>(true);
            Color textColor = taken ? DeadText : (picked ? Ink : Color.white);
            for (int i = 0; i < texts.Length; i++)
                texts[i].color = textColor;
        }

        void PaintActions(int action)
        {
            if (view == null)
                return;
            ActionMarks.Apply(view.actionSlots, action, ref view.actionFull, ref view.actionEmpty);
        }

        static void SetFill(RectTransform fill, int current, int max)
        {
            if (fill == null)
                return;
            float amount = max <= 0 ? 0f : Mathf.Clamp01(current / (float)max);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(amount, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
        }

        static void WireButton(Button button, UnityAction action)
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
            string[] prefer = { "Microsoft YaHei", "微软雅黑", "SimHei", "黑体" };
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
