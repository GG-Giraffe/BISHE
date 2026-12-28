using UnityEditor;
using UnityEngine;

namespace DealGame.EditorTools
{
    /// <summary>
    /// 在引擎里逐条配置商品的图片、名称和初始价格。
    /// </summary>
    public class GoodsEditorWindow : EditorWindow
    {
        const string AssetPath = "Assets/Resources/Deal/GoodsCatalog.asset";

        GoodsCatalog catalog;
        SerializedObject serialized;
        int selected;
        Vector2 listScroll;
        Vector2 bodyScroll;

        [MenuItem("文玩交易/商品编辑器")]
        public static void Open()
        {
            var window = GetWindow<GoodsEditorWindow>("商品编辑器");
            window.minSize = new Vector2(720f, 460f);
            window.Show();
        }

        void OnEnable()
        {
            LoadCatalog();
        }

        void OnGUI()
        {
            if (catalog == null || serialized == null)
                LoadCatalog();
            if (catalog == null)
            {
                EditorGUILayout.HelpBox("商品目录还没建好。", MessageType.Warning);
                if (GUILayout.Button("创建商品目录"))
                    LoadCatalog();
                return;
            }

            serialized.Update();
            EditorGUILayout.HelpBox("每件商品配三项：图片、名称、初始价格。开局仓库会按这里的条目放入商品。", MessageType.Info);
            EditorGUILayout.BeginHorizontal();
            DrawList();
            DrawBody();
            EditorGUILayout.EndHorizontal();
            serialized.ApplyModifiedProperties();
        }

        void DrawList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(220f));
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("新建", GUILayout.Height(26f)))
                AddItem();
            using (new EditorGUI.DisabledScope(catalog.items.Count == 0))
            {
                if (GUILayout.Button("删除", GUILayout.Height(26f)))
                    RemoveSelected();
            }
            EditorGUILayout.EndHorizontal();

            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            for (int i = 0; i < catalog.items.Count; i++)
            {
                var item = catalog.items[i];
                string label = (i + 1) + "  " + (item == null || string.IsNullOrEmpty(item.name) ? "未命名" : item.name);
                if (GUILayout.Toggle(selected == i, label, "Button"))
                    selected = i;
            }

            if (catalog.items.Count == 0)
                EditorGUILayout.HelpBox("还没有商品。点新建加一件。", MessageType.None);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        void DrawBody()
        {
            EditorGUILayout.BeginVertical();
            bodyScroll = EditorGUILayout.BeginScrollView(bodyScroll);
            if (selected < 0 || selected >= catalog.items.Count)
            {
                EditorGUILayout.HelpBox("在左边选一件商品。", MessageType.None);
                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();
                return;
            }

            var items = serialized.FindProperty("items");
            var item = items.GetArrayElementAtIndex(selected);
            EditorGUILayout.LabelField("第 " + (selected + 1) + " 件", EditorStyles.boldLabel);
            EditorGUILayout.Space(4f);
            DrawSprite(item.FindPropertyRelative("image"), "图片", 220f);
            EditorGUILayout.PropertyField(item.FindPropertyRelative("name"), new GUIContent("名称"));
            var price = item.FindPropertyRelative("initialPrice");
            EditorGUILayout.PropertyField(price, new GUIContent("初始价格"));
            if (price.intValue < 0)
                price.intValue = 0;
            EditorGUILayout.Space(12f);
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(selected <= 0))
            {
                if (GUILayout.Button("上移"))
                    Move(-1);
            }
            using (new EditorGUI.DisabledScope(selected >= catalog.items.Count - 1))
            {
                if (GUILayout.Button("下移"))
                    Move(1);
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        static void DrawSprite(SerializedProperty property, string label, float preview)
        {
            EditorGUILayout.PropertyField(property, new GUIContent(label));
            var sprite = property.objectReferenceValue as Sprite;
            var rect = GUILayoutUtility.GetRect(preview, preview, GUILayout.ExpandWidth(false));
            EditorGUI.DrawRect(rect, new Color(0.16f, 0.14f, 0.12f, 1f));
            if (sprite == null || sprite.texture == null)
                return;
            var tex = sprite.texture;
            var tr = sprite.textureRect;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            GUI.DrawTextureWithTexCoords(rect, tex, uv, true);
        }

        void AddItem()
        {
            serialized.ApplyModifiedProperties();
            Undo.RecordObject(catalog, "新建商品");
            catalog.items.Add(new GoodsEntry());
            selected = catalog.items.Count - 1;
            EditorUtility.SetDirty(catalog);
            serialized.Update();
        }

        void RemoveSelected()
        {
            if (selected < 0 || selected >= catalog.items.Count)
                return;
            serialized.ApplyModifiedProperties();
            Undo.RecordObject(catalog, "删除商品");
            catalog.items.RemoveAt(selected);
            if (selected >= catalog.items.Count)
                selected = catalog.items.Count - 1;
            EditorUtility.SetDirty(catalog);
            serialized.Update();
        }

        void Move(int delta)
        {
            int next = selected + delta;
            if (next < 0 || next >= catalog.items.Count)
                return;
            serialized.ApplyModifiedProperties();
            Undo.RecordObject(catalog, "调整商品顺序");
            var item = catalog.items[selected];
            catalog.items.RemoveAt(selected);
            catalog.items.Insert(next, item);
            selected = next;
            EditorUtility.SetDirty(catalog);
            serialized.Update();
        }

        void LoadCatalog()
        {
            catalog = AssetDatabase.LoadAssetAtPath<GoodsCatalog>(AssetPath);
            if (catalog == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                    AssetDatabase.CreateFolder("Assets", "Resources");
                if (!AssetDatabase.IsValidFolder("Assets/Resources/Deal"))
                    AssetDatabase.CreateFolder("Assets/Resources", "Deal");
                catalog = CreateInstance<GoodsCatalog>();
                FillDefaults(catalog);
                AssetDatabase.CreateAsset(catalog, AssetPath);
                AssetDatabase.SaveAssets();
            }

            if (catalog.items == null)
                catalog.items = new System.Collections.Generic.List<GoodsEntry>();
            if (catalog.items.Count == 0)
            {
                FillDefaults(catalog);
                EditorUtility.SetDirty(catalog);
            }

            serialized = new SerializedObject(catalog);
            if (selected >= catalog.items.Count)
                selected = Mathf.Max(0, catalog.items.Count - 1);
        }

        static void FillDefaults(GoodsCatalog catalog)
        {
            catalog.items.Clear();
            catalog.items.Add(new GoodsEntry { name = "核桃对", initialPrice = 100 });
            catalog.items.Add(new GoodsEntry { name = "竹节手串", initialPrice = 500 });
            catalog.items.Add(new GoodsEntry { name = "旧玉佩", initialPrice = 80 });
        }
    }
}
