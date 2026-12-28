using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DealGame.EditorTools
{
    public static class BattleHudPrefabMenu
    {
        const string Path = "Assets/Resources/Deal/BattleHud.prefab";
        const string ShopPath = "Assets/Resources/Deal/ShopHud.prefab";
        const string ExplorePath = "Assets/Resources/Deal/ExploreHud.prefab";
        const string ExploreScenePath = "Assets/Scenes/Explore.unity";
        const string ShopScenePath = "Assets/Scenes/Shop.unity";
        const string ShopStampPath = "Assets/Resources/Deal/ShopHud.stamp.txt";
        const string ShopStamp = "image-slots-v1";
        const string ExploreStampPath = "Assets/Resources/Deal/ExploreHud.stamp.txt";
        const string ExploreStamp = "status-image-slots-v1";

        [MenuItem("文玩交易/打开店铺")]
        public static void OpenShop()
        {
            OpenScene("Assets/Scenes/Shop.unity", "没有找到店铺场景。");
        }

        [MenuItem("文玩交易/打开探索")]
        public static void OpenExplore()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ExploreScenePath) == null)
                CreateExploreScene();
            OpenScene(ExploreScenePath, "没有找到探索场景。");
        }

        [MenuItem("文玩交易/选中店铺界面预制体")]
        public static void PingShopHud()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShopPath);
            if (prefab == null)
            {
                CreateShop();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShopPath);
            }

            if (prefab == null)
            {
                EditorUtility.DisplayDialog("文玩交易", "没有找到店铺界面。", "好");
                return;
            }

            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            AssetDatabase.OpenAsset(prefab);
        }

        [MenuItem("文玩交易/选中探索界面预制体")]
        public static void PingExploreHud()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExplorePath);
            if (prefab == null)
            {
                CreateExplore();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExplorePath);
            }

            if (prefab == null)
            {
                EditorUtility.DisplayDialog("文玩交易", "没有找到探索界面。", "好");
                return;
            }

            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            AssetDatabase.OpenAsset(prefab);
        }

        [MenuItem("文玩交易/打开交易关卡")]
        public static void OpenDeal()
        {
            OpenScene("Assets/Scenes/SampleScene.unity", "没有找到交易场景。");
        }

        [MenuItem("文玩交易/打开教学关卡")]
        public static void OpenTutorial()
        {
            OpenScene("Assets/Scenes/Tutorial.unity", "没有找到教学场景。");
        }

        [MenuItem("文玩交易/选中牌局界面预制体")]
        public static void PingBattleHud()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            if (prefab == null)
            {
                Create();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            }

            if (prefab == null)
            {
                EditorUtility.DisplayDialog("文玩交易", "没有找到牌局界面。", "好");
                return;
            }

            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            AssetDatabase.OpenAsset(prefab);
        }

        static void OpenScene(string scene, string missing)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scene) == null)
            {
                EditorUtility.DisplayDialog("文玩交易", missing, "好");
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(scene);
        }

        [MenuItem("文玩交易/生成牌局界面预制体")]
        public static void CreateFromMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Path) != null)
            {
                if (!EditorUtility.DisplayDialog("文玩交易", "已经有牌局界面。重新生成会覆盖你拖过的位置。", "覆盖", "取消"))
                    return;
            }

            Create();
            EditorUtility.DisplayDialog("文玩交易", "已生成 Assets/Resources/Deal/BattleHud。在 Project 里双击它，用矩形工具（快捷键 T）拖动各组件。保存预制体后，下次 Play 会用新位置。", "好");
        }

        [InitializeOnLoadMethod]
        static void EnsureExists()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                    return;
                if (AssetDatabase.LoadAssetAtPath<GameObject>(Path) == null)
                    Create();
                if (AssetDatabase.LoadAssetAtPath<GameObject>(ShopPath) == null || ReadStamp(ShopStampPath) != ShopStamp)
                {
                    CreateShop();
                    ReplaceShopHudInScene();
                    WriteStamp(ShopStampPath, ShopStamp);
                }
                try
                {
                    if (ReadExploreStamp() != ExploreStamp)
                    {
                        CreateExplore();
                        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ExploreScenePath) == null)
                            CreateExploreScene();
                        else
                            ReplaceExploreHudInScene();
                        WriteExploreStamp(ExploreStamp);
                    }
                    else if (AssetDatabase.LoadAssetAtPath<GameObject>(ExplorePath) == null)
                    {
                        CreateExplore();
                        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ExploreScenePath) == null)
                            CreateExploreScene();
                        else if (!SceneFileHasHud())
                            EnsureExploreHudInScene();
                    }
                    else if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ExploreScenePath) == null)
                    {
                        CreateExploreScene();
                    }
                    else if (!SceneFileHasHud())
                    {
                        EnsureExploreHudInScene();
                    }

                    EnsureExploreInBuild();
                }
                catch (System.Exception exception)
                {
                    Debug.LogWarning("生成探索界面时出错：" + exception.Message);
                }
            };
        }

        [MenuItem("文玩交易/生成店铺界面预制体")]
        public static void CreateShopFromMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ShopPath) != null)
            {
                if (!EditorUtility.DisplayDialog("文玩交易", "已经有店铺界面。重新生成会覆盖你拖过的位置。", "覆盖", "取消"))
                    return;
            }

            CreateShop();
            EditorUtility.DisplayDialog("文玩交易", "已生成 Assets/Resources/Deal/ShopHud。在 Project 里双击它，用矩形工具（快捷键 T）拖动各组件。保存预制体后，下次 Play 会用新位置。", "好");
        }

        [MenuItem("文玩交易/生成探索界面预制体")]
        public static void CreateExploreFromMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ExplorePath) != null)
            {
                if (!EditorUtility.DisplayDialog("文玩交易", "已经有探索界面。重新生成会覆盖你拖过的位置。", "覆盖", "取消"))
                    return;
            }

            CreateExplore();
            ReplaceExploreHudInScene();
            WriteExploreStamp(ExploreStamp);
            EditorUtility.DisplayDialog("文玩交易", "已生成 Assets/Resources/Deal/ExploreHud。在 Project 里双击它，用矩形工具（快捷键 T）拖动各组件。保存预制体后，下次 Play 会用新位置。", "好");
        }

        [MenuItem("文玩交易/生成探索场景")]
        public static void CreateExploreSceneFromMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ExploreScenePath) != null)
            {
                EnsureExploreHudInScene();
                EditorUtility.DisplayDialog("文玩交易", "探索场景已在 Assets/Scenes/Explore。", "好");
                return;
            }

            CreateExploreScene();
            EditorUtility.DisplayDialog("文玩交易", "已生成 Assets/Scenes/Explore。菜单「文玩交易/打开探索」可直接打开。", "好");
        }

        public static void CreateShop()
        {
            EnsureFolder();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var hud = ShopHudFactory.Create(font);
            PrefabUtility.SaveAsPrefabAsset(hud, ShopPath);
            Object.DestroyImmediate(hud);
            AssetDatabase.SaveAssets();
        }

        public static void CreateExplore()
        {
            EnsureFolder();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var hud = ExploreHudFactory.Create(font);
            PrefabUtility.SaveAsPrefabAsset(hud, ExplorePath);
            Object.DestroyImmediate(hud);
            AssetDatabase.SaveAssets();
        }

        public static void CreateExploreScene()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ExplorePath) == null)
                CreateExplore();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            BuildExploreContent(scene);
            EditorSceneManager.SaveScene(scene, ExploreScenePath);
            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.Refresh();
            EnsureExploreInBuild();
        }

        static string ReadExploreStamp()
        {
            return ReadStamp(ExploreStampPath);
        }

        static void WriteExploreStamp(string stamp)
        {
            WriteStamp(ExploreStampPath, stamp);
        }

        static string ReadStamp(string path)
        {
            if (!System.IO.File.Exists(path))
                return string.Empty;
            return System.IO.File.ReadAllText(path).Trim();
        }

        static void WriteStamp(string path, string stamp)
        {
            EnsureFolder();
            System.IO.File.WriteAllText(path, stamp);
            AssetDatabase.Refresh();
        }

        static void ReplaceShopHudInScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ShopScenePath) == null)
                return;
            var active = EditorSceneManager.GetActiveScene();
            bool openedAdditive = false;
            Scene scene = active;
            if (active.path != ShopScenePath)
            {
                scene = EditorSceneManager.OpenScene(ShopScenePath, OpenSceneMode.Additive);
                openedAdditive = true;
            }

            try
            {
                Canvas canvas = null;
                ShopScreen screen = null;
                var roots = scene.GetRootGameObjects();
                var old = new List<GameObject>();
                for (int i = 0; i < roots.Length; i++)
                {
                    if (canvas == null)
                        canvas = roots[i].GetComponentInChildren<Canvas>(true);
                    if (screen == null)
                        screen = roots[i].GetComponentInChildren<ShopScreen>(true);
                    var views = roots[i].GetComponentsInChildren<ShopHudView>(true);
                    for (int v = 0; v < views.Length; v++)
                        old.Add(views[v].gameObject);
                }

                for (int i = 0; i < old.Count; i++)
                    Object.DestroyImmediate(old[i]);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShopPath);
                if (canvas == null || prefab == null)
                    return;
                var hud = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                hud.name = "ShopHud";
                hud.transform.SetParent(canvas.transform, false);
                var rect = hud.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                if (screen != null)
                    screen.view = hud.GetComponent<ShopHudView>();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (openedAdditive && scene.IsValid())
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        static void ReplaceExploreHudInScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ExploreScenePath) == null)
                return;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ExplorePath) == null)
                CreateExplore();

            var active = EditorSceneManager.GetActiveScene();
            bool openedAdditive = false;
            Scene scene = active;
            if (active.path != ExploreScenePath)
            {
                scene = EditorSceneManager.OpenScene(ExploreScenePath, OpenSceneMode.Additive);
                openedAdditive = true;
            }

            try
            {
                RemoveExploreHuds(scene);
                PlaceExploreHud(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (openedAdditive && scene.IsValid())
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        static void RemoveExploreHuds(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            var doomed = new List<GameObject>();
            for (int i = 0; i < roots.Length; i++)
            {
                var views = roots[i].GetComponentsInChildren<ExploreHudView>(true);
                for (int j = 0; j < views.Length; j++)
                {
                    if (views[j] != null)
                        doomed.Add(views[j].gameObject);
                }
            }

            for (int i = 0; i < doomed.Count; i++)
            {
                if (doomed[i] != null)
                    Object.DestroyImmediate(doomed[i]);
            }
        }

        static bool SceneFileHasHud()
        {
            if (!System.IO.File.Exists(ExploreScenePath))
                return false;
            var text = System.IO.File.ReadAllText(ExploreScenePath);
            return text.Contains("ExploreHud");
        }

        static void EnsureExploreHudInScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ExploreScenePath) == null)
                return;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ExplorePath) == null)
                CreateExplore();

            var active = EditorSceneManager.GetActiveScene();
            bool openedAdditive = false;
            Scene scene = active;
            if (active.path != ExploreScenePath)
            {
                scene = EditorSceneManager.OpenScene(ExploreScenePath, OpenSceneMode.Additive);
                openedAdditive = true;
            }

            try
            {
                if (HasExploreHud(scene))
                    return;
                PlaceExploreHud(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (openedAdditive && scene.IsValid())
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        static bool HasExploreHud(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].GetComponentInChildren<ExploreHudView>(true) != null)
                    return true;
            }

            return false;
        }

        static void BuildExploreContent(Scene scene)
        {
            var ink = new Color(0.11f, 0.086f, 0.07f, 1f);
            var cameraGo = new GameObject("Main Camera");
            SceneManager.MoveGameObjectToScene(cameraGo, scene);
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = ink;
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.depth = -1f;
            cameraGo.AddComponent<AudioListener>();

            var host = new GameObject("探索");
            SceneManager.MoveGameObjectToScene(host, scene);
            var flow = host.AddComponent<SceneFlow>();
            var screen = host.AddComponent<ExploreScreen>();
            screen.flow = flow;

            var canvasGo = new GameObject("探索界面", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(canvasGo, scene);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var background = new GameObject("背景", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(canvasGo.transform, false);
            var backgroundImage = background.GetComponent<Image>();
            backgroundImage.color = ink;
            backgroundImage.raycastTarget = false;
            var backgroundRect = background.GetComponent<RectTransform>();
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;

            var events = new GameObject("EventSystem");
            SceneManager.MoveGameObjectToScene(events, scene);
            events.AddComponent<EventSystem>();
            events.AddComponent<StandaloneInputModule>();

            screen.view = PlaceExploreHud(scene);
        }

        static ExploreHudView PlaceExploreHud(Scene scene)
        {
            Canvas canvas = null;
            ExploreScreen screen = null;
            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (canvas == null)
                    canvas = roots[i].GetComponentInChildren<Canvas>(true);
                if (screen == null)
                    screen = roots[i].GetComponentInChildren<ExploreScreen>(true);
            }

            if (canvas == null)
                return null;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExplorePath);
            if (prefab == null)
                return null;
            var hud = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            hud.name = "ExploreHud";
            hud.transform.SetParent(canvas.transform, false);
            var rect = hud.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var view = hud.GetComponent<ExploreHudView>();
            if (screen != null)
                screen.view = view;
            return view;
        }

        static void EnsureExploreInBuild()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ExploreScenePath) == null)
                return;
            var scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path == ExploreScenePath)
                    return;
            }

            var list = new List<EditorBuildSettingsScene>(scenes)
            {
                new EditorBuildSettingsScene(ExploreScenePath, true)
            };
            EditorBuildSettings.scenes = list.ToArray();
        }

        public static void Create()
        {
            EnsureFolder();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var hud = BattleHudFactory.Create(font);
            PrefabUtility.SaveAsPrefabAsset(hud, Path);
            Object.DestroyImmediate(hud);
            AssetDatabase.SaveAssets();
        }

        static void EnsureFolder()
        {
            var folder = System.IO.Path.GetDirectoryName(Path);
            if (!AssetDatabase.IsValidFolder(folder))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                    AssetDatabase.CreateFolder("Assets", "Resources");
                if (!AssetDatabase.IsValidFolder("Assets/Resources/Deal"))
                    AssetDatabase.CreateFolder("Assets/Resources", "Deal");
            }
        }
    }
}
