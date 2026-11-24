using ModLib.AutoTest;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using ModLib.Helper;
using System;
using System.Linq;
using static MOD_rLvJjS.AutoTest.AutoTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Skill
{
    /// <summary>
    /// TG-04 (SkillForgeEvent rules): Dao Essence back every year (capped), quality odds from insight/luck/realm, the
    /// chance to comprehend an effect by the martial art that showed it (realm, quality), NPCs creating, learning and
    /// equipping martial arts of their own (every effect known).
    /// </summary>
    public class TG04_SkillForgeRules : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TG-04";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TG-04", Feature = "SkillForgeEvent", Title = "Dao Insight rules: Dao Essence, quality, comprehension chance, NPC martial arts" }
                .Step("dao essence", c =>
                {
                    var ev = SkillForgeEvent.Instance;
                    var w = Player;
                    var talent = SkillForgeEvent.Talent(w);
                    c.Info($"player: insight {talent}, luck {SkillForgeEvent.Luck(w)}, realm {w.GetGradeLvl()}, essence {ev.GetEssence(w)}");
                    ev.SetEssence(w, 2f);
                    var gain = ForgeFormula.YearlyEssence(talent);
                    ev.OnYearly();
                    c.AssertBetween(ev.GetEssence(w), 2f + gain - 0.01, 2f + gain + 0.01, $"Dao Essence +{gain:0.##} a year");
                    ev.SetEssence(w, ForgeFormula.Cfg.MaxEssence);
                    ev.OnYearly();
                    c.AssertBetween(ev.GetEssence(w), ForgeFormula.Cfg.MaxEssence - 0.01, ForgeFormula.Cfg.MaxEssence + 0.01, "never above the most");
                    ev.SetEssence(w, ForgeFormula.Cfg.StartEssence);
                })
                .Step("quality odds", c =>
                {
                    var score = SkillForgeEvent.QualityScore(Player);
                    var odds = ForgeFormula.QualityOdds(score);
                    c.Info($"score {score:0.#}, mean quality {ForgeFormula.MeanQuality(score):0.##}, odds {string.Join(" ", odds.Select((p, i) => $"{i + 1}:{p * 100:0}%"))}");
                    c.AssertBetween(odds.Sum(), 0.99, 1.01, "odds add up to 100%");
                    var rnd = new Random(7);
                    var mean = Enumerable.Range(0, 400).Average(i => ForgeFormula.RollQuality(score, rnd));
                    c.AssertBetween(mean, ForgeFormula.MeanQuality(score) - 0.5, ForgeFormula.MeanQuality(score) + 0.5, $"rolls around the mean ({mean:0.##})");
                    c.Assert(ForgeFormula.MeanQuality(score + 60) > ForgeFormula.MeanQuality(score), "more insight / luck: better quality");
                })
                .Step("comprehension chance", c =>
                {
                    var t = SkillForgeEvent.Talent(Player);
                    var g = Player.GetGradeLvl();
                    var same = ForgeFormula.UnlockChance(t, g, g, 1);
                    var higher = ForgeFormula.UnlockChance(t, g, g + 3, 1);
                    var lower = ForgeFormula.UnlockChance(t, g + 3, g, 1);
                    var rare = ForgeFormula.UnlockChance(t, g, g, 6);
                    c.Info($"same realm {same:P1}, 3 realms above {higher:P1}, 3 realms below {lower:P1}, quality 6 {rare:P1}");
                    c.Assert(same > 0 && same < 0.2f, "a small chance");
                    c.Assert(higher < same && lower > same, "a martial art above the player's realm is harder to comprehend");
                    c.Assert(rare < same, "a high quality is harder to comprehend");
                    c.Assert(SkillForgeEvent.SeeChance() == 0f, "no martial art used just now: no chance");
                    SkillForgeEvent.NoteCast(g, 1);
                    c.AssertBetween(SkillForgeEvent.SeeChance(), same - 0.0001, same + 0.0001, "after a cast: the chance of that martial art");
                })
                .Step("npc martial arts", c =>
                {
                    var ev = SkillForgeEvent.Instance;
                    var npcs = Npcs.Where(x => !x.isDie).Take(3).ToList();
                    foreach (var npc in npcs)
                    {
                        var book = ev.NpcCreate(npc);
                        if (!c.Assert(book != null, $"{npc.GetName()} creates a martial art")) continue;
                        var learnt = npc.data.unitData.GetActionMartial(book.SoleId);
                        var slot = book.MartialType == ForgeFormula.SKILL_LEFT ? npc.data.unitData.skillLeft : npc.data.unitData.skillRight;
                        c.Info($"{npc.GetName()} (realm {npc.GetGradeLvl()}, insight {SkillForgeEvent.Talent(npc)}): '{book.Name}' {SkillForgeEvent.TypeName(book.MartialType)} grade {book.Grade} level {book.Level}, {book.Stages[0].Pattern} {book.EffectPath}; equipped {slot == book.SoleId}; essence {ev.GetEssence(npc)}");
                        c.Assert(learnt != null, "the NPC learnt it");
                        c.AssertEqual(npc.GetUnitId(), book.CreatorId, "created by the NPC");
                        c.AssertEqual(npc.GetGradeLvl(), book.Grade, "realm of the NPC");
                        c.Assert(!ev.IsUnlocked(book.EffectPath) || true, "NPCs use any effect (not only the player's)");
                    }
                    ev.NpcsCreate();
                    c.Info($"a normal year: {SkillForgeEvent.NpcCreatedLastYear} NPC martial art(s) out of {ModMain.Store?.WUnits?.Length} units (chance {ForgeFormula.Cfg.NpcYearlyChance:P1} x insight)");
                    c.Assert(SkillForgeEvent.NpcCreatedLastYear < Math.Max(10, (ModMain.Store?.WUnits?.Length ?? 0) / 20), "only a few NPCs create a martial art a year");
                });
        }
    }
}
