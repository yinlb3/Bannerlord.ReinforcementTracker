// Reinforcement Tracker - arithmetic of the join-state simulation.
using System;

namespace Bannerlord.ReinforcementTracker
{
    // Kept free of game types so the formulas can be tested on their own.
    internal static class ScoreMath
    {
        public static float Clamp01(float value)
        {
            if (value < 0f)
            {
                return 0f;
            }

            if (value > 1f)
            {
                return 1f;
            }

            return value;
        }

        // Share of the attacker after a party worth `part` of the map total
        // joins the attacker or the defender side.
        public static float AttackerShareAfter(
            float attackerShare,
            float part,
            bool attacker)
        {
            return attacker
                ? (attackerShare + part) / (1f + part)
                : attackerShare / (1f + part);
        }

        // Share of one side in the balance score after a party joins it.
        public static float SideShareAfter(
            float sideShare,
            float otherShare,
            float part)
        {
            float sum = sideShare + otherShare;
            return sum > 0f
                ? (sideShare + part) / (sum + part)
                : 0.5f;
        }

        // Extra count a side gets once its healthy troops exceed the
        // capacity baseline (at least 100).
        public static float HealthyBonus(
            int healthy,
            int capacity,
            float coefficient)
        {
            if (healthy <= 0)
            {
                return 0f;
            }

            int baseCapacity = Math.Max(100, capacity);
            if (healthy <= baseCapacity)
            {
                return 0f;
            }

            return (healthy - baseCapacity) /
                (baseCapacity * coefficient);
        }

        public static float TotalScore(
            float balance,
            float balanceWeight,
            float relation,
            float relationWeight,
            float randomMean,
            float trait)
        {
            return Clamp01(
                balance * balanceWeight +
                relation * relationWeight +
                randomMean +
                trait);
        }

        public static int Bias(int chance, int offset)
        {
            return Math.Max(0, Math.Min(100, chance - offset));
        }

        public static float Need(float count, int bias)
        {
            return (100f + count - bias) / 100f;
        }
    }
}
