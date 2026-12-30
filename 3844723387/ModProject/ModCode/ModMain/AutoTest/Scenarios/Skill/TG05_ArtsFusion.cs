using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Skill
{
    /// <summary>
    /// TG-05 (SkillForgeEvent Arts Fusion): locked (requirements shown), opened by its story once the comprehension points
    /// and the realm are enough, then two forged attacks fused into one with both stages (preview of the fused cast), the
    /// sources removed, Dao Essence paid.
    /// </summary>
    public class TG05_ArtsFusion : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TG-05";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            ForgedBook a = null, b = null;
            int minGrade = 0, insight = 0;
            float essence = 0, cost = 0, cooldown = 0;
            int grade = 0, mean = 0, mp = 0, chosenBase = 0;
            return new Scenario { Id = "TG-05", Feature = "SkillForgeEvent", Title = "Arts Fusion: locked, story, fuse two martial arts with their stages" }
                .Step("locked", c =>
                {
                    var ev = SkillForgeEvent.Instance;
                    minGrade = ForgeFormula.Cfg.FusionMinGrade;
                    insight = ev.Insight;
                    c.Assert(!ev.FusionUnlocked, "Arts Fusion locked in a new save");
                    c.Info($"label: {ev.FusionLabel()}");
                    SkillForgeEvent.OpenFusion();
                    c.Assert(SkillForgeEvent.FusionWindow == null, "locked: no window");
                    c.Assert(ScreenTexts().Any(x => x.Contains($"{ev.Insight}/{ForgeFormula.Cfg.FusionInsightNeeded}")), "the requirements are shown");
                }, 1000)
                .Step("story", c =>
                {
                    CloseAll(UIType.TextInfo);
                    var ev = SkillForgeEvent.Instance;
                    // the realm of a new character is 1: the test lowers the realm needed and gives the points
                    ForgeFormula.Cfg.FusionMinGrade = 1;
                    ev.Insight = ForgeFormula.Cfg.FusionInsightNeeded;
                    c.Assert(ev.FusionReady(), "requirements met");
                    SkillForgeEvent.OpenFusion();
                }, 1500)
                .Wait("story shown", c => DramaUI() != null, 10000, 300)
                .Step("story choice", c =>
                {
                    c.Info($"story: {DramaText()}");
                    c.Assert(ChooseOption(GameTool.LS("doc_skillforge_story_opt")), "story option chosen");
                }, 1000)
                .Step("opened", c =>
                {
                    DismissDramas();
                    c.Assert(SkillForgeEvent.Instance.FusionUnlocked, "Arts Fusion opened by the story");
                    c.AssertEqual(GameTool.LS("doc_skillforge_fusion_button"), SkillForgeEvent.Instance.FusionLabel(), "button without progress");
                })
                .Step("two books", c =>
                {
                    a = Forge(c, ForgeFormula.SKILL_LEFT, TestEffect("projectile"), ForgePatternEnum.Projectile);
                    b = Forge(c, ForgeFormula.SKILL_LEFT, TestEffect("explosion"), ForgePatternEnum.Rain);
                    var la = a == null ? null : Learn(c, a);
                    var lb = b == null ? null : Learn(c, b);
                    if (la != null) a = SkillForgeEvent.GetBook(la.data.soleID);
                    if (lb != null) b = SkillForgeEvent.GetBook(lb.data.soleID);
                    if (a == null || b == null) return;
                    // learnt but not trained: refused
                    FillEssence();
                    var error = SkillForgeEvent.Instance.CannotFuse(Player, a.SoleId, b.SoleId);
                    c.Info($"not trained: {error}");
                    c.Assert(error == GameTool.LS("doc_skillforge_fusion_mastery"), "martial arts not trained to their highest level are refused");
                    c.AssertEqual(SkillForgeEvent.MaxMasteryOf(Player, a.SoleId), Master(c, a.SoleId), $"first martial art trained to its highest level (quality {a.Level} + realm {a.Grade} + 1)");
                    c.AssertEqual(SkillForgeEvent.MaxMasteryOf(Player, b.SoleId), Master(c, b.SoleId), $"second martial art trained to its highest level (quality {b.Level} + realm {b.Grade} + 1)");
                    essence = SkillForgeEvent.Instance.GetEssence(Player);
                })
                .Step("open fusion", c => SkillForgeEvent.OpenFusion(), 300)
                .Wait("fusion window open", c => SkillForgeEvent.FusionWindow != null, 5000, 200)
                .Step("fusion window", c =>
                {
                    c.Assert(SkillForgeEvent.FusionWindow != null, "window open");
                    var list = SkillForgeEvent.FusionList;
                    c.Info($"books: {string.Join(", ", list.Select(x => $"{x.Name} ({x.SoleId})"))}");
                    c.Assert(list.Any(x => x.SoleId == a?.SoleId) && list.Any(x => x.SoleId == b?.SoleId), "learnt martial arts listed");
                    c.Assert(list.All(x => Player.data.unitData.GetActionMartial(x.SoleId) != null), "only learnt martial arts are listed (a book in the bag is not)");
                    c.Assert(SkillForgeEvent.FusionIconCount >= 2, $"game icons of the martial arts ({SkillForgeEvent.FusionIconCount})");
                    // step 1: the first martial art; step 2: only those of its kind; step 3: the fusion
                    SkillForgeEvent.Pick(list.FindIndex(x => x.SoleId == a?.SoleId));
                    c.AssertEqual(1, SkillForgeEvent.FusionStep, "step 1");
                    SkillForgeEvent.FusionRail.Click(1);
                    c.AssertEqual(2, SkillForgeEvent.FusionStep, "a click on the rail shows step 2");
                    c.AssertEqual(1, SkillForgeEvent.FusionRail.Selected, "the rail: step 2 chosen");
                    var second = SkillForgeEvent.FusionList;
                    c.Assert(second.All(x => x.MartialType == a.MartialType && x.SoleId != a.SoleId), "step 2 lists the martial arts of the kind of the first");
                    SkillForgeEvent.Pick(second.FindIndex(x => x.SoleId == b?.SoleId));
                    c.AssertEqual(2, SkillForgeEvent.FusionPicks.Count, "two martial arts picked");
                }, 1200)
                .Step("step 2 shown", c =>
                {
                    c.AssertEqual(2, SkillForgeEvent.FusionStep, "step 2 shown");
                    c.AssertEqual(SkillForgeEvent.FusionList.FindIndex(x => x.SoleId == b?.SoleId), SkillForgeEvent.FusionRowGlowed, "the row of the art picked in this step glows");
                }, 300)
                .Step("step 3", c =>
                {
                    SkillForgeEvent.ShowFusionStep(3);
                    // the second stage plays only when the first one hit, and hits harder
                    c.AssertEqual(1, SkillForgeEvent.ConditionsShown, "one condition (stage 2)");
                    SkillForgeEvent.SetFusionCondition(0, (int)ForgeConditionEnum.PrevHit);
                    c.AssertEqual(ForgeConditionEnum.PrevHit, SkillForgeEvent.FusionConditions.FirstOrDefault(), "condition of stage 2: previous stage hit");
                    c.Assert((SkillForgeEvent.FusionText ?? "").Contains(ForgeUIHelper.ConditionText(ForgeConditionEnum.PrevHit)), "the condition is shown in the stages");
                    // what the fusion will be: realm / quality the mean of the two, MP of both, the longest cooldown x a factor, its own price
                    grade = SkillForgeEvent.FusedGrade(a, b);
                    mean = SkillForgeEvent.FusedLevel(a, b);
                    mp = SkillForgeEvent.FusedMpPercent(a, b);
                    cooldown = SkillForgeEvent.FusedCooldownSec(a, b);
                    cost = SkillForgeEvent.FusionEssence(a, b);
                    c.Info($"realm {a.Grade}+{b.Grade} -> {grade}, quality {a.Level}+{b.Level} -> {mean}(+1), MP +{mp}%, cooldown {ForgeFormula.BookCooldown(a)}/{ForgeFormula.BookCooldown(b)} -> {cooldown} s, Dao Essence {cost}");
                    c.Assert(cooldown >= System.Math.Max(ForgeFormula.BookCooldown(a), ForgeFormula.BookCooldown(b)) * ForgeFormula.Cfg.FusionCooldownMul - 0.06f, "cooldown: the longest x the factor");
                    // the icon of the fused art: those that suit its effects, chosen again
                    c.Info($"icons offered: {SkillForgeEvent.FusionIconBases.Count}, shown {SkillForgeEvent.FusionIconsShown}");
                    c.Assert(SkillForgeEvent.FusionIconsShown > 0, "icons to choose for the fused art");
                    SkillForgeEvent.ClickFusionIcon(System.Math.Min(1, SkillForgeEvent.FusionIconBases.Count - 1));
                    chosenBase = SkillForgeEvent.FusionBaseId;
                    c.AssertEqual(SkillForgeEvent.FusionIconBases.IndexOf(chosenBase) % SkillForgeEvent.FUSION_ICONS, SkillForgeEvent.FusionIconGlowed, "the chosen icon glows (a frame centered on it)");
                    c.AssertEqual(-1, SkillForgeEvent.FusionRowGlowed, "no row glows in step 3");
                    var help = SkillForgeEvent.FusionHelpShown;
                    c.Assert(new[] { "essence", "fusion", "condition", "fused", "icon" }.All(help.Contains), $"the ? of step 3: {string.Join(", ", help)}");
                    c.Assert(SkillForgeEvent.FusionBandAligned, "the frame of the icons is level with the name box (top) and the description box (bottom)");
                }, 300)
                .Wait("fused cast shown", c => (SkillForgeEvent.Preview?.SimRuns ?? 0) >= 1, 15000, 200)
                .Step("preview of the fusion", c =>
                {
                    var p = SkillForgeEvent.Preview;
                    c.Info($"{SkillForgeEvent.FusionText?.Replace("\n", " | ")}; run: {p.LastRunSpawns} effects, {p.LastRunHits} hits, {p.LastRunDamage} damage");
                    c.AssertEqual(2, p.SimStages?.Count ?? 0, "the preview plays both stages");
                    c.Assert(p.LastRunHits > 0, "the fused cast hits the target");
                    c.Assert(p.HasFigures && p.HasBackground, "figures and arena");
                    c.Assert((SkillForgeEvent.FusionText ?? "").Contains("<sprite"), "the result has icons of the game");
                }, 0)
                .Step("fuse", c =>
                {
                    var book = SkillForgeEvent.ClickFuse();
                    if (!c.Assert(book != null, "fused")) return;
                    var prop = Player.GetUnitProps().FirstOrDefault(x => x.soleID == book.SoleId);
                    c.Info($"'{book.Name}' grade {book.Grade} level {book.Level} (sources {a?.Level}, {b?.Level}), stages {string.Join(" + ", book.Stages.Select(s => s.Pattern))}");
                    c.Assert(Player.data.unitData.GetActionMartial(book.SoleId) != null, "the fused martial art is learnt at once");
                    c.Assert(book.Fused && book.Stages.Count == 2, "fused book with both stages");
                    c.AssertEqual(ForgeConditionEnum.Always, book.Stages[0].Condition, "stage 1 always plays");
                    c.AssertEqual(ForgeConditionEnum.PrevHit, book.Stages[1].Condition, "stage 2: the condition chosen");
                    c.Assert(SkillForgeEvent.GetBook(a.SoleId) == null && SkillForgeEvent.GetBook(b.SoleId) == null, "sources removed from the books");
                    c.Assert(Player.data.unitData.GetActionMartial(a.SoleId) == null && Player.data.unitData.GetActionMartial(b.SoleId) == null, "sources forgotten");
                    c.AssertBetween(SkillForgeEvent.Instance.GetEssence(Player), essence - cost - 0.01, essence - cost + 0.01, $"Dao Essence paid ({cost}, by the fused art)");
                    c.AssertEqual(grade, book.Grade, "realm: the mean of the two");
                    c.AssertBetween(book.Level, mean, System.Math.Min(6, mean + 1), "quality: the mean of the two, maybe +1");
                    c.AssertEqual(mp, book.ExtraMpPercent, "MP of both arts");
                    c.AssertBetween(book.FusedCooldown, cooldown - 0.01, cooldown + 0.01, "cooldown of the fusion");
                    // learnt at once: the book is no longer in the bag, the learnt martial art has its base
                    c.AssertEqual(chosenBase, Player.data.unitData.GetActionMartial(book.SoleId)?.data?.To<DataProps.MartialData>()?.baseID, "the icon (base art) chosen");
                }, 800)
                .Step("close", c =>
                {
                    CloseAll(UIType.TextInfo);
                    SkillForgeEvent.CloseFusion();
                    ForgeFormula.Cfg.FusionMinGrade = minGrade;
                    SkillForgeEvent.Instance.Insight = insight;
                    c.Assert(SkillForgeEvent.Preview == null, "preview closed");
                }, 500);
        }
    }
}
