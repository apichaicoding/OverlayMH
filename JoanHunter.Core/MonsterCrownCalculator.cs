
using System;
using System.Collections.Generic;

namespace JoanHunter.Core
{
    public enum MonsterCrown
    {
        None,
        Mini,
        Silver,
        Gold
    }

    public static class MonsterCrownCalculator
    {
        private sealed record CrownThreshold(
            float Mini,
            float Silver,
            float Gold
        );

        private static readonly Dictionary<int, CrownThreshold>
            Thresholds = new()
            {
                [63] = new CrownThreshold(0.90f, 1.15f, 1.23f),
                [71] = new CrownThreshold(0.90f, 1.10f, 1.20f),
                [77] = new CrownThreshold(0.90f, 1.15f, 1.23f)
            };

        public static bool TryCalculate(
            int monsterId,
            float normalizedSize,
            out MonsterCrown crown)
        {
            crown = MonsterCrown.None;

            if (!float.IsFinite(normalizedSize))
                return false;

            if (!Thresholds.TryGetValue(
                monsterId,
                out CrownThreshold? threshold))
                return false;

            crown = normalizedSize >= threshold.Gold
                ? MonsterCrown.Gold
                : normalizedSize >= threshold.Silver
                    ? MonsterCrown.Silver
                    : normalizedSize <= threshold.Mini
                        ? MonsterCrown.Mini
                        : MonsterCrown.None;

            return true;
        }
    }
}
