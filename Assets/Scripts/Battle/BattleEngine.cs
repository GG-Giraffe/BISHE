using System;
using System.Collections.Generic;

namespace DealGame
{
    public class BattleEngine
    {
        readonly BattleSetup setup;
        readonly Random random;
        readonly List<string> log = new List<string>();
        readonly List<CardDefinition> chosenDeck = new List<CardDefinition>();
        int sequence;
        int cardsPlayedThisTurn;
        int pendingInterestTimes = 1;
        double priceCutFactor = 1;
        int flatCut;
        int interestTimesThisCard = 1;
        bool resolvingCard;
        bool checkingStages;
        bool stagesDirty;
        bool useChosenDeck;

        public BattleEngine(BattleSetup setup, Random random)
        {
            this.setup = setup ?? throw new ArgumentNullException(nameof(setup));
            if (setup.rules == null)
                throw new InvalidOperationException("对局配置缺少全局规则。");
            this.random = random ?? new Random();
            State = new BattleState();
        }

        public BattleSetup Setup => setup;
        public BattleState State { get; }
        public bool LastActionRejected { get; private set; }

        public int EndTurnCost
        {
            get
            {
                int cost = setup.rules.endTurnPatienceBase
                    + (State.PlayerTurnIndex - 1) * setup.rules.endTurnPatienceIncrease;
                return cost < 0 ? 0 : cost;
            }
        }

