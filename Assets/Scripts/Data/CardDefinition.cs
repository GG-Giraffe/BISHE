using System.Collections.Generic;
using UnityEngine;

namespace DealGame
{
    [CreateAssetMenu(menuName = "文玩交易/卡牌", fileName = "卡牌")]
    public class CardDefinition : ScriptableObject
    {
        public string displayName = "新卡牌";
        [TextArea(2, 5)]
        [Tooltip("牌面上显示的效果文字。只影响显示，不改变实际结算。")]
        public string description;
        public int patienceCost = 1;
        [Tooltip("打出后额外抽牌。0 表示不抽。")]
        public int drawCount;
        public bool endDealEarly;
        [Tooltip("压力牌不进套牌，不能打出。玩家回合结束时结算效果，然后消失。")]
        public bool isPressureCard;
        [Tooltip("勾选后，若它是本回合打出的第一张牌，费用变为 0。判定发生在能不能打出之前。")]
        public bool freeIfFirstThisTurn;
        [Tooltip("勾选后出现在开局组牌里。取消后这张牌不会进入初始选择。")]
        public bool isStarter;
        public List<EffectBinding> effects = new List<EffectBinding>();
    }
}
