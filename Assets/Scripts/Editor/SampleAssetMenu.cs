using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DealGame.EditorTools
{
    public static class SampleAssetMenu
    {
        const string SetupPath = "Assets/Resources/Deal/BattleSetup.asset";

        [MenuItem("文玩交易/生成示例资产")]
        public static void CreateSample()
        {
            if (AssetDatabase.LoadAssetAtPath<BattleSetup>(SetupPath) != null)
            {
                EditorUtility.DisplayDialog("文玩交易", "示例资产已经存在，没有覆盖。若要重做，用「重新生成示例资产」。", "好");
                return;
            }

            WriteSample();
        }

        [MenuItem("文玩交易/重新生成示例资产")]
        public static void RecreateSample()
        {
            if (!EditorUtility.DisplayDialog("文玩交易", "会删掉 Assets/Data/Deal 和 Assets/Resources/Deal 里现有的示例，再重新生成。", "覆盖", "取消"))
                return;
            if (AssetDatabase.IsValidFolder("Assets/Data/Deal"))
                AssetDatabase.DeleteAsset("Assets/Data/Deal");
            if (AssetDatabase.IsValidFolder("Assets/Resources/Deal"))
                AssetDatabase.DeleteAsset("Assets/Resources/Deal");
            WriteSample();
        }

        [MenuItem("文玩交易/试打")]
        public static void Play()
        {
            EditorApplication.isPlaying = true;
        }

        static void WriteSample()
        {
            ContentGraph graph = SampleContent.CreateInMemory();
            var used = new HashSet<string>();
            for (int i = 0; i < graph.Assets.Count; i++)
            {
                ScriptableObject asset = graph.Assets[i];
                if (asset == null || asset == graph.Setup)
                    continue;
                string folder = FolderFor(asset);
                EnsureFolder(folder);
                string file = string.IsNullOrEmpty(asset.name) ? "未命名" : asset.name;
                string path = Unique(folder + "/" + file + ".asset", used);
                AssetDatabase.CreateAsset(asset, path);
            }

            EnsureFolder("Assets/Resources/Deal");
            AssetDatabase.CreateAsset(graph.Setup, SetupPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = graph.Setup;
            EditorGUIUtility.PingObject(graph.Setup);
            Debug.Log("文玩交易示例资产已生成：" + SetupPath);
        }

        static string FolderFor(ScriptableObject asset)
        {
            if (asset is BattleRules) return "Assets/Data/Deal/Rules";
            if (asset is ArtifactDefinition) return "Assets/Data/Deal/Artifacts";
            if (asset is CardDefinition) return "Assets/Data/Deal/Cards";
            if (asset is EffectDefinition) return "Assets/Data/Deal/Effects";
            if (asset is BuffDefinition) return "Assets/Data/Deal/Buffs";
            if (asset is CustomerDefinition) return "Assets/Data/Deal/Customers";
            if (asset is DeckDefinition) return "Assets/Data/Deal/Decks";
            if (asset is PressurePoolDefinition) return "Assets/Data/Deal/Pressure";
            return "Assets/Data/Deal";
        }

        static string Unique(string path, HashSet<string> used)
        {
            string candidate = path;
            int index = 2;
            while (used.Contains(candidate) || AssetDatabase.LoadAssetAtPath<Object>(candidate) != null)
            {
                string directory = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "Assets";
                string name = Path.GetFileNameWithoutExtension(path);
                candidate = directory + "/" + name + "_" + index + ".asset";
                index++;
            }

            used.Add(candidate);
            return candidate;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
