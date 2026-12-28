using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace DealGame.EditorTools
{
    public class EnemyEditorWindow : EditorWindow
    {
        const string Folder = "Assets/Data/Deal/Customers";
        const string PrefKey = "DealGame.EnemyEditor.Selected";
        const string SetupPath = "Assets/Resources/Deal/BattleSetup.asset";

        readonly List<CustomerDefinition> customers = new List<CustomerDefinition>();
        CustomerDefinition selected;
        SerializedObject serialized;
        Vector2 listScroll;
        Vector2 bodyScroll;
        int stageAction = -1;
        int stageFrom;
        int stageTo;
        int intentAction = -1;
        int intentFrom;
        int intentTo;

        [MenuItem("文玩交易/敌人编辑器")]
        public static void OpenMenu()
        {
            Open(null);
        }

        public static void Open(CustomerDefinition customer)
        {
            var window = GetWindow<EnemyEditorWindow>("敌人编辑器");
            window.minSize = new Vector2(860f, 520f);
            window.Show();
            window.RefreshCustomers();
            if (customer != null)
                window.Select(customer);
            else
                window.RestoreSelection();
        }

        void OnEnable()
        {
            Undo.undoRedoPerformed += OnUndo;
            RefreshCustomers();
            RestoreSelection();
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndo;
            ApplyNow();
        }

        void OnFocus()
        {
            RefreshCustomers();
            if (selected != null && !customers.Contains(selected))
                RestoreSelection();
        }

        void OnProjectChange()
        {
            RefreshCustomers();
            if (selected != null && !customers.Contains(selected))
                RestoreSelection();
            Repaint();
        }

        void OnUndo()
        {
            if (serialized != null)
                serialized.Update();
            Repaint();
        }

        void OnGUI()
        {
            EditorGUILayout.HelpBox("这里配战斗里的顾客。游戏里仍叫顾客。立绘和每人不同耐心以后再加。", MessageType.Info);
            EditorGUILayout.BeginHorizontal();
            DrawList();
            DrawBody();
            EditorGUILayout.EndHorizontal();
        }

        void DrawList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(220f));
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("新建", GUILayout.Height(26f)))
                CreateCustomer();
            using (new EditorGUI.DisabledScope(selected == null))
            {
                if (GUILayout.Button("复制", GUILayout.Height(26f)))
                    DuplicateSelected();
                if (GUILayout.Button("删除", GUILayout.Height(26f)))
                    DeleteSelected();
            }

            EditorGUILayout.EndHorizontal();
            listScroll = EditorGUILayout.BeginScrollView(listScroll, GUILayout.ExpandHeight(true));
            for (int i = 0; i < customers.Count; i++)
            {
                CustomerDefinition customer = customers[i];
                if (customer == null)
                    continue;
                bool on = selected == customer;
                if (GUILayout.Toggle(on, ListLabel(customer), "Button") && !on)
                    Select(customer);
            }

            if (customers.Count == 0)
                EditorGUILayout.HelpBox("还没有敌人。点新建加一个。", MessageType.None);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        void DrawBody()
        {
            EditorGUILayout.BeginVertical();
            bodyScroll = EditorGUILayout.BeginScrollView(bodyScroll);
            if (selected == null || serialized == null)
            {
                EditorGUILayout.HelpBox("在左边选一个敌人。", MessageType.None);
                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();
                return;
            }

            serialized.Update();
            DrawIdentity();
            EditorGUILayout.Space(10f);
            DrawPricing();
            EditorGUILayout.Space(10f);
            DrawStages();
            EditorGUILayout.Space(10f);
            DrawIntents();
            EditorGUILayout.Space(10f);
            DrawPreview();
            serialized.ApplyModifiedProperties();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        void DrawIdentity()
        {
            EditorGUILayout.LabelField("身份", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serialized.FindProperty("displayName"), new GUIContent("显示名"));
            BattleSetup setup = AssetDatabase.LoadAssetAtPath<BattleSetup>(SetupPath);
            if (setup != null && setup.customer == selected)
                EditorGUILayout.HelpBox("当前对局用的就是这个敌人。", MessageType.None);
            else if (setup != null && setup.customer != null)
                EditorGUILayout.HelpBox("对局现在用的是「" + setup.customer.displayName + "」。改这里不会影响试打，除非把对局里的顾客换成这个。", MessageType.None);
        }

        void DrawPricing()
        {
            EditorGUILayout.LabelField("开价", EditorStyles.boldLabel);
            SerializedProperty minProp = serialized.FindProperty("discountMinPercent");
            SerializedProperty maxProp = serialized.FindProperty("discountMaxPercent");
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel("心理价占成本 %");
            minProp.intValue = EditorGUILayout.IntField(minProp.intValue, GUILayout.Width(56f));
            GUILayout.Label("–", GUILayout.Width(12f));
            maxProp.intValue = EditorGUILayout.IntField(maxProp.intValue, GUILayout.Width(56f));
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
            if (minProp.intValue < 0)
                minProp.intValue = 0;
            if (maxProp.intValue < 0)
                maxProp.intValue = 0;
            int lo = minProp.intValue;
            int hi = maxProp.intValue;
            if (lo > hi)
            {
                int swap = lo;
                lo = hi;
                hi = swap;
                EditorGUILayout.HelpBox("下限比上限大，结算时会自动对调。预览按对调后的区间。", MessageType.Warning);
            }

            EditorGUILayout.LabelField("成本 100 时，开局心理价 " + PriceMath.Psyche(100, lo, lo, null) + "–" + PriceMath.Psyche(100, hi, hi, null));
        }

        void DrawStages()
        {
            SerializedProperty stages = serialized.FindProperty("stages");
            EditorGUILayout.LabelField("兴趣阶段", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("阶段名", GUILayout.MinWidth(100f));
            GUILayout.Label("所需兴趣", GUILayout.Width(72f));
            GUILayout.Label("涨幅 %", GUILayout.Width(72f));
            GUILayout.Label("", GUILayout.Width(108f));
            EditorGUILayout.EndHorizontal();

            stageAction = -1;
            for (int i = 0; i < stages.arraySize; i++)
            {
                SerializedProperty row = stages.GetArrayElementAtIndex(i);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(row.FindPropertyRelative("stageName"), GUIContent.none, GUILayout.MinWidth(100f));
                EditorGUILayout.PropertyField(row.FindPropertyRelative("interestRequired"), GUIContent.none, GUILayout.Width(72f));
                EditorGUILayout.PropertyField(row.FindPropertyRelative("priceIncreasePercent"), GUIContent.none, GUILayout.Width(72f));
                using (new EditorGUI.DisabledScope(i == 0))
                {
                    if (GUILayout.Button("上", GUILayout.Width(34f)))
                        QueueMove(ref stageAction, ref stageFrom, ref stageTo, i, i - 1);
                }

                using (new EditorGUI.DisabledScope(i >= stages.arraySize - 1))
                {
                    if (GUILayout.Button("下", GUILayout.Width(34f)))
                        QueueMove(ref stageAction, ref stageFrom, ref stageTo, i, i + 1);
                }

                if (GUILayout.Button("删", GUILayout.Width(34f)))
                    QueueMove(ref stageAction, ref stageFrom, ref stageTo, i, -1);
                EditorGUILayout.EndHorizontal();
            }

            if (GUILayout.Button("添加阶段", GUILayout.Width(120f)))
                AddStage(stages);
            ApplyQueued(stages, stageAction, stageFrom, stageTo);

            string stageIssue = StageIssue(stages);
            if (!string.IsNullOrEmpty(stageIssue))
                EditorGUILayout.HelpBox(stageIssue, MessageType.Warning);
            DrawStageBars(stages);
        }

        void DrawIntents()
        {
            SerializedProperty intents = serialized.FindProperty("intents");
            EditorGUILayout.LabelField("回合意图", EditorStyles.boldLabel);
            int total = TotalWeight(intents);
            intentAction = -1;
            for (int i = 0; i < intents.arraySize; i++)
            {
                SerializedProperty row = intents.GetArrayElementAtIndex(i);
                SerializedProperty typeProp = row.FindPropertyRelative("intentType");
                var type = (IntentType)typeProp.enumValueIndex;
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(typeProp, GUIContent.none, GUILayout.Width(140f));
                type = (IntentType)typeProp.enumValueIndex;
                if (type == IntentType.ApplyBuff)
                {
                    EditorGUILayout.PropertyField(row.FindPropertyRelative("buff"), GUIContent.none, GUILayout.MinWidth(120f));
                    GUILayout.Label("层", GUILayout.Width(16f));
                    EditorGUILayout.PropertyField(row.FindPropertyRelative("stacks"), GUIContent.none, GUILayout.Width(36f));
                    GUILayout.Label("回合", GUILayout.Width(28f));
                    EditorGUILayout.PropertyField(row.FindPropertyRelative("duration"), GUIContent.none, GUILayout.Width(36f));
                }
                else
                {
                    GUILayout.Label("数值", GUILayout.Width(28f));
                    EditorGUILayout.PropertyField(row.FindPropertyRelative("value"), GUIContent.none, GUILayout.Width(48f));
                    if (type == IntentType.ReducePrice)
                        EditorGUILayout.PropertyField(row.FindPropertyRelative("priceMode"), GUIContent.none, GUILayout.Width(90f));
                }

                GUILayout.Label("权重", GUILayout.Width(28f));
                SerializedProperty weightProp = row.FindPropertyRelative("weight");
                EditorGUILayout.PropertyField(weightProp, GUIContent.none, GUILayout.Width(40f));
                if (weightProp.intValue < 0)
                    weightProp.intValue = 0;
                int percent = total <= 0 || weightProp.intValue <= 0
                    ? 0
                    : Mathf.RoundToInt(weightProp.intValue * 100f / total);
                GUILayout.Label(percent + "%", GUILayout.Width(40f));
                using (new EditorGUI.DisabledScope(i == 0))
                {
                    if (GUILayout.Button("上", GUILayout.Width(28f)))
                        QueueMove(ref intentAction, ref intentFrom, ref intentTo, i, i - 1);
                }

                using (new EditorGUI.DisabledScope(i >= intents.arraySize - 1))
                {
                    if (GUILayout.Button("下", GUILayout.Width(28f)))
                        QueueMove(ref intentAction, ref intentFrom, ref intentTo, i, i + 1);
                }

                if (GUILayout.Button("删", GUILayout.Width(28f)))
                    QueueMove(ref intentAction, ref intentFrom, ref intentTo, i, -1);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
            }

            if (GUILayout.Button("添加意图", GUILayout.Width(120f)))
                AddIntent(intents);
            ApplyQueued(intents, intentAction, intentFrom, intentTo);

            string intentIssue = IntentIssue(intents);
            if (!string.IsNullOrEmpty(intentIssue))
                EditorGUILayout.HelpBox(intentIssue, MessageType.Warning);
        }

        void DrawPreview()
        {
            if (selected == null)
                return;
            serialized.ApplyModifiedProperties();
            var builder = new StringBuilder();
            int total = 0;
            if (selected.intents != null)
            {
                for (int i = 0; i < selected.intents.Count; i++)
                {
                    IntentEntry intent = selected.intents[i];
                    if (intent != null && intent.weight > 0)
                        total += intent.weight;
                }

                builder.Append("权重合计 ").Append(total).AppendLine();
                for (int i = 0; i < selected.intents.Count; i++)
                {
                    IntentEntry intent = selected.intents[i];
                    if (intent == null)
                        continue;
                    int percent = total <= 0 || intent.weight <= 0
                        ? 0
                        : Mathf.RoundToInt(intent.weight * 100f / total);
                    builder.Append(percent).Append("%  ").AppendLine(CardText.Intent(intent));
                }
            }

            if (selected.stages != null)
            {
                for (int i = 0; i < selected.stages.Count; i++)
                {
                    InterestStage stage = selected.stages[i];
                    if (stage == null)
                        continue;
                    string name = string.IsNullOrEmpty(stage.stageName) ? "未命名" : stage.stageName;
                    builder.Append("兴趣 ").Append(stage.interestRequired).Append("：").Append(name).Append(" +").Append(stage.priceIncreasePercent).AppendLine("%");
                }
            }

            if (builder.Length > 0)
                EditorGUILayout.HelpBox(builder.ToString().TrimEnd(), MessageType.None);
        }

        void DrawStageBars(SerializedProperty stages)
        {
            float max = 1f;
            for (int i = 0; i < stages.arraySize; i++)
            {
                int required = stages.GetArrayElementAtIndex(i).FindPropertyRelative("interestRequired").intValue;
                if (required > max)
                    max = required;
            }

            for (int i = 0; i < stages.arraySize; i++)
            {
                SerializedProperty row = stages.GetArrayElementAtIndex(i);
                string name = row.FindPropertyRelative("stageName").stringValue;
                if (string.IsNullOrEmpty(name))
                    name = "未命名";
                int required = row.FindPropertyRelative("interestRequired").intValue;
                Rect rect = GUILayoutUtility.GetRect(18f, 18f, GUILayout.ExpandWidth(true));
                EditorGUI.ProgressBar(rect, required / max, name + "  " + required);
            }
        }

        static void AddStage(SerializedProperty stages)
        {
            int lastRequired = 0;
            float lastRise = 10f;
            if (stages.arraySize > 0)
            {
                SerializedProperty last = stages.GetArrayElementAtIndex(stages.arraySize - 1);
                lastRequired = last.FindPropertyRelative("interestRequired").intValue;
                lastRise = last.FindPropertyRelative("priceIncreasePercent").floatValue;
            }

            int index = stages.arraySize;
            stages.arraySize = index + 1;
            SerializedProperty row = stages.GetArrayElementAtIndex(index);
            row.FindPropertyRelative("stageName").stringValue = "新阶段";
            row.FindPropertyRelative("interestRequired").intValue = lastRequired + 15;
            row.FindPropertyRelative("priceIncreasePercent").floatValue = lastRise;
        }

        static void AddIntent(SerializedProperty intents)
        {
            int index = intents.arraySize;
            intents.arraySize = index + 1;
            SerializedProperty row = intents.GetArrayElementAtIndex(index);
            row.FindPropertyRelative("intentType").enumValueIndex = (int)IntentType.ApplyPressure;
            row.FindPropertyRelative("value").intValue = 1;
            row.FindPropertyRelative("weight").intValue = 1;
            row.FindPropertyRelative("priceMode").enumValueIndex = (int)PriceChangeMode.Percent;
            row.FindPropertyRelative("buff").objectReferenceValue = null;
            row.FindPropertyRelative("stacks").intValue = 1;
            row.FindPropertyRelative("duration").intValue = 1;
        }

        static void QueueMove(ref int action, ref int from, ref int to, int index, int destination)
        {
            action = destination < 0 ? 1 : 2;
            from = index;
            to = destination;
        }

        static void ApplyQueued(SerializedProperty list, int action, int from, int to)
        {
            if (action == 1 && from >= 0 && from < list.arraySize)
                list.DeleteArrayElementAtIndex(from);
            else if (action == 2 && from >= 0 && to >= 0 && from < list.arraySize && to < list.arraySize)
                list.MoveArrayElement(from, to);
        }

        static int TotalWeight(SerializedProperty intents)
        {
            int total = 0;
            for (int i = 0; i < intents.arraySize; i++)
            {
                int weight = intents.GetArrayElementAtIndex(i).FindPropertyRelative("weight").intValue;
                if (weight > 0)
                    total += weight;
            }

            return total;
        }

        static string StageIssue(SerializedProperty stages)
        {
            int previous = int.MinValue;
            bool any = false;
            for (int i = 0; i < stages.arraySize; i++)
            {
                int required = stages.GetArrayElementAtIndex(i).FindPropertyRelative("interestRequired").intValue;
                if (any && required <= previous)
                    return "阶段所需兴趣必须递增。";
                previous = required;
                any = true;
            }

            return null;
        }

        static string IntentIssue(SerializedProperty intents)
        {
            if (intents.arraySize == 0)
                return "至少加一条回合意图。";
            if (TotalWeight(intents) <= 0)
                return "至少有一条意图的权重大于 0，否则顾客回合不会行动。";
            for (int i = 0; i < intents.arraySize; i++)
            {
                SerializedProperty row = intents.GetArrayElementAtIndex(i);
                var type = (IntentType)row.FindPropertyRelative("intentType").enumValueIndex;
                if (type == IntentType.ApplyBuff && row.FindPropertyRelative("buff").objectReferenceValue == null)
                    return "有一条意图是施加 Buff，但还没挂上 Buff。";
            }

            return null;
        }

        static string ListLabel(CustomerDefinition customer)
        {
            if (customer != null && !string.IsNullOrEmpty(customer.displayName))
                return customer.displayName;
            return customer != null ? customer.name : "未命名";
        }

        void CreateCustomer()
        {
            ApplyNow();
            SampleAssetMenu.EnsureFolder(Folder);
            var customer = CreateInstance<CustomerDefinition>();
            customer.displayName = "新顾客";
            customer.discountMinPercent = 40;
            customer.discountMaxPercent = 70;
            customer.intents.Add(new IntentEntry
            {
                intentType = IntentType.ApplyPressure,
                value = 1,
                weight = 1,
                stacks = 1,
                duration = 1,
            });
            customer.stages.Add(new InterestStage
            {
                stageName = "看上眼",
                interestRequired = 15,
                priceIncreasePercent = 10f,
            });
            string path = AssetDatabase.GenerateUniqueAssetPath(Folder + "/新顾客.asset");
            AssetDatabase.CreateAsset(customer, path);
            AssetDatabase.SaveAssets();
            RefreshCustomers();
            Select(customer);
        }

        void DuplicateSelected()
        {
            if (selected == null)
                return;
            ApplyNow();
            string src = AssetDatabase.GetAssetPath(selected);
            if (string.IsNullOrEmpty(src))
                return;
            string copyName = FileName(ListLabel(selected) + " 副本");
            string dst = AssetDatabase.GenerateUniqueAssetPath(Folder + "/" + copyName + ".asset");
            if (!AssetDatabase.CopyAsset(src, dst))
                return;
            AssetDatabase.SaveAssets();
            var copy = AssetDatabase.LoadAssetAtPath<CustomerDefinition>(dst);
            if (copy == null)
                return;
            copy.displayName = ListLabel(selected) + " 副本";
            EditorUtility.SetDirty(copy);
            AssetDatabase.SaveAssets();
            RefreshCustomers();
            Select(copy);
        }

        void DeleteSelected()
        {
            if (selected == null)
                return;
            string name = ListLabel(selected);
            BattleSetup setup = AssetDatabase.LoadAssetAtPath<BattleSetup>(SetupPath);
            bool inUse = setup != null && setup.customer == selected;
            string message = inUse
                ? "对局正在使用「" + name + "」。删掉后试打没有顾客。"
                : "删除敌人「" + name + "」？这个操作不能用撤销恢复。";
            if (!EditorUtility.DisplayDialog("删除敌人", message, "删除", "取消"))
                return;
            string path = AssetDatabase.GetAssetPath(selected);
            if (inUse)
            {
                setup.customer = null;
                EditorUtility.SetDirty(setup);
            }

            selected = null;
            serialized = null;
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.SaveAssets();
            RefreshCustomers();
            RestoreSelection();
        }

        void Select(CustomerDefinition customer)
        {
            ApplyNow();
            selected = customer;
            serialized = customer != null ? new SerializedObject(customer) : null;
            if (customer != null)
            {
                Selection.activeObject = customer;
                EditorPrefs.SetString(PrefKey, AssetDatabase.GetAssetPath(customer));
            }
        }

        void RestoreSelection()
        {
            string path = EditorPrefs.GetString(PrefKey, "");
            CustomerDefinition remembered = string.IsNullOrEmpty(path)
                ? null
                : AssetDatabase.LoadAssetAtPath<CustomerDefinition>(path);
            if (remembered != null && customers.Contains(remembered))
            {
                Select(remembered);
                return;
            }

            Select(customers.Count > 0 ? customers[0] : null);
        }

        void RefreshCustomers()
        {
            customers.Clear();
            string[] guids = AssetDatabase.FindAssets("t:CustomerDefinition");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var customer = AssetDatabase.LoadAssetAtPath<CustomerDefinition>(path);
                if (customer != null)
                    customers.Add(customer);
            }

            customers.Sort((a, b) => string.CompareOrdinal(ListLabel(a), ListLabel(b)));
        }

        void ApplyNow()
        {
            if (serialized == null)
                return;
            serialized.ApplyModifiedProperties();
            if (selected != null)
                EditorUtility.SetDirty(selected);
        }

        static string FileName(string display)
        {
            if (string.IsNullOrWhiteSpace(display))
                return "新顾客";
            foreach (char c in Path.GetInvalidFileNameChars())
                display = display.Replace(c, '_');
            return display.Trim();
        }
    }
}
