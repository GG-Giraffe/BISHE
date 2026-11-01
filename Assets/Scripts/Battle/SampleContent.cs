using System.Collections.Generic;
using UnityEngine;

namespace DealGame
{
    public class ContentGraph
    {
        public BattleSetup Setup;
        public readonly List<ScriptableObject> Assets = new List<ScriptableObject>();
    }

    public static class SampleContent
    {
        public static ContentGraph CreateInMemory()
        {
            var graph = new ContentGraph();

            var shield = Effect("获得护盾", EffectType.GainShield);
            var interest = Effect("获得兴趣", EffectType.GainInterest);
            var applyBuff = Effect("施加Buff", EffectType.ApplyBuff);
            var reduce = Effect("减少兴趣", EffectType.ReduceInterest);
            var patience = Effect("获得耐心", EffectType.GainPatience);
            var nextInterest = Effect("下张兴趣翻倍", EffectType.DoubleNextInterest);
            var loseShield = Effect("减少护盾", EffectType.ReduceShield);
            var cutPrice = Effect("降低价格", EffectType.ReducePrice);
            var firstPatience = Effect("首张额外耐心", EffectType.GainPatienceIfFirst);
            Track(graph, shield, interest, applyBuff, reduce, patience, nextInterest, loseShield, cutPrice, firstPatience);

            var doubt = ScriptableObject.CreateInstance<BuffDefinition>();
            doubt.name = "心疑";
            doubt.displayName = "心疑";
            doubt.description = "回合开始时，兴趣下降。";
            doubt.defaultTarget = BuffTarget.Player;
            doubt.stackMode = BuffStackMode.Intensity;
            doubt.defaultDuration = 2;
            doubt.trigger = BuffTrigger.TurnStart;
            doubt.tickEffect = reduce;
            doubt.magnitudePerStack = 2;
            var fond = Buff("心动", "客人产生的兴趣增加25%", BuffTarget.Customer, 125, 0);
            var doubtPrice = Buff("质疑", "客人产生的兴趣减少25%", BuffTarget.Customer, 75, 0);
            var timid = Buff("心虚", "自身出牌产生的护盾值减少X（X为层数）", BuffTarget.Player, 0, 1);
            var confident = Buff("自信", "自身出牌产生的护盾值增加X（X为层数）", BuffTarget.Player, 0, 0, 1);
            var weighing = Buff("考虑中", "客人的兴趣上限降低40%", BuffTarget.Customer, 0, 0, 0, 60);
            Track(graph, doubt, fond, doubtPrice, timid, confident, weighing);

            var close = Card("成交", "提升8点兴趣，提前结束交易", 0, 0, true, false, true);
            close.displayName = "成交！";
            close.effects.Add(Bind(interest, 8));
            var goods = Card("都是好货", "提升8点兴趣", 1, 0, false, false, true);
            goods.effects.Add(Bind(interest, 8));
            var consider = Card("考虑考虑", "获得3层护盾", 1, 0, false, false, true);
            consider.effects.Add(Bind(shield, 3));
            var look = Card("再看看呗", "抽一张牌", 1, 1, false, false, true);
            var think = Card("思考", "获得3层护盾，抽2张牌", 2, 2, false, false, true);
            think.effects.Add(Bind(shield, 3));
            var boast = Card("自慢", "增加1回合耐心，作为回合第一张牌时获得耐心加1", 0, 0, false, false, true);
            boast.effects.Add(Bind(patience, 1));
            boast.effects.Add(Bind(firstPatience, 1));
            var coax = Card("循循善诱", "下一张牌的产生的兴趣翻倍", 1, 0, false, false, true);
            coax.effects.Add(Bind(nextInterest, 2));
            var regular = Card("都是熟客", "施加\"心动\"效果两个回合", 2, 0, false, false, true);
            regular.effects.Add(BindBuff(applyBuff, fond, BuffTarget.Customer, 1, 2));
            var hard = Card("故作为难", "古玩的价格下降10%，对顾客施加\"考虑中\"两回合", 2, 0, false, false, true);
            hard.effects.Add(new EffectBinding
            {
                effect = cutPrice,
                magnitude = 10,
                target = BuffTarget.Customer,
                priceMode = PriceChangeMode.Percent,
                stacks = 1,
                duration = 1,
            });
            hard.effects.Add(BindBuff(applyBuff, weighing, BuffTarget.Customer, 1, 2));
            var fake = Card("真的假的", "无法被打出，回合结束时存在于手牌则玩家护盾减少3", 0, 0, false, true, false);
            fake.displayName = "真的假的?";
            fake.effects.Add(Bind(loseShield, 3));
            var uneasy = Card("不安", "无法被打出，回合结束时存在于手牌则获得状态\"心虚\"两回合", 0, 0, false, true, false);
            uneasy.effects.Add(BindBuff(applyBuff, timid, BuffTarget.Player, 1, 2));
            Track(graph, close, goods, consider, look, think, boast, coax, regular, hard, fake, uneasy);

            var walnut = Artifact("核桃对", "一对闷尖核桃，包浆已经养出来了。", 800);
            var bracelet = Artifact("竹节手串", "老竹车的节，上手很轻。", 500);
            Track(graph, walnut, bracelet);

            var customer = ScriptableObject.CreateInstance<CustomerDefinition>();
            customer.name = "老客";
            customer.displayName = "老客";
            customer.discountMinPercent = 40;
            customer.discountMaxPercent = 70;
            customer.intents.Add(Intent(IntentType.GainShield, 5, 3));
            customer.intents.Add(Intent(IntentType.ApplyPressure, 4, 3));
            customer.intents.Add(new IntentEntry
            {
                intentType = IntentType.ReducePrice,
                value = 8,
                weight = 2,
                priceMode = PriceChangeMode.Percent,
            });
            customer.intents.Add(new IntentEntry
            {
                intentType = IntentType.ApplyBuff,
                weight = 2,
                buff = doubt,
                stacks = 1,
                duration = 2,
            });
            customer.stages.Add(Stage("看上眼", 4, 8f));
            customer.stages.Add(Stage("爱不释手", 9, 10f));
            customer.stages.Add(Stage("非要不可", 15, 12f));
            Track(graph, customer);

            var deck = ScriptableObject.CreateInstance<DeckDefinition>();
            deck.name = "开局套牌";
            deck.displayName = "开局套牌";
            Track(graph, deck);

            var pool = ScriptableObject.CreateInstance<PressurePoolDefinition>();
            pool.name = "压力牌池";
            pool.displayName = "压力牌池";
            pool.entries.Add(new PressureEntry { card = fake, weight = 1 });
            pool.entries.Add(new PressureEntry { card = uneasy, weight = 1 });
            Track(graph, pool);

            var rules = ScriptableObject.CreateInstance<BattleRules>();
            rules.name = "全局规则";
            rules.startingPatience = 14;
            rules.firstTurnDrawCount = 5;
            rules.laterTurnDrawCount = 4;
            rules.handLimit = 0;
            rules.endTurnPatienceBase = 1;
            rules.endTurnPatienceIncrease = 1;
            rules.pressureChancePerPoint = 0.12f;
            rules.pressureChanceCap = 0.55f;
            rules.markupPercents = new List<int> { 30, 60, 100 };
            Track(graph, rules);

            var setup = ScriptableObject.CreateInstance<BattleSetup>();
            setup.name = "对局配置";
            setup.rules = rules;
            setup.artifact = walnut;
            setup.deck = deck;
            setup.pressurePool = pool;
            setup.customer = customer;
            setup.cardChoices.Add(close);
            setup.cardChoices.Add(goods);
            setup.cardChoices.Add(consider);
            setup.cardChoices.Add(look);
            setup.cardChoices.Add(think);
            setup.cardChoices.Add(coax);
            setup.cardChoices.Add(boast);
            setup.cardChoices.Add(regular);
            setup.cardChoices.Add(hard);
            setup.buffGlossary.Add(fond);
            setup.buffGlossary.Add(doubtPrice);
            setup.buffGlossary.Add(timid);
            setup.buffGlossary.Add(confident);
            setup.buffGlossary.Add(weighing);
            setup.buffGlossary.Add(doubt);
            Track(graph, setup);
            graph.Setup = setup;
            return graph;
        }

