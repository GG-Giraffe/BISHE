using System.Text;

namespace DealGame
{
    public static class CardText
    {
        public static string Describe(CardDefinition card)
        {
            if (card == null)
                return "没有卡牌";

            var builder = new StringBuilder();
            if (card.isPressureCard)
            {
                builder.AppendLine("压力牌。回合结束时结算，然后消失。不能打出。");
            }
            else
            {
                builder.Append("消耗 ").Append(card.patienceCost).AppendLine(" 耐心");
                if (card.freeIfFirstThisTurn)
                    builder.AppendLine("若是本回合打出的第一张牌，费用变为 0");
                if (card.drawCount > 0)
                    builder.Append("抽 ").Append(card.drawCount).AppendLine(" 张");
            }

            if (card.effects != null)
            {
                for (int i = 0; i < card.effects.Count; i++)
                {
                    string line = DescribeBinding(card.effects[i]);
                    if (!string.IsNullOrEmpty(line))
                        builder.AppendLine(line);
                }
            }

            if (card.endDealEarly)
                builder.AppendLine("结算后结束交易");

            return builder.ToString().TrimEnd();
        }

        public static string DescribeBinding(EffectBinding binding)
        {
            if (binding == null || binding.effect == null)
                return string.Empty;

            int magnitude = binding.magnitude;
            switch (binding.effect.effectType)
            {
                case EffectType.GainShield:
                    return TargetName(binding.target) + "获得 " + magnitude + " 点护盾";
                case EffectType.GainInterest:
                    return "获得 " + magnitude + " 点兴趣";
                case EffectType.ReduceInterest:
                    return "兴趣减少 " + magnitude;
                case EffectType.ApplyBuff:
                    string buffName = binding.buff != null ? binding.buff.displayName : "Buff";
                    int stacks = binding.stacks < 1 ? 1 : binding.stacks;
                    string life = binding.duration <= 0 ? "永久" : binding.duration + " 回合";
                    return "对" + TargetName(binding.target) + "施加 " + buffName + " " + stacks + " 层，" + life;
                case EffectType.GainPatience:
                    return "耐心 +" + magnitude;
                case EffectType.DoubleNextInterest:
                    int times = magnitude < 2 ? 2 : magnitude;
                    return "下一张打出的牌，产生的兴趣 ×" + times;
                case EffectType.ReduceShield:
                    return TargetName(binding.target) + "护盾减少 " + magnitude;
                case EffectType.ReducePrice:
                    return binding.priceMode == PriceChangeMode.Flat
                        ? "价格下降 " + magnitude
                        : "价格下降 " + magnitude + "%";
                case EffectType.GainPatienceIfFirst:
                    return "作为回合第一张牌时，耐心 +" + magnitude;
                case EffectType.LosePatience:
                    return "耐心 -" + magnitude;
                default:
                    return binding.effect.displayName;
            }
        }

        public static string Intent(IntentEntry intent)
        {
            if (intent == null)
                return "观望";

            switch (intent.intentType)
            {
                case IntentType.GainShield:
                    return "获得 " + intent.value + " 点护盾";
                case IntentType.ApplyPressure:
                    return "施加 " + intent.value + " 点压力";
                case IntentType.ReducePrice:
                    return intent.priceMode == PriceChangeMode.Percent
                        ? "降价 " + intent.value + "%"
                        : "降价 " + intent.value;
                case IntentType.ApplyBuff:
                    string buffName = intent.buff != null ? intent.buff.displayName : "负面效果";
                    int stacks = intent.stacks < 1 ? 1 : intent.stacks;
                    string life = intent.duration <= 0 ? "永久" : intent.duration + " 回合";
                    return "施加" + buffName + " " + stacks + " 层，" + life;
                default:
                    return "观望";
            }
        }

        public static string TargetName(BuffTarget target)
        {
            return target == BuffTarget.Customer ? "顾客" : "玩家";
        }
    }
}
