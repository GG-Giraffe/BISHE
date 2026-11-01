using System.Collections.Generic;
using UnityEngine;

namespace DealGame
{
    [CreateAssetMenu(menuName = "文玩交易/对局配置", fileName = "对局配置")]
    public class BattleSetup : ScriptableObject
    {
        public BattleRules rules;
        public ArtifactDefinition artifact;
        public DeckDefinition deck;
        public PressurePoolDefinition pressurePool;
        public CustomerDefinition customer;
        [Tooltip("开局可以放进牌库的牌。压力牌不要放在这里。")]
        public List<CardDefinition> cardChoices = new List<CardDefinition>();
        [Tooltip("对战左上角「效果说明」里显示的持续效果。说明文字用各自 Buff 上的描述。")]
        public List<BuffDefinition> buffGlossary = new List<BuffDefinition>();
    }
}
