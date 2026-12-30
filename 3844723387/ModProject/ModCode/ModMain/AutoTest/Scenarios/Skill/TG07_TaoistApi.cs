using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Skill
{
    /// <summary>
    /// TG-07 (with Taoist; skipped without it): Taoist's own bridge to Dao of Creation (MOD_nE7UL2.Helper.DocHelper, found by
    /// reflection) works with this build of DocApi: ready, an NPC creates an art, a copy taught to the player, Dao Essence.
    /// The storylines that use it (Q, R) are tested by Taoist (TS-17, TS-18).
    /// </summary>
    public class TG07_TaoistApi : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TG-07";

        private const string HELPER = "MOD_nE7UL2.Helper.DocHelper";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TG-07", Feature = "DocApi", Title = "Dao of Creation as Taoist sees it (its DocHelper)" }
                .Step("bridge", c =>
                {
                    if (!ForgeFormula.TaoistLoaded) { c.Skip("Taoist is not loaded"); return; }
                    if (!ModApiHelper.IsLoaded(HELPER)) { c.Skip("this Taoist has no DocHelper (before 6.2)"); return; }
                    var wanted = ModApiHelper.Get(HELPER, "API_VERSION", 0);
                    c.Assert(wanted > 0 && wanted <= DocApi.VERSION, $"Taoist is written for DocApi {wanted}, this is {DocApi.VERSION}");
                    if (!c.Assert(ModApiHelper.Get(HELPER, "Ready", false), "Taoist finds Dao of Creation ready")) return;
                    var npc = Npcs.Where(x => !x.isDie).OrderByDescending(x => SkillForgeEvent.Talent(x)).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC")) return;
                    var id = npc.GetUnitId();
                    SkillForgeEvent.Instance.SetEssence(npc, 0f);
                    ModApiHelper.Invoke(HELPER, "AddEssence", id, 100f);
                    c.Assert(DocApi.GetEssence(id) >= 99f, $"Dao Essence given by Taoist ({DocApi.GetEssence(id)})");
                    var made = ModApiHelper.Call<string>(HELPER, "NpcForge", null, id);
                    if (!c.Assert(made != null, "an NPC creates a martial art for a storyline")) return;
                    c.AssertEqual(SkillForgeEvent.GetBook(made).Name, ModApiHelper.Call<string>(HELPER, "BookName", null, made), "its name");
                    c.AssertEqual(SkillForgeEvent.GetBook(made).EffectPath, ForgeDraft.FromCode(DocApi.BookCode(made))?.Stage.EffectPath, "the code of its design");
                    c.Assert(ModApiHelper.Call(HELPER, "ArtsOf", new string[0], id).Contains(made), "the arts of the NPC");
                    var copy = ModApiHelper.Call<string>(HELPER, "GiveCopy", null, made, Player.GetUnitId(), true);
                    c.Assert(copy != null && Player.data.unitData.GetActionMartial(copy) != null, "taught to the player");
                    c.Assert(ModApiHelper.Call(HELPER, "ArtsOf", new string[0], Player.GetUnitId()).Contains(copy), "the arts of the player: the check of TS-17 / TS-18");
                })
                .Step("options page", c =>
                {
                    if (!ForgeFormula.TaoistLoaded) return;
                    // what the pages of S&M Configs are made of (the window itself: Taoist TT-02)
                    var mine = ModOptionsHelper.LoadedOptions().FirstOrDefault(x => x.Key == "rLvJjS");
                    c.Assert(mine.Value != null && mine.Value.Options.Count > 0, $"the options of Dao of Creation are offered to S&M Configs ({mine.Value?.Options.Count})");
                    var untranslated = mine.Value.Options.SelectMany(o => new[] { o.Label, o.Desc, o.Group }).Where(k => !string.IsNullOrEmpty(k) && GameTool.LS(k) == k).Distinct().ToList();
                    c.AssertEqual(0, untranslated.Count, $"every text of the page exists ({string.Join(", ", untranslated)})");
                });
        }
    }
}
