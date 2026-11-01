using System;
using System.Collections.Generic;
using UnityEngine;

namespace DealGame
{
    [Serializable]
    public class IntentEntry
    {
        public IntentType intentType = IntentType.ApplyPressure;
        public int value = 1;
        public int weight = 1;
        public PriceChangeMode priceMode = PriceChangeMode.Percent;
        public BuffDefinition buff;
        public int stacks = 1;
        public int duration = 1;
    }

    [Serializable]
    public class InterestStage
    {
        public string stageName = "新阶段";
        public int interestRequired = 5;
        [Tooltip("心理预期价乘上这个百分比。")]
        public float priceIncreasePercent = 5f;
    }

    [CreateAssetMenu(menuName = "文玩交易/顾客", fileName = "顾客")]
    public class CustomerDefinition : ScriptableObject
    {
        public string displayName = "顾客";
        [Tooltip("开局心理价占成本价的百分比下限。100 等于成本价，低于 100 就低于成本价。")]
        public int discountMinPercent = 40;
        [Tooltip("开局心理价占成本价的百分比上限。可以高于 100。")]
        public int discountMaxPercent = 70;
        public List<IntentEntry> intents = new List<IntentEntry>();
        public List<InterestStage> stages = new List<InterestStage>();
    }
}
