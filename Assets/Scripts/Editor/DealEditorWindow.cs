using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DealGame.EditorTools
{
    public class DealEditorWindow : EditorWindow
    {
        enum Page
        {
            Rules,
            Artifact,
            Card,
            Effect,
            Buff,
            Customer,
            Deck,
            Pressure,
            Setup,
        }

        static readonly string[] PageNames =
        {
            "规则", "文玩", "卡牌", "效果", "Buff", "顾客", "套牌", "压力牌", "对局",
        };

        Page page = Page.Artifact;
        ScriptableObject selected;
        UnityEditor.Editor inspector;
        Vector2 listScroll;
        Vector2 bodyScroll;

        [MenuItem("文玩交易/内容编辑器")]
        public static void Open()
        {
            var window = GetWindow<DealEditorWindow>("文玩交易");
            window.minSize = new Vector2(760f, 480f);
        }

        void OnGUI()
        {
            EditorGUILayout.HelpBox("试打直接进入 Play，读取 Assets/Resources/Deal/BattleSetup。开局先组牌，每种最多 4 张，一共最多 20 张，再选加价百分比。对局里点击牌放大，把牌拖到上方区域打出。", MessageType.Info);
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < PageNames.Length; i++)
            {
                bool on = (int)page == i;
                if (GUILayout.Toggle(on, PageNames[i], EditorStyles.toolbarButton) && !on)
                {
                    page = (Page)i;
                    selected = null;
                    DestroyImmediate(inspector);
                    inspector = null;
                }
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(6f);
            EditorGUILayout.BeginHorizontal();
            DrawList();
            DrawBody();
            EditorGUILayout.EndHorizontal();
        }

        void DrawList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(220f));
            if (GUILayout.Button("新建", GUILayout.Height(28f)))
                CreateCurrent();
            listScroll = EditorGUILayout.BeginScrollView(listScroll, GUILayout.ExpandHeight(true));
            var assets = FindPageAssets();
            for (int i = 0; i < assets.Count; i++)
            {
                bool on = selected == assets[i];
                if (GUILayout.Toggle(on, assets[i].name, "Button"))
                    Select(assets[i]);
            }

            if (assets.Count == 0)
                EditorGUILayout.HelpBox("还没有资产。可以新建，或用菜单生成示例。", MessageType.None);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        void DrawBody()
        {
            bodyScroll = EditorGUILayout.BeginScrollView(bodyScroll);
            if (selected == null)
            {
                EditorGUILayout.LabelField("选择左侧的一项。");
            }
            else
            {
                if (inspector == null || inspector.target != selected)
                {
                    DestroyImmediate(inspector);
                    inspector = UnityEditor.Editor.CreateEditor(selected);
                }

                inspector.OnInspectorGUI();
            }

            EditorGUILayout.EndScrollView();
        }

        void Select(ScriptableObject asset)
        {
            if (selected == asset)
                return;
            selected = asset;
            DestroyImmediate(inspector);
            inspector = null;
            Selection.activeObject = asset;
        }

        List<ScriptableObject> FindPageAssets()
        {
            string filter = PageFilter(page);
            string[] guids = AssetDatabase.FindAssets(filter);
            var result = new List<ScriptableObject>();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (asset != null)
                    result.Add(asset);
            }

            result.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return result;
        }

        void CreateCurrent()
        {
            switch (page)
            {
                case Page.Rules:
                    CreateAsset(ScriptableObject.CreateInstance<BattleRules>(), "Assets/Data/Deal/Rules", "全局规则");
                    break;
                case Page.Artifact:
                    var artifact = ScriptableObject.CreateInstance<ArtifactDefinition>();
                    artifact.displayName = "新文玩";
                    artifact.costPrice = 100;
                    CreateAsset(artifact, "Assets/Data/Deal/Artifacts", "新文玩");
                    break;
                case Page.Card:
                    var card = ScriptableObject.CreateInstance<CardDefinition>();
                    card.displayName = "新卡牌";
                    CreateAsset(card, "Assets/Data/Deal/Cards", "新卡牌");
                    break;
                case Page.Effect:
                    var effect = ScriptableObject.CreateInstance<EffectDefinition>();
                    effect.displayName = "新效果";
                    CreateAsset(effect, "Assets/Data/Deal/Effects", "新效果");
                    break;
                case Page.Buff:
                    var buff = ScriptableObject.CreateInstance<BuffDefinition>();
                    buff.displayName = "新Buff";
                    CreateAsset(buff, "Assets/Data/Deal/Buffs", "新Buff");
                    break;
                case Page.Customer:
                    var customer = ScriptableObject.CreateInstance<CustomerDefinition>();
                    customer.displayName = "新顾客";
                    CreateAsset(customer, "Assets/Data/Deal/Customers", "新顾客");
                    break;
                case Page.Deck:
                    var deck = ScriptableObject.CreateInstance<DeckDefinition>();
                    deck.displayName = "新套牌";
                    CreateAsset(deck, "Assets/Data/Deal/Decks", "新套牌");
                    break;
                case Page.Pressure:
                    var pool = ScriptableObject.CreateInstance<PressurePoolDefinition>();
                    pool.displayName = "新压力牌池";
                    CreateAsset(pool, "Assets/Data/Deal/Pressure", "新压力牌池");
                    break;
                case Page.Setup:
                    CreateAsset(ScriptableObject.CreateInstance<BattleSetup>(), "Assets/Resources/Deal", "BattleSetup");
                    break;
            }
        }

        void CreateAsset(ScriptableObject asset, string folder, string fileName)
        {
            SampleAssetMenu.EnsureFolder(folder);
            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + fileName + ".asset");
            asset.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            Select(asset);
            EditorGUIUtility.PingObject(asset);
        }

        static string PageFilter(Page value)
        {
            switch (value)
            {
                case Page.Rules: return "t:BattleRules";
                case Page.Artifact: return "t:ArtifactDefinition";
                case Page.Card: return "t:CardDefinition";
                case Page.Effect: return "t:EffectDefinition";
                case Page.Buff: return "t:BuffDefinition";
                case Page.Customer: return "t:CustomerDefinition";
                case Page.Deck: return "t:DeckDefinition";
                case Page.Pressure: return "t:PressurePoolDefinition";
                default: return "t:BattleSetup";
            }
        }

        void OnDisable()
        {
            DestroyImmediate(inspector);
            inspector = null;
        }
    }
}
