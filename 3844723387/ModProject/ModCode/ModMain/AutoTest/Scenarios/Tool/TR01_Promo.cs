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
using ModLib.Object;

namespace MOD_rLvJjS.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TR-01 (tool, run-promo.ps1): the pictures and the video clips of Dao of Creation 1.0 for the Workshop and the video
    /// (marketing/video-1.0.0), one chapter after the other: Dao Insight (its four pages, the cast of the preview filmed),
    /// Arts Fusion (steps 1 and 3, the fused preview filmed, the fusion made), then one battle where each created art is
    /// filmed (clip: the effects in motion) and pictured: volley, rain, field, summon, blades, the fused art, light pillar,
    /// wind blades, quake, traps, poison mist, fire spears, sword light (each of another element, pattern or path). Not a test: a
    /// feature that is missing only skips its picture or clip; the save is restored after the run.
    /// </summary>
    public class TR01_Promo : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TR-01";

        private const int RENDER_MS = 1500;

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetCursorPos(int x, int y);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int index);

        /// <summary>A picture: opened, drawn, captured (step promo-name, "promo" of scenarios.json).</summary>
        private static Scenario Shot(Scenario s, string name, Func<AutoTestContext, bool> open, int waitMs = RENDER_MS)
        {
            var ok = false;
            return s
                .Step($"open {name}", c =>
                {
                    // the mouse out of the window: no tooltip in the picture
                    try { SetCursorPos(GetSystemMetrics(0) - 1, GetSystemMetrics(1) - 1); } catch { }
                    try { ok = open(c); } catch (Exception ex) { ok = false; c.Info($"{name}: {ex.Message}"); }
                    if (!ok) c.Info($"{name}: not available, no picture");
                }, 900)
                .Step($"promo {name}", c => { if (ok) c.Snap($"promo-{name}"); }, waitMs);
        }

        /// <summary>
        /// A video clip (clips/TR-01_clip-name, "promo" entry clip-name with "clip": true): the recording starts (run-autotest.ps1 writes
        /// "started" in its folder), then <paramref name="play"/> runs, and the scenario waits until the clip is done.
        /// </summary>
        private static Scenario Film(Scenario s, string name, int ms, Func<AutoTestContext, bool> play)
        {
            string dir = null;
            return s
                .Step($"clip {name}", c =>
                {
                    try { SetCursorPos(GetSystemMetrics(0) - 1, GetSystemMetrics(1) - 1); } catch { }
                    dir = c.Clip($"clip-{name}", ms);
                    if (dir == null) c.Info($"{name}: no recording outside a run");
                }, 600)
                .Wait($"clip {name} started", c => dir == null || System.IO.File.Exists(System.IO.Path.Combine(dir, "started")), 15000, 30, 0)
                .Step($"play {name}", c =>
                {
                    if (dir == null) return;
                    var ok = false;
                    try { ok = play(c); } catch (Exception ex) { c.Info($"{name}: {ex.Message}"); }
                    if (!ok) c.Info($"{name}: not available, an empty clip");
                }, 0)
                .Wait($"clip {name} done", c => dir == null || System.IO.File.Exists(System.IO.Path.Combine(dir, "frames.txt")), ms + 30000, 200, 0);
        }

        /// <summary>The best looking effects of an element for a pattern: medium / large, with the usage, not too wide.</summary>
        private static EffectCatalogItem Pretty(string element, params string[] usages) =>
            EffectCatalogHelper.All.Where(x => x.Kind == "Skill" && EffectCatalogHelper.IsForgeable(x) && x.Element.Contains(element) && x.Usage.Any(usages.Contains))
                .OrderByDescending(x => x.Size == "large" ? 2 : x.Size == "medium" ? 3 : 0).ThenByDescending(x => x.Tags.Count).ThenByDescending(x => x.Coverage).FirstOrDefault()
            ?? EffectOf(element);

        /// <summary>An effect of the catalog by name (picked by hand for its looks), else the prettiest of an element.</summary>
        private static EffectCatalogItem Named(string name, string element, params string[] usages)
        {
            var e = EffectCatalogHelper.All.FirstOrDefault(x => x.Kind == "Skill" && x.Name == name && EffectCatalogHelper.IsForgeable(x));
            return e ?? Pretty(element, usages);
        }

        /// <summary>The opponent stands still, weak: only the player's arts in the pictures.</summary>
        private static void Pacify()
        {
            var p = ModBattleEvent.PlayerUnit;
            foreach (var u in ModBattleEvent.BattleUnits.ToArray())
            {
                if (u == null || u.isDie || p == null || !p.IsEnemy(u)) continue;
                BattleHelper.KeepAlive(u);
                u.AddState(UnitStateType.NotUserAllSkill, 999f);
                u.AddState(UnitStateType.NotMove, 999f);
                u.data.attack.baseValue = 1;
            }
            if (p != null) { ProtectPlayer(); p.data.hp = p.data.maxHP.value; }
        }

        private static ForgedBook Book(AutoTestContext c, int type, EffectCatalogItem e, ForgePatternEnum p, Action<ForgeStage> set) =>
            Forge(c, type, e, p, set);

        private static bool Cast(ForgedBook b)
        {
            var p = ModBattleEvent.PlayerUnit;
            if (!InBattle || p == null || b == null) return false;
            ProtectPlayer();
            p.data.mp = p.data.maxMP.value;
            var foe = ModBattleEvent.BattleUnits.ToArray().FirstOrDefault(u => u != null && !u.isDie && p.IsEnemy(u));
            if (foe == null) return false;
            BattleHelper.KeepAlive(foe);
            Pacify();
            foe.data.hp = foe.data.maxHP.value;
            foe.MoveUnit((UnityEngine.Vector2)p.transform.position + new UnityEngine.Vector2(5f, 1f));
            ForgeBattle.AimOverride = foe.transform.position;
            // each art is cast twice (its clip, its picture): an ultimate's long cooldown would refuse the second cast
            ForgeBattle.Ready(p, b);
            var sim = ForgeBattle.Cast(p, b, p.transform.position, (UnityEngine.Vector2)foe.transform.position - (UnityEngine.Vector2)p.transform.position);
            return sim != null;
        }

        /// <summary>Every unit and window hidden; <paramref name="undo"/> shows them again.</summary>
        private static void HideAll(List<Action> undo)
        {
            foreach (var u in ModBattleEvent.BattleUnits.ToArray())
                if (u?.transform != null)
                    foreach (var r in u.transform.GetComponentsInChildren<UnityEngine.Renderer>(true)) if (r.enabled) { r.enabled = false; undo.Add(() => { if (r != null) r.enabled = true; }); }
            foreach (var cv in UnityEngine.Object.FindObjectsOfType<UnityEngine.Canvas>()) if (cv.enabled) { cv.enabled = false; undo.Add(() => { if (cv != null) cv.enabled = true; }); }
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            var arts = new Dictionary<string, ForgedBook>();
            ForgedBook a = null, b = null;
            WorldUnitBase npc = null;
            var s = new Scenario { Id = "TR-01", Feature = "Promo", Title = "Promotion pictures and clips: Dao of Creation 1.0", Kind = ScenarioKind.Tool, Overlay = false, SnapSteps = false }
                .Step("prepare", c =>
                {
                    CloseAll(UIType.GodEye, UIType.PiscesPendant, UIType.DevilDemon);
                    foreach (var f in ForgeForms.ALL) SkillForgeEvent.Instance.Forms.Add(f);
                    MasterAll();
                    GiveBasis(200);
                    FillEssence();
                    var t = Player.GetDynProperty(ModLib.Enum.UnitDynPropertyEnum.Talent);
                    if (t.value < 120) t.baseValue += 120 - t.value;
                    var ev = SkillForgeEvent.Instance;
                    foreach (var x in EffectCatalogHelper.All.Where(x => x.Kind == "Skill" && EffectCatalogHelper.IsForgeable(x)).Where((x, i) => i % 12 == 0)) ev.Unlock(x.Path);
                    foreach (var n in new[] { "bifanghuoqiu", "baoweiqihuoqiu" }) ev.Unlock(Named(n, "fire", "explosion").Path);
                    foreach (var el in new[] { "fire", "frost", "thunder", "wood", "wind", "sword" }) ev.Unlock(Pretty(el, "projectile", "explosion", "aoe").Path);
                }, 500);

            // ---- Dao Insight: page 1 effects, 2 settings, 3 trade-offs, 4 the art (its cast filmed)
            s = s.Step("open Dao Insight", c => SkillForgeEvent.OpenWindow(), 1500);
            s = Shot(s, "insight-effects", c => { SkillForgeEvent.ClickRow(5); return SkillForgeEvent.Window != null; }, 600);
            s = Shot(s, "insight-effect", c =>
            {
                var e = Named("bifanghuoqiu", "fire", "projectile");
                SkillForgeEvent.SearchFor(0, e.Name);
                SkillForgeEvent.ClickRow(Math.Max(0, SkillForgeEvent.Results.FindIndex(x => x.Path == e.Path)));
                return SkillForgeEvent.Selected != null;
            }, 1200);
            s = Shot(s, "insight-settings", c =>
            {
                var fly = Named("baoweiqihuoqiu", "fire", "projectile");
                SkillForgeEvent.SearchFor(0, fly.Name);
                SkillForgeEvent.ClickRow(Math.Max(0, SkillForgeEvent.Results.FindIndex(x => x.Path == fly.Path)));
                SkillForgeEvent.ShowTab(2);
                SkillForgeEvent.SetDraft(ForgeFormula.SKILL_RIGHT, ForgePatternEnum.Projectile);
                SkillForgeEvent.SetParam("Count", 7);
                SkillForgeEvent.SetParam("SpreadDeg", 70);
                SkillForgeEvent.SetParam("Range", 14);
                SkillForgeEvent.SetShape("Path", (int)ForgePathEnum.Arc);
                SkillForgeEvent.SetShape("Rhythm", (int)ForgeRhythmEnum.Hover);
                return SkillForgeEvent.Draft != null;
            }, 1400);
            s = Shot(s, "insight-tradeoffs", c =>
            {
                SkillForgeEvent.ShowTab(SkillForgeEvent.TAB_TRADE);
                SkillForgeEvent.SetStatus(1);
                SkillForgeEvent.SetStatusNumbers(60, 4f);
                SkillForgeEvent.SetBoost("MpPercent", 10);
                SkillForgeEvent.SetFlaw(ForgeFlawEnum.Backlash, true);
                SkillForgeEvent.SetFlaw(ForgeFlawEnum.SlowStart, true);
                return true;
            }, 1400);
            s = Shot(s, "insight-create", c =>
            {
                SkillForgeEvent.ShowTab(SkillForgeEvent.TAB_SHOW);
                SkillForgeEvent.SetNameDesc("Seven Suns Burning the Sky", "Seven suns leave the palm, turn to their prey and burn what they touch.");
                return true;
            }, 2600);
            // the preview plays the cast again and again: a few seconds of it
            s = Film(s, "insight-preview", 5000, c => SkillForgeEvent.Preview != null);
            s = s.Step("close Dao Insight", c => { CloseAll(UIType.TextInfo); SkillForgeEvent.CloseWindow(); }, 800)

                // ---- Arts Fusion: two arts learnt and mastered, then fused (the fused art is cast in the battle)
                .Step("two arts", c =>
                {
                    var ev = SkillForgeEvent.Instance;
                    ev.FusionUnlocked = true;
                    a = Book(c, ForgeFormula.SKILL_RIGHT, Named("bifanghuoqiu", "frost", "projectile", "aoe"), ForgePatternEnum.Projectile, x => { x.Count = 5; x.Range = 12; x.Status = ForgeStatusEnum.Chill; x.StatusChance = 100; });
                    b = Book(c, ForgeFormula.SKILL_RIGHT, Named("kanyushi_guang_zi", "thunder", "explosion", "aoe"), ForgePatternEnum.Rain, x => { x.Count = 5; x.Radius = 3f; });
                    if (a != null) { a.Name = "Nine Frosts Seal the River"; var l = Learn(c, a); if (l != null) { a = SkillForgeEvent.GetBook(l.data.soleID); Master(c, a.SoleId); } }
                    if (b != null) { b.Name = "Heaven's Wrath"; var l = Learn(c, b); if (l != null) { b = SkillForgeEvent.GetBook(l.data.soleID); Master(c, b.SoleId); } }
                    FillEssence();
                    SkillForgeEvent.OpenFusion();
                }, 1500);
            s = Shot(s, "fusion-pick", c =>
            {
                if (SkillForgeEvent.FusionWindow == null) return false;
                SkillForgeEvent.Pick(SkillForgeEvent.FusionList.FindIndex(x => x.SoleId == a?.SoleId));
                return true;
            }, 1500);
            s = Shot(s, "fusion-result", c =>
            {
                SkillForgeEvent.ShowFusionStep(2);
                SkillForgeEvent.Pick(SkillForgeEvent.FusionList.FindIndex(x => x.SoleId == b?.SoleId));
                SkillForgeEvent.ShowFusionStep(3);
                SkillForgeEvent.SetFusionCondition(0, (int)ForgeConditionEnum.TargetHasStatus);
                return SkillForgeEvent.FusionStep == 3;
            }, 2300);
            s = Film(s, "fusion-preview", 5600, c => SkillForgeEvent.FusionWindow != null && SkillForgeEvent.Preview != null);
            s = s.Step("fuse", c =>
                {
                    var fused = SkillForgeEvent.FusionWindow != null ? SkillForgeEvent.ClickFuse() : null;
                    if (fused != null) fused.Name = "Frost and Thunder";
                    arts["fused"] = fused;
                    c.Info($"fused: {fused?.Name} ({fused?.Stages.Count} stages)");
                }, 500)
                .Step("close fusion", c => { CloseAll(UIType.TextInfo); SkillForgeEvent.CloseFusion(); CloseAll(UIType.TextInfo); }, 1200)

                // ---- the arts of the battle chapter
                .Step("arts", c =>
                {
                    arts["volley"] = Book(c, ForgeFormula.SKILL_RIGHT, Named("baoweiqihuoqiu", "fire", "projectile"), ForgePatternEnum.Projectile, x => { x.Count = 7; x.SpreadDeg = 70; x.Range = 14; x.Speed = 5; x.HomingDeg = 20; x.Scale = 1.5f; });
                    arts["rain"] = Book(c, ForgeFormula.ULTIMATE, Named("baoweiqihuoqiuluo", "fire", "explosion"), ForgePatternEnum.Rain, x => { x.Count = 9; x.Radius = 4f; x.IntervalMs = 110; x.Scale = 1.6f; });
                    arts["field"] = Book(c, ForgeFormula.SKILL_RIGHT, Pretty("frost", "field", "aoe", "explosion"), ForgePatternEnum.Field, x => { x.Radius = 4f; x.LifeMs = 6000; x.IntervalMs = 800; x.Status = ForgeStatusEnum.Freeze; x.StatusChance = 100; x.StatusSec = 2f; });
                    arts["summon"] = Book(c, ForgeFormula.ULTIMATE, Named("huangshulangzhaohuan", "wood", "summon", "explosion"), ForgePatternEnum.Summon, x => { x.Count = 3; x.LifeMs = 20000; });
                    arts["blades"] = Book(c, ForgeFormula.SKILL_LEFT, Named("chuanchengzhejian2", "sword", "projectile"), ForgePatternEnum.Projectile, x => { x.Count = 9; x.SpreadDeg = 100; x.Range = 14; x.Speed = 6; x.LifeMs = 3000; x.AngleDeg = -90; });
                    // more arts, each of another element, pattern or path (the video shows each once)
                    arts["pillar"] = Book(c, ForgeFormula.SKILL_RIGHT, Named("shenshou_qique_liejie_zha", "thunder", "explosion", "beam"), ForgePatternEnum.Strike, x => { x.Hits = 2; x.Radius = 3f; x.IntervalMs = 450; });
                    arts["wind"] = Book(c, ForgeFormula.SKILL_RIGHT, Named("dangkangfeng", "wind", "projectile"), ForgePatternEnum.Projectile, x => { x.Count = 3; x.SpreadDeg = 40; x.Range = 10; x.Speed = 9; x.Path = ForgePathEnum.Boomerang; x.Scale = 1.4f; });
                    arts["quake"] = Book(c, ForgeFormula.ULTIMATE, Named("xingtian_cuidi", "earth", "aoe", "explosion"), ForgePatternEnum.Area, x => { x.Radius = 6f; x.Hits = 3; x.IntervalMs = 450; });
                    arts["traps"] = Book(c, ForgeFormula.SKILL_RIGHT, Named("genpilong_tianleizhen_jin", "thunder", "aoe", "explosion"), ForgePatternEnum.Trap, x => { x.Count = 4; x.Radius = 2f; x.FuseMs = 600; x.Layout = ForgeLayoutEnum.Ring; });
                    arts["miasma"] = Book(c, ForgeFormula.SKILL_RIGHT, Named("duzhaohua", "wood", "field", "aoe"), ForgePatternEnum.Field, x => { x.Radius = 3.5f; x.LifeMs = 5000; x.IntervalMs = 700; x.Field = ForgeFieldEnum.Pull; x.Status = ForgeStatusEnum.Poison; x.StatusChance = 100; });
                    arts["spears"] = Book(c, ForgeFormula.SKILL_LEFT, Named("changchengqiang", "spear", "projectile"), ForgePatternEnum.Projectile, x => { x.Count = 5; x.SpreadDeg = 60; x.Range = 12; x.Speed = 8; x.Path = ForgePathEnum.Arc; });
                    arts["swordlight"] = Book(c, ForgeFormula.ULTIMATE, Named("xianfa_jianxian_bajian", "sword", "beam", "explosion"), ForgePatternEnum.Strike, x => { x.Hits = 1; x.Radius = 3f; x.Scale = 1.2f; });
                    npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    c.Info(string.Join("; ", arts.Select(x => $"{x.Key}: {x.Value?.EffectPath}")));
                    ForgeFormula.Cfg.SummonHpShare = 20f;
                    if (npc != null) StartRealDuel(npc);
                }, 500)
                .Wait("battle", c => { if (npc == null) return true; StartBattle(); ProtectPlayer(); return InBattle && StartBattle(); }, 120000, 1000)
                .Step("settle", c => Pacify(), 4500);
            // the battle map alone (no unit, no window): the background of the preview (ModImg/skillforge_arena.jpg)
            var undo = new List<Action>();
            s = s.Step("hide for the arena", c =>
            {
                if (!InBattle) return;
                HideAll(undo);
            }, 300)
            .Step("arena", c => { if (undo.Count > 0) c.Snap("arena"); }, 700)
            .Step("show again", c =>
            {
                foreach (var u in undo) u();
                undo.Clear();
            }, 900);
            // each art filmed (its effects in motion, for the video), then cast again for its picture
            foreach (var x in new[] { new { k = "volley", clip = 4200, ms = 400 }, new { k = "rain", clip = 4800, ms = 750 }, new { k = "field", clip = 5200, ms = 1100 },
                new { k = "summon", clip = 5200, ms = 1500 }, new { k = "blades", clip = 4200, ms = 650 }, new { k = "fused", clip = 5600, ms = 900 },
                new { k = "pillar", clip = 4200, ms = 700 }, new { k = "wind", clip = 4500, ms = 600 }, new { k = "quake", clip = 4200, ms = 700 },
                new { k = "traps", clip = 4800, ms = 1200 }, new { k = "miasma", clip = 5000, ms = 1500 }, new { k = "spears", clip = 4200, ms = 600 },
                new { k = "swordlight", clip = 4500, ms = 900 } })
            {
                var k = x.k;
                s = Film(s, $"battle-{k}", x.clip, c => arts.TryGetValue(k, out var book) && Cast(book)).Step($"after the clip {k}", c => { ForgeBattle.StopAll(); Pacify(); }, 1500);
                s = Shot(s, $"battle-{k}", c => arts.TryGetValue(k, out var book) && Cast(book), x.ms).Step($"pause {k}", c => { }, 2500).Step($"clear {k}", c => ForgeBattle.StopAll(), 0);
            }
            return s.Step("win", c => { ForgeFormula.Cfg.SummonHpShare = new ModStts._SkillForge().SummonHpShare; ForgeBattle.AimOverride = null; if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map", c => npc == null || LeaveBattle(), 90000, 2000)
                .Step("close", c => CloseAll(UIType.TextInfo), 500);
        }
    }
}
