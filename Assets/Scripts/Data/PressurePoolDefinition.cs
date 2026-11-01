using System;
using System.Collections.Generic;
using UnityEngine;

namespace DealGame
{
    [Serializable]
    public class PressureEntry
    {
        public CardDefinition card;
        public int weight = 1;
    }

    [CreateAssetMenu(menuName = "文玩交易/压力牌池", fileName = "压力牌池")]
    public class PressurePoolDefinition : ScriptableObject
    {
        public string displayName = "压力牌池";
        public List<PressureEntry> entries = new List<PressureEntry>();
    }
}
