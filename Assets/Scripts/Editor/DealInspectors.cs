using System.Text;
using UnityEditor;
using UnityEngine;

namespace DealGame.EditorTools
{
    [CustomPropertyDrawer(typeof(EffectBinding))]
    public class EffectBindingDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return 6f * Line();
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            var rect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            Field(ref rect, property, "effect", "效果");
            Field(ref rect, property, "magnitude", "数值");
            Field(ref rect, property, "target", "目标");
            Field(ref rect, property, "buff", "Buff");
            Field(ref rect, property, "stacks", "层数");
            Field(ref rect, property, "duration", "持续回合");
            EditorGUI.EndProperty();
        }

        static void Field(ref Rect rect, SerializedProperty property, string name, string label)
        {
            EditorGUI.PropertyField(rect, property.FindPropertyRelative(name), new GUIContent(label));
            rect.y += Line();
        }

        static float Line()
        {
            return EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        }
    }

    [CustomPropertyDrawer(typeof(IntentEntry))]
    public class IntentEntryDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return Lines(property) * (EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            var rect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            var typeProp = property.FindPropertyRelative("intentType");
            EditorGUI.PropertyField(rect, typeProp, new GUIContent("类型"));
            rect.y += Step();
            var type = (IntentType)typeProp.intValue;
            if (type == IntentType.ApplyBuff)
            {
                Field(ref rect, property, "weight", "权重");
                Field(ref rect, property, "buff", "Buff");
                Field(ref rect, property, "stacks", "层数");
                Field(ref rect, property, "duration", "持续回合");
            }
            else if (type == IntentType.ReducePrice)
            {
                Field(ref rect, property, "value", "数值");
                Field(ref rect, property, "weight", "权重");
                Field(ref rect, property, "priceMode", "降价方式");
            }
            else
            {
                Field(ref rect, property, "value", "数值");
                Field(ref rect, property, "weight", "权重");
            }

            EditorGUI.EndProperty();
        }

        static void Field(ref Rect rect, SerializedProperty property, string name, string label)
        {
            EditorGUI.PropertyField(rect, property.FindPropertyRelative(name), new GUIContent(label));
            rect.y += Step();
        }

        static int Lines(SerializedProperty property)
        {
            var type = (IntentType)property.FindPropertyRelative("intentType").intValue;
            if (type == IntentType.ApplyBuff)
                return 5;
            if (type == IntentType.ReducePrice)
                return 4;
            return 3;
        }

        static float Step()
        {
            return EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        }
    }

    [CustomPropertyDrawer(typeof(InterestStage))]
    public class InterestStageDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return 3f * (EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            float step = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            var rect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            EditorGUI.PropertyField(rect, property.FindPropertyRelative("stageName"), new GUIContent("阶段名"));
            rect.y += step;
            EditorGUI.PropertyField(rect, property.FindPropertyRelative("interestRequired"), new GUIContent("所需兴趣"));
            rect.y += step;
            EditorGUI.PropertyField(rect, property.FindPropertyRelative("priceIncreasePercent"), new GUIContent("涨幅百分比"));
            EditorGUI.EndProperty();
        }
    }

    [CustomPropertyDrawer(typeof(DeckEntry))]
    public class DeckEntryDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return 2f * (EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            DrawPair(position, property, "card", "卡牌", "count", "张数");
        }

        internal static void DrawPair(Rect position, SerializedProperty property, string first, string firstLabel, string second, string secondLabel)
        {
            EditorGUI.BeginProperty(position, new GUIContent(firstLabel), property);
            float step = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            var rect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            EditorGUI.PropertyField(rect, property.FindPropertyRelative(first), new GUIContent(firstLabel));
            rect.y += step;
            EditorGUI.PropertyField(rect, property.FindPropertyRelative(second), new GUIContent(secondLabel));
            EditorGUI.EndProperty();
        }
    }

    [CustomPropertyDrawer(typeof(PressureEntry))]
    public class PressureEntryDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return 2f * (EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            DeckEntryDrawer.DrawPair(position, property, "card", "压力牌", "weight", "权重");
        }
    }

    public abstract class ZhInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawFields();
            serializedObject.ApplyModifiedProperties();
            DrawPreview();
        }

        protected abstract void DrawFields();

        protected virtual void DrawPreview()
        {
        }

        protected void Field(string name, string label, string tooltip = null)
        {
            var property = serializedObject.FindProperty(name);
            if (property != null)
                EditorGUILayout.PropertyField(property, new GUIContent(label, tooltip), true);
        }

        protected void Title(string text)
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
        }
    }

    [CustomEditor(typeof(BattleRules))]
    public class BattleRulesInspector : ZhInspector
    {
        protected override void DrawFields()
        {
            Title("耐心");
            Field("startingPatience", "初始耐心");
            Field("endTurnPatienceBase", "首回合结束扣除");
            Field("endTurnPatienceIncrease", "每回合多扣");
            Title("抽牌");
            Field("firstTurnDrawCount", "首回合抽牌");
            Field("laterTurnDrawCount", "后续抽牌");
            Field("handLimit", "手牌上限（0 为无上限）");
            Title("压力");
            Field("pressureChancePerPoint", "每点压力的抽牌概率", "每有 1 点压力，抽牌时抽到压力牌的几率提高这个比例。0.1 表示 10%。");
            Field("pressureChanceCap", "抽牌概率上限");
            Title("开局");
            Field("markupPercents", "可选加价百分比");
            Field("maxCopiesPerCard", "每种牌最多张数（0 按 4）");
            Field("maxDeckSize", "牌库最多张数（0 按 20）");
        }
    }

    [CustomEditor(typeof(CardDefinition))]
    public class CardInspector : ZhInspector
    {
        protected override void DrawFields()
        {
            Field("displayName", "名称");
            Field("description", "效果描述", "牌面上显示的文字。改这里只改文字，不改实际结算。");
            Field("patienceCost", "耐心消耗");
            Field("drawCount", "抽牌数量");
            Field("endDealEarly", "提前结束交易");
            Field("isPressureCard", "压力牌");
            Field("freeIfFirstThisTurn", "本回合第一张时费用为 0");
            Field("isStarter", "进入初始牌库", "勾选后出现在开局组牌里。取消后这张牌不会进入初始选择。");
            Field("effects", "效果");
        }
    }

    [CustomEditor(typeof(EffectDefinition))]
    public class EffectInspector : ZhInspector
    {
        protected override void DrawFields()
        {
            Field("displayName", "名称");
            Field("effectType", "类型");
        }
    }

    [CustomEditor(typeof(BuffDefinition))]
    public class BuffInspector : ZhInspector
    {
        protected override void DrawFields()
        {
            Field("displayName", "名称");
            Field("description", "描述");
            Field("defaultTarget", "默认目标");
            Field("stackMode", "叠加方式");
            Field("defaultDuration", "默认持续回合");
            Field("trigger", "触发时机");
            Field("tickEffect", "触发时调用的效果");
            Field("magnitudePerStack", "每层数值");
            Field("interestPercent", "兴趣倍率（%）");
            Field("shieldPenaltyPerStack", "每层减少的护盾");
            Field("shieldBonusPerStack", "每层增加的护盾");
            Field("stageRequirementPercent", "阶段所需兴趣（%）");
        }
    }

    [CustomEditor(typeof(CustomerDefinition))]
    public class CustomerInspector : ZhInspector
    {
        protected override void DrawFields()
        {
            if (GUILayout.Button("在敌人编辑器中打开"))
                EnemyEditorWindow.Open((CustomerDefinition)target);
            Field("displayName", "名称");
            Field("discountMinPercent", "开局心理价下限（占成本价 %）");
            Field("discountMaxPercent", "开局心理价上限（占成本价 %）");
            Field("intents", "意图");
            Field("stages", "兴趣阶段");
        }

        protected override void DrawPreview()
        {
            var customer = (CustomerDefinition)target;
            var builder = new StringBuilder();
            int total = 0;
            if (customer.intents != null)
            {
                for (int i = 0; i < customer.intents.Count; i++)
                {
                    if (customer.intents[i] != null && customer.intents[i].weight > 0)
                        total += customer.intents[i].weight;
                }

                for (int i = 0; i < customer.intents.Count; i++)
                {
                    IntentEntry intent = customer.intents[i];
                    if (intent == null)
                        continue;
                    int percent = total <= 0 ? 0 : Mathf.RoundToInt(intent.weight * 100f / total);
                    builder.Append(percent).Append("%  ").AppendLine(CardText.Intent(intent));
                }
            }

            if (customer.stages != null)
            {
                for (int i = 0; i < customer.stages.Count; i++)
                {
                    InterestStage stage = customer.stages[i];
                    if (stage == null)
                        continue;
                    builder.Append("兴趣 ")
                        .Append(stage.interestRequired)
                        .Append("：")
                        .Append(stage.stageName)
                        .Append(" +")
                        .Append(stage.priceIncreasePercent)
                        .AppendLine("%");
                }
            }

            if (builder.Length > 0)
            {
                EditorGUILayout.Space(8f);
                EditorGUILayout.HelpBox(builder.ToString().TrimEnd(), MessageType.None);
            }
        }
    }

    [CustomEditor(typeof(ArtifactDefinition))]
    public class ArtifactInspector : ZhInspector
    {
        protected override void DrawFields()
        {
            Field("displayName", "名称");
            Field("description", "介绍");
            Field("costPrice", "成本价");
        }
    }

    [CustomEditor(typeof(DeckDefinition))]
    public class DeckInspector : ZhInspector
    {
        protected override void DrawFields()
        {
            Field("displayName", "名称");
            Field("entries", "牌");
        }

        protected override void DrawPreview()
        {
            var deck = (DeckDefinition)target;
            if (deck.entries == null)
                return;
            for (int i = 0; i < deck.entries.Count; i++)
            {
                DeckEntry entry = deck.entries[i];
                if (entry != null && entry.card != null && entry.card.isPressureCard)
                {
                    EditorGUILayout.HelpBox("套牌里有压力牌「" + entry.card.displayName + "」。发牌时会跳过它，请改放到压力牌池。", MessageType.Warning);
                }
            }
        }
    }

    [CustomEditor(typeof(PressurePoolDefinition))]
    public class PressurePoolInspector : ZhInspector
    {
        protected override void DrawFields()
        {
            Field("displayName", "名称");
            Field("entries", "压力牌");
        }
    }

    [CustomEditor(typeof(BattleSetup))]
    public class BattleSetupInspector : ZhInspector
    {
        protected override void DrawFields()
        {
            Field("rules", "全局规则");
            Field("artifact", "文玩");
            Field("deck", "默认套牌");
            Field("pressurePool", "压力牌池");
            Field("customer", "顾客");
            Field("cardChoices", "开局可选卡牌");
            Field("buffGlossary", "效果词条", "用来认出牌面和悬停说明里的持续效果。说明用 Buff 上的描述。");
        }
    }
}
