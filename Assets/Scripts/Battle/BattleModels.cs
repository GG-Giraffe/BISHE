using System.Collections.Generic;

namespace DealGame
{
    public class CardInstance
    {
        public CardDefinition Definition;
        public int Sequence;

        public CardInstance(CardDefinition definition, int sequence)
        {
            Definition = definition;
            Sequence = sequence;
        }

        public bool IsPressure => Definition != null && Definition.isPressureCard;
    }

    public class ActiveBuff
    {
        public BuffDefinition Definition;
        public BuffTarget Target;
        public int Stacks;
        public int Remaining;
        public bool CountArmed;

        public bool Permanent => Remaining < 0;
    }

    public class BattleState
    {
        public int Patience;
        public int PlayerShield;
        public int Pressure;
        public int CustomerShield;
        public int Interest;
        public int CostPrice;
        public int ListPrice;
        public int QuotedPrice;
        public float StageMarkupPercent;
        public int PsychePrice;
        public int CurrentPrice;
        public int PlayerTurnIndex = 1;
        public bool DealEnded;
        public string EndReason = string.Empty;
        public string LastLog = string.Empty;
        public List<CardInstance> Draw = new List<CardInstance>();
        public List<CardInstance> Hand = new List<CardInstance>();
        public List<CardInstance> Discard = new List<CardInstance>();
        public List<ActiveBuff> Buffs = new List<ActiveBuff>();
        public List<bool> StageTriggered = new List<bool>();
        public IntentEntry CurrentIntent;
    }

    public struct InterestProgress
    {
        public int Current;
        public int Cap;
        public string CurrentStage;
        public string NextStage;
        public bool Complete;
        public bool HasStageMarkup;
        public float StageMarkup;
    }
}
