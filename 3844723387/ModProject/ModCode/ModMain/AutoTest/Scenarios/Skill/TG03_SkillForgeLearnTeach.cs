using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using System.Linq;
using static MOD_rLvJjS.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Skill
{
    /// <summary>
    /// TG-03 (SkillForgeEvent/SkillForgePatches): a forged book keeps its book when the player learns it and when the
    /// player teaches the martial art to an NPC (the patches register copies with a new soleID).
    /// </summary>
    public class TG03_SkillForgeLearnTeach : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TG-03";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            ForgedBook book = null;
            DataUnit.ActionMartialData learnt = null;
            return new Scenario { Id = "TG-03", Feature = "SkillForgeEvent", Title = "Dao Insight: learnt and taught martial arts keep their book" }
                .Step("patches", c =>
                {
                    var patched = ModMain.Harmony?.GetPatchedMethods().Select(x => $"{x.DeclaringType?.Name}.{x.Name}").ToList() ?? new System.Collections.Generic.List<string>();
                    c.Info($"patched: {string.Join(", ", patched)}");
                    foreach (var m in new[] { "UnitInfoData.StudyActionMartialProp", "UnitActionRoleTeachSkill.SkillTeach", "SkillAttack.Create", "SkillSpecial.Create", "MartialInfoData.get_name", "BattleEffectMgr.Create", "BattleEffectMgr.CreateSync" })
                        c.Assert(patched.Contains(m), $"{m} patched");
                    // the attacks of the subclasses of SkillAttack that have their own Create (a forged book on such a base)
                    var creates = SkillForgePatches.SkillAttackCreatePatch.Patched.Count;
                    c.Info($"Create of SkillAttack and its subclasses patched: {creates}");
                    c.Assert(creates > 20, "every Create of the attacks of the game is patched");
                })
                .Step("forge", c => book = Forge(c, ForgeFormula.SKILL_LEFT, TestEffect(), ForgePatternEnum.Strike))
                .Step("learn", c => { if (book != null) learnt = Learn(c, book); })
                .Step("teach", c =>
                {
                    if (learnt == null) return;
                    var npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC to teach")) return;
                    var copy = UnitActionRoleTeachSkill.SkillTeach(npc, learnt, true);
                    if (!c.Assert(copy?.data != null, $"martial art taught to {npc.GetName()}")) return;
                    var copyBook = SkillForgeEvent.GetBook(copy.data.soleID);
                    c.Info($"taught: {learnt.data.soleID} -> {copy.data.soleID} ({(copy.data.soleID == learnt.data.soleID ? "same soleID" : "new soleID")}), name {copy.data.To<DataProps.MartialData>()?.martialInfo?.name}");
                    c.Assert(copyBook != null, "the NPC's martial art keeps its book");
                    c.AssertEqual(book.EffectPath, copyBook?.EffectPath, "same effect as the book");
                    c.Assert(npc.data.unitData.GetActionMartial(copy.data.soleID) != null, "the NPC knows the martial art");
                })
                .Step("unknown copy", c =>
                {
                    // a martial art that is not forged is never registered
                    c.Assert(SkillForgeEvent.Instance.RegisterCopy("not-a-book", "x", "test") == false, "copy of a martial art that is not forged: ignored");
                    c.Assert(SkillForgeEvent.GetBook("x") == null, "no book for it");
                })
                .Step("api of other mods", c =>
                {
                    // DocApi (other mods by reflection: Taoist's storylines): an NPC creates an art, a copy is taught to the player
                    var npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).Skip(1).FirstOrDefault();
                    if (!c.Assert(npc != null && Helper.DocApi.IsReady, "Dao of Creation ready, an NPC")) return;
                    var essence = Helper.DocApi.GetEssence(npc.GetUnitId());
                    Helper.DocApi.AddEssence(npc.GetUnitId(), 100f);
                    var made = Helper.DocApi.NpcForge(npc.GetUnitId());
                    c.Info($"{npc.GetName()} (Dao Essence {essence:0.#}) made {made} '{Helper.DocApi.BookName(made)}'; its arts: {string.Join(", ", Helper.DocApi.ArtsOf(npc.GetUnitId()))}");
                    if (!c.Assert(made != null && Helper.DocApi.IsForged(made), "an NPC creates a martial art")) return;
                    c.Assert(Helper.DocApi.ArtsOf(npc.GetUnitId()).Contains(made), "and has learnt it");
                    var copy = Helper.DocApi.GiveCopy(made, Player.GetUnitId(), true);
                    c.Info($"taught to the player: {copy}");
                    c.Assert(copy != null && copy != made && Player.data.unitData.GetActionMartial(copy) != null, "a copy taught to the player (learnt)");
                    c.AssertEqual(SkillForgeEvent.GetBook(made)?.EffectPath, SkillForgeEvent.GetBook(copy)?.EffectPath, "the copy keeps the book");
                    c.Assert(Helper.DocApi.NpcForge("no-such-unit") == null && Helper.DocApi.GiveCopy("x", Player.GetUnitId(), false) == null, "unknown ids: null");
                })
                .Step("api by reflection", c =>
                {
                    // as another mod calls it (no reference to Dao of Creation): ModLib ModApiHelper
                    const string API = "MOD_rLvJjS.Helper.DocApi";
                    var npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).Skip(2).FirstOrDefault();
                    c.Assert(ModApiHelper.Has(API, 1) && ModApiHelper.Get(API, "IsReady", false), $"DocApi found, version {ModApiHelper.VersionOf(API)}, ready");
                    if (!c.Assert(npc != null, "an NPC")) return;
                    ModApiHelper.Invoke(API, "AddEssence", npc.GetUnitId(), 100f);
                    var made = ModApiHelper.Call<string>(API, "NpcForge", null, npc.GetUnitId());
                    c.Info($"by reflection: {npc.GetName()} made {made} '{ModApiHelper.Call<string>(API, "BookName", null, made)}'");
                    c.Assert(made != null && ModApiHelper.Call(API, "IsForged", false, made), "an NPC creates a martial art");
                    c.Assert(ModApiHelper.Call(API, "ArtsOf", new string[0], npc.GetUnitId()).Contains(made), "and has learnt it");
                    c.Assert(ModApiHelper.Call(API, "GetEssence", -1f, npc.GetUnitId()) >= 0f, "its Dao Essence");
                    c.Assert(ModApiHelper.Call(API, "NoSuchMember", "fallback") == "fallback", "a missing member: the fallback");
                });
        }
    }
}
