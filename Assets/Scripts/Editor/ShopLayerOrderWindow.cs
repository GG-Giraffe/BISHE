using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DealGame.EditorTools
{
    /// <summary>
    /// 列出店铺主界面里各美术层，直接改层级数字，也可以从这里新增图层。
    /// </summary>
    public class ShopLayerOrderWindow : EditorWindow
    {
        const string ArtFolder = "Assets/主界面美术";
        const float ArtScale = 0.5f;

        Vector2 scroll;
        Vector2 unusedScroll;
        Sprite pendingSprite;
        bool showUnused = true;

        [MenuItem("文玩交易/主界面图层")]
        public static void Open()
        {
            var window = GetWindow<ShopLayerOrderWindow>("主界面图层");
            window.minSize = new Vector2(380f, 360f);
            window.Show();
        }

        void OnEnable()
        {
            autoRepaintOnSceneChange = true;
        }

        void OnHierarchyChange()
        {
            Repaint();
        }

        void OnProjectChange()
        {
            Repaint();
        }

        void OnGUI()
        {
            var hud = FindHud();
            EditorGUILayout.HelpBox("数字越大越靠前。从下面新增图层，会做成和船、前景一样的界面图，不用从 Project 往 Hierarchy 里拖。", MessageType.Info);
            if (hud == null)
            {
                EditorGUILayout.HelpBox("当前场景里没有 ShopHud。打开店铺场景后再调。", MessageType.Warning);
                return;
            }

            DrawAddBar(hud);
            EditorGUILayout.Space(6f);
            DrawUnused(hud);
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("当前图层", EditorStyles.boldLabel);

            var layers = Collect(hud.transform);
            if (layers.Length == 0)
            {
                EditorGUILayout.HelpBox("还没有图层。用上面的新增，或给物体挂上 ShopLayerOrder。", MessageType.Warning);
                return;
            }

            Sort(layers);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUI.BeginChangeCheck();
            for (int i = layers.Length - 1; i >= 0; i--)
            {
                var layer = layers[i];
                if (layer == null)
                    continue;
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button(layer.gameObject.name, GUILayout.Width(140f), GUILayout.Height(22f)))
                    Selection.activeGameObject = layer.gameObject;
                int next = EditorGUILayout.IntField(layer.order, GUILayout.Width(60f));
                if (next != layer.order)
                {
                    Undo.RecordObject(layer, "调整图层");
                    layer.order = next;
                    EditorUtility.SetDirty(layer);
                }

                using (new EditorGUI.DisabledScope(i >= layers.Length - 1))
                {
                    if (GUILayout.Button("上移", GUILayout.Width(48f)))
                        Nudge(layers, i, 1);
                }

                using (new EditorGUI.DisabledScope(i <= 0))
                {
                    if (GUILayout.Button("下移", GUILayout.Width(48f)))
                        Nudge(layers, i, -1);
                }

                if (GUILayout.Button("删", GUILayout.Width(36f)))
                    RemoveLayer(layer);

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
            if (EditorGUI.EndChangeCheck())
                ApplyAll(layers);
        }

        void DrawAddBar(ShopHudView hud)
        {
            EditorGUILayout.BeginHorizontal();
            pendingSprite = (Sprite)EditorGUILayout.ObjectField(pendingSprite, typeof(Sprite), false, GUILayout.Height(20f));
            using (new EditorGUI.DisabledScope(pendingSprite == null))
            {
                if (GUILayout.Button("新增图层", GUILayout.Width(88f), GUILayout.Height(22f)))
                {
                    AddLayer(hud, pendingSprite);
                    pendingSprite = null;
                    GUI.FocusControl(null);
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        void DrawUnused(ShopHudView hud)
        {
            var unused = UnusedArt(hud);
            showUnused = EditorGUILayout.Foldout(showUnused, "主界面美术里还没加的图（" + unused.Count + "）", true);
            if (!showUnused)
                return;
            if (unused.Count == 0)
            {
                EditorGUILayout.LabelField("都已经在界面里了。", EditorStyles.miniLabel);
                return;
            }

            unusedScroll = EditorGUILayout.BeginScrollView(unusedScroll, GUILayout.MaxHeight(140f));
            for (int i = 0; i < unused.Count; i++)
            {
                var sprite = unused[i];
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(sprite.name, GUILayout.MinWidth(120f));
                if (GUILayout.Button("加入", GUILayout.Width(52f)))
                    AddLayer(hud, sprite);
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        static List<Sprite> UnusedArt(ShopHudView hud)
        {
            var used = new HashSet<string>();
            CollectUsedNames(hud.transform, used);
            var unused = new List<Sprite>();
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { ArtFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                    continue;
                if (sprite.name.Contains("参考图"))
                    continue;
                if (used.Contains(sprite.name))
                    continue;
                unused.Add(sprite);
            }

            unused.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return unused;
        }

        static void CollectUsedNames(Transform hud, HashSet<string> used)
        {
            used.Add(hud.name);
            for (int i = 0; i < hud.childCount; i++)
            {
                var child = hud.GetChild(i);
                used.Add(child.name);
                var image = child.GetComponent<Image>();
                if (image != null && image.sprite != null)
                    used.Add(image.sprite.name);
            }
        }

        static void AddLayer(ShopHudView hud, Sprite sprite)
        {
            if (hud == null || sprite == null)
                return;

            string objectName = UniqueName(hud.transform, sprite.name);
            var go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "新增图层");
            go.layer = hud.gameObject.layer;
            go.transform.SetParent(hud.transform, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            float width = sprite.rect.width * ArtScale;
            float height = sprite.rect.height * ArtScale;
            if (width < 8f)
                width = 8f;
            if (height < 8f)
                height = 8f;
            rt.sizeDelta = new Vector2(width, height);

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;

            var layer = go.AddComponent<ShopLayerOrder>();
            layer.order = NextOrder(hud.transform);
            layer.Apply();

            EditorUtility.SetDirty(hud);
            if (PrefabUtility.IsPartOfPrefabInstance(hud.gameObject))
            {
                string prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(hud.gameObject);
                if (!string.IsNullOrEmpty(prefabPath))
                    PrefabUtility.ApplyAddedGameObject(go, prefabPath, InteractionMode.AutomatedAction);
            }

            Selection.activeGameObject = go;
            EditorGUIUtility.PingObject(go);
        }

        static void RemoveLayer(ShopLayerOrder layer)
        {
            if (layer == null)
                return;
            var parent = layer.transform.parent;
            string name = layer.gameObject.name;
            if (!EditorUtility.DisplayDialog("删除图层", "删除「" + name + "」？只从界面拿掉，图片文件还在。", "删除", "取消"))
                return;
            Undo.DestroyObjectImmediate(layer.gameObject);
            if (parent != null)
            {
                var rest = Collect(parent);
                ApplyAll(rest);
            }
        }

        static string UniqueName(Transform parent, string name)
        {
            if (parent.Find(name) == null)
                return name;
            int n = 2;
            while (parent.Find(name + n) != null)
                n++;
            return name + n;
        }

        static int NextOrder(Transform hud)
        {
            int max = 0;
            bool any = false;
            for (int i = 0; i < hud.childCount; i++)
            {
                var layer = hud.GetChild(i).GetComponent<ShopLayerOrder>();
                if (layer == null)
                    continue;
                any = true;
                if (layer.order > max)
                    max = layer.order;
            }

            return any ? max + 1 : 0;
        }

        static ShopHudView FindHud()
        {
            return Object.FindObjectOfType<ShopHudView>();
        }

        static ShopLayerOrder[] Collect(Transform hud)
        {
            int count = 0;
            for (int i = 0; i < hud.childCount; i++)
            {
                if (hud.GetChild(i).GetComponent<ShopLayerOrder>() != null)
                    count++;
            }

            var layers = new ShopLayerOrder[count];
            int write = 0;
            for (int i = 0; i < hud.childCount; i++)
            {
                var layer = hud.GetChild(i).GetComponent<ShopLayerOrder>();
                if (layer != null)
                    layers[write++] = layer;
            }

            return layers;
        }

        static void Sort(ShopLayerOrder[] layers)
        {
            for (int i = 0; i < layers.Length - 1; i++)
            {
                int min = i;
                for (int j = i + 1; j < layers.Length; j++)
                {
                    if (layers[j].order < layers[min].order)
                        min = j;
                }

                if (min != i)
                {
                    var swap = layers[i];
                    layers[i] = layers[min];
                    layers[min] = swap;
                }
            }
        }

        static void Nudge(ShopLayerOrder[] layers, int index, int delta)
        {
            int other = index + delta;
            if (other < 0 || other >= layers.Length)
                return;
            Undo.RecordObjects(new Object[] { layers[index], layers[other] }, "调整图层");
            int swap = layers[index].order;
            layers[index].order = layers[other].order;
            layers[other].order = swap;
            EditorUtility.SetDirty(layers[index]);
            EditorUtility.SetDirty(layers[other]);
            ApplyAll(layers);
        }

        static void ApplyAll(ShopLayerOrder[] layers)
        {
            if (layers.Length == 0 || layers[0] == null)
                return;
            layers[0].Apply();
        }
    }

    [CustomEditor(typeof(ShopLayerOrder))]
    public class ShopLayerOrderInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.HelpBox("数字越大越靠前。也可以打开 文玩交易/主界面图层 一次改所有层。", MessageType.None);
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("order"), new GUIContent("层级"));
            serializedObject.ApplyModifiedProperties();
            if (EditorGUI.EndChangeCheck())
            {
                var layer = (ShopLayerOrder)target;
                layer.Apply();
            }

            if (GUILayout.Button("打开主界面图层"))
                ShopLayerOrderWindow.Open();
        }
    }
}
