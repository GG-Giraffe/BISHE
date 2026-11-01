using System;
using UnityEngine;

namespace DealGame
{
    [Serializable]
    public class EffectBinding
    {
        public EffectDefinition effect;
        public int magnitude;
        public BuffTarget target = BuffTarget.Player;
        public BuffDefinition buff;
        public int stacks = 1;
        public int duration = 1;
        public PriceChangeMode priceMode = PriceChangeMode.Percent;
    }

    [CreateAssetMenu(menuName = "文玩交易/效果", fileName = "效果")]
    public class EffectDefinition : ScriptableObject
    {
        public string displayName = "新效果";
        public EffectType effectType = EffectType.GainInterest;
    }
}
