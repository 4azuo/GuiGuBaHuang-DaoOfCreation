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
                    foreach (var m in new[] { "UnitInfoData.StudyActionMartialProp", "UnitActionRoleTeachSkill.SkillTeach", "SkillAttack.Create", "MartialInfoData.get_name", "BattleEffectMgr.Create", "BattleEffectMgr.CreateSync" })
                        c.Assert(patched.Contains(m), $"{m} patched");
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
                });
        }
    }
}
