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
using static ModLib.AutoTest.TownTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Skill
{
    /// <summary>
    /// TG-02 (SkillForgeEvent): the Dao Insight window opened from the martial art tab of the player window - page 1
    /// (comprehended effects filtered by the kind of martial art they suit, list down to the bottom, preview on the arena),
    /// page 2 (one row per number of the pattern; size and duration only for a passive), page 3 (the cast from the
    /// player's figure to a target figure with hit numbers, hit power), "Create" (Dao Essence paid, name, realm,
    /// quality), refusals (no Dao Essence, effect not comprehended, screen-wide effect).
    /// </summary>
    public class TG02_SkillForge : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TG-02";

        /// <summary>Lit pixels (1 of 16 read) needed to say the preview draws something.</summary>
        public const int MIN_LIT_PIXELS = 30;

        private static int _watchMax;
        private static void ResetWatch() => _watchMax = 0;
        /// <summary>Lit pixels of the effects now (no background); the most seen is kept.</summary>
        private static int Watch()
        {
            var lit = SkillForgeEvent.Preview?.CountLitPixels() ?? 0;
            if (lit > _watchMax) _watchMax = lit;
            return lit;
        }

        /// <summary>Numbers page 2 shows for each pattern of an attack.</summary>
        private static readonly string[][] EXPECTED_PARAMS =
        {
            new[] { "DelayMs", "Scale", "AngleDeg", "LifeMs", "Count", "Scatter", "SpreadDeg", "Speed", "Range", "HomingDeg", "Pierce" },
            new[] { "DelayMs", "Scale", "AngleDeg", "LifeMs", "Radius", "Hits", "IntervalMs" },
            new[] { "DelayMs", "Scale", "AngleDeg", "LifeMs", "Count", "Scatter", "Radius", "IntervalMs" },
            new[] { "DelayMs", "Scale", "AngleDeg", "LifeMs", "Radius", "Hits", "IntervalMs" },
        };

        /// <summary>
        /// Page 3: the flaws that do nothing to the draft are greyed out and cannot be taken; the others show the insight
        /// they give back after their box (Vack 2026-12).
        /// </summary>
        private static void CheckIdleFlaws(AutoTestContext c, string what)
        {
            SkillForgeEvent.ShowTab(SkillForgeEvent.TAB_TRADE);
            var idle = SkillForgeEvent.FlawsShown.Where(f => ForgeFormula.FlawRelevance(f, SkillForgeEvent.DraftType, new[] { SkillForgeEvent.Draft }, SkillForgeEvent.DraftTrigger, SkillForgeEvent.DraftTriggerValue) < 0.05f).ToList();
            c.Info($"{what}: flaws of no effect {string.Join(", ", idle)}");
            foreach (var f in SkillForgeEvent.FlawsShown)
            {
                if (idle.Contains(f))
                {
                    c.Assert(SkillForgeEvent.FlawDisabled(f), $"{what}: {f} of no effect is disabled");
                    SkillForgeEvent.SetFlaw(f, true);
                    c.Assert(!SkillForgeEvent.DraftFlaws.Contains(f) && !SkillForgeEvent.FlawTicked(f), $"{what}: {f} cannot be taken (not ticked)");
                }
                else c.Assert(!SkillForgeEvent.FlawDisabled(f), $"{what}: {f} can be taken");
            }
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            var renewedPoints = 0f;
            float essenceBefore = 0;
            string learntId = null;
            var chosenBase = 0;
            string forgedId = null;
            int numbers = 0;
            var sc = new Scenario { Id = "TG-02", Feature = "SkillForgeEvent", Title = "Dao Insight: martial art tab button, 3 pages, arena preview, damage, create, refusals" }
                .Step("player window", c =>
                {
                    CloseAll(UIType.TextInfo, UIType.TextInfoLong);
                    c.Assert(SkillForgeEvent.Instance != null, "SkillForgeEvent loaded in the save");
                    SkillForgeEvent.Instance.GiveStarterEffects();
                    // the highest numbers of the window (the limits without books: TG-12)
                    MasterAll();
                    // some basis of every attribute (small and medium effects; large ones / ultimates still refused)
                    GiveBasis(ForgeFormula.Cfg.ReqMedium);
                    // insight enough for the spell of the test (5 projectiles, a status, power options: more with Taoist)
                    var talent = Player.GetDynProperty(ModLib.Enum.UnitDynPropertyEnum.Talent);
                    if (talent.value < 110) talent.baseValue += 110 - talent.value;
                    var thunder = ModLib.Object.EnumObject.GetEnumByVal<ModLib.Enum.UnitPropertyEnum>("basisThunder");
                    c.Info($"basis after GiveBasis: thunder {SkillForgeEvent.Basis(Player, "basisThunder")} (property {(thunder == null ? "?" : Player.GetProperty<int>(thunder).ToString())}, dyn base {Player.GetDynProperty(ModLib.Enum.UnitDynPropertyEnum.BasisThunder).baseValue}), fire {SkillForgeEvent.Basis(Player, "basisFire")}");
                    c.Info($"catalog {EffectCatalogHelper.All.Count} effects, forgeable {EffectCatalogHelper.All.Count(EffectCatalogHelper.IsForgeable)}; comprehended {SkillForgeEvent.Instance.Unlocked.Count}");
                    foreach (var t in ForgeFormula.TYPES)
                        c.Info($"suit {SkillForgeEvent.TypeName(t)}: {EffectCatalogHelper.All.Count(x => EffectCatalogHelper.IsForgeable(x) && ForgeFormula.SuitableTypes(x).Contains(t))} effects");
                    // at least the starters: a scenario run before in the same game (side by side, the order of a game changes)
                    // may have comprehended more (17 of 12 seen)
                    c.Assert(SkillForgeEvent.Instance.StarterGiven && SkillForgeEvent.Instance.Unlocked.Count >= ForgeFormula.Cfg.StarterEffects, $"starter effects of the save ({SkillForgeEvent.Instance.Unlocked.Count}, at least {ForgeFormula.Cfg.StarterEffects})");
                    // a few more comprehended effects so that every kind has some (a passive among them)
                    foreach (var t in ForgeFormula.TYPES)
                    {
                        var e = EffectCatalogHelper.All.FirstOrDefault(x => x.Kind == "Skill" && EffectCatalogHelper.IsForgeable(x) && ForgeFormula.SuitableTypes(x)[0] == t);
                        if (e != null) SkillForgeEvent.Instance.Unlock(e.Path);
                    }
                    g.ui.OpenUISafe<UIPlayerInfo>(UIType.PlayerInfo);
                }, 1000)
                .Step("martial art tab", c =>
                {
                    var info = g.ui.GetUI<UIPlayerInfo>(UIType.PlayerInfo);
                    if (!c.Assert(info != null, "player window open")) return;
                    info.tglSkill.isOn = true;
                }, 1000)
                .Step("tab buttons", c =>
                {
                    var b = SkillForgeEvent.InsightButton;
                    var f = SkillForgeEvent.FusionButton;
                    c.Assert(b?.Item != null && b.Item.gameObject.activeInHierarchy, $"'{GameTool.LS("doc_skillforge_button")}' in the martial art tab");
                    c.Assert(f?.Item != null && f.Item.gameObject.activeInHierarchy, $"'{f?.ButtonLabel?.text}' in the martial art tab");
                    c.Assert((f?.ButtonLabel?.text ?? "").Contains($"/{ForgeFormula.Cfg.FusionInsightNeeded}"), "Arts Fusion shows its comprehension progress while locked");
                    var unlearn = g.ui.GetUI<UIPlayerInfo>(UIType.PlayerInfo)?.uiSkill?.btnMartialUnequip;
                    if (unlearn != null && b?.Item != null)
                        c.Assert(b.Item.transform.position.x > unlearn.transform.position.x && f.Item.transform.position.x > b.Item.transform.position.x,
                            "the buttons are right of 'Unlearn' (not under the menu of the window)");
                    b?.Item.onClick.Invoke();
                }, 1000)
                .Wait("window opened by the button", c => SkillForgeEvent.Window != null && SkillForgeEvent.Window.UI.IsExists() && SkillForgeEvent.Preview != null, 10000, 500)
                .Step("page 1 list", c =>
                {
                    c.Info($"list rows {SkillForgeEvent.PageSize}, results {SkillForgeEvent.Results.Count}");
                    c.Assert(SkillForgeEvent.PageSize >= 14, $"the list goes down to the bottom of the window ({SkillForgeEvent.PageSize} rows)");
                    c.AssertEqual(SkillForgeEvent.Instance.Unlocked.Count, SkillForgeEvent.Results.Count, "the comprehended effects");
                    c.Assert(SkillForgeEvent.Selected != null, $"first effect selected: {SkillForgeEvent.Selected?.Name}");
                    c.AssertEqual(SkillForgeEvent.Results.IndexOf(SkillForgeEvent.Selected) % SkillForgeEvent.PageSize, SkillForgeEvent.RowGlowed, "the row of the chosen effect glows (a frame centered on it)");
                    c.Assert(SkillForgeEvent.Preview.HasBackground, "arena background behind the effects");
                    c.Assert((SkillForgeEvent.InfoText ?? "").Contains("<sprite"), "the description has icons of the game");
                    ResetWatch();
                }, 300)
                .Wait("preview drawn", c => Watch() >= MIN_LIT_PIXELS, 8000, 100, 0)
                .Step("preview check", c =>
                {
                    c.Assert(_watchMax >= MIN_LIT_PIXELS, $"the effect is drawn outside the battle ({_watchMax} lit pixels)");
                    // what the preview does not replay (scripts of the battle removed from the effects shown so far)
                    c.Info($"scripts removed by the preview: {string.Join(", ", ModLib.Object.EffectStage.RemovedScripts.OrderByDescending(x => x.Value).Select(x => $"{x.Key} x{x.Value}"))}");
                    c.AssertEqual(EffectPreview.BattleOnlyNote(SkillForgeEvent.Selected?.Path), SkillForgeEvent.Preview.Note, "the note under the preview is the one of the effect shown");
                }, 0)
                .Step("battle-only note", c =>
                {
                    // an effect with parts only a battle plays: a note under the preview tells what they do there
                    var item = EffectCatalogHelper.All.Where(EffectCatalogHelper.IsForgeable).Take(300).FirstOrDefault(x => EffectPreview.BattleOnlyNote(x.Path) != null);
                    if (!c.Assert(item != null, "an effect of the catalog with a part only a battle plays")) return;
                    SkillForgeEvent.Preview.Show(item);
                    c.Info($"{item.Name}: {SkillForgeEvent.Preview.Note}");
                    c.Assert(!string.IsNullOrEmpty(SkillForgeEvent.Preview.Note), "its note is shown under the preview");
                }, 1500)
                .Step("battle-only note: back", c =>
                {
                    if (SkillForgeEvent.Selected != null) SkillForgeEvent.Preview.Show(SkillForgeEvent.Selected);
                }, 200)
                .Step("kind filter", c =>
                {
                    for (var i = 1; i <= ForgeFormula.TYPES.Length; i++)
                    {
                        var t = ForgeFormula.TYPES[i - 1];
                        SkillForgeEvent.SearchFor(i, "");
                        c.Info($"{SkillForgeEvent.TypeName(t)}: {SkillForgeEvent.Results.Count} comprehended effects");
                        c.Assert(SkillForgeEvent.Results.All(x => ForgeFormula.SuitableTypes(x).Contains(t)), $"filter {SkillForgeEvent.TypeName(t)}: only effects that suit it");
                    }
                    var w = Player;
                    var big = EffectCatalogHelper.All.FirstOrDefault(x => x.Kind == "Skill" && !EffectCatalogHelper.IsForgeable(x));
                    var locked = EffectCatalogHelper.All.FirstOrDefault(x => EffectCatalogHelper.IsForgeable(x) && !SkillForgeEvent.Instance.IsUnlocked(x.Path));
                    c.Assert(SkillForgeEvent.Instance.CannotForge(w, ForgeFormula.SKILL_LEFT, new[] { ForgeFormula.DefaultStage(big, ForgePatternEnum.Strike) }, true) == GameTool.LS("doc_skillforge_err_too_big"), $"screen-wide effect refused ({big?.Name})");
                    c.Assert(SkillForgeEvent.Instance.CannotForge(w, ForgeFormula.SKILL_LEFT, new[] { ForgeFormula.DefaultStage(locked, ForgePatternEnum.Strike) }, true) == GameTool.LS("doc_skillforge_err_locked"), $"effect not comprehended refused ({locked?.Name})");
                    c.Assert(!SkillForgeEvent.Instance.Unlock(big?.Path), "a screen-wide effect is never comprehended");
                    // the basis of the element: a large fire / thunder... effect needs more than a new character has
                    var hard = EffectCatalogHelper.All.FirstOrDefault(x => EffectCatalogHelper.IsForgeable(x) && ForgeFormula.Requirement(x, ForgeFormula.ULTIMATE) is var r && r != null
                        && SkillForgeEvent.Basis(w, r.Value.Key) < r.Value.Value);
                    if (hard != null)
                    {
                        SkillForgeEvent.Instance.Unlock(hard.Path);
                        var req = ForgeFormula.Requirement(hard, ForgeFormula.ULTIMATE).Value;
                        var error = SkillForgeEvent.Instance.CannotForge(w, ForgeFormula.ULTIMATE, new[] { ForgeFormula.DefaultStage(hard, ForgePatternEnum.Strike) }, true);
                        c.Info($"{hard.Name} as an ultimate needs {req.Key} {req.Value}, the player has {SkillForgeEvent.Basis(w, req.Key)}: {error}");
                        c.Assert(error == LocalTextHelper.LSF("doc_skillforge_err_basis", SkillForgeEvent.BasisName(req.Key), req.Value, SkillForgeEvent.Basis(w, req.Key)), "not enough basis: refused with the basis needed");
                    }
                    // an effect for attacks and spells
                    SkillForgeEvent.SearchFor(0, "");
                    var both = SkillForgeEvent.Results.FindIndex(x => ForgeFormula.SuitableTypes(x).Contains(ForgeFormula.SKILL_LEFT) && ForgeFormula.SuitableTypes(x).Contains(ForgeFormula.SKILL_RIGHT));
                    SkillForgeEvent.ClickRow(both >= 0 && both < SkillForgeEvent.PageSize ? both : 0);
                    c.Info($"selected {SkillForgeEvent.Selected?.Name}: suits {string.Join(", ", ForgeFormula.SuitableTypes(SkillForgeEvent.Selected).Select(SkillForgeEvent.TypeName))}, patterns {string.Join(", ", ForgeFormula.AllowedPatterns(SkillForgeEvent.Selected))}");
                }, 500)
                .Step("page 2", c =>
                {
                    c.AssertEqual(4, SkillForgeEvent.Rail.Rows.Count, "the rail: a row a page");
                    c.AssertEqual(0, SkillForgeEvent.Rail.Selected, "the rail: page 1 chosen");
                    SkillForgeEvent.Rail.Click(1);
                    c.AssertEqual(2, SkillForgeEvent.Tab, "a click on the rail shows page 2");
                    c.AssertEqual(1, SkillForgeEvent.Rail.Selected, "the rail: page 2 chosen");
                    c.Info($"figures: {SkillForgeEvent.Preview.FiguresInfo}");
                    c.Assert(SkillForgeEvent.Preview.HasFigures, "the player's battle model and a target NPC's on the arena");
                }, 800);
            var patterns = new[] { ForgePatternEnum.Projectile, ForgePatternEnum.Strike, ForgePatternEnum.Rain, ForgePatternEnum.Area };
            for (var i = 0; i < patterns.Length; i++)
            {
                var k = i;
                sc = sc.Step($"pattern {patterns[k]}", c =>
                {
                    SkillForgeEvent.SetDraft(ForgeFormula.SKILL_LEFT, patterns[k]);
                    c.AssertEqual(patterns[k], SkillForgeEvent.Draft?.Pattern, "pattern set");
                    var shown = SkillForgeEvent.ShownParams;
                    c.Info($"{patterns[k]}: {string.Join(", ", shown)}");
                    c.Assert(shown.SequenceEqual(EXPECTED_PARAMS[k]), $"numbers of {patterns[k]} only ({string.Join(", ", EXPECTED_PARAMS[k])})");
                }, 1500);
            }
            return sc
                .Step("passive", c =>
                {
                    // a passive: its effect suits a passive
                    SkillForgeEvent.ShowTab(1);
                    SkillForgeEvent.SearchFor(1 + System.Array.IndexOf(ForgeFormula.TYPES, ForgeFormula.ABILITY), "");
                    SkillForgeEvent.ClickRow(0);
                    SkillForgeEvent.ShowTab(2);
                    SkillForgeEvent.SetDraft(ForgeFormula.ABILITY, ForgePatternEnum.Area);
                    c.AssertEqual(ForgeFormula.ABILITY, SkillForgeEvent.DraftType, "kind: heart art (filter of page 1)");
                    c.Assert(SkillForgeEvent.TriggerShown, "a heart art has its trigger");
                    c.Assert(!SkillForgeEvent.BoostsShown, "no power options for a heart art");
                    SkillForgeEvent.SetTrigger(System.Array.IndexOf(System.Enum.GetValues(typeof(ForgeTriggerEnum)), ForgeTriggerEnum.Periodic));
                    c.AssertEqual(ForgeTriggerEnum.Periodic, SkillForgeEvent.DraftTrigger, "trigger: periodic");
                    c.Assert(SkillForgeEvent.DraftTriggerValue > 0, $"periodic every {SkillForgeEvent.DraftTriggerValue} s");
                    c.Info($"heart art {SkillForgeEvent.Selected?.Name}: patterns {string.Join(", ", SkillForgeEvent.DraftPatterns)}; {SkillForgeEvent.SettingsText?.Replace("\n", " | ")}");
                    c.Assert(SkillForgeEvent.DraftPatterns.Contains(ForgePatternEnum.Stance) && SkillForgeEvent.DraftPatterns.Contains(ForgePatternEnum.Summon), "a heart art can also take a stance or summon");
                }, 1500)
                .Step("heart art shown", c =>
                {
                    // page 4 of a heart art: no icon to choose (no frame, no glow), the notice moved up under the label; its
                    // element is that of its effect (Vack 2026-12: a random element could not be learnt)
                    SkillForgeEvent.ShowTab(SkillForgeEvent.TAB_SHOW);
                    c.Assert(!SkillForgeEvent.IconPickerShown, "no icon picker for a heart art");
                    c.AssertEqual(-1, SkillForgeEvent.IconGlowed, "no icon glows");
                    c.Assert(System.Math.Abs(SkillForgeEvent.NoticeRaised - SkillForgeEvent.NOTICE_UP) < 0.5f, $"the notice moved up under the label ({SkillForgeEvent.NoticeRaised})");
                    var grade = System.Math.Max(SkillForgeEvent.MIN_GRADE, System.Math.Min(SkillForgeEvent.MAX_GRADE, Player.GetGradeLvl()));
                    var effect = EffectCatalogHelper.Find(SkillForgeEvent.Draft?.EffectPath);
                    var el = SkillForgeEvent.HeartElement;
                    var basis = effect?.Element?.FirstOrDefault(x => ForgeFormula.BASIS_OF.ContainsKey(x));
                    c.Info($"effect {effect?.Path} elements {string.Join(", ", effect?.Element ?? new List<string>())}: heart art element {el}");
                    c.AssertEqual(basis == null ? HeartBases.ANY : HeartBases.BasType(ForgeFormula.BASIS_OF[basis]), el, "the element of the heart art is that of its effect");
                    var bases = SkillHelper.GetMartialBaseIds(MartialType.Ability, grade);
                    var drawn = HeartBases.ForEffect(effect, bases);
                    c.Assert(drawn.Count > 0 && drawn.All(b => HeartBases.ElementOf(b) == el), $"its base is drawn among the {drawn.Count} bases of the element ({string.Join(", ", drawn)})");
                    var req = HeartBases.ElementRequirement(el, grade);
                    c.Info($"{el} asks {req.Key} {req.Value}, the player has {HeartBases.Have(Player, req.Key)}: {(HeartBases.CanLearnElement(Player, el, grade) ? "learnable" : "not learnable")}");
                    c.Info(SkillForgeEvent.IconLabel);
                    c.Assert((SkillForgeEvent.IconLabel ?? "").Contains(HeartBases.ElementName(el)), "the label names the element");
                    CheckIdleFlaws(c, "heart art");
                    SkillForgeEvent.ShowTab(SkillForgeEvent.TAB_SHOW);
                    // an effect of no basis (light, dark...): any basis
                    c.AssertEqual(HeartBases.ANY, HeartBases.ElementOfEffect(new ModLib.Object.EffectCatalogItem { Element = new List<string> { "light" } }), "an effect of no basis: any basis");
                    c.Info(SkillForgeEvent.ShowText?.Replace("\n", " | "));
                }, 1500)
                .Step("summon and stance", c =>
                {
                    // a spell: summon (monster, number, duration) and stance (heal, attack, defense)
                    SkillForgeEvent.ShowTab(1);
                    SkillForgeEvent.SearchFor(1 + System.Array.IndexOf(ForgeFormula.TYPES, ForgeFormula.SKILL_RIGHT), "");
                    SkillForgeEvent.ClickRow(0);
                    SkillForgeEvent.ShowTab(2);
                    SkillForgeEvent.SetDraft(ForgeFormula.SKILL_RIGHT, ForgePatternEnum.Summon);
                    c.AssertEqual(ForgePatternEnum.Summon, SkillForgeEvent.Draft?.Pattern, "pattern summon");
                    c.Assert(SkillForgeEvent.SummonShown, "the monster to call is chosen");
                    c.Assert(SkillForgeEvent.ShownParams.SequenceEqual(new[] { "DelayMs", "Scale", "AngleDeg", "LifeMs", "Count" }), $"numbers of a summon ({string.Join(", ", SkillForgeEvent.ShownParams)})");
                    c.Assert(!SkillForgeEvent.BoostsShown, "no power options for a summon");
                    SkillForgeEvent.SetSummon(3);
                    SkillForgeEvent.SetParam("Count", 9);
                    c.AssertEqual(SkillForgeEvent.MAX_SUMMONS, SkillForgeEvent.Draft.Count, "at most 3 monsters");
                    c.Info($"summon {SummonCatalogHelper.NameOf(SkillForgeEvent.Draft.SummonId)}: {SkillForgeEvent.SettingsText?.Replace("\n", " | ")}");
                    // how the monsters fight: they move (no radius) or stay, spread within a radius
                    c.Assert(SkillForgeEvent.SummonMoveShown && !SkillForgeEvent.Draft.SummonStay, "the monsters move by default (their movement is chosen)");
                    SkillForgeEvent.SetSummonStay(true);
                    c.Assert(SkillForgeEvent.Draft.SummonStay && SkillForgeEvent.ShownParams.SequenceEqual(new[] { "DelayMs", "Scale", "AngleDeg", "LifeMs", "Count", "Radius" }), $"monsters that stay: their radius too ({string.Join(", ", SkillForgeEvent.ShownParams)})");
                    SkillForgeEvent.SetSummonStay(false);
                    // a monster that stands still in the game (a turret, a plant): it always stays
                    var still = SummonCatalogHelper.All.FindIndex(x => x.StandsStill);
                    if (still >= 0)
                    {
                        var keep = SummonCatalogHelper.All.FindIndex(x => x.Id == SkillForgeEvent.Draft.SummonId);
                        SkillForgeEvent.SetSummon(still);
                        c.Assert(SkillForgeEvent.SummonStays && !SkillForgeEvent.SummonMoveEnabled && SkillForgeEvent.ShownParams.Contains("Radius"),
                            $"{SummonCatalogHelper.All[still].Name} stands still in the game: it stays (movement locked, its radius shown)");
                        SkillForgeEvent.SetSummon(keep);
                        c.Assert(!SkillForgeEvent.SummonStays && SkillForgeEvent.SummonMoveEnabled, "a monster that moves: the movement can be chosen again");
                    }
                    // a short reach taken on a spell, then the pattern made a stance: short reach does nothing to it, given up and disabled
                    SkillForgeEvent.SetFlaw(ForgeFlawEnum.ShortReach, true);
                    SkillForgeEvent.SetDraft(ForgeFormula.SKILL_RIGHT, ForgePatternEnum.Stance);
                    c.Assert(!SkillForgeEvent.DraftFlaws.Contains(ForgeFlawEnum.ShortReach), "a flaw of no effect after a change is given up");
                    CheckIdleFlaws(c, "stance");
                    c.Assert(SkillForgeEvent.FlawDisabled(ForgeFlawEnum.ShortReach) && SkillForgeEvent.FlawDisabled(ForgeFlawEnum.Wild), "stance: short reach and wild aim disabled");
                    c.Snap("flaws-idle");
                }, 1500)
                .Step("stance", c =>
                {
                    SkillForgeEvent.ShowTab(SkillForgeEvent.TAB_SETTINGS);
                    c.Assert(SkillForgeEvent.ShownParams.SequenceEqual(new[] { "DelayMs", "Scale", "AngleDeg", "LifeMs", "HealPercent", "AttackPercent", "DefensePercent", "ResistPercent" }), $"numbers of a stance ({string.Join(", ", SkillForgeEvent.ShownParams)})");
                    c.Info($"stance: {SkillForgeEvent.SettingsText?.Replace("\n", " | ")}");
                    // cast again: renewed by default, stacking is dearer
                    renewedPoints = SkillForgeEvent.DraftPoints();
                    c.Assert(!SkillForgeEvent.Draft.StanceStack, "a stance is renewed by default");
                    SkillForgeEvent.SetStanceStack(true);
                    c.Assert(SkillForgeEvent.Draft.StanceStack && SkillForgeEvent.DraftPoints() > renewedPoints, $"stacking needs more insight ({renewedPoints} -> {SkillForgeEvent.DraftPoints()})");
                    c.Snap("stance-stack");
                }, 1500)
                .Step("stance renewed, trap, field", c =>
                {
                    SkillForgeEvent.SetStanceStack(false);
                    c.Assert(System.Math.Abs(SkillForgeEvent.DraftPoints() - renewedPoints) < 0.05f, "renewed again: its price back");
                    // trap: count (at most 5), trigger radius, how long it waits; field: radius, duration, interval
                    SkillForgeEvent.SetDraft(ForgeFormula.SKILL_RIGHT, ForgePatternEnum.Trap);
                    c.AssertEqual(ForgePatternEnum.Trap, SkillForgeEvent.Draft?.Pattern, "pattern trap");
                    c.Assert(SkillForgeEvent.ShownParams.SequenceEqual(new[] { "DelayMs", "Scale", "AngleDeg", "LifeMs", "Count", "Scatter", "Radius", "FuseMs" }), $"numbers of a trap ({string.Join(", ", SkillForgeEvent.ShownParams)})");
                    SkillForgeEvent.SetParam("Count", 9);
                    c.AssertEqual(SkillForgeEvent.MAX_TRAPS, SkillForgeEvent.Draft.Count, "at most 5 traps");
                    SkillForgeEvent.SetDraft(ForgeFormula.SKILL_RIGHT, ForgePatternEnum.Field);
                    c.Assert(SkillForgeEvent.ShownParams.SequenceEqual(new[] { "DelayMs", "Scale", "AngleDeg", "LifeMs", "Radius", "IntervalMs", "FuseMs" }), $"numbers of a field ({string.Join(", ", SkillForgeEvent.ShownParams)})");
                    c.Info($"field: {SkillForgeEvent.Draft.FieldTicks} hits; {SkillForgeEvent.SettingsText?.Replace("\n", " | ")}");
                }, 1500)
                .Step("projectiles", c =>
                {
                    SkillForgeEvent.ShowTab(1);
                    SkillForgeEvent.SearchFor(0, "");
                    var both = SkillForgeEvent.Results.FindIndex(x => ForgeFormula.SuitableTypes(x).Contains(ForgeFormula.SKILL_RIGHT)
                        && (!(ForgeFormula.Requirement(x, ForgeFormula.SKILL_RIGHT) is KeyValuePair<string, int> r) || SkillForgeEvent.Basis(Player, r.Key) >= r.Value));
                    if (both < 0)
                    {
                        // a spell effect, the player given the basis it needs (every effect has an attribute of the game)
                        var e = EffectCatalogHelper.All.First(x => x.Kind == "Skill" && EffectCatalogHelper.IsForgeable(x) && ForgeFormula.SuitableTypes(x).Contains(ForgeFormula.SKILL_RIGHT));
                        EnsureBasis(e, ForgeFormula.SKILL_RIGHT);
                        SkillForgeEvent.Instance.Unlock(e.Path);
                        SkillForgeEvent.SearchFor(0, e.Name);
                        both = 0;
                    }
                    // a row of a later page: found by its name
                    if (both >= SkillForgeEvent.PageSize)
                    {
                        SkillForgeEvent.SearchFor(0, SkillForgeEvent.Results[both].Name);
                        both = SkillForgeEvent.Results.FindIndex(x => ForgeFormula.SuitableTypes(x).Contains(ForgeFormula.SKILL_RIGHT));
                    }
                    SkillForgeEvent.ClickRow(System.Math.Max(0, both));
                    c.Info($"spell effect {SkillForgeEvent.Selected?.Name}: {SkillForgeEvent.InfoText?.Replace("\n", " | ")}");
                    SkillForgeEvent.ShowTab(2);
                    SkillForgeEvent.SetDraft(ForgeFormula.SKILL_RIGHT, ForgePatternEnum.Projectile);
                    SkillForgeEvent.SetParam("Count", 5);
                    SkillForgeEvent.SetParam("SpreadDeg", 30);
                    SkillForgeEvent.SetParam("Range", 12);
                    c.AssertEqual(5, SkillForgeEvent.Draft.Count, "5 projectiles");
                    c.AssertEqual(ForgeFormula.SKILL_RIGHT, SkillForgeEvent.DraftType, "kind: spell");
                    // power options: page 3 (trade-offs)
                    SkillForgeEvent.ShowTab(SkillForgeEvent.TAB_TRADE);
                    c.Assert(SkillForgeEvent.BoostsShown, "power options shown for an attack");
                    var before = ForgeFormula.BoostMul(SkillForgeEvent.DraftBoosts);
                    SkillForgeEvent.SetBoost("MpPercent", 10);
                    SkillForgeEvent.SetBoost("CooldownMul", 2);
                    var after = ForgeFormula.BoostMul(SkillForgeEvent.DraftBoosts);
                    c.Info($"power x{before:0.00} -> x{after:0.00}; {SkillForgeEvent.SettingsText?.Replace("\n", " | ")}");
                    c.Assert(after > before, "MP spent and a longer cooldown raise the power");
                }, 1500)
                .Step("shapes", c =>
                {
                    SkillForgeEvent.ShowTab(2);
                    c.Assert(SkillForgeEvent.ShapesShown.SequenceEqual(new[] { "Path", "Rhythm" }), $"projectiles: path and rhythm ({string.Join(", ", SkillForgeEvent.ShapesShown)})");
                    var plain = SkillForgeEvent.DraftPoints();
                    SkillForgeEvent.SetShape("Path", (int)ForgePathEnum.Bounce);
                    SkillForgeEvent.SetShape("Rhythm", (int)ForgeRhythmEnum.Sequence);
                    c.Assert(SkillForgeEvent.ShownParams.Contains("IntervalMs") && SkillForgeEvent.DraftPoints() > plain, $"one after the other: its interval; insight {plain} -> {SkillForgeEvent.DraftPoints()}");
                    SkillForgeEvent.SetParam("Count", 15);
                    c.AssertEqual(ForgeFormula.MAX_COUNT, SkillForgeEvent.Draft.Count, "9 projectiles at most");
                    var dear = ForgeFormula.ExtraPoints(SkillForgeEvent.Draft);
                    SkillForgeEvent.SetParam("Scatter", 60);
                    c.Assert(ForgeFormula.ExtraPoints(SkillForgeEvent.Draft) < dear, $"damage given up: the extra projectiles are cheaper ({dear} -> {ForgeFormula.ExtraPoints(SkillForgeEvent.Draft)})");
                    SkillForgeEvent.SetParam("Count", 15);
                    c.AssertEqual(15, SkillForgeEvent.Draft.Count, "and up to 15 of them");
                    SkillForgeEvent.SetParam("Scatter", 0);
                    c.AssertEqual(ForgeFormula.MAX_COUNT, SkillForgeEvent.Draft.Count, "no damage given up: 9 again");
                    SkillForgeEvent.SetParam("Count", 5);
                    SkillForgeEvent.ShowTab(SkillForgeEvent.TAB_TRADE);
                    c.Assert(SkillForgeEvent.ShapesShown.SequenceEqual(new[] { "Mark" }), "page 3: the marks");
                    SkillForgeEvent.ShowTab(2);
                }, 1500)
                .Step("shapes back", c =>
                {
                    SkillForgeEvent.SetShape("Path", (int)ForgePathEnum.Straight);
                    SkillForgeEvent.SetShape("Rhythm", (int)ForgeRhythmEnum.Together);
                }, 200)
                .Step("help", c =>
                {
                    // "?" of each page: the rows shown have theirs, every one has its texts
                    SkillForgeEvent.ShowTab(2);
                    var p2 = SkillForgeEvent.HelpShown;
                    c.Assert(new[] { "essence", "type", "pattern", "DelayMs", "Scale", "Count", "HomingDeg", "Pierce" }.All(p2.Contains) && !p2.Contains("IntervalMs") && !p2.Contains("trigger"), $"page 2: {string.Join(", ", p2)}");
                    SkillForgeEvent.ShowTab(SkillForgeEvent.TAB_TRADE);
                    var p3 = SkillForgeEvent.HelpShown;
                    c.Assert(new[] { "essence", "status", "boosts", "flaws" }.All(p3.Contains) && !p3.Contains("pattern"), $"page 3: {string.Join(", ", p3)}");
                    var missing = p2.Concat(p3).Distinct().SelectMany(k => new[] { $"doc_help_{k.ToLowerInvariant()}", $"doc_help_{k.ToLowerInvariant()}_t" }).Where(k => GameTool.LS(k) == k).ToList();
                    c.AssertEqual(0, missing.Count, $"texts of the help ({string.Join(", ", missing)})");
                    c.Assert(SkillForgeEvent.ClickHelp("flaws"), "a click on one");
                    c.Assert(ScreenTexts().Any(x => x.Contains(GameTool.LS("doc_help_flaws").Split('\n')[0])), "its explanation is shown");
                }, 600)
                .Step("trade-offs", c =>
                {
                    // status of the element of the effect: points, Dao Essence and damage
                    var statuses = SkillForgeEvent.DraftStatuses;
                    c.Info($"statuses of {SkillForgeEvent.Selected?.Name} ({string.Join(", ", SkillForgeEvent.Selected?.Element ?? new List<string>())}): {string.Join(", ", statuses)}");
                    c.Assert(SkillForgeEvent.StatusShown && statuses.Count > 0, "statuses offered by the element of the effect");
                    c.Assert(statuses.SequenceEqual(ForgeFormula.StatusesFor(SkillForgeEvent.Selected)), "the statuses of its element");
                    var points = SkillForgeEvent.DraftPoints();
                    var cost = ForgeFormula.Cost(SkillForgeEvent.DraftType, new[] { SkillForgeEvent.Draft });
                    var perHit = ForgeFormula.PerHit(1000, new[] { SkillForgeEvent.Draft }, SkillForgeEvent.Draft);
                    SkillForgeEvent.SetStatus(1);
                    SkillForgeEvent.SetStatusNumbers(30, 2f);
                    c.AssertEqual(statuses[0], SkillForgeEvent.Draft.Status, "status set");
                    c.Info($"{statuses[0]} 30 % {SkillForgeEvent.Draft.StatusSec} s: points {points} -> {SkillForgeEvent.DraftPoints()}, essence {cost} -> {ForgeFormula.Cost(SkillForgeEvent.DraftType, new[] { SkillForgeEvent.Draft })}, hit {perHit} -> {ForgeFormula.PerHit(1000, new[] { SkillForgeEvent.Draft }, SkillForgeEvent.Draft)}");
                    c.Assert(SkillForgeEvent.DraftPoints() > points, "a status needs insight");
                    c.Assert(ForgeFormula.Cost(SkillForgeEvent.DraftType, new[] { SkillForgeEvent.Draft }) > cost, "a status costs Dao Essence");
                    c.Assert(ForgeFormula.PerHit(1000, new[] { SkillForgeEvent.Draft }, SkillForgeEvent.Draft) < perHit, "a status cuts the damage");
                    // flaws: points given back, cheaper
                    c.AssertEqual(ForgeFormula.FLAWS.Length, SkillForgeEvent.FlawsShown.Count, "every flaw offered for a spell");
                    CheckIdleFlaws(c, "spell");
                    var withStatus = SkillForgeEvent.DraftPoints();
                    SkillForgeEvent.SetFlaw(ForgeFlawEnum.Backlash, true);
                    SkillForgeEvent.SetFlaw(ForgeFlawEnum.Wild, true);
                    c.Assert(SkillForgeEvent.DraftPoints() < withStatus, $"flaws give insight back ({withStatus} -> {SkillForgeEvent.DraftPoints()})");
                    // too much: refused by the insight
                    SkillForgeEvent.SetBoost("MpPercent", ForgeFormula.Cfg.MaxMpPercent);
                    SkillForgeEvent.SetBoost("HpPercent", ForgeFormula.Cfg.MaxHpPercent);
                    SkillForgeEvent.SetBoost("CooldownMul", ForgeFormula.Cfg.MaxCooldownMul);
                    var error = SkillForgeEvent.DraftError();
                    c.Info($"everything at the most: {SkillForgeEvent.DraftPoints()} / {ForgeFormula.PointsLimit(SkillForgeEvent.Talent(Player))}: {error}");
                    c.Assert(error != null && error.Contains(LocalTextHelper.LSF("doc_skillforge_err_points", SkillForgeEvent.DraftPoints().ToString("0.#"), ForgeFormula.PointsLimit(SkillForgeEvent.Talent(Player)).ToString("0.#"))), "more than the insight: refused");
                    c.Assert((SkillForgeEvent.TradeText ?? "").Contains(error ?? "-"), "the reason is shown on page 3");
                    // back to a martial art the player can make
                    SkillForgeEvent.SetBoost("MpPercent", 10);
                    SkillForgeEvent.SetBoost("HpPercent", 0);
                    SkillForgeEvent.SetBoost("CooldownMul", 2);
                    SkillForgeEvent.SetFlaw(ForgeFlawEnum.Wild, false);
                    c.Info(SkillForgeEvent.TradeText?.Replace("\n", " | "));
                    c.Assert(SkillForgeEvent.DraftError() == null, $"within the insight ({SkillForgeEvent.DraftPoints()})");
                    // every row tells the insight it needs (+) or gives back (-)
                    c.Info($"rows: MP {SkillForgeEvent.RowText("MpPercent")}, cooldown {SkillForgeEvent.RowText("CooldownMul")}, flaw {SkillForgeEvent.FlawLabel(ForgeFlawEnum.Backlash)}");
                    c.Assert((SkillForgeEvent.RowText("MpPercent") ?? "").Contains("+"), "a power option shows the insight it needs");
                    c.Assert((SkillForgeEvent.FlawLabel(ForgeFlawEnum.Backlash) ?? "").Contains("-" + ForgeFormula.FlawCfg(ForgeFlawEnum.Backlash).Points.ToString("0.#")), "a flaw shows the insight it gives back");
                    // the insight left unused raises the quality score
                    var leftScore = ForgeFormula.LeftoverQuality(SkillForgeEvent.DraftPoints(), ForgeFormula.PointsLimit(SkillForgeEvent.Talent(Player)));
                    c.Info($"insight left: quality score +{leftScore:0.#}");
                    c.Assert(leftScore > 0 && SkillForgeEvent.DraftQualityScore() > SkillForgeEvent.QualityScore(Player), "the insight left unused raises the quality score");
                }, 1500)
                .Step("page 3", c =>
                {
                    SkillForgeEvent.ShowTab(SkillForgeEvent.TAB_SHOW);
                    numbers = SkillForgeEvent.Preview.NumbersShown;
                    SkillForgeEvent.SetNameDesc("Thunder Test Spell", "A spell made by the autotest");
                    // the texts typed in the inputs are those of the draft (Vack 2026-12: the default name was kept)
                    c.AssertEqual("Thunder Test Spell", SkillForgeEvent.DraftName, "the name typed is the name of the draft");
                    c.AssertEqual("A spell made by the autotest", SkillForgeEvent.DraftDesc, "the description typed is the one of the draft");
                    // typing: the keys of the game answer "not pressed" (ModLib UIInputFocusGuard, 2.4.14)
                    SkillForgeEvent.FocusNameInput();
                    // the icon: the third base of the kind
                    c.Info($"icons: {SkillForgeEvent.IconsShown} shown of {SkillForgeEvent.IconBases.Count} bases");
                    c.Assert(SkillForgeEvent.IconsShown > 0, "icons of the martial arts of the kind shown");
                    // only the bases of the basis of the effect (a fire effect made a palm art, 2026-12); no basis: by the pictures
                    var all = SkillHelper.GetMartialBaseIds((MartialType)SkillForgeEvent.DraftType, Player.GetGradeLvl());
                    var suit = all.Count(b => EffectCatalogHelper.Icons.Score(SkillForgeEvent.IconName(b, SkillForgeEvent.DraftType), SkillForgeEvent.Selected?.Attributes()) > 0);
                    c.Info($"elements {string.Join(", ", (SkillForgeEvent.Selected?.Attributes() ?? new List<string>()))}: {SkillForgeEvent.IconBases.Count} icons offered of {all.Count} ({suit} suit)");
                    var kinds = ForgeFormula.BasTypesOf(new[] { SkillForgeEvent.Selected });
                    var ofKind = all.Count(b => kinds.Contains(SkillForgeEvent.AttackBasType(b)));
                    if (ofKind > 0)
                        c.Assert(SkillForgeEvent.IconBases.Count == ofKind && SkillForgeEvent.IconBases.All(b => kinds.Contains(SkillForgeEvent.AttackBasType(b))), $"only the bases of the basis of the effect ({string.Join(", ", kinds)})");
                    else if (suit > 0)
                        c.Assert(SkillForgeEvent.IconBases.Count == suit && SkillForgeEvent.IconBases.All(b => EffectCatalogHelper.Icons.Score(SkillForgeEvent.IconName(b, SkillForgeEvent.DraftType), SkillForgeEvent.Selected?.Attributes()) > 0), "only the icons that suit the effect");
                    c.Assert(SkillForgeEvent.DistinctIconsShown >= System.Math.Min(2, SkillForgeEvent.IconBases.Count), $"skill icons of the game, each base its own ({SkillForgeEvent.DistinctIconsShown} different)");
                    SkillForgeEvent.ClickIcon(System.Math.Min(2, SkillForgeEvent.IconBases.Count - 1));
                    c.Assert(SkillForgeEvent.DraftBaseId > 0, $"icon chosen (base {SkillForgeEvent.DraftBaseId})");
                    c.AssertEqual(SkillForgeEvent.IconBases.IndexOf(SkillForgeEvent.DraftBaseId) % SkillForgeEvent.ICONS, SkillForgeEvent.IconGlowed, "the chosen icon glows (a frame centered on it)");
                    c.Assert(SkillForgeEvent.IconPickerShown && SkillForgeEvent.IconBandAligned, "the frame of the icons is level with the name box (top) and the description box (bottom)");
                    c.Assert(System.Math.Abs(SkillForgeEvent.NoticeRaised) < 0.5f, "the notice under the icons, inside the frame");
                    chosenBase = SkillForgeEvent.DraftBaseId;
                }, 0)
                .Wait("typing in the name", c => ModLib.Object.UIInputFocusGuard.Typing, 3000, 100, 0)
                .Step("keys of the game while typing", c =>
                {
                    foreach (var m in new[]
                    {
                        HarmonyLib.AccessTools.Method(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetKeyDown), new[] { typeof(UnityEngine.KeyCode) }),
                        HarmonyLib.AccessTools.Method(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetKey), new[] { typeof(UnityEngine.KeyCode) }),
                        HarmonyLib.AccessTools.Method(typeof(InputSDK), nameof(InputSDK.GetKeyDown), new[] { typeof(InputButton) }),
                    })
                    {
                        var info = m == null ? null : HarmonyLib.Harmony.GetPatchInfo(m);
                        c.Assert(info != null && info.Prefixes.Any(x => x.owner == "ModLib.UIInputFocusGuard"), $"{m?.DeclaringType?.Name}.{m?.Name} answers 'not pressed' while typing");
                    }
                    SkillForgeEvent.BlurNameInput();
                }, 300)
                .Wait("not typing", c => !ModLib.Object.UIInputFocusGuard.Typing, 3000, 100, 0)
                .Wait("cast shown", c => (SkillForgeEvent.Preview?.SimRuns ?? 0) >= 1, 15000, 200, 0)
                .Step("damage shown", c =>
                {
                    var p = SkillForgeEvent.Preview;
                    c.Info($"run {p.SimRuns}: {p.LastRunSpawns} effects, {p.LastRunHits} hit(s) on the target, hit power {p.LastRunDamage}; numbers shown {p.NumbersShown - numbers}");
                    c.Info(SkillForgeEvent.ShowText?.Replace("\n", " | "));
                    c.Assert(p.HasFigures && p.HasBackground, "figures and arena on page 3");
                    c.Assert(p.LastRunSpawns >= 5, "the 5 projectiles are shown");
                    c.Assert(p.LastRunHits >= 1 && p.LastRunDamage > 0, "projectiles hit the target");
                    c.Assert(p.NumbersShown > numbers, "hit numbers rise over the target");
                    c.Assert((SkillForgeEvent.ShowText ?? "").Contains(p.LastRunDamage.ToString()), "page 3 shows the hit power of the cast");
                    c.Assert(SkillForgeEvent.CreateEnabled, "Create enabled");
                    essenceBefore = SkillForgeEvent.Instance.GetEssence(Player);
                }, 300)
                .Step("create", c =>
                {
                    var name = SkillForgeEvent.DraftName;
                    var cost = ForgeFormula.Cost(SkillForgeEvent.DraftType, new[] { SkillForgeEvent.Draft }, SkillForgeEvent.DraftFlaws);
                    SkillForgeEvent.Instance.Drafts.Clear();
                    var book = SkillForgeEvent.ClickCreate();
                    if (!c.Assert(book != null, $"book made: {SkillForgeEvent.LastError}")) return;
                    forgedId = book.SoleId;
                    var prop = Player.GetUnitProps().FirstOrDefault(x => x.soleID == book.SoleId);
                    if (!c.Assert(prop != null, "book in the bag")) return;
                    var m = prop.To<DataProps.MartialData>();
                    c.Info($"'{m.martialInfo?.name}' {m.martialType} base {m.baseID} grade {m.grade} level {m.martialInfo?.level}; essence {essenceBefore} -> {SkillForgeEvent.Instance.GetEssence(Player)} (cost {cost})");
                    c.AssertEqual(name, m.martialInfo?.name, "the game shows the name given");
                    c.AssertEqual(MartialType.SkillRight, m.martialType, "kind spell");
                    c.AssertEqual(Player.GetGradeLvl(), m.grade, "realm of the player");
                    c.AssertBetween(m.martialInfo.level, 1, 6, "quality 1-6");
                    c.AssertEqual(book.Level, m.martialInfo.level, "quality remembered");
                    c.AssertBetween(SkillForgeEvent.Instance.GetEssence(Player), essenceBefore - cost - 0.01, essenceBefore - cost + 0.01, "Dao Essence paid");
                    c.AssertEqual(5, book.Stages[0].Count, "stage remembered (5 projectiles)");
                    c.AssertEqual("Thunder Test Spell", book.Name, "name given on page 3");
                    c.AssertEqual(chosenBase, m.baseID, "the base of the icon chosen");
                    c.AssertEqual("A spell made by the autotest", book.Desc, "description given on page 3");
                    c.Assert(book.Boosts.MpPercent == 10 && book.Boosts.CooldownMul > 1.9f, "power options remembered");
                    c.AssertEqual(SkillForgeEvent.DraftStatuses[0], book.Stages[0].Status, "status remembered");
                    c.Assert(book.Flaws.SequenceEqual(new[] { ForgeFlawEnum.Backlash }), "flaw remembered");
                    // the art made: the window closed, its draft kept under its name (Vack 2026-12)
                    c.Assert(SkillForgeEvent.Window == null && SkillForgeEvent.Preview == null, "the window is closed once the art is made");
                    var kept = SkillForgeEvent.LastSavedDraft;
                    c.Assert(kept != null && SkillForgeEvent.Instance.Drafts.Count == 1 && SkillForgeEvent.Instance.Drafts[0].Name == book.Name, $"its draft is kept ({SkillForgeEvent.Instance.Drafts.Count}: {kept?.Name})");
                    c.Assert(kept?.Stage?.Count == 5 && kept.Flaws.SequenceEqual(book.Flaws) && kept.Desc == book.Desc, "the draft has the settings of the art");
                }, 100)
                // the art made told once the window is closed (with its draft)
                .Wait("created message", c => g.ui.HasUI(UIType.CheckPopup) || g.ui.HasUI(UIType.TextInfo), 3000, 50)
                .Step("close message", c => CloseAll(UIType.TextInfo), 500)
                .Step("window opened again", c => SkillForgeEvent.OpenWindow(), 300)
                .Wait("window open again", c => SkillForgeEvent.Window != null && SkillForgeEvent.Preview != null, 10000, 300)
                .Step("draft of the art made", c =>
                {
                    // page 1 lists the draft of the art made: loaded with its settings
                    SkillForgeEvent.ShowTab(SkillForgeEvent.TAB_EFFECT);
                    SkillForgeEvent.ShowDrafts(true);
                    c.Assert(SkillForgeEvent.DraftsMode && SkillForgeEvent.SelectedDraft == 0, "page 1 lists the draft of the art made");
                    SkillForgeEvent.NextFromEffect();
                    c.AssertEqual("Thunder Test Spell", SkillForgeEvent.DraftName, "loaded again");
                }, 1000)
                .Step("save draft", c =>
                {
                    SkillForgeEvent.Instance.Drafts.Clear();
                    var d = SkillForgeEvent.ClickSaveDraft();
                    c.Assert(d != null && SkillForgeEvent.Instance.Drafts.Count == 1, "draft saved");
                    // the drafts are full: refused
                    for (var i = 1; i < ForgeFormula.Cfg.MaxDrafts; i++)
                    {
                        var more = d.Clone();
                        more.Name = $"Draft {i}";
                        SkillForgeEvent.Instance.SaveDraft(more, out _);
                    }
                    var extra = d.Clone();
                    extra.Name = "One too many";
                    c.Assert(SkillForgeEvent.Instance.SaveDraft(extra, out var full) == null && full != null, $"at most {ForgeFormula.Cfg.MaxDrafts} drafts: {full}");
                    while (SkillForgeEvent.Instance.Drafts.Count > 1) SkillForgeEvent.Instance.DeleteDraft(1);
                    SkillForgeEvent.ShowTab(SkillForgeEvent.TAB_EFFECT);
                    SkillForgeEvent.ShowDrafts(true);
                    c.Info(SkillForgeEvent.InfoText?.Replace("\n", " | "));
                    c.Assert(SkillForgeEvent.DraftsMode && SkillForgeEvent.SelectedDraft == 0, "page 1 lists the drafts");
                    // the info of a draft in sections: the art, its stage with its numbers, its flaws, what it costs and whether it can be made
                    var info = SkillForgeEvent.InfoText ?? "";
                    foreach (var key in new[] { "doc_tip_sec_art", "doc_skillforge_stages", "doc_skillforge_flaws", "doc_draft_sec_cost" })
                        c.Assert(info.Contains(GameTool.LS(key)), $"draft info: {GameTool.LS(key)}");
                    c.Assert(info.Contains(GameTool.LS("doc_draft_can_make")) || info.Contains($"<color={ForgeUIHelper.BAD}>"), "draft info: whether it can be made now (or why not)");
                }, 1500)
                .Step("load draft", c =>
                {
                    SkillForgeEvent.NextFromEffect();
                    c.AssertEqual(SkillForgeEvent.TAB_SETTINGS, SkillForgeEvent.Tab, "page 2 with the draft");
                    c.AssertEqual(ForgeFormula.SKILL_RIGHT, SkillForgeEvent.DraftType, "kind loaded");
                    c.AssertEqual(5, SkillForgeEvent.Draft?.Count, "numbers loaded (5 projectiles)");
                    c.AssertEqual(SkillForgeEvent.DraftStatuses[0], SkillForgeEvent.Draft?.Status, "status loaded");
                    c.Assert(SkillForgeEvent.DraftFlaws.SequenceEqual(new[] { ForgeFlawEnum.Backlash }), "flaws loaded");
                    c.AssertEqual("Thunder Test Spell", SkillForgeEvent.DraftName, "name loaded");
                    SkillForgeEvent.ShowTab(SkillForgeEvent.TAB_EFFECT);
                    SkillForgeEvent.ShowDrafts(true);
                }, 1000)
                .Step("draft code", c =>
                {
                    // shared as a code: copied, pasted back (a second draft, renamed: never over the player's own)
                    var code = SkillForgeEvent.ClickCopyCode();
                    c.Info($"code ({code?.Length} chars): {code?.Substring(0, Math.Min(40, code?.Length ?? 0))}...");
                    c.Assert(code != null && code.StartsWith(ForgeDraft.CODE_PREFIX), "the code of the selected draft");
                    c.AssertEqual(code, UnityEngine.GUIUtility.systemCopyBuffer, "the code is in the clipboard");
                    var d = SkillForgeEvent.ClickPasteCode();
                    c.Assert(d != null && SkillForgeEvent.Instance.Drafts.Count == 2, "a draft pasted from the clipboard");
                    c.AssertEqual("Thunder Test Spell (2)", d?.Name, "renamed: the player's draft is kept");
                    c.AssertEqual(5, d?.Stage?.Count, "its numbers");
                    c.Assert(SkillForgeEvent.ClickPasteCode("not a code") == null && SkillForgeEvent.Instance.Drafts.Count == 2, "not a code: refused");
                    g.ui.CloseUI(UIType.CheckPopup);
                    SkillForgeEvent.ShowDrafts(true);
                    SkillForgeEvent.ClickDeleteDraft();
                    SkillForgeEvent.ShowDrafts(true);
                    SkillForgeEvent.ClickDeleteDraft();
                    c.AssertEqual(0, SkillForgeEvent.Instance.Drafts.Count, "drafts deleted");
                    SkillForgeEvent.ShowDrafts(false);
                }, 1000)
                .Step("no essence", c =>
                {
                    SkillForgeEvent.Instance.SetEssence(Player, 0);
                    SkillForgeEvent.ShowTab(SkillForgeEvent.TAB_SHOW);
                    var error = SkillForgeEvent.Instance.CannotForge(Player, SkillForgeEvent.DraftType, new[] { SkillForgeEvent.Draft }, true);
                    c.Info($"without Dao Essence: {error}");
                    c.Assert(error != null && !SkillForgeEvent.CreateEnabled, "no Dao Essence: Create disabled");
                    c.Assert((SkillForgeEvent.ShowText ?? "").Contains(error ?? "-"), "the reason is shown");
                }, 800)
                .Step("close window", c =>
                {
                    SkillForgeEvent.Instance.SetEssence(Player, ForgeFormula.Cfg.StartEssence);
                    SkillForgeEvent.CloseWindow();
                    c.Assert(SkillForgeEvent.Preview == null && SkillForgeEvent.Window == null, "window and preview closed");
                }, 500)
                .Step("preview removed", c =>
                {
                    c.Assert(UnityEngine.GameObject.Find("DOC_EffectPreview") == null, "preview camera/effect objects destroyed");
                    CloseAll(UIType.PlayerInfo);
                })
                .Step("book of the bag", c =>
                {
                    // the game's window of the book: the tooltip of the forged art beside it (Vack 2026-12: the book did not
                    // say what it does)
                    var prop = Player.GetUnitProps().FirstOrDefault(x => x.soleID == forgedId);
                    if (!c.Assert(prop != null, "the book made is in the bag")) return;
                    g.ui.OpenUISafe<UIMartialPropInfo>(UIType.MartialPropInfo).InitData(Player, prop.To<DataProps.MartialData>(), false);
                }, 300)
                .Wait("tooltip shown", c => BookTooltip.ShownSoleId == forgedId, 5000, 100)
                .Wait("tooltip arena played", c => (BookTooltip.Preview?.SimRuns ?? 0) >= 1, 15000, 200, 0)
                .Step("tooltip", c =>
                {
                    var text = BookTooltip.ShownText ?? "";
                    c.Info(text.Replace("\n", " | "));
                    c.Assert(text.Contains("Thunder Test Spell"), "its name");
                    c.Assert(text.Contains("A spell made by the autotest"), "its description");
                    c.Assert(text.Contains(SkillForgeEvent.TypeName(ForgeFormula.SKILL_RIGHT)), "its kind");
                    c.Assert(BookTooltip.Preview.HasFigures && BookTooltip.Preview.LastRunSpawns >= 5, $"its effect played in the arena ({BookTooltip.Preview.LastRunSpawns} effects)");
                    c.Assert(BookTooltip.ClearOfWindow, $"beside the game's window, not over it ({BookTooltip.PlaceInfo})");
                    c.Assert(BookTooltip.FrameGap < 0.002f && BookTooltip.TopOffset < 0.002f, $"against the window of the book, its top level with it (gap {BookTooltip.FrameGap:0.####}, top {BookTooltip.TopOffset:0.####} of the screen)");
                    c.Snap("book-tooltip");
                }, 500)
                .Step("book window closed", c => g.ui.CloseUI(UIType.MartialPropInfo), 300)
                .Wait("tooltip removed", c => BookTooltip.ShownSoleId == null && BookTooltip.Preview == null, 3000, 100)
                .Step("description of the game", c =>
                {
                    // "Skill Info" of the game's windows: the description and the stages of the forged art, not the attack of its base
                    var book = SkillForgeEvent.GetBook(forgedId);
                    var prop = Player.GetUnitProps().FirstOrDefault(x => x.soleID == forgedId);
                    if (!c.Assert(book != null && prop != null, "the book made")) return;
                    var desc = UIMartialInfoTool.GetDesc(prop.To<DataProps.MartialData>()) ?? "";
                    c.Info(desc.Replace("\n", " | "));
                    c.Assert(desc.Contains("A spell made by the autotest") && desc.Contains(SkillForgeEvent.StageText(book.Stages[0]).Split('<')[0].Trim()), "the game's description is that of the forged art");
                    c.Assert(!desc.Contains("<sprite"), "no icon of the mod in the game's text");
                }, 300)
                .Step("art learnt", c =>
                {
                    // the game's window of the art learnt (the slots of the character): the tooltip covers none of its windows
                    var am = Learn(c, SkillForgeEvent.GetBook(forgedId));
                    if (am == null) return;
                    learntId = am.data.soleID;
                    g.ui.OpenUISafe<UIMartialInfo>(UIType.MartialInfo).InitData(Player, am, UnityEngine.Vector2.zero);
                }, 500)
                .Wait("tooltip of the art learnt", c => BookTooltip.ShownSoleId == learntId && (BookTooltip.Preview?.SimRuns ?? 0) >= 1, 15000, 200, 0)
                .Step("tooltip of the art learnt shown", c =>
                {
                    c.Info(BookTooltip.PlaceInfo);
                    c.Assert(BookTooltip.Obstacles > 0, $"the windows of the game read ({BookTooltip.Obstacles})");
                    c.Assert(BookTooltip.ClearOfWindow, $"covers none of the game's windows ({BookTooltip.PlaceInfo})");
                    c.Assert(BookTooltip.FrameGap < 0.002f, $"against the window of the art (gap {BookTooltip.FrameGap:0.####} of the screen)");
                    c.Assert(BookTooltip.TopOffset < 0.002f, $"its top level with the window's ({BookTooltip.TopOffset:0.####} of the screen)");
                    var text = BookTooltip.ShownText ?? "";
                    c.Assert(text.Contains(GameTool.LS("doc_tip_sec_art")) && text.Contains(GameTool.LS("doc_skillforge_stages")), "its sections");
                    c.Snap("art-learnt-tooltip");
                }, 500)
                .Step("art window closed", c => g.ui.CloseUI(UIType.MartialInfo), 300)
                .Wait("tooltip of the art removed", c => BookTooltip.ShownSoleId == null, 3000, 100);
        }
    }
}
