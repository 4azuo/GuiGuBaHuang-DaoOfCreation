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
        /// 2: StatusNames, SetStatusResist, GetStatusResist).</summary>
        public const int VERSION = 2;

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
        /// "All": every status), 0..100 % (0 takes it off): the status is shrugged off at this chance (with a stance's
        /// resistance, drawn one after the other). Kept for the game session, not saved: set it again at each load. False:
        /// unknown status or no unit id.
        /// </summary>
        public static bool SetStatusResist(string unitId, string status, int percent)
        {
            if (string.IsNullOrEmpty(unitId) || !StatusOf(status, out var s)) return false;
            ForgeStatuses.SetUnitResist(unitId, s, percent);
            return true;
        }

        /// <summary>The lasting resistance (%) of a unit to a status (the best of its own and of "All"; 0: none or unknown).</summary>
        public static int GetStatusResist(string unitId, string status) =>
            StatusOf(status, out var s) ? ForgeStatuses.UnitResistOf(unitId, s) : 0;
    }
}