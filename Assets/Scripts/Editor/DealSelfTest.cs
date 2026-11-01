using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace DealGame.EditorTools
{
    public static class DealSelfTest
    {
        [MenuItem("文玩交易/运行逻辑自测")]
        public static void RunFromMenu()
        {
            string report = RunCore(out bool ok);
            Debug.Log(report);
            EditorUtility.DisplayDialog("逻辑自测", ok ? "通过" : "有失败，详见 Console", "好");
        }

        public static void RunBatch()
        {
            string report = RunCore(out bool ok);
            Debug.Log(report);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        internal static string RunCore(out bool ok)
        {
            var failures = new StringBuilder();
            int passed = 0;
            void Check(bool condition, string name)
            {
                if (condition)
                {
                    passed++;
                    return;
                }

                failures.AppendLine("失败 " + name);
            }

            void Eq(int actual, int expected, string name)
            {
                Check(actual == expected, name + " 实际 " + actual + " 期望 " + expected);
            }

            Check(PriceMath.List(800, 60) == 1280, "标价 800 加价 60%");
            Check(PriceMath.Psyche(1000, 20, 20, new System.Random(1)) == 200, "心理价是成本价的百分之二十");
            Check(PriceMath.Psyche(800, 50, 50, new System.Random(1)) == 400, "心理价可以低于成本价");
            Check(PriceMath.Psyche(800, 150, 150, new System.Random(1)) == 1200, "心理价也可以高于成本价");

            Eq(PartialShieldInterest(), 2, "护盾抵消后兴趣");
            Eq(PartialShieldLeft(), 5, "兴趣打不穿时护盾剩余");
            Eq(SequentialInterest(), 1, "两段兴趣依次扣护盾");
            Eq(StagePrice(), 1210, "连跨两段价格连乘");
            Eq(StageNotAgain(), 1210, "已触发阶段不重复涨价");
            Eq(InterestDropKeepsPrice(), 1210, "兴趣下降不回价格");
            Eq(InterestDropValue(), 0, "兴趣可以被减到 0");
            Check(CannotPlayExpensive(), "费用高于耐心不能打出");
            Check(ExactPatienceSkipsCustomer(), "耐心被牌扣光后顾客不再降价");
            Check(PressureAbsorbedOnce(), "护盾按点抵消压力，下一回合开始才清护盾");
            Check(EndTurnCostEscalates(), "结束回合的耐心逐回合增加，扣光后顾客不再行动");
            Check(EndDealKeepsPatience(), "结束交易不扣耐心、不弃牌");
            Check(PlayedCardGoesToDiscard(), "打出的牌进入弃牌区");
            Check(ReshuffleDiscard(), "牌库空时弃牌洗回");
            Check(PressureDoesNotConsumeDeck(), "压力牌占用抽牌名额且不消耗牌库");
            Check(PressureResolvesThenVanishes(), "压力牌在回合结束生效后消失");
            Check(HandLimitStopsDraw(), "手牌上限到了就停止抽牌");
            Check(BuffLastsOneTurnStart(), "持续 1 回合的 Buff 能赶上一次回合开始");
            Check(FirstCardIsFree(), "本回合第一张费用为 0 的牌，第二张恢复原费用");
            Eq(BoastFirstPatience(), 7, "自慢第一张多给 1 点耐心");
            Eq(BoastLaterPatience(), 8, "自慢之后只给 1 点耐心");
            Eq(ConsideringOpensLastStage(), 1008, "让价 10% 后考虑中把已有兴趣送进最高档");
            Check(ConsideringLimitText(), "考虑中期间阶段上限跟着降低，结束后恢复");
            Eq(ConfidentShield(), 5, "自信按层数增加出牌护盾");
            Eq(DoubledThenFondness(), 20, "先翻倍再乘心动");
            Eq(FondnessRounds(), 4, "心动一点二五倍四舍五入");
            Eq(TimidShieldFloor(), 0, "心虚把卡牌护盾减到 0");
            Eq(TimidShieldRemainder(), 3, "心虚按层数减少护盾");
            Check(PressureCutsShieldBeforeCustomer(), "压力牌先削护盾，顾客压力再按剩余护盾抵消");
            Eq(PatienceFromCard(), 7, "卡牌可以增加耐心");
            Check(ChosenDeckReplacesAsset(), "开局自选牌库替换默认套牌");

            ok = failures.Length == 0;
            if (ok)
                return "逻辑自测通过 " + passed + " 项";
            return "逻辑自测失败\n" + failures + "\n通过 " + passed + " 项";
        }

        static int PartialShieldInterest()
        {
            BattleEngine engine = Engine(draw: 0);
            engine.Begin(0, 100);
            engine.State.CustomerShield = 3;
            engine.State.Hand.Add(Instance(InterestCard(5)));
            engine.PlayCard(0);
            return engine.State.Interest;
        }

        static int PartialShieldLeft()
        {
            BattleEngine engine = Engine(draw: 0);
            engine.Begin(0, 100);
            engine.State.CustomerShield = 8;
            engine.State.Hand.Add(Instance(InterestCard(3)));
            engine.PlayCard(0);
            return engine.State.CustomerShield;
        }

        static int SequentialInterest()
        {
            var card = InterestCard(3);
            card.effects.Add(Bind(card.effects[0].effect, 3));
            BattleEngine engine = Engine(draw: 0);
            engine.Begin(0, 100);
            engine.State.CustomerShield = 5;
            engine.State.Hand.Add(Instance(card));
            engine.PlayCard(0);
            return engine.State.Interest;
        }

        static int StagePrice()
        {
            BattleEngine engine = Engine(draw: 0, stageA: 5, stageB: 6);
            engine.Begin(0, 100);
            engine.State.CurrentPrice = 1000;
            engine.State.Hand.Add(Instance(InterestCard(6)));
            engine.PlayCard(0);
            return engine.State.CurrentPrice;
        }

        static int StageNotAgain()
        {
            BattleEngine engine = Engine(draw: 0, stageA: 5, stageB: 6);
            engine.Begin(0, 100);
            engine.State.CurrentPrice = 1000;
            engine.State.Hand.Add(Instance(InterestCard(6)));
            engine.State.Hand.Add(Instance(InterestCard(6)));
            engine.PlayCard(0);
            engine.PlayCard(0);
            return engine.State.CurrentPrice;
        }

        static int InterestDropKeepsPrice()
        {
            BattleEngine engine = Engine(draw: 0, stageA: 5, stageB: 6);
            engine.Begin(0, 100);
            engine.State.CurrentPrice = 1000;
            engine.State.Hand.Add(Instance(InterestCard(6)));
            engine.State.Hand.Add(Instance(ReduceCard(20)));
            engine.PlayCard(0);
            engine.PlayCard(0);
            return engine.State.CurrentPrice;
        }

        static int InterestDropValue()
        {
            BattleEngine engine = Engine(draw: 0, stageA: 5, stageB: 6);
            engine.Begin(0, 100);
            engine.State.Hand.Add(Instance(InterestCard(6)));
            engine.State.Hand.Add(Instance(ReduceCard(20)));
            engine.PlayCard(0);
            engine.PlayCard(0);
            return engine.State.Interest;
        }

        static bool CannotPlayExpensive()
        {
            BattleEngine engine = Engine(draw: 0);
            engine.Begin(0, 100);
            engine.State.Patience = 1;
            var card = InterestCard(1);
            card.patienceCost = 2;
            engine.State.Hand.Add(Instance(card));
            string message = engine.PlayCard(0);
            return engine.LastActionRejected
                && engine.State.Hand.Count == 1
                && engine.State.Patience == 1
                && message.Contains("不能打出");
        }

        static bool ExactPatienceSkipsCustomer()
        {
            BattleEngine engine = Engine(draw: 0, stageA: 5, stageB: 100);
            engine.Begin(0, 100);
            engine.State.Patience = 1;
            engine.State.CurrentPrice = 1000;
            engine.State.CurrentIntent = new IntentEntry
            {
                intentType = IntentType.ReducePrice,
                value = 50,
                priceMode = PriceChangeMode.Percent,
                weight = 1,
            };
            var card = InterestCard(5);
            card.patienceCost = 1;
            engine.State.Hand.Add(Instance(card));
            engine.PlayCard(0);
            return engine.State.DealEnded
                && engine.State.CurrentPrice == 1100
                && engine.State.EndReason == "耐心耗尽";
        }

        static bool PressureAbsorbedOnce()
        {
            BattleEngine engine = Engine(draw: 0, endBase: 0, endGain: 0);
            engine.Begin(0, 100);
            engine.State.Patience = 10;
            engine.State.PlayerShield = 4;
            engine.State.CurrentIntent = new IntentEntry
            {
                intentType = IntentType.ApplyPressure,
                value = 10,
                weight = 1,
            };
            engine.EndTurn();
            return engine.State.Pressure == 6
                && engine.State.PlayerShield == 0
                && engine.State.PlayerTurnIndex == 2
                && !engine.State.DealEnded;
        }

        static bool EndTurnCostEscalates()
        {
            BattleEngine engine = Engine(draw: 0, endBase: 1, endGain: 1);
            engine.Begin(0, 100);
            engine.State.Patience = 3;
            engine.State.CurrentIntent = new IntentEntry
            {
                intentType = IntentType.ApplyPressure,
                value = 5,
                weight = 1,
            };
            engine.EndTurn();
            bool first = engine.State.Patience == 2
                && engine.State.Pressure == 5
                && engine.State.PlayerTurnIndex == 2
                && !engine.State.DealEnded;
            engine.EndTurn();
            bool second = engine.State.DealEnded
                && engine.State.Patience == 0
                && engine.State.Pressure == 5
                && engine.State.EndReason == "耐心耗尽";
            return first && second;
        }

        static bool EndDealKeepsPatience()
        {
            BattleEngine engine = Engine(draw: 0);
            engine.Begin(0, 100);
            engine.State.Patience = 8;
            engine.State.Hand.Add(Instance(InterestCard(1)));
            engine.EndDeal();
            return engine.State.DealEnded
                && engine.State.Patience == 8
                && engine.State.Hand.Count == 1
                && engine.State.EndReason == "主动结束交易";
        }

        static bool PlayedCardGoesToDiscard()
        {
            var card = InterestCard(1);
            card.patienceCost = 1;
            BattleEngine engine = Engine(draw: 0);
            engine.Begin(0, 100);
            engine.State.Patience = 5;
            engine.State.Hand.Add(Instance(card));
            engine.PlayCard(0);
            return engine.State.Hand.Count == 0
                && engine.State.Discard.Count == 1
                && engine.State.Discard[0].Definition == card;
        }

        static bool ReshuffleDiscard()
        {
            var card = InterestCard(0);
            card.patienceCost = 0;
            card.drawCount = 1;
            card.effects.Clear();
            BattleEngine engine = Engine(draw: 0);
            engine.Begin(0, 100);
            engine.State.Patience = 5;
            engine.State.Draw.Clear();
            engine.State.Hand.Add(Instance(card));
            engine.PlayCard(0);
            return engine.State.Hand.Count == 1
                && engine.State.Hand[0].Definition == card
                && engine.State.Discard.Count == 0;
        }

        static bool PressureDoesNotConsumeDeck()
        {
            var normal = InterestCard(1);
            var pressure = ReduceCard(3);
            pressure.isPressureCard = true;
            BattleEngine engine = Engine(draw: 0, laterDraw: 1, pressureChance: 1f, pressureCap: 1f, poolCard: pressure);
            engine.Begin(0, 100);
            engine.State.Draw.Clear();
            engine.State.Draw.Add(Instance(normal));
            engine.State.CurrentIntent = new IntentEntry
            {
                intentType = IntentType.ApplyPressure,
                value = 1,
                weight = 1,
            };
            engine.EndTurn();
            return engine.State.Draw.Count == 1
                && engine.State.Draw[0].Definition == normal
                && engine.State.Hand.Count == 1
                && engine.State.Hand[0].IsPressure;
        }

        static bool PressureResolvesThenVanishes()
        {
            var normal = InterestCard(1);
            var pressure = ReduceCard(3);
            pressure.isPressureCard = true;
            BattleEngine engine = Engine(draw: 0, laterDraw: 1, endBase: 0, endGain: 0, pressureChance: 1f, pressureCap: 1f, poolCard: pressure);
            engine.Begin(0, 100);
            engine.State.Draw.Clear();
            engine.State.Draw.Add(Instance(normal));
            engine.State.Pressure = 1;
            engine.State.CurrentIntent = new IntentEntry
            {
                intentType = IntentType.GainShield,
                value = 0,
                weight = 1,
            };
            engine.EndTurn();
            engine.State.Interest = 10;
            engine.EndTurn();
            bool vanished = true;
            for (int i = 0; i < engine.State.Discard.Count; i++)
            {
                if (engine.State.Discard[i].Definition == pressure)
                    vanished = false;
            }

            return engine.State.Interest == 7
                && engine.State.Draw.Count == 1
                && vanished;
        }

        static bool HandLimitStopsDraw()
        {
            var card = InterestCard(1);
            BattleEngine engine = Engine(draw: 5, handLimit: 2);
            var deck = engine.Setup.deck;
            deck.entries.Add(new DeckEntry { card = card, count = 10 });
            engine.Begin(0, 100);
            return engine.State.Hand.Count == 2 && engine.State.Draw.Count == 8;
        }

        static bool BuffLastsOneTurnStart()
        {
            var shield = ScriptableObject.CreateInstance<EffectDefinition>();
            shield.effectType = EffectType.GainShield;
            var buff = ScriptableObject.CreateInstance<BuffDefinition>();
            buff.displayName = "垫话";
            buff.trigger = BuffTrigger.TurnStart;
            buff.tickEffect = shield;
            buff.magnitudePerStack = 2;
            buff.defaultDuration = 1;
            BattleEngine engine = Engine(draw: 0, endBase: 0, endGain: 0);
            engine.Begin(0, 100);
            engine.State.Patience = 20;
            engine.State.Buffs.Add(new ActiveBuff
            {
                Definition = buff,
                Target = BuffTarget.Player,
                Stacks = 1,
                Remaining = 1,
                CountArmed = false,
            });
            engine.EndTurn();
            bool first = engine.State.PlayerShield == 2 && engine.State.Buffs.Count == 1;
            engine.EndTurn();
            bool second = engine.State.PlayerShield == 0 && engine.State.Buffs.Count == 0;
            return first && second;
        }

        static int BoastFirstPatience()
        {
            BattleEngine engine = BoastEngine();
            engine.PlayCard(0);
            return engine.State.Patience;
        }

        static int BoastLaterPatience()
        {
            BattleEngine engine = BoastEngine();
            engine.PlayCard(0);
            engine.PlayCard(0);
            return engine.State.Patience;
        }

        static BattleEngine BoastEngine()
        {
            var gain = ScriptableObject.CreateInstance<EffectDefinition>();
            gain.effectType = EffectType.GainPatience;
            var extra = ScriptableObject.CreateInstance<EffectDefinition>();
            extra.effectType = EffectType.GainPatienceIfFirst;
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            card.displayName = "自慢";
            card.patienceCost = 0;
            card.effects.Add(Bind(gain, 1));
            card.effects.Add(Bind(extra, 1));
            BattleEngine engine = Engine(draw: 0);
            engine.Begin(0, 100);
            engine.State.Patience = 5;
            engine.State.Hand.Add(Instance(card));
            engine.State.Hand.Add(Instance(card));
            return engine;
        }

        static int ConsideringOpensLastStage()
        {
            BattleEngine engine = Engine(draw: 0, stageA: 4, stageB: 9);
            engine.Setup.customer.stages[0].priceIncreasePercent = 8f;
            engine.Setup.customer.stages[1].priceIncreasePercent = 10f;
            engine.Setup.customer.stages.Add(new InterestStage
            {
                stageName = "丙",
                interestRequired = 15,
                priceIncreasePercent = 12f,
            });
            var cut = ScriptableObject.CreateInstance<EffectDefinition>();
            cut.effectType = EffectType.ReducePrice;
            var apply = ScriptableObject.CreateInstance<EffectDefinition>();
            apply.effectType = EffectType.ApplyBuff;
            var weighing = ScriptableObject.CreateInstance<BuffDefinition>();
            weighing.displayName = "考虑中";
            weighing.stageRequirementPercent = 60;
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            card.displayName = "故作为难";
            card.patienceCost = 0;
            card.effects.Add(Bind(cut, 10));
            var buffBind = Bind(apply, 0);
            buffBind.buff = weighing;
            buffBind.target = BuffTarget.Customer;
            buffBind.duration = 2;
            card.effects.Add(buffBind);
            engine.Begin(0, 1000);
            engine.State.Interest = 9;
            engine.State.StageTriggered[0] = true;
            engine.State.StageTriggered[1] = true;
            engine.State.CurrentPrice = 1000;
            engine.State.Hand.Add(Instance(card));
            engine.PlayCard(0);
            return engine.State.CurrentPrice;
        }

        static bool ConsideringLimitText()
        {
            BattleEngine engine = Engine(draw: 0, stageA: 4, stageB: 9);
            engine.Setup.customer.stages.Add(new InterestStage
            {
                stageName = "丙",
                interestRequired = 15,
                priceIncreasePercent = 12f,
            });
            var apply = ScriptableObject.CreateInstance<EffectDefinition>();
            apply.effectType = EffectType.ApplyBuff;
            var weighing = ScriptableObject.CreateInstance<BuffDefinition>();
            weighing.displayName = "考虑中";
            weighing.stageRequirementPercent = 60;
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            card.displayName = "故作为难";
            card.patienceCost = 0;
            var buffBind = Bind(apply, 0);
            buffBind.buff = weighing;
            buffBind.target = BuffTarget.Customer;
            buffBind.duration = 2;
            card.effects.Add(buffBind);
            engine.Begin(0, 1000);
            string before = engine.InterestText();
            engine.State.Hand.Add(Instance(card));
            engine.PlayCard(0);
            string first = engine.InterestText();
            engine.State.StageTriggered[0] = true;
            string second = engine.InterestText();
            engine.State.StageTriggered[1] = true;
            string third = engine.InterestText();
            engine.State.Buffs.Clear();
            string restored = engine.InterestText();
            return before.Contains("下一段 甲 4")
                && first.Contains("下一段 甲 3")
                && second.Contains("下一段 乙 6")
                && third.Contains("下一段 丙 9")
                && restored.Contains("下一段 丙 15");
        }

        static int ConfidentShield()
        {
            var confident = ScriptableObject.CreateInstance<BuffDefinition>();
            confident.shieldBonusPerStack = 1;
            var shield = ScriptableObject.CreateInstance<EffectDefinition>();
            shield.effectType = EffectType.GainShield;
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            card.displayName = "护";
            card.patienceCost = 0;
            card.effects.Add(Bind(shield, 3));
            BattleEngine engine = Engine(draw: 0);
            engine.Begin(0, 100);
            engine.State.Buffs.Add(new ActiveBuff
            {
                Definition = confident,
                Target = BuffTarget.Player,
                Stacks = 2,
                Remaining = 2,
                CountArmed = true,
            });
            engine.State.Hand.Add(Instance(card));
            engine.PlayCard(0);
            return engine.State.PlayerShield;
        }

        static bool FirstCardIsFree()
        {
            var card = InterestCard(1);
            card.patienceCost = 4;
            card.freeIfFirstThisTurn = true;
            BattleEngine engine = Engine(draw: 0);
            engine.Begin(0, 100);
            engine.State.Patience = 2;
            engine.State.Hand.Add(Instance(card));
            engine.State.Hand.Add(Instance(card));
            engine.PlayCard(0);
            bool first = !engine.LastActionRejected && engine.State.Patience == 2 && engine.State.Interest == 1;
            string blocked = engine.PlayCard(0);
            bool second = engine.LastActionRejected && engine.State.Hand.Count == 1 && blocked.Contains("不能打出");
            return first && second;
        }

        static int DoubledThenFondness()
        {
            var times = ScriptableObject.CreateInstance<EffectDefinition>();
            times.effectType = EffectType.DoubleNextInterest;
            var lure = ScriptableObject.CreateInstance<CardDefinition>();
            lure.displayName = "引";
            lure.patienceCost = 0;
            lure.effects.Add(Bind(times, 2));
            var fond = ScriptableObject.CreateInstance<BuffDefinition>();
            fond.interestPercent = 125;
            BattleEngine engine = Engine(draw: 0);
            engine.Begin(0, 100);
            engine.State.Patience = 5;
            engine.State.Buffs.Add(new ActiveBuff
            {
                Definition = fond,
                Target = BuffTarget.Customer,
                Stacks = 1,
                Remaining = 2,
                CountArmed = true,
            });
            engine.State.Hand.Add(Instance(lure));
            engine.State.Hand.Add(Instance(InterestCard(8)));
            engine.PlayCard(0);
            engine.PlayCard(0);
            return engine.State.Interest;
        }

        static int FondnessRounds()
        {
            var fond = ScriptableObject.CreateInstance<BuffDefinition>();
            fond.interestPercent = 125;
            BattleEngine engine = Engine(draw: 0);
            engine.Begin(0, 100);
            engine.State.Buffs.Add(new ActiveBuff
            {
                Definition = fond,
                Target = BuffTarget.Customer,
                Stacks = 2,
                Remaining = 2,
                CountArmed = true,
            });
            engine.State.Hand.Add(Instance(InterestCard(3)));
            engine.PlayCard(0);
            return engine.State.Interest;
        }

        static int TimidShieldFloor()
        {
            return ShieldAfterTimid(2, 3);
        }

        static int TimidShieldRemainder()
        {
            return ShieldAfterTimid(5, 2);
        }

        static int ShieldAfterTimid(int gained, int stacks)
        {
            var timid = ScriptableObject.CreateInstance<BuffDefinition>();
            timid.shieldPenaltyPerStack = 1;
            BattleEngine engine = Engine(draw: 0);
            engine.Begin(0, 100);
            engine.State.Buffs.Add(new ActiveBuff
            {
                Definition = timid,
                Target = BuffTarget.Player,
                Stacks = stacks,
                Remaining = 2,
                CountArmed = true,
            });
            var effect = ScriptableObject.CreateInstance<EffectDefinition>();
            effect.effectType = EffectType.GainShield;
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            card.displayName = "护";
            card.patienceCost = 0;
            card.effects.Add(Bind(effect, gained));
            engine.State.Hand.Add(Instance(card));
            engine.PlayCard(0);
            return engine.State.PlayerShield;
        }

        static bool PressureCutsShieldBeforeCustomer()
        {
            var effect = ScriptableObject.CreateInstance<EffectDefinition>();
            effect.effectType = EffectType.ReduceShield;
            var pressure = ScriptableObject.CreateInstance<CardDefinition>();
            pressure.displayName = "削";
            pressure.isPressureCard = true;
            pressure.effects.Add(Bind(effect, 3));
            BattleEngine engine = Engine(draw: 0, endBase: 0, endGain: 0);
            engine.Begin(0, 100);
            engine.State.Patience = 8;
            engine.State.PlayerShield = 5;
            engine.State.Hand.Add(Instance(pressure));
            engine.State.CurrentIntent = new IntentEntry
            {
                intentType = IntentType.ApplyPressure,
                value = 10,
                weight = 1,
            };
            engine.EndTurn();
            return engine.State.Pressure == 8;
        }

        static int PatienceFromCard()
        {
            var effect = ScriptableObject.CreateInstance<EffectDefinition>();
            effect.effectType = EffectType.GainPatience;
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            card.displayName = "缓";
            card.patienceCost = 0;
            card.effects.Add(Bind(effect, 2));
            BattleEngine engine = Engine(draw: 0);
            engine.Begin(0, 100);
            engine.State.Patience = 5;
            engine.State.Hand.Add(Instance(card));
            engine.PlayCard(0);
            return engine.State.Patience;
        }

        static bool ChosenDeckReplacesAsset()
        {
            var assetCard = InterestCard(9);
            var chosen = InterestCard(1);
            chosen.displayName = "自选";
            BattleEngine engine = Engine(draw: 1);
            engine.Setup.deck.entries.Add(new DeckEntry { card = assetCard, count = 3 });
            engine.SetChosenDeck(new List<CardDefinition> { chosen });
            engine.Begin(0, 100);
            return engine.State.Hand.Count == 1
                && engine.State.Hand[0].Definition == chosen
                && engine.State.Draw.Count == 0
                && engine.State.Interest == 0;
        }

        static BattleEngine Engine(
            int draw = 0,
            int laterDraw = 0,
            int endBase = 1,
            int endGain = 1,
            int handLimit = 0,
            int stageA = 0,
            int stageB = 0,
            float pressureChance = 0f,
            float pressureCap = 1f,
            CardDefinition poolCard = null)
        {
            var rules = ScriptableObject.CreateInstance<BattleRules>();
            rules.startingPatience = 10;
            rules.firstTurnDrawCount = draw;
            rules.laterTurnDrawCount = laterDraw;
            rules.handLimit = handLimit;
            rules.endTurnPatienceBase = endBase;
            rules.endTurnPatienceIncrease = endGain;
            rules.pressureChancePerPoint = pressureChance;
            rules.pressureChanceCap = pressureCap;
            var customer = ScriptableObject.CreateInstance<CustomerDefinition>();
            customer.displayName = "顾客";
            if (stageA > 0)
                customer.stages.Add(new InterestStage { stageName = "甲", interestRequired = stageA, priceIncreasePercent = 10f });
            if (stageB > 0)
                customer.stages.Add(new InterestStage { stageName = "乙", interestRequired = stageB, priceIncreasePercent = 10f });
            var artifact = ScriptableObject.CreateInstance<ArtifactDefinition>();
            artifact.costPrice = 1000;
            var deck = ScriptableObject.CreateInstance<DeckDefinition>();
            var pool = ScriptableObject.CreateInstance<PressurePoolDefinition>();
            if (poolCard != null)
                pool.entries.Add(new PressureEntry { card = poolCard, weight = 1 });
            var setup = ScriptableObject.CreateInstance<BattleSetup>();
            setup.rules = rules;
            setup.customer = customer;
            setup.artifact = artifact;
            setup.deck = deck;
            setup.pressurePool = pool;
            return new BattleEngine(setup, new System.Random(1));
        }

        static CardDefinition InterestCard(int amount)
        {
            var effect = ScriptableObject.CreateInstance<EffectDefinition>();
            effect.effectType = EffectType.GainInterest;
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            card.displayName = "抬兴趣";
            card.patienceCost = 0;
            card.effects.Add(Bind(effect, amount));
            return card;
        }

        static CardDefinition ReduceCard(int amount)
        {
            var effect = ScriptableObject.CreateInstance<EffectDefinition>();
            effect.effectType = EffectType.ReduceInterest;
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            card.displayName = "降温";
            card.patienceCost = 0;
            card.effects.Add(Bind(effect, amount));
            return card;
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

        static CardInstance Instance(CardDefinition card)
        {
            return new CardInstance(card, 1);
        }
    }
}
