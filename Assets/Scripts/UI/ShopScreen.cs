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
        static readonly Color InkBg = new Color(0.11f, 0.086f, 0.07f, 1f);

        public SceneFlow flow;
        public ShopHudView view;

        [Tooltip("左上角显示的日期。")]
        public int day = 1;

        [Tooltip("左上角显示的时间。")]
        public string clock = "08:00";

        [Tooltip("左上角显示的金钱。")]
        public int money;

        bool wired;

        void Awake()
        {
            if (flow == null)
                flow = GetComponent<SceneFlow>();
            if (flow == null)
                flow = gameObject.AddComponent<SceneFlow>();
            var camera = Camera.main;
            if (camera != null)
                camera.backgroundColor = InkBg;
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
            if (view.dayText != null)
                view.dayText.text = day.ToString();
            if (view.timeText != null)
                view.timeText.text = string.IsNullOrEmpty(clock) ? string.Empty : clock;
            if (view.moneyText != null)
                view.moneyText.text = money.ToString();
            Wire(view.businessButton, flow.StartBusiness);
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
            var background = new GameObject("背景", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(root, false);
            background.GetComponent<Image>().color = InkBg;
            background.GetComponent<Image>().raycastTarget = false;
            Stretch(background.GetComponent<RectTransform>());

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
