using MOD_rLvJjS.Mod;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// The bases of the heart arts (BattleAbilityBase) by element: each asks a basis to be learnt (basType / basRequire:
    /// basAllAny - any basis -, or one of the 12 bases), read with the game's own numbers (MartialInfoData.basType /
    /// basRequire of a book of the base, UnitActionPropMartialStudy.IsBasRequire). A forged heart art takes a base of the
    /// element of its effect (its first element with a basis, ForgeFormula.BASIS_OF; light, dark, none: any basis): the
    /// basis it asks is the one its effect already needs (a random base of any element could not be learnt).
    /// </summary>
    public static class HeartBases
    {
        public const string ANY = "basAllAny";

        private static readonly Dictionary<string, KeyValuePair<string, int>> _requirements = new Dictionary<string, KeyValuePair<string, int>>();

        /// <summary>The element (basType) of a base of heart art, null when it is not one.</summary>
        public static string ElementOf(int baseId)
        {
            try { return g.conf.battleAbilityBase.GetItem(baseId)?.basType; }
            catch { return null; }
        }

        /// <summary>The bases of heart art of an element at the realm <paramref name="grade"/>.</summary>
        public static List<int> Of(string element, int grade) =>
            SkillHelper.GetMartialBaseIds(MartialType.Ability, grade).Where(b => ElementOf(b) == element).ToList();

        /// <summary>The element (basType) of a heart art of the effect: that of its first element with a basis, else any basis.</summary>
        public static string ElementOfEffect(EffectCatalogItem e)
        {
            var el = e?.Element?.FirstOrDefault(x => ForgeFormula.BASIS_OF.ContainsKey(x));
            return el == null ? ANY : BasType(ForgeFormula.BASIS_OF[el]);
        }

        /// <summary>
        /// The bases of <paramref name="bases"/> a heart art of the effect may take: those of its element, else those of
        /// any basis, else all of them.
        /// </summary>
        public static List<int> ForEffect(EffectCatalogItem e, IList<int> bases)
        {
            var el = ElementOfEffect(e);
            var of = bases.Where(b => ElementOf(b) == el).ToList();
            if (of.Count == 0) of = bases.Where(b => ElementOf(b) == ANY).ToList();
            return of.Count > 0 ? of : bases.ToList();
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
            if (basType == ANY) return ForgeFormula.BASIS_OF.Values.Distinct().Select(x => SkillForgeEvent.Basis(w, x)).DefaultIfEmpty(0).Max();
            return SkillForgeEvent.Basis(w, BasisKey(basType));
        }

        /// <summary>"basisBlade" -> "basBlade" (the basType of the game).</summary>
        public static string BasType(string basisKey) => basisKey != null && basisKey.StartsWith("basis") ? "bas" + basisKey.Substring(5) : basisKey;

        /// <summary>"basBlade" -> "basisBlade" (UnitDynPropertyEnum).</summary>
        public static string BasisKey(string basType) => basType != null && basType.StartsWith("bas") && !basType.StartsWith("basis") ? "basis" + basType.Substring(3) : basType;

        /// <summary>The name of an element ("any basis" for basAllAny).</summary>
        public static string ElementName(string basType) =>
            basType == ANY ? GameTool.LS("doc_heart_el_any") : string.IsNullOrEmpty(basType) ? "-" : SkillForgeEvent.BasisName(BasisKey(basType));
    }
}
