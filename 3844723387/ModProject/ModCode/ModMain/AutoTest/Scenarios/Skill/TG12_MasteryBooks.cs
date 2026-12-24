using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Skill
{
    /// <summary>
    /// TG-12 (mastery books): the limits of the numbers of Dao Insight without books, raised level by level in order; the
    /// window, designs above the limits, bosses, city shop, page of the window of the manuals.
    /// </summary>
    public class TG12_MasteryBooks : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TG-12";

        private static SkillForgeEvent Ev => SkillForgeEvent.Instance;

        /// <summary>Why the player cannot make a stance of this attack (the reason of the mastery only).</summary>
        private static string Why(int attack, int lifeMs = 6000, bool stack = false) => Ev.MasteryError(ForgeFormula.SKILL_RIGHT, new List<ForgeStage>
        {
            new ForgeStage { Pattern = ForgePatternEnum.Stance, AttackPercent = attack, LifeMs = lifeMs, StanceStack = stack }
        }, null, null, 5f);

        private static int Item(string s, int level) => ForgeMastery.ItemOf(s, level);

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            Dictionary<string, int> saved = null;
            HashSet<string> forms = null;
            var unlockAll = false;
            var talentAdded = 0;
            const string A = ForgeMastery.ATTACK;
            return new Scenario { Id = "TG-12", Feature = "SkillForgeEvent", Title = "Mastery books: the limits of Dao Insight raised level by level, in order" }
                .Step("no book", c =>
                {
                    unlockAll = ForgeFormula.Cfg.UnlockAllForms;
                    ForgeFormula.Cfg.UnlockAllForms = false;
                    saved = new Dictionary<string, int>(Ev.Studied);
                    forms = new HashSet<string>(Ev.Forms);
                    Ev.Studied.Clear();
                    foreach (var f in ForgeForms.ALL) Ev.Forms.Add(f);
                    var talent = Player.GetDynProperty(ModLib.Enum.UnitDynPropertyEnum.Talent);
                    if (talent.value < 110) { talentAdded = 110 - talent.value; talent.baseValue += talentAdded; }
                    foreach (var s in ForgeMastery.KEYS)
                        for (var l = 1; l <= ForgeMastery.Levels(s); l++)
                        {
                            var item = g.conf.itemProps.GetItem(Item(s, l));
                            c.Assert(item != null && GameTool.LS(item.name) != item.name && GameTool.LS(item.desc) != item.desc, $"{s} {l}: item {Item(s, l)} '{(item == null ? "-" : GameTool.LS(item.name))}'");
                        }
                    c.Assert(Why(10) == null, "10 % attack: allowed without books");
                    c.Assert((Why(20) ?? "").Contains(SkillForgeEvent.MasteryName(A, 1)), $"20 %: {Why(20)}");
                    c.Assert((Why(30) ?? "").Contains(SkillForgeEvent.MasteryName(A, 2)), $"30 %: {Why(30)}");
                    c.Assert(Why(10, 20000) != null && Why(10, 6000, true) != null, $"20 s, stacking: {Why(10, 20000, true)?.Replace("\n", " | ")}");
                    // the whole check of a design, as the window and the codes use it; an NPC has no limit
                    var e = EffectFor(ForgeFormula.ABILITY);
                    Ev.Unlock(e.Path);
                    EnsureBasis(e, ForgeFormula.SKILL_RIGHT);
                    FillEssence();
                    var stage = ForgeFormula.DefaultStage(e, ForgePatternEnum.Stance);
                    stage.AttackPercent = 50;
                    c.AssertEqual(Why(50), Ev.CannotForge(Player, ForgeFormula.SKILL_RIGHT, new[] { stage }, true), "a design above the mastery is refused with the book it needs");
                    c.Assert(Ev.CannotForge(Player, ForgeFormula.SKILL_RIGHT, new[] { stage }, false) == null, "no limit for NPCs");
                }, 300)
                .Step("open the window", c => SkillForgeEvent.OpenWindow(), 1500)
                .Step("sliders", c =>
                {
                    var e = EffectFor(ForgeFormula.ABILITY);
                    SkillForgeEvent.SearchFor(0, e.Name);
                    SkillForgeEvent.ClickRow(Math.Max(0, SkillForgeEvent.Results.FindIndex(x => x.Path == e.Path)));
                    SkillForgeEvent.ShowTab(2);
                    SkillForgeEvent.SetDraft(ForgeFormula.ABILITY, ForgePatternEnum.Stance);
                    if (!c.Assert(SkillForgeEvent.Draft?.Pattern == ForgePatternEnum.Stance && SkillForgeEvent.DraftType == ForgeFormula.ABILITY, $"heart art, stance ({SkillForgeEvent.Draft?.Pattern})")) return;
                    c.AssertEqual(10, SkillForgeEvent.Draft.AttackPercent, "the default attack brought within the limit");
                    c.Assert(SkillForgeEvent.DraftTriggerCooldown >= 10f, $"the default cooldown too ({SkillForgeEvent.DraftTriggerCooldown})");
                    SkillForgeEvent.SetParam("AttackPercent", 50);
                    SkillForgeEvent.SetParam("LifeMs", 20000);
                    c.AssertEqual(10, SkillForgeEvent.Draft.AttackPercent, "attack stops at 10 %");
                    c.AssertEqual(6000, SkillForgeEvent.Draft.LifeMs, "duration stops at 6 s");
                    c.Info($"attack row: {SkillForgeEvent.RowText("AttackPercent")}");
                    c.Assert((SkillForgeEvent.RowText("AttackPercent") ?? "").Contains(GameTool.LS("doc_mastery_max")), "the row tells it is the most");
                    c.Snap("limits-no-book");
                }, 1200)
                .Step("level 2 before level 1", c =>
                {
                    SkillForgeEvent.CloseWindow();
                    Player.AddUnitProp(Item(A, 2), 1);
                    c.Assert(!Ev.StudyMastery(Item(A, 2)) && Player.GetUnitPropCount(Item(A, 2)) == 1 && Ev.MasteryLevel(A) == 0, "level 2 refused, the book kept");
                })
                .Step("in order", c =>
                {
                    // the realm of the books lowered for the test (the character of the test is of the first realm)
                    var tiers = ForgeFormula.Cfg.MasteryTiers;
                    var realms = tiers.ToDictionary(x => x.Key, x => x.Value.Realm);
                    try
                    {
                        var realm = Player.GetGradeLvl();
                        tiers["1"].Realm = realm + 1;
                        Player.AddUnitProp(Item(A, 1), 1);
                        c.Assert(!Ev.StudyMastery(Item(A, 1)) && Player.GetUnitPropCount(Item(A, 1)) == 1, "a book above the player's realm: refused, kept");
                        foreach (var t in tiers.Values) t.Realm = 1;
                        c.Assert(Ev.StudyMastery(Item(A, 1)) && Player.GetUnitPropCount(Item(A, 1)) == 0, "level 1 studied, the book used");
                        c.Assert(Why(20) == null && Why(30) != null, "20 % allowed, 30 % not yet");
                        c.Assert(Ev.StudyMastery(Item(A, 2)), "then level 2");
                        c.Assert(Why(30) == null && Why(40) != null, "30 % allowed, 40 % not yet");
                        Player.AddUnitProp(Item(A, 1), 1);
                        c.Assert(!Ev.StudyMastery(Item(A, 1)), "a known level: the book kept");
                        Player.RemoveUnitProp(Item(A, 1), 1);
                    }
                    finally { foreach (var r in realms) tiers[r.Key].Realm = r.Value; }
                }, 400)
                .Step("bosses", c =>
                {
                    var low = Ev.DropMastery(1, 1f);
                    c.Assert(low == null, "a boss of realm 1 leaves none");
                    var high = Ev.DropMastery(10, 1f);
                    if (!c.Assert(high.HasValue, "a boss of realm 10 leaves one")) return;
                    var (s, l) = high.Value;
                    c.Assert(l == Ev.MasteryLevel(s) + 1 && Player.GetUnitPropCount(Item(s, l)) == 1, $"the next level of a series, in the bag: {SkillForgeEvent.MasteryName(s, l)}");
                    Player.RemoveUnitProp(Item(s, l), 1);
                }, 600)
                .Step("travel to a city", c => TravelTo(c, FindTown(x => x.IsCity())), 1500)
                .Step("shop", c =>
                {
                    Player.AddUnitMoney(Math.Max(0, 30000 - Player.GetUnitMoney()));
                    SkillForgeEvent.OpenManualShop(BagTown(c));
                }, 1200)
                .Wait("shop open", c => SkillForgeEvent.ManualShop != null, 8000, 300)
                .Step("buy", c =>
                {
                    var sold = SkillForgeEvent.ShopMastery;
                    c.Info($"sold: {string.Join(", ", sold.Select(x => SkillForgeEvent.MasteryName(x.Series, x.Level)))}");
                    c.Assert(sold.Count <= ForgeFormula.Cfg.MasteryStock && sold.All(x => x.Level == Ev.MasteryLevel(x.Series) + 1 && ForgeMastery.IsSold(x.Series, x.Level)), "next levels of the first tiers");
                    c.Snap("shop");
                    var (s, l) = sold.Count > 0 ? sold[0] : (ForgeMastery.HITS, 1);
                    var money = Player.GetUnitMoney();
                    c.Assert(SkillForgeEvent.BuyMastery(s, l), $"bought {SkillForgeEvent.MasteryName(s, l)}");
                    c.AssertEqual(money - ForgeMastery.PriceOf(s, l), Player.GetUnitMoney(), "paid");
                    c.Assert(Player.GetUnitPropCount(Item(s, l)) == 1 && !SkillForgeEvent.BuyMastery(s, l), "in the bag, not twice");
                    c.Assert(!SkillForgeEvent.BuyMastery(ForgeMastery.STACK, 1), "stacking is not sold");
                    Player.RemoveUnitProp(Item(s, l), 1);
                }, 900)
                .Step("manuals button", c =>
                {
                    // the shop closed first (one window of ModLib at a time)
                    CloseAll(UIType.TextInfo, UIType.TextInfoLong);
                    // two books of a series in the bag: studied in order
                    var tiers = ForgeFormula.Cfg.MasteryTiers;
                    var realms = tiers.ToDictionary(x => x.Key, x => x.Value.Realm);
                    try
                    {
                        foreach (var t in tiers.Values) t.Realm = 1;
                        Ev.Studied.Remove(ForgeMastery.HITS);
                        Player.AddUnitProp(Item(ForgeMastery.HITS, 2), 1);
                        Player.AddUnitProp(Item(ForgeMastery.HITS, 1), 1);
                        SkillForgeEvent.ClickManuals();
                    }
                    finally { foreach (var r in realms) tiers[r.Key].Realm = r.Value; }
                    c.AssertEqual(2, Ev.MasteryLevel(ForgeMastery.HITS), "both levels of the bag studied");
                }, 900)
                .Wait("manuals window", c => SkillForgeEvent.ManualsWindow != null, 5000, 200)
                .Step("mastery page", c =>
                {
                    SkillForgeEvent.ManualsWindow.Pages[3].Active();
                    c.AssertEqual(ForgeMastery.KEYS.Length, SkillForgeEvent.MasteryCards.Count, "a card each series");
                    c.Assert(SkillForgeEvent.MasteryCards.Values.All(x => !x.Contains("doc_")), "no text key left");
                    foreach (var x in SkillForgeEvent.MasteryCards) c.Info($"{x.Key}: {x.Value}");
                    var card = SkillForgeEvent.MasteryCards[A];
                    c.Assert(card.Contains("2/4") && card.Contains("30%") && card.Contains("40%"), "attack: level 2/4, 30 %, the next 40 %");
                }, 800)
                .Step("mastery page shown", c => c.Snap("mastery"), 500)
                .Step("restore", c =>
                {
                    SkillForgeEvent.CloseManuals(false);
                    ForgeFormula.Cfg.UnlockAllForms = true;
                    c.Assert(Why(50, 20000, true) == null, "with UnlockAllForms: no limit");
                    ForgeFormula.Cfg.UnlockAllForms = unlockAll;
                    if (saved != null) Ev.Studied = saved;
                    if (forms != null) Ev.Forms = forms;
                    if (talentAdded > 0) Player.GetDynProperty(ModLib.Enum.UnitDynPropertyEnum.Talent).baseValue -= talentAdded;
                }, 300);
        }
    }
}
