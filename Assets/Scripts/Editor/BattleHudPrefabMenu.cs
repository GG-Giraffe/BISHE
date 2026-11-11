using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DealGame.EditorTools
{
    public static class BattleHudPrefabMenu
    {
        const string Path = "Assets/Resources/Deal/BattleHud.prefab";
        const string ShopPath = "Assets/Resources/Deal/ShopHud.prefab";

        [MenuItem("文玩交易/打开店铺")]
        public static void OpenShop()
        {
            OpenScene("Assets/Scenes/Shop.unity", "没有找到店铺场景。");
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
                if (AssetDatabase.LoadAssetAtPath<GameObject>(ShopPath) == null)
                    CreateShop();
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

        public static void CreateShop()
        {
            EnsureFolder();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var hud = ShopHudFactory.Create(font);
            PrefabUtility.SaveAsPrefabAsset(hud, ShopPath);
            Object.DestroyImmediate(hud);
            AssetDatabase.SaveAssets();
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
