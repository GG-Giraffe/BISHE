using UnityEngine;

namespace DealGame
{
    [CreateAssetMenu(menuName = "文玩交易/Buff", fileName = "Buff")]
    public class BuffDefinition : ScriptableObject
    {
        public string displayName = "新 Buff";
        [TextArea(2, 4)] public string description;
        public BuffTarget defaultTarget = BuffTarget.Player;
        public BuffStackMode stackMode = BuffStackMode.Intensity;
        [Tooltip("还能赶上几次「回合开始」。当前回合里尚未发生的时机也会生效。0 表示永久。")]
        public int defaultDuration = 1;
        public BuffTrigger trigger = BuffTrigger.TurnStart;
        public EffectDefinition tickEffect;
        public int magnitudePerStack = 1;
        [Tooltip("大于 0 且不是 100 时，顾客身上的这个 Buff 会把打出的兴趣乘一次这个百分比。125 是 1.25 倍，75 是 0.75 倍。不随层数再乘。")]
        public int interestPercent;
        [Tooltip("大于 0 时，每层使玩家从卡牌获得的护盾减少这么多，减完最低为 0。")]
        public int shieldPenaltyPerStack;
        [Tooltip("大于 0 时，每层使玩家从卡牌获得的护盾增加这么多。")]
        public int shieldBonusPerStack;
        [Tooltip("大于 0 且不是 100 时，顾客身上的这个 Buff 把各阶段所需兴趣乘这个百分比。60 表示所需兴趣降到六成。不随层数再乘。已有兴趣会立刻重新判断阶段。")]
        public int stageRequirementPercent;
    }
}
