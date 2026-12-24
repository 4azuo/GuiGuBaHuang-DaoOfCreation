using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Object;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// Mastery books: how far the numbers of Dao Insight go. Each series (attack of a stance, projectiles, chance of a
    /// status...) has a limit without books and a higher one for each level studied, in order; the last level is the limit
    /// of Dao Insight itself. Their items follow those of the forms (ModConf/manual_itemProps.json). No game objects:
    /// unit-tested. NPCs have no limit.
    /// </summary>
    public static class ForgeMastery
    {
        public const string ATTACK = "Attack", DEFENSE = "Defense", RESIST = "Resist", HEAL = "Heal", DURATION = "Duration", STACK = "Stack",
            COOLDOWN = "Cooldown", COUNT = "Count", HITS = "Hits", STATUS = "Status", BOOSTS = "Boosts";

        /// <summary>The series: levels, tier of its first level (SkillForge.MasteryTiers; the next levels a tier each). The order
        /// and the levels are those of the items: add at the end only.</summary>
        public static readonly (string Key, int Levels, int Tier)[] SERIES =
        {
            (ATTACK, 4, 1), (DEFENSE, 4, 1), (RESIST, 3, 1), (HEAL, 2, 1), (DURATION, 3, 1), (STACK, 1, 3),
            (COOLDOWN, 3, 2), (COUNT, 3, 1), (HITS, 2, 1), (STATUS, 3, 1), (BOOSTS, 2, 2),
        };

        /// <summary>The item of level 1 of the first series.</summary>
        public const int FIRST_ITEM = 384472331;

        public static readonly string[] KEYS = SERIES.Select(x => x.Key).ToArray();

        public static int Levels(string series) => SERIES.Where(x => x.Key == series).Select(x => x.Levels).FirstOrDefault();

        /// <summary>The item of a level (1..) of a series; 0: none.</summary>
        public static int ItemOf(string series, int level)
        {
            var item = FIRST_ITEM;
            foreach (var s in SERIES)
            {
                if (s.Key == series) return level >= 1 && level <= s.Levels ? item + level - 1 : 0;
                item += s.Levels;
            }
            return 0;
        }

        /// <summary>The series and level of an item (null: not a mastery book).</summary>
        public static (string Series, int Level)? Of(int itemId)
        {
            var item = FIRST_ITEM;
            foreach (var s in SERIES)
            {
                if (itemId >= item && itemId < item + s.Levels) return (s.Key, itemId - item + 1);
                item += s.Levels;
            }
            return null;
        }

        // ------------------------------------------------------------------ study

        /// <summary>How hard a level is (1..4).</summary>
        public static int TierOf(string series, int level) => SERIES.Where(x => x.Key == series).Select(x => x.Tier).FirstOrDefault() + level - 1;

        private static ModStts._MasteryTier Tier(string series, int level) =>
            ForgeFormula.Cfg.MasteryTiers.TryGetValue(TierOf(series, level).ToString(), out var t) ? t : new ModStts._MasteryTier();

        public static int InsightFor(string series, int level) => Tier(series, level).Insight;
        public static int RealmFor(string series, int level) => Tier(series, level).Realm;
        public static int PriceOf(string series, int level) => Math.Max(1, Tier(series, level).Price);
        public static bool CanStudy(string series, int level, float insight, int realm) => insight + 0.001f >= InsightFor(series, level) && realm >= RealmFor(series, level);
        /// <summary>The cities sell this level (else: bosses only).</summary>
        public static bool IsSold(string series, int level) => TierOf(series, level) <= ForgeFormula.Cfg.MasteryShopTier;

        /// <summary>The next level of every series not finished.</summary>
        public static List<(string Series, int Level)> Next(Func<string, int> levelOf) =>
            SERIES.Select(x => (x.Key, levelOf(x.Key) + 1)).Where(x => x.Item2 <= Levels(x.Key)).ToList();

        /// <summary>What a city sells a year: the next level of a few series (the same series all year).</summary>
        public static List<(string Series, int Level)> Stock(string townId, int year, int count, Func<string, int> levelOf)
        {
            var seed = 29;
            foreach (var ch in townId ?? "") seed = unchecked(seed * 31 + ch);
            var rnd = new Random(unchecked(seed * 31 + year));
            var order = KEYS.OrderBy(x => rnd.Next()).Take(Math.Max(0, count)).ToList();
            return Next(levelOf).Where(x => order.Contains(x.Series) && IsSold(x.Series, x.Level)).ToList();
        }

        /// <summary>The book a boss leaves: a next level (one not <paramref name="had"/>) of its realm or below; null: none.</summary>
        public static (string Series, int Level)? Draw(Random rnd, int bossGrade, Func<string, int> levelOf, Func<string, int, bool> had = null)
        {
            var from = Next(levelOf).Where(x => RealmFor(x.Series, x.Level) <= bossGrade && (had == null || !had(x.Series, x.Level))).ToList();
            return from.Count == 0 ? ((string, int)?)null : from[rnd.Next(from.Count)];
        }

        // ------------------------------------------------------------------ limits

        /// <summary>A lower number is the stronger one (the limit is a minimum).</summary>
        public static bool IsMinimum(string series) => series == COOLDOWN;

        /// <summary>The limit of a series at a level (0: without books); the last level: none but that of Dao Insight.</summary>
        public static float Limit(string series, int level)
        {
            var none = IsMinimum(series) ? 0f : float.MaxValue;
            if (level >= Levels(series)) return none;
            if (!ForgeFormula.Cfg.MasteryLimits.TryGetValue(series, out var limits) || limits == null || limits.Count == 0) return none;
            return limits[Math.Max(0, Math.Min(limits.Count - 1, level))];
        }

        /// <summary>The number shown for a level (that of the last level too).</summary>
        public static float Shown(string series, int level) =>
            ForgeFormula.Cfg.MasteryLimits.TryGetValue(series, out var limits) && limits != null && limits.Count > 0 ? limits[Math.Max(0, Math.Min(limits.Count - 1, level))] : 0f;

        public static bool Allows(string series, int level, float value) =>
            IsMinimum(series) ? value >= Limit(series, level) - 0.005f : value <= Limit(series, level) + 0.005f;

        /// <summary>The lowest level that allows a number.</summary>
        public static int LevelFor(string series, float value)
        {
            var level = 0;
            while (level < Levels(series) && !Allows(series, level, value)) level++;
            return level;
        }

        /// <summary>The power options as a share of the most of each (the highest of them).</summary>
        public static float BoostShare(ForgeBoosts b)
        {
            if (b == null) return 0f;
            var c = ForgeFormula.Cfg;
            float Share(float value, float most) => most <= 0f ? 0f : value / most;
            return new[] { Share(b.MpPercent, c.MaxMpPercent), Share(b.HpPercent, c.MaxHpPercent), Share(b.ExtraDelayMs, c.MaxExtraDelayMs), Share(b.CooldownMul - 1f, c.MaxCooldownMul - 1f) }.Max();
        }

        /// <summary>The series of a number of a stage (null: no limit): the key of the slider of Dao Insight.</summary>
        public static string SeriesOf(string param, ForgePatternEnum pattern)
        {
            switch (param)
            {
                case "AttackPercent": return ATTACK;
                case "DefensePercent": return DEFENSE;
                case "ResistPercent": return RESIST;
                case "HealPercent": return HEAL;
                case "LifeMs": return pattern == ForgePatternEnum.Stance ? DURATION : null;
                case "Count": return ForgeFormula.CanScatter(pattern) ? COUNT : null;
                case "Hits": return pattern == ForgePatternEnum.Strike || pattern == ForgePatternEnum.Area ? HITS : null;
                default: return null;
            }
        }

        /// <summary>The most of a number of a stage at a level, in the unit of the stage (LifeMs: ms).</summary>
        public static float ParamLimit(string param, ForgePatternEnum pattern, Func<string, int> levelOf)
        {
            var series = SeriesOf(param, pattern);
            if (series == null) return float.MaxValue;
            var limit = Limit(series, levelOf(series));
            return param == "LifeMs" && limit < float.MaxValue ? limit * 1000f : limit;
        }

        /// <summary>The most of a power option at a level (rounded down to a step of its slider).</summary>
        public static float BoostLimit(string key, int level)
        {
            var c = ForgeFormula.Cfg;
            var share = Math.Min(1f, Limit(BOOSTS, level));
            switch (key)
            {
                case "MpPercent": return (float)Math.Floor(c.MaxMpPercent * share + 0.001f);
                case "HpPercent": return (float)Math.Floor(c.MaxHpPercent * share + 0.001f);
                case "ExtraDelayMs": return (float)Math.Floor(c.MaxExtraDelayMs * share / 100f + 0.001f) * 100f;
                case "CooldownMul": return 1f + (float)Math.Floor((c.MaxCooldownMul - 1f) * share * 4f + 0.001f) / 4f;
                default: return float.MaxValue;
            }
        }

        private static readonly string[] PARAMS = { "AttackPercent", "DefensePercent", "ResistPercent", "HealPercent", "LifeMs", "Count", "Hits" };

        private static float ValueOf(ForgeStage s, string param)
        {
            switch (param)
            {
                case "AttackPercent": return s.AttackPercent;
                case "DefensePercent": return s.DefensePercent;
                case "ResistPercent": return s.ResistPercent;
                case "HealPercent": return s.HealPercent;
                case "LifeMs": return s.LifeMs / 1000f;
                case "Count": return s.Count;
                default: return s.Hits;
            }
        }

        /// <summary>The level of each series a martial art needs (only those above 0; a step only shows its effect: none).</summary>
        public static Dictionary<string, int> Needed(int type, IEnumerable<ForgeStage> stages, ForgeBoosts boosts = null, ForgeTriggerEnum? trigger = null, float triggerCooldown = float.MaxValue)
        {
            var rs = new Dictionary<string, int>();
            void Need(string series, float value)
            {
                var level = LevelFor(series, value);
                if (level > 0 && (!rs.TryGetValue(series, out var had) || had < level)) rs[series] = level;
            }
            if (ForgeFormula.CastsStages(type))
                foreach (var s in stages ?? new ForgeStage[0])
                {
                    foreach (var p in PARAMS)
                    {
                        var series = SeriesOf(p, s.Pattern);
                        var ofStance = series == ATTACK || series == DEFENSE || series == RESIST || series == HEAL;
                        if (series != null && (!ofStance || s.Pattern == ForgePatternEnum.Stance)) Need(series, ValueOf(s, p));
                    }
                    if (ForgeFormula.StanceStacks(s)) Need(STACK, 1f);
                    if (s.DoesHit && s.Status != ForgeStatusEnum.None) Need(STATUS, s.StatusChance);
                }
            if (ForgeFormula.IsAttack(type)) Need(BOOSTS, BoostShare(boosts));
            // at the start of a battle it fires once: its cooldown is nothing
            if (type == ForgeFormula.ABILITY && trigger.HasValue && trigger != ForgeTriggerEnum.BattleStart) Need(COOLDOWN, triggerCooldown);
            return rs;
        }

        /// <summary>The numbers of a stage brought within the limits (the default numbers of a new draft).</summary>
        public static void Clamp(ForgeStage s, Func<string, int> levelOf)
        {
            float Most(string param) => ParamLimit(param, s.Pattern, levelOf);
            if (s.AttackPercent > Most("AttackPercent")) s.AttackPercent = (int)Most("AttackPercent");
            if (s.DefensePercent > Most("DefensePercent")) s.DefensePercent = (int)Most("DefensePercent");
            if (s.ResistPercent > Most("ResistPercent")) s.ResistPercent = (int)Most("ResistPercent");
            if (s.HealPercent > Most("HealPercent")) s.HealPercent = (int)Most("HealPercent");
            if (s.LifeMs > Most("LifeMs")) s.LifeMs = (int)Most("LifeMs");
            if (s.Count > Most("Count")) s.Count = (int)Most("Count");
            if (s.Hits > Most("Hits")) s.Hits = (int)Most("Hits");
            if (s.StatusChance > Limit(STATUS, levelOf(STATUS))) s.StatusChance = (int)Limit(STATUS, levelOf(STATUS));
        }
    }
}
