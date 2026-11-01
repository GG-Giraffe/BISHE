using System;

namespace DealGame
{
    public static class PriceMath
    {
        public static int ApplyDelta(int price, double percent)
        {
            double next = price * (1.0 + percent / 100.0);
            int rounded = (int)Math.Round(next, MidpointRounding.AwayFromZero);
            return rounded < 0 ? 0 : rounded;
        }

        public static int List(int cost, int markupPercent)
        {
            if (markupPercent < 0)
                markupPercent = 0;
            return ApplyDelta(cost, markupPercent);
        }

        public static int Psyche(int costPrice, int minPercentOfCost, int maxPercentOfCost, Random random)
        {
            if (minPercentOfCost > maxPercentOfCost)
            {
                int swap = minPercentOfCost;
                minPercentOfCost = maxPercentOfCost;
                maxPercentOfCost = swap;
            }

            if (minPercentOfCost < 0)
                minPercentOfCost = 0;
            if (maxPercentOfCost < 0)
                maxPercentOfCost = 0;

            int roll = minPercentOfCost == maxPercentOfCost || random == null
                ? minPercentOfCost
                : random.Next(minPercentOfCost, maxPercentOfCost + 1);
            double raw = costPrice * (roll / 100.0);
            int price = (int)Math.Round(raw, MidpointRounding.AwayFromZero);
            return price < 0 ? 0 : price;
        }
    }
}
