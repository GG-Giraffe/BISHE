namespace DealGame
{
    public enum EffectType
    {
        [UnityEngine.InspectorName("获得护盾")] GainShield = 0,
        [UnityEngine.InspectorName("获得兴趣")] GainInterest = 1,
        [UnityEngine.InspectorName("施加 Buff")] ApplyBuff = 2,
        [UnityEngine.InspectorName("减少兴趣")] ReduceInterest = 3,
        [UnityEngine.InspectorName("获得耐心")] GainPatience = 4,
        [UnityEngine.InspectorName("下张兴趣翻倍")] DoubleNextInterest = 5,
        [UnityEngine.InspectorName("减少护盾")] ReduceShield = 6,
        [UnityEngine.InspectorName("降低价格")] ReducePrice = 7,
        [UnityEngine.InspectorName("首张额外耐心")] GainPatienceIfFirst = 8,
        [UnityEngine.InspectorName("减少耐心")] LosePatience = 9,
    }

    public enum BuffTarget
    {
        [UnityEngine.InspectorName("玩家")] Player = 0,
        [UnityEngine.InspectorName("顾客")] Customer = 1,
    }

    public enum BuffStackMode
    {
        [UnityEngine.InspectorName("叠层数")] Intensity = 0,
        [UnityEngine.InspectorName("叠回合")] Duration = 1,
    }

    public enum BuffTrigger
    {
        [UnityEngine.InspectorName("回合开始")] TurnStart = 0,
        [UnityEngine.InspectorName("回合结束")] TurnEnd = 1,
        [UnityEngine.InspectorName("顾客行动时")] OnCustomerAct = 2,
        [UnityEngine.InspectorName("进入兴趣阶段")] OnStageReached = 3,
    }

    public enum IntentType
    {
        [UnityEngine.InspectorName("自加护盾")] GainShield = 0,
        [UnityEngine.InspectorName("压力玩家")] ApplyPressure = 1,
        [UnityEngine.InspectorName("施加负面 Buff")] ApplyBuff = 2,
        [UnityEngine.InspectorName("直接降价")] ReducePrice = 3,
    }

    public enum PriceChangeMode
    {
        [UnityEngine.InspectorName("百分比")] Percent = 0,
        [UnityEngine.InspectorName("固定值")] Flat = 1,
    }
}
