using ModLib.Helper;
using ModLib.Object;
using MOD_rLvJjS.Mod;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// The achievements of Dao of Creation (1.2.0, ModLib 2.4.0 AchievementHelper): milestones of Dao Insight, Arts Fusion
    /// and the manuals, met in a save and kept for every game. Each gives one stat of Dao of Creation to the player, applied
    /// here (so without Taoist too) while it is achieved and turned on in the save (AchievementHelper.Active):
    /// - doc:Quality: the quality score of the arts the player creates (+ points; ForgeFormula.QualityFullScore = 150);
    /// - doc:Comprehend: the chance to comprehend an effect seen in a battle (+ %);
    /// - doc:Essence: the Dao Essence the player gets back in a year (+ %).
    /// The stat names begin with "doc:": Taoist sums its own stats over every achievement, these are never one of them.
    /// </summary>
    public static class DocAchievements
    {
        public const string MOD = "MOD_rLvJjS";
        public const string GROUP = "Dao of Creation";
        public const string QUALITY = "doc:Quality", COMPREHEND = "doc:Comprehend", ESSENCE = "doc:Essence";

        /// <summary>The value of a stat a level.</summary>
        public static readonly Dictionary<string, double> PER_LEVEL = new Dictionary<string, double>
        {
            [QUALITY] = 1.5, [COMPREHEND] = 3, [ESSENCE] = 5,
        };

        /// <summary>What is counted for an achievement (the data of a save: SkillForgeEvent).</summary>
        public enum Measure { Forged, Fused, Effects, Forms, Quality, Realm }

        /// <summary>The milestones: (key, what is counted, how many, level, stat).</summary>
        public static readonly (string key, Measure measure, int target, int level, string stat)[] MILESTONES =
        {
            ("forge1", Measure.Forged, 1, 1, QUALITY),
            ("forge5", Measure.Forged, 5, 2, QUALITY),
            ("forge15", Measure.Forged, 15, 3, QUALITY),
            ("forge40", Measure.Forged, 40, 5, QUALITY),
            ("effects10", Measure.Effects, 10, 1, COMPREHEND),
            ("effects40", Measure.Effects, 40, 3, COMPREHEND),
            ("effects100", Measure.Effects, 100, 5, COMPREHEND),
            ("fuse1", Measure.Fused, 1, 2, ESSENCE),
            ("fuse10", Measure.Fused, 10, 4, ESSENCE),
            ("forms5", Measure.Forms, 5, 2, ESSENCE),
            ("formsAll", Measure.Forms, 0, 5, ESSENCE),
            ("quality5", Measure.Quality, 5, 4, QUALITY),
            ("quality6", Measure.Quality, 6, 6, QUALITY),
            ("realm6", Measure.Realm, 6, 4, COMPREHEND),
            ("realm10", Measure.Realm, 10, 6, ESSENCE),
        };

        public static string IdOf(string key) => $"{MOD}.{key}";

        /// <summary>The value of a stat at a level (pure: unit tests).</summary>
        public static double ValueOf(string stat, int level) =>
            PER_LEVEL.TryGetValue(stat ?? string.Empty, out var v) ? v * Math.Max(1, Math.Min(6, level)) : 0;

        /// <summary>The target of a milestone: "every form" is the number of the forms.</summary>
        public static int TargetOf(Measure m, int target) => m == Measure.Forms && target <= 0 ? ForgeForms.ALL.Length : target;

        /// <summary>A milestone is met (pure: unit tests): a count reaches its target, a quality / realm is reached.</summary>
        public static bool Met(int value, int target) => target > 0 && value >= target;

        /// <summary>The achievements of Dao of Creation for ModLib (ModMain.DeclareAchievements).</summary>
        public static IEnumerable<AchievementDef> Declare()
        {
            foreach (var m in MILESTONES)
            {
                var ms = m;
                var target = TargetOf(ms.measure, ms.target);
                var d = new AchievementDef
                {
                    Id = IdOf(ms.key),
                    ModId = MOD,
                    Group = GROUP,
                    Level = ms.level,
                    Name = $"doc_ach_{ms.key}",
                    Condition = LocalTextHelper.LSF($"doc_ach_cond_{ms.measure.ToString().ToLowerInvariant()}", target),
                    IsMet = () => Met(Count(ms.measure), target),
                    Icon = ms.level >= 5 ? "zm_lingshi" : null,
                };
                d.Stats[ms.stat] = ValueOf(ms.stat, ms.level);
                d.Describe = () => Describe(ms.stat, d.Stats[ms.stat]);
                yield return d;
            }
        }

        /// <summary>"Quality of the created arts +3", "Comprehension +9 %", "Dao Essence a year +25 %".</summary>
        public static string Describe(string stat, double value) =>
            LocalTextHelper.LSF($"doc_ach_stat_{stat.Substring(4).ToLowerInvariant()}", value.ToString("0.##"));

        /// <summary>The count of a measure in the save (0 out of a game).</summary>
        public static int Count(Measure m)
        {
            var ev = SkillForgeEvent.Instance;
            var me = SkillForgeEvent.PlayerId;
            if (ev == null || me == null) return 0;
            var mine = ev.Books.Values.Where(x => x.CreatorId == me && x.SourceId == null).ToList();
            switch (m)
            {
                case Measure.Forged: return mine.Count(x => !x.Fused);
                case Measure.Fused: return mine.Count(x => x.Fused);
                case Measure.Effects: return ev.Unlocked.Count;
                case Measure.Forms: return ev.Forms.Count(x => ForgeForms.ALL.Contains(x));
                case Measure.Quality: return mine.Count == 0 ? 0 : mine.Max(x => x.Level);
                case Measure.Realm: return mine.Count == 0 ? 0 : mine.Max(x => x.Grade);
                default: return 0;
            }
        }

        /// <summary>A stat of the player from the achievements of Dao of Creation achieved and on in this save.</summary>
        public static double Stat(string stat)
        {
            // none in an autotest: the achievements of the machine changed the numbers the scenarios check (TG-04: the
            // chance to comprehend x1.03)
            if (ModLib.AutoTest.AutoTestRunner.OutDir != null) return 0;
            try { return AchievementHelper.StatTotal(stat, MOD); }
            catch (Exception) { return 0; }
        }

        /// <summary>The player's quality score with doc:Quality.</summary>
        public static float Quality(WorldUnitBase w, float score) => w != null && w.IsPlayer() ? score + (float)Stat(QUALITY) : score;

        /// <summary>The player's chance to comprehend with doc:Comprehend (at most 1).</summary>
        public static float Comprehend(WorldUnitBase w, float chance) => w != null && w.IsPlayer() ? Math.Min(1f, chance * (1f + (float)Stat(COMPREHEND) / 100f)) : chance;

        /// <summary>The player's Dao Essence of a year with doc:Essence.</summary>
        public static float Essence(WorldUnitBase w, float amount) => w != null && w.IsPlayer() ? amount * (1f + (float)Stat(ESSENCE) / 100f) : amount;
    }
}
