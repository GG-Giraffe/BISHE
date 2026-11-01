using System;
using System.Collections.Generic;
using UnityEngine;

namespace DealGame
{
    [Serializable]
    public class DeckEntry
    {
        public CardDefinition card;
        public int count = 1;
    }

    [CreateAssetMenu(menuName = "文玩交易/套牌", fileName = "套牌")]
    public class DeckDefinition : ScriptableObject
    {
        public string displayName = "套牌";
        public List<DeckEntry> entries = new List<DeckEntry>();
    }
}
