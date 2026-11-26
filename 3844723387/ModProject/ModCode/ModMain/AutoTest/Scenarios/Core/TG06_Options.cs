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
using static MOD_rLvJjS.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static MOD_rLvJjS.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Core
{
    /// <summary>
    /// TG-06 (doc_options.json, ModLib ModOptionsHelper): what a settings window writes (Taoist S&amp;M Configs: every value of
    /// the page) is applied at the next load of the settings, only the values changed are kept in the file, a file of an
    /// earlier version loses the former defaults; the player's file is put back at the end.
    /// </summary>
    public class TG06_Options : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TG-06";

        private const string ID = "rLvJjS";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            string saved = null;
            var file = "";
            return new Scenario { Id = "TG-06", Feature = "ModOptions", Title = "Options of the mod: written by a settings window, applied, only the changes kept" }
                .Step("keep the file", c =>
                {
                    file = ModOptionsHelper.ValuesFilePath(ID);
                    saved = System.IO.File.Exists(file) ? System.IO.File.ReadAllText(file) : null;
                    c.Info($"{file}: {saved?.Replace("\r", "").Replace("\n", " ")}");
                    var chosen = saved == null ? new Dictionary<string, object>() : ModOptionsHelper.ParseValues(saved);
                    c.Assert(chosen.ContainsKey(ModOptionsHelper.FORMAT_KEY), "the file holds only the changes (its format is written)");
                })
                .Step("write as a settings window", c =>
                {
                    var values = ModOptionsHelper.ReadValues(ID);
                    var schema = ModOptionsHelper.ReadSchema(ID);
                    c.AssertEqual(schema.Options.Count, schema.Options.Count(o => values.ContainsKey(o.Key)), "every option has a value to show (the chosen one, else the default)");
                    values["SkillForge.PowerUltimate"] = 5.0;
                    ModOptionsHelper.WriteValues(ID, values);
                    ModMain.ModObj.LoadSettings(ID);
                    c.AssertBetween(ForgeFormula.Cfg.PowerUltimate, 4.99, 5.01, "applied at the next load");
                    c.Assert(System.IO.File.ReadAllText(file).Contains("SkillForge.PowerUltimate"), "the change is kept");
                    c.Assert(!System.IO.File.ReadAllText(file).Contains("SkillForge.SummonHpShare") || saved != null && saved.Contains("SkillForge.SummonHpShare"), "a value not changed is not written");
                })
                .Step("back to the default", c =>
                {
                    var values = ModOptionsHelper.ReadValues(ID);
                    values["SkillForge.PowerUltimate"] = ModOptionsHelper.Defaults(ID)["SkillForge.PowerUltimate"];
                    ModOptionsHelper.WriteValues(ID, values);
                    ModMain.ModObj.LoadSettings(ID);
                    c.Assert(!System.IO.File.ReadAllText(file).Contains("SkillForge.PowerUltimate"), "a value put back to its default leaves the file");
                    c.AssertBetween(ForgeFormula.Cfg.PowerUltimate, new ModStts._SkillForge().PowerUltimate - 0.001, new ModStts._SkillForge().PowerUltimate + 0.001, "the default again");
                })
                .Step("a file of an earlier version", c =>
                {
                    System.IO.File.WriteAllText(file, "{ \"SkillForge.YearlyEssencePerTalent\": 0.12, \"SkillForge.PointsDotTickRate\": 6.0, \"SkillForge.MaxDrafts\": 12 }");
                    ModMain.ModObj.LoadSettings(ID);
                    c.AssertBetween(ForgeFormula.Cfg.YearlyEssencePerTalent, 0.0099, 0.0101, "Dao Essence a year: insight / 100 (0.12 was a former default, never chosen)");
                    c.AssertEqual(12, ForgeFormula.Cfg.MaxDrafts, "a value the player changed is kept");
                    System.IO.File.WriteAllText(file, "{ \"$format\": 2, \"SkillForge.YearlyEssencePerTalent\": 0.12 }");
                    ModMain.ModObj.LoadSettings(ID);
                    c.AssertBetween(ForgeFormula.Cfg.YearlyEssencePerTalent, 0.1199, 0.1201, "the same value chosen now is kept");
                })
                .Step("restore", c =>
                {
                    if (saved != null) System.IO.File.WriteAllText(file, saved); else System.IO.File.Delete(file);
                    ModMain.ModObj.LoadSettings(ID);
                });
        }
    }
}
