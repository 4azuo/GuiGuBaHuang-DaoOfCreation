using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Object;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// What the player must learn from a manual before creating martial arts with it (kinds, patterns, paths...): the forms,
    /// their items (ItemProps, ModConf/manual_itemProps.json), and what a martial art needs. No game objects: unit-tested. The
    /// first forms (attack, spell, step; projectile, strike; straight, all at once) are known by everybody; NPCs know all.
    /// </summary>
    public static class ForgeForms
    {
        /// <summary>The item of the first form; the others follow in order.</summary>
        public const int FIRST_ITEM = 384472301;

        /// <summary>Sold in the cities.</summary>
        public static readonly string[] BASIC = { "Ability", "Rain", "Area", "Stance", "Trap", "Layout", "Wave", "Sequence", "Homing" };
        /// <summary>Found on bosses only.</summary>
        public static readonly string[] ADVANCED = { "Ultimate", "Field", "FieldShape", "FieldPull", "FieldSupport", "Summon", "Arc", "Boomerang", "Bounce", "Hover", "Pierce", "Scatter", "Fuse", "Mark" };
        /// <summary>The hardest to study.</summary>
        public static readonly string[] MASTER = { "Ultimate", "FieldSupport", "Summon", "Bounce", "Mark" };
        /// <summary>Special effects (zones, lock-on, root, clone): never sold, a small share of the manuals of strong bosses,
        /// the hardest to study (ManualInsightSpecial / ManualRealmSpecial). Their items follow the others.</summary>
        public static readonly string[] SPECIAL = { "FieldTime", "FieldBind", "FieldGravity", "FieldGale", "Seek", "Root", "Clone" };
        public static readonly string[] ALL = BASIC.Concat(ADVANCED).Concat(SPECIAL).ToArray();
        public static bool IsSpecial(string form) => SPECIAL.Contains(form);

        public static int ItemOf(string form) { var i = Array.IndexOf(ALL, form); return i < 0 ? 0 : FIRST_ITEM + i; }
        /// <summary>The form of an item (null: not a manual).</summary>
        public static string FormOf(int itemId) => itemId >= FIRST_ITEM && itemId < FIRST_ITEM + ALL.Length ? ALL[itemId - FIRST_ITEM] : null;
        public static bool IsBasic(string form) => BASIC.Contains(form);

        public static string OfPattern(ForgePatternEnum p) => p == ForgePatternEnum.Projectile || p == ForgePatternEnum.Strike ? null : p.ToString();
        public static string OfType(int type) => type == ForgeFormula.ULTIMATE ? "Ultimate" : type == ForgeFormula.ABILITY ? "Ability" : null;
        public static string OfPath(ForgePathEnum p) => p == ForgePathEnum.Straight ? null : p.ToString();
        public static string OfRhythm(ForgeRhythmEnum r) => r == ForgeRhythmEnum.Together ? null : r.ToString();
        public static string OfLayout(ForgeLayoutEnum l) => l == ForgeLayoutEnum.Ring ? null : "Layout";
        public static string OfField(ForgeFieldEnum f) => f == ForgeFieldEnum.Steady ? null : f == ForgeFieldEnum.Pull ? "FieldPull" : f == ForgeFieldEnum.Heal || f == ForgeFieldEnum.Might || f == ForgeFieldEnum.Guard ? "FieldSupport"
            : f == ForgeFieldEnum.TimeSlow ? "FieldTime" : f == ForgeFieldEnum.Bind ? "FieldBind" : f == ForgeFieldEnum.Gravity ? "FieldGravity" : f == ForgeFieldEnum.Gale ? "FieldGale" : "FieldShape";
        public static string OfMark(ForgeMarkEnum m) => m == ForgeMarkEnum.None ? null : "Mark";
        public static string OfSeek(ForgeSeekEnum s) => s == ForgeSeekEnum.Front ? null : "Seek";
        /// <summary>The form of a status (only the root needs one).</summary>
        public static string OfStatus(ForgeStatusEnum s) => s == ForgeStatusEnum.Root ? "Root" : null;
        /// <summary>The form of a shape of a stage by its property (the selects of the window).</summary>
        public static string OfShape(string key, int value)
        {
            switch (key)
            {
                case "Path": return OfPath((ForgePathEnum)value);
                case "Rhythm": return OfRhythm((ForgeRhythmEnum)value);
                case "Layout": return OfLayout((ForgeLayoutEnum)value);
                case "Field": return OfField((ForgeFieldEnum)value);
                case "Mark": return OfMark((ForgeMarkEnum)value);
                case "Seek": return OfSeek((ForgeSeekEnum)value);
                default: return null;
            }
        }

        /// <summary>The forms a martial art needs (a step only shows its effect: none).</summary>
        public static List<string> Needed(int type, IEnumerable<ForgeStage> stages)
        {
            var rs = new List<string> { OfType(type) };
            if (ForgeFormula.CastsStages(type))
                foreach (var s in stages ?? new ForgeStage[0])
                {
                    rs.Add(OfPattern(s.Pattern));
                    if (s.Pattern == ForgePatternEnum.Projectile)
                    {
                        rs.Add(OfPath(s.Path));
                        rs.Add(OfRhythm(s.Rhythm));
                        if (ForgeFormula.HomingOf(s) > 0f) rs.Add("Homing");
                        if (ForgeFormula.PierceOf(s) > 0) rs.Add("Pierce");
                        rs.Add(OfSeek(ForgeFormula.SeekOf(s)));
                    }
                    if (s.Pattern == ForgePatternEnum.Trap) rs.Add(OfLayout(s.Layout));
                    if (s.Pattern == ForgePatternEnum.Field) rs.Add(OfField(s.Field));
                    if (ForgeFormula.ScatterOf(s) > 0) rs.Add("Scatter");
                    if (ForgeFormula.FuseOf(s) > 0) rs.Add("Fuse");
                    if (s.DoesHit) rs.Add(OfMark(s.Mark));
                    if (s.DoesHit) rs.Add(OfStatus(s.Status));
                }
            return rs.Where(x => x != null).Distinct().ToList();
        }

        /// <summary>Insight / realm a unit needs to study the manual of a form.</summary>
        public static int InsightFor(string form) => IsSpecial(form) ? ForgeFormula.Cfg.ManualInsightSpecial : MASTER.Contains(form) ? ForgeFormula.Cfg.ManualInsightMaster : IsBasic(form) ? ForgeFormula.Cfg.ManualInsightBasic : ForgeFormula.Cfg.ManualInsightAdvanced;
        public static int RealmFor(string form) => (ForgeFormula.Cfg.TimeSpaceForms?.Contains(form) ?? false) ? ForgeFormula.Cfg.ManualRealmTimeSpace
            : IsSpecial(form) ? ForgeFormula.Cfg.ManualRealmSpecial : MASTER.Contains(form) ? ForgeFormula.Cfg.ManualRealmMaster : IsBasic(form) ? ForgeFormula.Cfg.ManualRealmBasic : ForgeFormula.Cfg.ManualRealmAdvanced;
        public static bool CanStudy(string form, float insight, int realm) => insight + 0.001f >= InsightFor(form) && realm >= RealmFor(form);

        /// <summary>The realms of the manuals a boss of <paramref name="bossGrade"/> may leave: from its realm - ManualRealmBelow
        /// up to its realm (RealmFor of the form).</summary>
        public static bool DropsAt(string form, int bossGrade) =>
            RealmFor(form) <= bossGrade && RealmFor(form) >= bossGrade - Math.Max(0, ForgeFormula.Cfg.ManualRealmBelow);

        /// <summary>
        /// The form a boss of realm <paramref name="bossGrade"/> leaves (any when not given), known or not: only a manual of its
        /// realm band (DropsAt: never above its realm, never more than ManualRealmBelow below it); a boss of
        /// ManualSpecialMinGrade or above: a special one ManualSpecialChance of the time, else an advanced one three times out
        /// of four. Null: no manual of its band (a strong boss leaves no manual of a low realm).
        /// </summary>
        public static string Draw(Random rnd, int bossGrade = int.MaxValue)
        {
            bool Within(string f) => bossGrade == int.MaxValue || DropsAt(f, bossGrade);
            var special = SPECIAL.Where(Within).ToArray();
            if (special.Length > 0 && bossGrade >= ForgeFormula.Cfg.ManualSpecialMinGrade && rnd.NextDouble() < ForgeFormula.Cfg.ManualSpecialChance)
                return special[rnd.Next(special.Length)];
            var advanced = ADVANCED.Where(Within).ToArray();
            var basic = BASIC.Where(Within).ToArray();
            var from = advanced.Length > 0 && (basic.Length == 0 || rnd.NextDouble() < 0.75) ? advanced : basic;
            return from.Length == 0 ? null : from[rnd.Next(from.Length)];
        }

        /// <summary>The manuals a city sells this year (the same for everybody who looks: city, year).</summary>
        public static List<string> Stock(string townId, int year, int count)
        {
            var seed = 17;
            foreach (var ch in townId ?? "") seed = unchecked(seed * 31 + ch);
            var rnd = new Random(unchecked(seed * 31 + year));
            return BASIC.OrderBy(x => rnd.Next()).Take(Math.Max(0, count)).ToList();
        }
    }
}
