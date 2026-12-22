using MOD_rLvJjS.Mod;
using ModLib.Enum;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// The bases of the heart arts (BattleAbilityBase) by element: each asks a basis to be learnt (basType / basRequire:
    /// basAllAny - any basis -, or one of the 12 bases), read with the game's own study check
    /// (MartialInfoData.basType / basRequire of a book of the base, UnitActionPropMartialStudy.IsBasRequire). A heart art made on a base whose basis the player lacks
    /// cannot be learnt: the player chooses the element on page 4 of Dao Insight, a random base is drawn among those the
    /// unit can learn.
    /// </summary>
    public static class HeartBases
    {
        public const string ANY = "basAllAny";

        /// <summary>The elements in the order of the choice: any basis, then the weapons and the six roots.</summary>
        public static readonly string[] ELEMENTS =
        {
            ANY, "basBlade", "basSpear", "basSword", "basFist", "basPalm", "basFinger",
            "basFire", "basFroze", "basThunder", "basWind", "basEarth", "basWood",
        };

        private static readonly Dictionary<string, KeyValuePair<string, int>> _requirements = new Dictionary<string, KeyValuePair<string, int>>();
        private static readonly Random _random = new Random();

        /// <summary>The element (basType) of a base of heart art, null when it is not one.</summary>
        public static string ElementOf(int baseId)
        {
            try { return g.conf.battleAbilityBase.GetItem(baseId)?.basType; }
            catch { return null; }
        }

        /// <summary>The bases of heart art of an element at the realm <paramref name="grade"/>.</summary>
        public static List<int> Of(string element, int grade) =>
            SkillHelper.GetMartialBaseIds(MartialType.Ability, grade).Where(b => ElementOf(b) == element).ToList();

        /// <summary>The elements that have a base at the realm, in the order of ELEMENTS.</summary>
        public static List<string> Elements(int grade)
        {
            var have = new HashSet<string>(SkillHelper.GetMartialBaseIds(MartialType.Ability, grade).Select(ElementOf).Where(x => x != null));
            return ELEMENTS.Where(have.Contains).Concat(have.Where(x => !ELEMENTS.Contains(x)).OrderBy(x => x)).ToList();
        }

        /// <summary>
        /// The basis a book of the base asks at the realm and how much (the game's check of a study, on a book made for it);
        /// key null: none.
        /// </summary>
        public static KeyValuePair<string, int> Requirement(int baseId, int grade)
        {
            var key = $"{baseId}:{grade}";
            if (_requirements.TryGetValue(key, out var r)) return r;
            r = new KeyValuePair<string, int>(null, 0);
            try
            {
                // the basis and the value the game shows on the book (MartialInfoData; GetBasRequire answers a
                // DataStruct<string, int> whose number reads wrong through the interop)
                var info = SkillHelper.NewMartial(MartialType.Ability, baseId, grade, 1)?.To<DataProps.MartialData>()?.martialInfo;
                var basType = info?.basType;
                if (!string.IsNullOrEmpty(basType) && basType != "0") r = new KeyValuePair<string, int>(basType, info.basRequire);
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"HeartBases: requirement of {baseId}: {ex.Message}");
            }
            _requirements[key] = r;
            return r;
        }

        /// <summary>The requirement of an element at the realm (that of its first base: the bases of an element ask the same).</summary>
        public static KeyValuePair<string, int> ElementRequirement(string element, int grade)
        {
            var b = Of(element, grade).FirstOrDefault();
            return b == 0 ? new KeyValuePair<string, int>(null, 0) : Requirement(b, grade);
        }

        /// <summary>The unit has the basis to learn a book of the base.</summary>
        public static bool CanLearn(WorldUnitBase w, int baseId, int grade)
        {
            if (w == null) return true;
            var r = Requirement(baseId, grade);
            if (r.Key == null) return true;
            try { return UnitActionPropMartialStudy.IsBasRequire(w, r.Key, r.Value); }
            catch { return Have(w, r.Key) >= r.Value; }
        }

        public static bool CanLearnElement(WorldUnitBase w, string element, int grade)
        {
            var b = Of(element, grade).FirstOrDefault();
            return b == 0 || CanLearn(w, b, grade);
        }

        /// <summary>The basis of the unit for a basType of the game (any: its highest basis).</summary>
        public static int Have(WorldUnitBase w, string basType)
        {
            if (w == null || string.IsNullOrEmpty(basType)) return 0;
            if (basType == ANY) return ELEMENTS.Skip(1).Select(x => SkillForgeEvent.Basis(w, BasisKey(x))).DefaultIfEmpty(0).Max();
            return SkillForgeEvent.Basis(w, BasisKey(basType));
        }

        /// <summary>"basBlade" -> "basisBlade" (UnitDynPropertyEnum).</summary>
        public static string BasisKey(string basType) => basType != null && basType.StartsWith("bas") && !basType.StartsWith("basis") ? "basis" + basType.Substring(3) : basType;

        /// <summary>The name of an element ("any basis" for basAllAny).</summary>
        public static string ElementName(string basType) =>
            basType == ANY ? GameTool.LS("doc_heart_el_any") : string.IsNullOrEmpty(basType) ? "-" : SkillForgeEvent.BasisName(BasisKey(basType));

        /// <summary>A random base of the element at the realm (0: none).</summary>
        public static int RandomOf(string element, int grade)
        {
            var bases = Of(element, grade);
            if (bases.Count == 0) return 0;
            lock (_random) return bases[_random.Next(bases.Count)];
        }

        /// <summary>The bases of <paramref name="bases"/> the unit can learn, all of them when it can learn none.</summary>
        public static List<int> Learnable(WorldUnitBase w, IList<int> bases, int grade)
        {
            var ok = bases.Where(b => CanLearn(w, b, grade)).ToList();
            return ok.Count > 0 ? ok : bases.ToList();
        }
    }
}
