using UnityEditor;
using UnityEngine;

namespace DealGame.EditorTools
{
    /// <summary>
    /// 在引擎里逐条配置资讯的新闻图片、标题、头像图片和用户。
    /// </summary>
    public class ShopNewsEditorWindow : EditorWindow
    {
        const string AssetPath = "Assets/Resources/Deal/ShopNewsCatalog.asset";

        ShopNewsCatalog catalog;
        SerializedObject serialized;
        int selected;
        Vector2 listScroll;
        Vector2 bodyScroll;

        [MenuItem("文玩交易/资讯编辑器")]
        public static void Open()
        {
            var window = GetWindow<ShopNewsEditorWindow>("资讯编辑器");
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
                EditorGUILayout.HelpBox("资讯目录还没建好。", MessageType.Warning);
                if (GUILayout.Button("创建资讯目录"))
                    LoadCatalog();
                return;
            }

            serialized.Update();
            EditorGUILayout.HelpBox("每条资讯只配四项：新闻图片、标题、头像图片、用户。打开资讯栏时，会从这些条目里随机抽出下面设定的条数。", MessageType.Info);
            var showCount = serialized.FindProperty("showCount");
            if (showCount != null && showCount.intValue < 1)
                showCount.intValue = 4;
            EditorGUILayout.PropertyField(showCount, new GUIContent("每次展示"));
            if (showCount != null && showCount.intValue < 1)
                showCount.intValue = 1;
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
                string label = (i + 1) + "  " + (item == null || string.IsNullOrEmpty(item.title) ? "未命名" : item.title);
                if (GUILayout.Toggle(selected == i, label, "Button"))
                    selected = i;
            }

            if (catalog.items.Count == 0)
                EditorGUILayout.HelpBox("还没有资讯。点新建加一条。", MessageType.None);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        void DrawBody()
        {
            EditorGUILayout.BeginVertical();
            bodyScroll = EditorGUILayout.BeginScrollView(bodyScroll);
            if (selected < 0 || selected >= catalog.items.Count)
            {
                EditorGUILayout.HelpBox("在左边选一条资讯。", MessageType.None);
                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();
                return;
            }

            var items = serialized.FindProperty("items");
            var item = items.GetArrayElementAtIndex(selected);
            EditorGUILayout.LabelField("第 " + (selected + 1) + " 条", EditorStyles.boldLabel);
            EditorGUILayout.Space(4f);
            DrawSprite(item.FindPropertyRelative("photo"), "新闻图片", 220f);
            EditorGUILayout.PropertyField(item.FindPropertyRelative("title"), new GUIContent("标题"));
            EditorGUILayout.Space(8f);
            DrawSprite(item.FindPropertyRelative("avatar"), "头像图片", 72f);
            EditorGUILayout.PropertyField(item.FindPropertyRelative("user"), new GUIContent("用户"));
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
            Undo.RecordObject(catalog, "新建资讯");
            catalog.items.Add(new ShopNewsEntry());
            selected = catalog.items.Count - 1;
            EditorUtility.SetDirty(catalog);
            serialized.Update();
        }

        void RemoveSelected()
        {
            if (selected < 0 || selected >= catalog.items.Count)
                return;
            serialized.ApplyModifiedProperties();
            Undo.RecordObject(catalog, "删除资讯");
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
            Undo.RecordObject(catalog, "调整资讯顺序");
            var item = catalog.items[selected];
            catalog.items.RemoveAt(selected);
            catalog.items.Insert(next, item);
            selected = next;
            EditorUtility.SetDirty(catalog);
            serialized.Update();
        }

        void LoadCatalog()
        {
            catalog = AssetDatabase.LoadAssetAtPath<ShopNewsCatalog>(AssetPath);
            if (catalog == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                    AssetDatabase.CreateFolder("Assets", "Resources");
                if (!AssetDatabase.IsValidFolder("Assets/Resources/Deal"))
                    AssetDatabase.CreateFolder("Assets/Resources", "Deal");
                catalog = CreateInstance<ShopNewsCatalog>();
                for (int i = 0; i < 8; i++)
                    catalog.items.Add(new ShopNewsEntry());
                AssetDatabase.CreateAsset(catalog, AssetPath);
                AssetDatabase.SaveAssets();
            }

            if (catalog.showCount < 1)
            {
                catalog.showCount = 4;
                EditorUtility.SetDirty(catalog);
            }

            serialized = new SerializedObject(catalog);
            if (selected >= catalog.items.Count)
                selected = Mathf.Max(0, catalog.items.Count - 1);
        }
    }
}
