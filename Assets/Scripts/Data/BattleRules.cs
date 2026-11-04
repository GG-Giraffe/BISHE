using System.Collections.Generic;
using UnityEngine;

namespace DealGame
{
    [CreateAssetMenu(menuName = "文玩交易/全局规则", fileName = "全局规则")]
    public class BattleRules : ScriptableObject
    {
        public int startingPatience = 14;
        public int firstTurnDrawCount = 5;
        public int laterTurnDrawCount = 4;
        [Tooltip("0 表示手牌无上限。达到上限后停止抽牌。")]
        public int handLimit;
        public int endTurnPatienceBase = 1;
        public int endTurnPatienceIncrease = 1;
        [Tooltip("每有 1 点压力，抽牌时抽到压力牌的几率提高这个比例。0.1 表示 10%。")]
        [Range(0f, 1f)] public float pressureChancePerPoint = 0.1f;
        [Range(0f, 1f)] public float pressureChanceCap = 0.55f;
        public List<int> markupPercents = new List<int> { 30, 60, 100 };
        [Tooltip("开局组牌时，每种牌最多放几张。0 按 4 张算。")]
        public int maxCopiesPerCard = 4;
        [Tooltip("开局组牌时，牌库最多一共几张。0 按 20 张算。")]
        public int maxDeckSize = 20;

        public int CopyLimit => maxCopiesPerCard > 0 ? maxCopiesPerCard : 4;
        public int DeckLimit => maxDeckSize > 0 ? maxDeckSize : 20;
    }
}