        static void Track(ContentGraph graph, params ScriptableObject[] assets)
        {
            for (int i = 0; i < assets.Length; i++)
                graph.Assets.Add(assets[i]);
        }

        static EffectDefinition Effect(string name, EffectType type)
        {
            var effect = ScriptableObject.CreateInstance<EffectDefinition>();
            effect.name = name;
            effect.displayName = name;
            effect.effectType = type;
            return effect;
        }

        static CardDefinition Card(string name, string description, int cost, int draw, bool endDeal, bool pressure, bool starter)
        {
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            card.name = name;
            card.displayName = name;
            card.description = description;
            card.patienceCost = cost;
            card.drawCount = draw;
            card.endDealEarly = endDeal;
            card.isPressureCard = pressure;
            card.isStarter = starter;
            return card;
        }

        static BuffDefinition Buff(string name, string description, BuffTarget target, int interestPercent, int shieldPenalty, int shieldBonus = 0, int stagePercent = 0)
        {
            var buff = ScriptableObject.CreateInstance<BuffDefinition>();
            buff.name = name;
            buff.displayName = name;
            buff.description = description;
            buff.defaultTarget = target;
            buff.stackMode = BuffStackMode.Intensity;
            buff.defaultDuration = 2;
            buff.trigger = BuffTrigger.TurnStart;
            buff.interestPercent = interestPercent;
            buff.shieldPenaltyPerStack = shieldPenalty;
            buff.shieldBonusPerStack = shieldBonus;
            buff.stageRequirementPercent = stagePercent;
            return buff;
        }

        static EffectBinding Bind(EffectDefinition effect, int magnitude)
        {
            return new EffectBinding
            {
                effect = effect,
                magnitude = magnitude,
                target = BuffTarget.Player,
                stacks = 1,
                duration = 1,
            };
        }

        static EffectBinding BindBuff(EffectDefinition effect, BuffDefinition buff, BuffTarget target, int stacks, int duration)
        {
            return new EffectBinding
            {
                effect = effect,
                magnitude = 0,
                target = target,
                buff = buff,
                stacks = stacks,
                duration = duration,
            };
        }

        static ArtifactDefinition Artifact(string name, string description, int cost)
        {
            var artifact = ScriptableObject.CreateInstance<ArtifactDefinition>();
            artifact.name = name;
            artifact.displayName = name;
            artifact.description = description;
            artifact.costPrice = cost;
            return artifact;
        }

        static IntentEntry Intent(IntentType type, int value, int weight)
        {
            return new IntentEntry
            {
                intentType = type,
                value = value,
                weight = weight,
                stacks = 1,
                duration = 1,
            };
        }

        static InterestStage Stage(string name, int interest, float percent)
        {
            return new InterestStage
            {
                stageName = name,
                interestRequired = interest,
                priceIncreasePercent = percent,
            };
        }
    }
}