        public void SetChosenDeck(IList<CardDefinition> cards)
        {
            chosenDeck.Clear();
            useChosenDeck = true;
            if (cards == null)
                return;
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null)
                    chosenDeck.Add(cards[i]);
            }
        }

        public int NextInterestTimes => pendingInterestTimes < 1 ? 1 : pendingInterestTimes;

        public bool HoldPatienceDefeat { get; set; }

        public static int InterestAmount(CardDefinition card)
        {
            if (card == null || card.effects == null)
                return 0;
            int total = 0;
            for (int i = 0; i < card.effects.Count; i++)
            {
                EffectBinding binding = card.effects[i];
                if (binding == null || binding.effect == null || binding.effect.effectType != EffectType.GainInterest)
                    continue;
                if (binding.magnitude > 0)
                    total += binding.magnitude;
            }

            return total;
        }

        public int PlayCost(CardDefinition card)
        {
            if (card == null)
                return 0;
            int cost = card.patienceCost < 0 ? 0 : card.patienceCost;
            if (card.freeIfFirstThisTurn && cardsPlayedThisTurn == 0)
                return 0;
            return cost;
        }

        public string Begin(int markupPercent, int psychePrice)
        {
            var artifact = setup.artifact;
            State.CostPrice = artifact != null ? artifact.costPrice : 0;
            if (State.CostPrice < 0)
                State.CostPrice = 0;
            State.ListPrice = PriceMath.List(State.CostPrice, markupPercent);
            var customer = setup.customer;
            if (psychePrice < 0)
            {
                int min = customer != null ? customer.discountMinPercent : 40;
                int max = customer != null ? customer.discountMaxPercent : 70;
                psychePrice = PriceMath.Psyche(State.CostPrice, min, max, random);
            }

            SetLivePrice(psychePrice);
            State.QuotedPrice = State.CurrentPrice;
            State.StageMarkupPercent = 0;
            priceCutFactor = 1;
            flatCut = 0;
            cardsPlayedThisTurn = 0;
            pendingInterestTimes = 1;
            interestTimesThisCard = 1;
            State.Patience = setup.rules.startingPatience < 0 ? 0 : setup.rules.startingPatience;
            State.PlayerShield = 0;
            State.Pressure = 0;
            State.CustomerShield = 0;
            State.Interest = 0;
            State.PlayerTurnIndex = 1;
            State.DealEnded = false;
            State.EndReason = string.Empty;
            State.Draw.Clear();
            State.Hand.Clear();
            State.Discard.Clear();
            State.Buffs.Clear();
            State.StageTriggered.Clear();
            if (customer != null && customer.stages != null)
            {
                for (int i = 0; i < customer.stages.Count; i++)
                    State.StageTriggered.Add(false);
            }

            BuildDeck();
            Shuffle(State.Draw);
            log.Clear();
            State.CurrentIntent = RollIntent();
            BeginPlayerTurn();
            return Dump();
        }

        public string PlayCard(int index)
        {
            log.Clear();
            if (State.DealEnded)
                return Done("交易已结束");
            if (index < 0 || index >= State.Hand.Count)
                return Done("没有这张牌");

            CardInstance instance = State.Hand[index];
            CardDefinition card = instance.Definition;
            if (card == null)
                return Done("这张牌是空的");
            if (card.isPressureCard)
                return Done("压力牌不能打出");
            int cost = PlayCost(card);
            if (cost > State.Patience)
                return Done("耐心不足，不能打出");

            State.Patience -= cost;
            State.Hand.RemoveAt(index);
            State.Discard.Add(instance);
            cardsPlayedThisTurn++;
            log.Add("打出" + SafeName(card.displayName));
            interestTimesThisCard = pendingInterestTimes < 1 ? 1 : pendingInterestTimes;
            pendingInterestTimes = 1;
            resolvingCard = true;
            if (card.effects != null)
            {
                for (int i = 0; i < card.effects.Count; i++)
                    ResolveBinding(card.effects[i]);
            }

            resolvingCard = false;
            interestTimesThisCard = 1;

            if (card.drawCount > 0)
                Draw(card.drawCount);

            if (card.endDealEarly)
            {
                Finish("卡牌提前结束交易");
                return Dump();
            }

            if (State.Patience <= 0)
            {
                State.Patience = 0;
                if (!HoldPatienceDefeat)
                    Finish("耐心耗尽");
            }

            return Dump();
        }

        public string EndTurn()
        {
            log.Clear();
            if (State.DealEnded)
                return Done("交易已结束");
            if (!ApplyPlayerTurnEnd())
                return Dump();

            CustomerTurn();
            if (State.DealEnded)
                return Dump();

            State.PlayerTurnIndex++;
            BeginPlayerTurn();
            return Dump();
        }

        public string ScriptClosePlayerTurn()
        {
            log.Clear();
            if (State.DealEnded)
                return Done("交易已结束");
            ApplyPlayerTurnEnd();
            return Dump();
        }

        public string ScriptRunCustomerTurn()
        {
            log.Clear();
            if (State.DealEnded)
                return Done("交易已结束");
            CustomerTurn();
            return Dump();
        }

        public string ScriptOpenPlayerTurn()
        {
            log.Clear();
            if (State.DealEnded)
                return Done("交易已结束");
            State.PlayerTurnIndex++;
            BeginPlayerTurn();
            return Dump();
        }

        public void ForcePatience(int value)
        {
            State.Patience = value < 0 ? 0 : value;
        }

        public void ForceIntent(IntentType type, int value)
        {
            State.CurrentIntent = new IntentEntry();
            State.CurrentIntent.intentType = type;
            State.CurrentIntent.value = value < 0 ? 0 : value;
            State.CurrentIntent.weight = 1;
        }

        public void ReplaceHand(IList<CardDefinition> cards)
        {
            State.Hand.Clear();
            if (cards == null)
                return;
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null)
                    State.Hand.Add(new CardInstance(cards[i], ++sequence));
            }
        }

        bool ApplyPlayerTurnEnd()
        {
            var lasting = new List<ActiveBuff>(State.Buffs);
            Fire(BuffTrigger.TurnEnd, BuffTarget.Player);
            TickDurations(lasting);
            ResolvePressureCards();
            DiscardRemainingHand();

            int cost = EndTurnCost;
            State.Patience -= cost;
            if (State.Patience < 0)
                State.Patience = 0;
            log.Add("结束回合，消耗耐心 " + cost);
            if (State.Patience <= 0 && !HoldPatienceDefeat)
            {
                Finish("耐心耗尽");
                return false;
            }

            return true;
        }

        public string EndDeal()
        {
            log.Clear();
            if (State.DealEnded)
                return Done("交易已结束");
            Finish("主动结束交易");
            return Dump();
        }

        public string IntentText => CardText.Intent(State.CurrentIntent);

        public InterestProgress ReadInterest()
        {
            var view = new InterestProgress();
            view.Current = State.Interest < 0 ? 0 : State.Interest;
            var stages = setup.customer != null ? setup.customer.stages : null;
            if (stages == null)
                return view;

            int current = -1;
            int next = -1;
            for (int i = 0; i < stages.Count; i++)
            {
                if (stages[i] == null)
                    continue;
                bool done = i < State.StageTriggered.Count && State.StageTriggered[i];
                if (done)
                    current = i;
                else if (next < 0)
                    next = i;
            }

            if (current >= 0)
                view.CurrentStage = stages[current].stageName ?? string.Empty;
            else
                view.CurrentStage = "随便看看";
            if (next >= 0)
            {
                view.NextStage = stages[next].stageName ?? string.Empty;
                view.Cap = LiveStageRequirement(stages[next]);
                view.HasStageMarkup = true;
                view.StageMarkup = stages[next].priceIncreasePercent;
            }
            else if (current >= 0)
            {
                view.Complete = true;
                view.Cap = LiveStageRequirement(stages[current]);
            }

            return view;
        }

        public void CopyStageLights(List<bool> lights)
        {
            if (lights == null)
                return;
            lights.Clear();
            var stages = setup.customer != null ? setup.customer.stages : null;
            if (stages == null)
                return;
            for (int i = 0; i < stages.Count; i++)
            {
                if (stages[i] == null)
                    continue;
                bool done = i < State.StageTriggered.Count && State.StageTriggered[i];
                lights.Add(done);
            }
        }

        public string InterestText()
        {
            string next = "阶段已满";
            var stages = setup.customer != null ? setup.customer.stages : null;
            if (stages == null || stages.Count == 0)
            {
                next = "无阶段";
            }
            else
            {
                for (int i = 0; i < stages.Count; i++)
                {
                    bool done = i < State.StageTriggered.Count && State.StageTriggered[i];
                    if (!done && stages[i] != null)
                    {
                        next = "下一段 " + stages[i].stageName + " " + LiveStageRequirement(stages[i]);
                        break;
                    }
                }
            }

            return "兴趣 " + State.Interest + "    " + next;
        }

        public string BuffSummary(BuffTarget target)
        {
            var parts = new List<string>();
            for (int i = 0; i < State.Buffs.Count; i++)
            {
                ActiveBuff buff = State.Buffs[i];
                if (buff.Target != target || buff.Definition == null)
                    continue;
                string life = buff.Permanent ? "永久" : buff.Remaining + "回合";
                parts.Add(buff.Definition.displayName + " " + life);
            }

            return parts.Count == 0 ? string.Empty : string.Join("  ", parts);
        }

        void BeginPlayerTurn()
        {
            State.PlayerShield = 0;
            cardsPlayedThisTurn = 0;
            Fire(BuffTrigger.TurnStart, BuffTarget.Player);
            int count = State.PlayerTurnIndex <= 1
                ? setup.rules.firstTurnDrawCount
                : setup.rules.laterTurnDrawCount;
            if (count < 0)
                count = 0;
            int before = State.Hand.Count;
            Draw(count);
            log.Add("抽到 " + (State.Hand.Count - before) + " 张");
        }

        void CustomerTurn()
        {
            State.CustomerShield = 0;
            Fire(BuffTrigger.TurnStart, BuffTarget.Customer);
            ExecuteIntent();
            Fire(BuffTrigger.OnCustomerAct, null);
            Fire(BuffTrigger.TurnEnd, BuffTarget.Customer);
            State.CurrentIntent = RollIntent();
        }

        void ExecuteIntent()
        {
            IntentEntry intent = State.CurrentIntent;
            string who = CustomerName();
            if (intent == null)
            {
                log.Add(who + "没有动作");
                return;
            }

            switch (intent.intentType)
            {
                case IntentType.GainShield:
                    int shield = intent.value < 0 ? 0 : intent.value;
                    State.CustomerShield += shield;
                    log.Add(who + "获得 " + shield + " 点护盾");
                    break;
                case IntentType.ApplyPressure:
                    AddPressure(intent.value < 0 ? 0 : intent.value);
                    break;
                case IntentType.ReducePrice:
                    if (intent.priceMode == PriceChangeMode.Percent)
                        CutPricePercent(intent.value);
                    else
                        CutPriceFlat(intent.value);
                    break;
                case IntentType.ApplyBuff:
                    BuffTarget buffTarget = intent.buff != null ? intent.buff.defaultTarget : BuffTarget.Player;
                    ApplyBuff(intent.buff, buffTarget, intent.stacks, intent.duration);
                    break;
            }
        }

        void ResolvePressureCards()
        {
            var pending = new List<CardInstance>();
            for (int i = 0; i < State.Hand.Count; i++)
            {
                if (State.Hand[i].IsPressure)
                    pending.Add(State.Hand[i]);
            }

            pending.Sort((a, b) => a.Sequence.CompareTo(b.Sequence));
            for (int i = 0; i < pending.Count; i++)
            {
                CardInstance card = pending[i];
                State.Hand.Remove(card);
                string name = card.Definition != null ? SafeName(card.Definition.displayName) : "压力牌";
                log.Add(name + "生效");
                resolvingCard = true;
                if (card.Definition != null && card.Definition.effects != null)
                {
                    for (int e = 0; e < card.Definition.effects.Count; e++)
                        ResolveBinding(card.Definition.effects[e]);
                }

                resolvingCard = false;
            }
        }

        void DiscardRemainingHand()
        {
            if (State.Hand.Count == 0)
                return;
            log.Add("手牌 " + State.Hand.Count + " 张进入弃牌区");
            State.Discard.AddRange(State.Hand);
            State.Hand.Clear();
        }

        void Draw(int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (HandFull())
                    return;

                if (ShouldDrawPressure())
                {
                    CardDefinition pressure = PickPressureCard();
                    if (pressure != null)
                    {
                        State.Hand.Add(new CardInstance(pressure, ++sequence));
                        continue;
                    }
                }

                CardInstance drawn = PopDeck();
                if (drawn == null)
                    return;
                drawn.Sequence = ++sequence;
                State.Hand.Add(drawn);
            }
        }

        bool HandFull()
        {
            return setup.rules.handLimit > 0 && State.Hand.Count >= setup.rules.handLimit;
        }

        bool ShouldDrawPressure()
        {
            if (!HasPressureCard())
                return false;
            float chance = setup.rules.pressureChancePerPoint * State.Pressure;
            if (chance < 0f)
                chance = 0f;
            if (chance > setup.rules.pressureChanceCap)
                chance = setup.rules.pressureChanceCap;
            return random.NextDouble() < chance;
        }

        bool HasPressureCard()
        {
            var pool = setup.pressurePool;
            if (pool == null || pool.entries == null)
                return false;
            for (int i = 0; i < pool.entries.Count; i++)
            {
                PressureEntry entry = pool.entries[i];
                if (entry != null && entry.card != null && entry.weight > 0)
                    return true;
            }

            return false;
        }

        CardDefinition PickPressureCard()
        {
            var pool = setup.pressurePool;
            int total = 0;
            for (int i = 0; i < pool.entries.Count; i++)
            {
                PressureEntry entry = pool.entries[i];
                if (entry != null && entry.card != null && entry.weight > 0)
                    total += entry.weight;
            }

            if (total <= 0)
                return null;

            int roll = random.Next(total);
            for (int i = 0; i < pool.entries.Count; i++)
            {
                PressureEntry entry = pool.entries[i];
                if (entry == null || entry.card == null || entry.weight <= 0)
                    continue;
                roll -= entry.weight;
                if (roll < 0)
                    return entry.card;
            }

            return null;
        }

        CardInstance PopDeck()
        {
            EnsureDrawPile();
            if (State.Draw.Count == 0)
                return null;
            int last = State.Draw.Count - 1;
            CardInstance card = State.Draw[last];
            State.Draw.RemoveAt(last);
            return card;
        }

        void EnsureDrawPile()
        {
            if (State.Draw.Count > 0 || State.Discard.Count == 0)
                return;
            State.Draw.AddRange(State.Discard);
            State.Discard.Clear();
            Shuffle(State.Draw);
        }

        void BuildDeck()
        {
            if (useChosenDeck)
            {
                for (int i = 0; i < chosenDeck.Count; i++)
                {
                    CardDefinition card = chosenDeck[i];
                    if (card == null || card.isPressureCard)
                        continue;
                    State.Draw.Add(new CardInstance(card, ++sequence));
                }

                return;
            }

            var deck = setup.deck;
            if (deck == null || deck.entries == null)
                return;
            for (int i = 0; i < deck.entries.Count; i++)
            {
                DeckEntry entry = deck.entries[i];
                if (entry == null || entry.card == null || entry.card.isPressureCard || entry.count <= 0)
                    continue;
                for (int n = 0; n < entry.count; n++)
                    State.Draw.Add(new CardInstance(entry.card, ++sequence));
            }
        }

        void Shuffle(List<CardInstance> pile)
        {
            for (int i = pile.Count - 1; i > 0; i--)
            {
                int swap = random.Next(i + 1);
                CardInstance temp = pile[i];
                pile[i] = pile[swap];
                pile[swap] = temp;
            }
        }

        void ResolveBinding(EffectBinding binding)
        {
            if (binding == null || binding.effect == null)
                return;

            int magnitude = binding.magnitude < 0 ? 0 : binding.magnitude;
            switch (binding.effect.effectType)
            {
                case EffectType.GainShield:
                    AddShield(binding.target, magnitude);
                    break;
                case EffectType.GainInterest:
                    AddInterest(magnitude);
                    break;
                case EffectType.ReduceInterest:
                    ReduceInterest(magnitude);
                    break;
                case EffectType.ApplyBuff:
                    ApplyBuff(binding.buff, binding.target, binding.stacks, binding.duration);
                    break;
                case EffectType.GainPatience:
                    GainPatience(magnitude);
                    break;
                case EffectType.DoubleNextInterest:
                    ArmNextInterest(magnitude);
                    break;
                case EffectType.ReduceShield:
                    LoseShield(binding.target, magnitude);
                    break;
                case EffectType.ReducePrice:
                    CutPrice(binding, magnitude);
                    break;
                case EffectType.GainPatienceIfFirst:
                    if (cardsPlayedThisTurn == 1)
                        GainPatience(magnitude);
                    break;
                case EffectType.LosePatience:
                    LosePatience(magnitude);
                    break;
            }
        }

        void CutPrice(EffectBinding binding, int magnitude)
        {
            if (binding != null && binding.priceMode == PriceChangeMode.Flat)
                CutPriceFlat(magnitude);
            else
                CutPricePercent(magnitude);
        }

        void CutPricePercent(int magnitude)
        {
            if (magnitude <= 0)
                return;
            priceCutFactor *= 1.0 - magnitude / 100.0;
            if (priceCutFactor < 0)
                priceCutFactor = 0;
            RefreshMarkedPrice();
            log.Add("降价 " + magnitude + "%");
        }

        void CutPriceFlat(int magnitude)
        {
            if (magnitude <= 0)
                return;
            flatCut += magnitude;
            RefreshMarkedPrice();
            log.Add("降价 " + magnitude);
        }

        void AddStageMarkup(float percent)
        {
            State.StageMarkupPercent += percent;
            RefreshMarkedPrice();
        }

        void RefreshMarkedPrice()
        {
            int marked = PriceMath.ApplyDelta(State.QuotedPrice, State.StageMarkupPercent);
            double next = marked * priceCutFactor - flatCut;
            int price = (int)Math.Round(next, MidpointRounding.AwayFromZero);
            SetLivePrice(price);
        }

        void GainPatience(int amount)
        {
            if (amount <= 0)
                return;
            State.Patience += amount;
            log.Add("耐心 +" + amount);
        }

        void LosePatience(int amount)
        {
            if (amount <= 0)
                return;
            int lost = State.Patience < amount ? State.Patience : amount;
            State.Patience -= lost;
            if (lost > 0)
                log.Add("耐心 -" + lost);
            if (State.Patience <= 0 && !HoldPatienceDefeat)
            {
                State.Patience = 0;
                Finish("耐心耗尽");
            }
        }

        void ArmNextInterest(int times)
        {
            if (times < 2)
                times = 2;
            pendingInterestTimes = times;
            log.Add("下一张牌产生的兴趣 ×" + times);
        }

        void LoseShield(BuffTarget target, int amount)
        {
            if (amount <= 0)
                return;
            bool customer = target == BuffTarget.Customer;
            int current = customer ? State.CustomerShield : State.PlayerShield;
            int lost = current < amount ? current : amount;
            if (customer)
                State.CustomerShield -= lost;
            else
                State.PlayerShield -= lost;
            log.Add(CardText.TargetName(target) + "护盾 -" + lost);
        }

        void AddShield(BuffTarget target, int amount)
        {
            if (amount <= 0)
                return;
            int penalty = CardShieldPenalty(target);
            int bonus = CardShieldBonus(target);
            int granted = amount + bonus - penalty;
            if (granted < 0)
                granted = 0;
            if (target == BuffTarget.Customer)
                State.CustomerShield += granted;
            else
                State.PlayerShield += granted;
            if (granted == 0 && (penalty > 0 || bonus > 0))
                log.Add(CardText.TargetName(target) + "的护盾被削弱到 0");
            else if (bonus > 0 && penalty > 0)
                log.Add(CardText.TargetName(target) + "获得 " + granted + " 点护盾（增加 " + bonus + "，减少 " + penalty + "）");
            else if (bonus > 0)
                log.Add(CardText.TargetName(target) + "获得 " + granted + " 点护盾（增加 " + bonus + "）");
            else if (penalty > 0)
                log.Add(CardText.TargetName(target) + "获得 " + granted + " 点护盾（减少 " + penalty + "）");
            else
                log.Add(CardText.TargetName(target) + "获得 " + granted + " 点护盾");
        }

        int CardShieldBonus(BuffTarget target)
        {
            if (!resolvingCard || target != BuffTarget.Player)
                return 0;
            int bonus = 0;
            for (int i = 0; i < State.Buffs.Count; i++)
            {
                ActiveBuff buff = State.Buffs[i];
                if (buff.Target != BuffTarget.Player || buff.Definition == null || buff.Definition.shieldBonusPerStack <= 0)
                    continue;
                int stacks = buff.Stacks < 1 ? 1 : buff.Stacks;
                bonus += buff.Definition.shieldBonusPerStack * stacks;
            }

            return bonus < 0 ? 0 : bonus;
        }

        int CardShieldPenalty(BuffTarget target)
        {
            if (!resolvingCard || target != BuffTarget.Player)
                return 0;
            int penalty = 0;
            for (int i = 0; i < State.Buffs.Count; i++)
            {
                ActiveBuff buff = State.Buffs[i];
                if (buff.Target != BuffTarget.Player || buff.Definition == null || buff.Definition.shieldPenaltyPerStack <= 0)
                    continue;
                int stacks = buff.Stacks < 1 ? 1 : buff.Stacks;
                penalty += buff.Definition.shieldPenaltyPerStack * stacks;
            }

            return penalty < 0 ? 0 : penalty;
        }

        void AddInterest(int amount)
        {
            if (amount <= 0)
                return;
            int produced = ProducedInterest(amount);
            if (produced != amount)
                log.Add("兴趣变为 " + produced);
            amount = produced;
            if (amount <= 0)
                return;
            int absorbed = State.CustomerShield < amount ? State.CustomerShield : amount;
            if (absorbed < 0)
                absorbed = 0;
            State.CustomerShield -= absorbed;
            int gained = amount - absorbed;
            State.Interest += gained;
            if (gained > 0 && absorbed > 0)
                log.Add("兴趣 +" + gained + "（护盾抵消 " + absorbed + "）");
            else if (gained > 0)
                log.Add("兴趣 +" + gained);
            else if (absorbed > 0)
                log.Add("兴趣被护盾抵消 " + absorbed);

            if (checkingStages)
                stagesDirty = true;
            else
                CheckStages();
        }

        int ProducedInterest(int amount)
        {
            double value = amount;
            if (interestTimesThisCard > 1)
                value *= interestTimesThisCard;
            for (int i = 0; i < State.Buffs.Count; i++)
            {
                ActiveBuff buff = State.Buffs[i];
                if (buff.Target != BuffTarget.Customer || buff.Definition == null)
                    continue;
                int percent = buff.Definition.interestPercent;
                if (percent <= 0 || percent == 100)
                    continue;
                value *= percent / 100.0;
            }

            int result = (int)Math.Round(value, MidpointRounding.AwayFromZero);
            return result < 0 ? 0 : result;
        }

        void ReduceInterest(int amount)
        {
            if (amount <= 0)
                return;
            int before = State.Interest;
            State.Interest -= amount;
            if (State.Interest < 0)
                State.Interest = 0;
            int lost = before - State.Interest;
            if (lost > 0)
                log.Add("兴趣 -" + lost);
        }

        void AddPressure(int amount)
        {
            if (amount <= 0)
                return;
            int absorbed = State.PlayerShield < amount ? State.PlayerShield : amount;
            if (absorbed < 0)
                absorbed = 0;
            State.PlayerShield -= absorbed;
            int gained = amount - absorbed;
            State.Pressure += gained;
            if (gained > 0 && absorbed > 0)
                log.Add("压力 +" + gained + "（护盾抵消 " + absorbed + "）");
            else if (gained > 0)
                log.Add("压力 +" + gained);
            else
                log.Add("压力被护盾抵消 " + absorbed);
        }

        void CheckStages()
        {
            var stages = setup.customer != null ? setup.customer.stages : null;
            if (stages == null || stages.Count == 0)
                return;

            checkingStages = true;
            int guard = 0;
            do
            {
                stagesDirty = false;
                for (int i = 0; i < stages.Count; i++)
                {
                    InterestStage stage = stages[i];
                    if (stage == null)
                        continue;
                    while (State.StageTriggered.Count <= i)
                        State.StageTriggered.Add(false);
                    double required = stage.interestRequired * StageRequirementFactor();
                    if (State.StageTriggered[i] || State.Interest + 0.0001 < required)
                        continue;

                    State.StageTriggered[i] = true;
                    AddStageMarkup(stage.priceIncreasePercent);
                    log.Add("进入「" + stage.stageName + "」");
                    Fire(BuffTrigger.OnStageReached, null);
                    stagesDirty = true;
                    break;
                }
            }
            while (stagesDirty && ++guard < 12);

            checkingStages = false;
        }

        int LiveStageRequirement(InterestStage stage)
        {
            double required = stage.interestRequired * StageRequirementFactor();
            if (required <= 0)
                return 0;
            double whole = Math.Round(required, MidpointRounding.AwayFromZero);
            if (Math.Abs(required - whole) <= 0.0001)
                return (int)whole;
            return (int)Math.Ceiling(required);
        }

        double StageRequirementFactor()
        {
            double factor = 1;
            for (int i = 0; i < State.Buffs.Count; i++)
            {
                ActiveBuff buff = State.Buffs[i];
                if (buff.Target != BuffTarget.Customer || buff.Definition == null)
                    continue;
                int percent = buff.Definition.stageRequirementPercent;
                if (percent <= 0 || percent == 100)
                    continue;
                factor *= percent / 100.0;
            }

            return factor < 0 ? 0 : factor;
        }

        void ApplyBuff(BuffDefinition definition, BuffTarget target, int stacks, int duration)
        {
            if (definition == null)
                return;
            if (stacks < 1)
                stacks = 1;

            ActiveBuff existing = null;
            for (int i = 0; i < State.Buffs.Count; i++)
            {
                ActiveBuff candidate = State.Buffs[i];
                if (candidate.Definition == definition && candidate.Target == target)
                {
                    existing = candidate;
                    break;
                }
            }

            if (existing == null)
            {
                State.Buffs.Add(new ActiveBuff
                {
                    Definition = definition,
                    Target = target,
                    Stacks = stacks,
                    Remaining = duration <= 0 ? -1 : duration,
                    CountArmed = false,
                });
            }
            else if (definition.stackMode == BuffStackMode.Duration)
            {
                if (duration <= 0 || existing.Remaining < 0)
                    existing.Remaining = -1;
                else
                    existing.Remaining += duration;
                if (stacks > existing.Stacks)
                    existing.Stacks = stacks;
            }
            else
            {
                existing.Stacks += stacks;
                if (duration <= 0 || existing.Remaining < 0)
                    existing.Remaining = -1;
                else if (duration > existing.Remaining)
                    existing.Remaining = duration;
            }

            string life = duration <= 0 ? "永久" : duration + "回合";
            log.Add("施加" + SafeName(definition.displayName) + " " + stacks + "层，" + life);
            int stagePercent = definition.stageRequirementPercent;
            if (target == BuffTarget.Customer && stagePercent > 0 && stagePercent != 100)
            {
                if (checkingStages)
                    stagesDirty = true;
                else
                    CheckStages();
            }
        }

        void Fire(BuffTrigger trigger, BuffTarget? onlyTarget)
        {
            var snapshot = new List<ActiveBuff>(State.Buffs);
            for (int i = 0; i < snapshot.Count; i++)
            {
                ActiveBuff buff = snapshot[i];
                if (!State.Buffs.Contains(buff) || buff.Definition == null)
                    continue;
                if (buff.Definition.trigger != trigger)
                    continue;
                if (onlyTarget.HasValue && buff.Target != onlyTarget.Value)
                    continue;
                ResolveBuffTick(buff);
            }
        }

        void ResolveBuffTick(ActiveBuff buff)
        {
            EffectDefinition effect = buff.Definition.tickEffect;
            if (effect == null)
                return;

            int magnitude = buff.Definition.magnitudePerStack * (buff.Stacks < 1 ? 1 : buff.Stacks);
            if (magnitude < 0)
                magnitude = 0;
            var binding = new EffectBinding
            {
                effect = effect,
                magnitude = magnitude,
                target = buff.Target,
                stacks = 1,
                duration = buff.Definition.defaultDuration,
            };
            ResolveBinding(binding);
        }

        void TickDurations(List<ActiveBuff> lasting)
        {
            if (lasting == null)
                return;
            for (int i = lasting.Count - 1; i >= 0; i--)
            {
                ActiveBuff buff = lasting[i];
                if (!State.Buffs.Contains(buff) || buff.Permanent)
                    continue;
                buff.Remaining--;
                if (buff.Remaining > 0)
                    continue;
                string name = buff.Definition != null ? SafeName(buff.Definition.displayName) : "效果";
                log.Add(name + "消退");
                State.Buffs.Remove(buff);
            }
        }

        IntentEntry RollIntent()
        {
            var intents = setup.customer != null ? setup.customer.intents : null;
            if (intents == null || intents.Count == 0)
                return null;

            int total = 0;
            for (int i = 0; i < intents.Count; i++)
            {
                IntentEntry entry = intents[i];
                if (entry != null && entry.weight > 0)
                    total += entry.weight;
            }

            if (total <= 0)
                return null;

            int roll = random.Next(total);
            for (int i = 0; i < intents.Count; i++)
            {
                IntentEntry entry = intents[i];
                if (entry == null || entry.weight <= 0)
                    continue;
                roll -= entry.weight;
                if (roll < 0)
                    return entry;
            }

            return intents[intents.Count - 1];
        }

        void SetLivePrice(int price)
        {
            if (price < 0)
                price = 0;
            State.CurrentPrice = price;
            State.PsychePrice = price;
        }

        void Finish(string reason)
        {
            if (State.DealEnded)
                return;
            State.DealEnded = true;
            State.EndReason = reason;
            log.Add(reason);
        }

        string CustomerName()
        {
            if (setup.customer == null || string.IsNullOrEmpty(setup.customer.displayName))
                return "顾客";
            return setup.customer.displayName;
        }

        static string SafeName(string value)
        {
            return string.IsNullOrEmpty(value) ? "未命名" : value;
        }

        string Dump()
        {
            LastActionRejected = false;
            State.LastLog = string.Join("，", log);
            return State.LastLog;
        }

        string Done(string message)
        {
            LastActionRejected = true;
            State.LastLog = message;
            return message;
        }
    }
}
