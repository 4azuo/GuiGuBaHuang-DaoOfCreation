using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using System;
using System.Linq;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// What other mods may ask of Dao of Creation, by reflection (no reference to this assembly): type
    /// "MOD_rLvJjS.Helper.DocApi", public static members, plain types only (unit ids, soleIDs). Kept stable: a new member
    /// raises VERSION, none is removed or changed. Taoist uses it in its storylines (an NPC creating a martial art,
    /// teaching it). Every call is safe: false / null when Dao of Creation is not ready or the ids are unknown.
    /// </summary>
    public static class DocApi
    {
        /// <summary>Version of this API (1: IsReady, NpcForge, GiveCopy, BookName, IsForged, ArtsOf, GetEssence, AddEssence;
        /// 2: StatusNames, SetStatusResist, GetStatusResist; 3: the resistances by source - SetStatusResist(source, ...),
        /// RegisterStatusResistProvider, GetStatusResist(source, ...) -, Inflict; 4: IsSummoning; 5: BookCode).</summary>
        public const int VERSION = 5;

        /// <summary>
        /// True only while a forged art is making its summon (the game's CreateUnitMonst called by Dao of Creation): a mod
        /// that changes the monsters made in a battle (growth, traits, shields) leaves this one alone - Dao of Creation sets
        /// its HP / attack / defense to a share of its caster's right after (SummonHpShare / SummonAttackShare /
        /// SummonDefenseShare). Read it in the unit-made event of the game: it is false again once CreateUnitMonst returns.
        /// </summary>
        public static bool IsSummoning => ForgeBattle.Summoning;

        /// <summary>Dao of Creation is loaded in this game (its save data and effect catalog).</summary>
        public static bool IsReady => SkillForgeEvent.Instance != null && EffectCatalogHelper.All.Count > 0;

        private static WorldUnitBase Unit(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return null;
            try { return g.world?.unit?.GetUnit(unitId); } catch { return null; }
        }

        /// <summary>
        /// An NPC creates an attack martial art (a random effect, its insight and Dao Essence as for any NPC), learns it and
        /// may put it in its slot. Returns its soleID (null: it could not).
        /// </summary>
        public static string NpcForge(string unitId)
        {
            try
            {
                var w = Unit(unitId);
                if (!IsReady || w == null || w.isDie || w.IsPlayer()) return null;
                return SkillForgeEvent.Instance.NpcCreate(w)?.SoleId;
            }
            catch (Exception ex) { DebugHelper.WriteLine($"DocApi.NpcForge: {ex.Message}"); return null; }
        }

        /// <summary>
        /// A copy of a forged martial art given to a unit (in its bag: the same stages, kind, realm, quality; base martial
        /// art of the source when found), learnt at once when <paramref name="learn"/> (teaching). Returns the soleID of the
        /// copy (null: unknown art or unit).
        /// </summary>
        public static string GiveCopy(string soleId, string toUnitId, bool learn)
        {
            try
            {
                var book = SkillForgeEvent.GetBook(soleId);
                var to = Unit(toUnitId);
                if (!IsReady || book == null || to == null || to.isDie) return null;
                var type = (MartialType)book.MartialType;
                var baseId = BaseOf(book);
                if (baseId <= 0)
                {
                    var bases = SkillHelper.GetMartialBaseIds(type, book.Grade);
                    if (bases.Count == 0) return null;
                    baseId = bases[0];
                }
                var prop = SkillHelper.NewMartial(type, baseId, book.Grade, book.Level);
                if (prop == null) return null;
                to.AddUnitProp(prop);
                SkillForgeEvent.Instance.RegisterCopy(book.SourceId ?? book.SoleId, prop.soleID, "given");
                if (learn) to.data.unitData.StudyActionMartialProp(prop);
                return prop.soleID;
            }
            catch (Exception ex) { DebugHelper.WriteLine($"DocApi.GiveCopy: {ex.Message}"); return null; }
        }

        /// <summary>The base martial art of a forged one: from its creator's martial arts or bag (0: not found).</summary>
        private static int BaseOf(ForgedBook book)
        {
            var w = Unit(book.CreatorId);
            if (w == null) return 0;
            var learnt = w.data.unitData.GetActionMartial(book.SoleId)?.data?.To<DataProps.MartialData>();
            if (learnt != null) return learnt.martialInfo.baseID;
            var prop = w.GetUnitProps().FirstOrDefault(x => x.soleID == book.SoleId);
            return prop?.To<DataProps.MartialData>()?.martialInfo?.baseID ?? 0;
        }

        /// <summary>The name of a forged martial art (null: not forged).</summary>
        public static string BookName(string soleId) => SkillForgeEvent.GetBook(soleId)?.Name;

        /// <summary>The DOC1 code of the design of a forged martial art (VERSION 5), what the art library of the website takes;
        /// null: not forged, or made by Arts Fusion (several stages: no single design).</summary>
        public static string BookCode(string soleId) => ForgeDraft.CodeOf(SkillForgeEvent.GetBook(soleId));

        /// <summary>A martial art made by Dao Insight / Arts Fusion (or a copy of one).</summary>
        public static bool IsForged(string soleId) => SkillForgeEvent.GetBook(soleId) != null;

        /// <summary>The forged martial arts a unit has learnt (soleIDs).</summary>
        public static string[] ArtsOf(string unitId)
        {
            try
            {
                var w = Unit(unitId);
                if (!IsReady || w == null) return new string[0];
                return SkillForgeEvent.Instance.Books.Keys.Where(id => w.data.unitData.GetActionMartial(id) != null).ToArray();
            }
            catch (Exception ex) { DebugHelper.WriteLine($"DocApi.ArtsOf: {ex.Message}"); return new string[0]; }
        }

        /// <summary>Dao Essence of a unit (what creating a martial art costs).</summary>
        public static float GetEssence(string unitId)
        {
            var w = Unit(unitId);
            return !IsReady || w == null ? 0f : SkillForgeEvent.Instance.GetEssence(w);
        }

        /// <summary>Dao Essence given to (or taken from) a unit, within its bounds (a reward of a story).</summary>
        public static void AddEssence(string unitId, float amount)
        {
            var w = Unit(unitId);
            if (!IsReady || w == null) return;
            SkillForgeEvent.Instance.SetEssence(w, SkillForgeEvent.Instance.GetEssence(w) + amount);
        }

        /// <summary>The statuses of the forged arts (names for SetStatusResist / GetStatusResist), and "All".</summary>
        public static string[] StatusNames =>
            new[] { "All" }.Concat(System.Enum.GetNames(typeof(ForgeStatusEnum)).Where(x => x != nameof(ForgeStatusEnum.None))).ToArray();

        private static bool StatusOf(string status, out ForgeStatusEnum s)
        {
            s = ForgeStatusEnum.None;
            if (string.Equals(status, "All", StringComparison.OrdinalIgnoreCase)) return true;
            return System.Enum.TryParse(status, true, out s) && s != ForgeStatusEnum.None;
        }

        /// <summary>
        /// A lasting resistance of a unit to a status of the forged arts (<paramref name="status"/>: a name of StatusNames,
        /// "All": every status), 0..100 % (0 takes it off), from the source "default" (DocApi 2: the same as
        /// SetStatusResist("default", ...)). False: unknown status or no unit id.
        /// </summary>
        public static bool SetStatusResist(string unitId, string status, int percent) =>
            SetStatusResist(ForgeStatuses.DEFAULT_SOURCE, unitId, status, percent);

        /// <summary>
        /// A lasting resistance of a unit to a status of the forged arts from a <paramref name="source"/> (a mod or one of
        /// its features: "MyriadRaces.race", "Taoist.constitution"...), 0..100 % (0 takes it off). The sources do not replace
        /// each other: a status gets through each of them (1 - Π(1 - r), at most StatusResistCap, 90 %), then through a
        /// stance. Kept for the game session, not saved: set it again at each load. False: unknown status or no unit id.
        /// </summary>
        public static bool SetStatusResist(string source, string unitId, string status, int percent)
        {
            if (string.IsNullOrEmpty(unitId) || !StatusOf(status, out var s)) return false;
            ForgeStatuses.SetUnitResist(source, unitId, s, percent);
            return true;
        }

        /// <summary>
        /// A provider of lasting resistances for a <paramref name="source"/>: (unit id, status name of StatusNames) -> 0..100 %,
        /// asked for world units when a status is drawn (keep it cheap; an exception counts as 0). One a source: registered
        /// again, it is replaced; null removes it. Combined with the values set for that source by the best of both, and
        /// with the other sources as SetStatusResist. False: no source.
        /// </summary>
        public static bool RegisterStatusResistProvider(string source, Func<string, string, int> provider)
        {
            if (string.IsNullOrEmpty(source)) return false;
            ForgeStatuses.SetResistProvider(source, provider);
            return true;
        }

        /// <summary>The lasting resistance (%) of a unit to a status, every source together (0: none or unknown).</summary>
        public static int GetStatusResist(string unitId, string status) =>
            StatusOf(status, out var s) ? ForgeStatuses.UnitResistOf(unitId, s) : 0;

        /// <summary>The lasting resistance (%) of a unit to a status from one source (0: none or unknown).</summary>
        public static int GetStatusResist(string source, string unitId, string status) =>
            StatusOf(status, out var s) ? ForgeStatuses.SourceResistOf(source, unitId, s) : 0;

        /// <summary>
        /// A status of the forged arts put on <paramref name="target"/> by <paramref name="caster"/> outside a forged art (a
        /// constitution, a special monster...): both are battle units of the game (UnitCtrlBase, a monster too), the status
        /// a name of StatusNames, for <paramref name="seconds"/> (within the bounds of the status), its values (damage over
        /// time, lowered stats) from <paramref name="hitDamage"/>, the damage of the hit it follows, as for a forged art.
        /// Resistances, bosses and stacks as for a forged art. True: put (or renewed); false: resisted, unknown or no unit.
        /// </summary>
        public static bool Inflict(object caster, object target, string status, float seconds, long hitDamage)
        {
            try
            {
                if (!(caster is UnitCtrlBase c) || !(target is UnitCtrlBase t) || t.isDie || !StatusOf(status, out var s) || s == ForgeStatusEnum.None)
                    return false;
                var before = ForgeStatuses.Applied.TryGetValue(s, out var n0) ? n0 : 0;
                ForgeStatuses.Apply(c, t, new ForgeStage { Pattern = ForgePatternEnum.Strike, Status = s, StatusChance = 100, StatusSec = Math.Max(0.1f, seconds) }, Math.Max(1L, hitDamage));
                return (ForgeStatuses.Applied.TryGetValue(s, out var n1) ? n1 : 0) > before;
            }
            catch (Exception ex) { DebugHelper.WriteLine($"DocApi.Inflict: {ex.Message}"); return false; }
        }    }
}