using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using ModLib.Mod;
using System.Collections.Generic;
using System.Linq;
using Vector2 = UnityEngine.Vector2;
using Time = UnityEngine.Time;
using static MOD_rLvJjS.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static MOD_rLvJjS.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-13: the time the mod takes in a crowded battle (ProfileHelper of ModLib). In a duel, the opponent sent far away and bound,
    /// MONSTERS hostile monsters around the player, each with a heart art when hit (a strike that burns, stacking). A
    /// baseline window (the monsters standing), then a load window: the player casts again and again a rain of burning
    /// stacking projectiles, a gravity zone, a slowed time zone and a wide chilling strike; the monsters answer. The frames of
    /// the game and the time of the mod by section are noted; the mod must stay small within a frame.
    /// </summary>
    public class TB13_Load : IScenarioDefinition
    {
        public string Id => "TB-13";

        private const int MONSTERS = 20;
        private const float BASE_SEC = 5f, LOAD_SEC = 15f, CAST_EVERY = 0.4f;
        /// <summary>Most own time of the mod in a frame on average / at the 95th percentile (ms) under this load (~160 forged hits
        /// a second: a guard against a slower mod; the game's own work for the hits is apart, ProfileHelper.GameAvgMs).</summary>
        private const double MAX_AVG_MS = 4.0, MAX_P95_MS = 30.0;

        public Scenario Create()
        {
            WorldUnitBase npc = null;
            var monsts = new List<UnitCtrlBase>();
            var books = new List<ForgedBook>();
            ForgedBook answer = null;
            float t0 = 0f, nextCast = 0f;
            int castIdx = 0, mostStatuses = 0, mostZones = 0, mostSims = 0, casts0 = 0, fires0 = 0, ticks0 = 0, deferred0 = 0, reads0 = 0, scans0 = 0;
            double baseFrame = 0, baseMod = 0;
            var dramas = 0;

            UnitCtrlBase Foe() => BattleUnitOf(npc);

            ForgedBook Book(int type, ForgePatternEnum pattern, System.Action<ForgeStage> setup, ForgeTriggerEnum trigger = ForgeTriggerEnum.BattleStart)
            {
                var s = ForgeFormula.DefaultStage(TestEffect("explosion"), pattern);
                setup(s);
                return new ForgedBook { SoleId = $"DOC_TB13_{books.Count}", Name = $"TB-13 {pattern}", MartialType = type, Grade = 1, Level = 1, Stages = new List<ForgeStage> { s },
                    Trigger = trigger, TriggerChance = 100, TriggerCooldown = 1f };
            }

            void KeepAll()
            {
                ProtectPlayer();
                if (DismissDramas() > 0) dramas++;
                var foe = Foe();
                var pl = ModBattleEvent.PlayerUnit;
                if (foe != null && pl != null && !foe.isDie)
                {
                    if (((Vector2)foe.transform.position - (Vector2)pl.transform.position).magnitude < 12f) foe.MoveUnit((Vector2)pl.transform.position + new Vector2(18f, 0f));
                    if (!foe.IsState(UnitStateType.NotMove)) foe.AddState(UnitStateType.NotMove, 120f);
                    if (!foe.IsState(UnitStateType.NotUserAllSkill)) foe.AddState(UnitStateType.NotUserAllSkill, 120f);
                }
                foreach (var m in monsts.Where(x => x != null && !x.isDie)) { BattleHelper.KeepAlive(m); m.data.hp = m.data.maxHP.value; }
                if (pl != null) { pl.data.hp = pl.data.maxHP.value; pl.data.mp = pl.data.maxMP.value; }
                mostStatuses = System.Math.Max(mostStatuses, ForgeStatuses.Count);
                mostZones = System.Math.Max(mostZones, ForgeZones.Count);
                mostSims = System.Math.Max(mostSims, ForgeBattle.Active.Count);
            }

            return new Scenario { Id = "TB-13", Feature = "Performance", Title = "Load: the time of the mod in a crowded battle of forged arts", Overlay = false }
                .Step("prepare", c =>
                {
                    npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC to fight")) return;
                    books.Add(Book(ForgeFormula.SKILL_LEFT, ForgePatternEnum.Rain, s => { s.Count = 8; s.Radius = 4f; s.IntervalMs = 100; s.Status = ForgeStatusEnum.Burn; s.StatusChance = 100; s.StatusSec = 4f; s.StatusStack = true; }));
                    books.Add(Book(ForgeFormula.SKILL_RIGHT, ForgePatternEnum.Field, s => { s.Field = ForgeFieldEnum.Gravity; s.Radius = 5f; s.LifeMs = 4000; s.IntervalMs = 500; }));
                    books.Add(Book(ForgeFormula.SKILL_RIGHT, ForgePatternEnum.Field, s => { s.Field = ForgeFieldEnum.TimeSlow; s.Radius = 5f; s.LifeMs = 4000; s.IntervalMs = 500; }));
                    books.Add(Book(ForgeFormula.SKILL_LEFT, ForgePatternEnum.Strike, s => { s.Hits = 3; s.IntervalMs = 150; s.Radius = 6f; s.Status = ForgeStatusEnum.Chill; s.StatusChance = 100; s.StatusSec = 3f; s.StatusStack = true; }));
                    answer = Book(ForgeFormula.ABILITY, ForgePatternEnum.Strike, s => { s.Hits = 1; s.Radius = 1.5f; s.Status = ForgeStatusEnum.Poison; s.StatusChance = 100; s.StatusSec = 3f; s.StatusStack = true; }, ForgeTriggerEnum.OnHit);
                    c.Info($"books: {string.Join(", ", books.Select(b => b.Name))}; answer of the monsters {answer.Name}");
                    // the monsters are kept silent by NotUserAllSkill, their heart arts answer
                    ForgeStatuses.HeartsIgnoreGameStates = true;
                }, 500)
                .Step("start duel", c => { if (npc != null) StartRealDuel(npc); })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return npc == null || InBattle; }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || StartBattle(); }, 60000, 1000)
                .Step("monsters around the player", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!c.Assert(InBattle && p != null, "in the battle")) return;
                    KeepAll();
                    var id = SummonCatalogHelper.All.First(x => !x.StandsStill).Id;
                    for (var i = 0; i < MONSTERS; i++)
                    {
                        var a = (float)(i * 2.0 * System.Math.PI / MONSTERS);
                        var at = (Vector2)p.transform.position + new Vector2((float)System.Math.Cos(a), (float)System.Math.Sin(a)) * (2.5f + (i % 3));
                        var m = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(id, at, UnitType.Monst, 10);
                        if (m == null) continue;
                        m.AddState(UnitStateType.NotMove, 120f);
                        m.AddState(UnitStateType.NotUserAllSkill, 120f);
                        monsts.Add(m);
                        ForgePassives.Add(m, answer);
                    }
                    KeepAll();
                    c.Assert(monsts.Count == MONSTERS, $"{monsts.Count} monsters around the player");
                    p.AddState(UnitStateType.NotMove, 60f);
                    // the sections of Dao of Creation: its own (no mod prefix) and its event handlers (DOC_...); the other mods' handlers
                    // ("<CacheId>.On...") and ModLib's dispatch ("game:...") apart
                    ProfileHelper.Mine = n => n.StartsWith("DOC_") || (!n.Contains(".") && !n.StartsWith("game:"));
                    ProfileHelper.Start();
                    t0 = Time.time;
                }, 0)
                .Wait("baseline", c => { KeepAll(); return Time.time - t0 >= BASE_SEC; }, 30000, 100)
                .Step("baseline report", c =>
                {
                    baseFrame = ProfileHelper.FrameAvgMs;
                    baseMod = ProfileHelper.MineAvgMs;
                    c.Info($"[baseline, {monsts.Count} monsters standing] {ProfileHelper.Report()}");
                    ProfileHelper.Start();
                    casts0 = ForgeBattle.CastCount;
                    fires0 = ForgePassives.Fires.Values.Sum();
                    ticks0 = ForgeStatuses.Ticks;
                    deferred0 = ForgeBattle.Deferred;
                    reads0 = ForgeBattle.UnitReads;
                    scans0 = ForgeZones.Scans;
                    t0 = Time.time;
                    nextCast = 0f;
                }, 0)
                .Wait("load", c =>
                {
                    KeepAll();
                    var p = ModBattleEvent.PlayerUnit;
                    if (p != null && Time.time >= nextCast)
                    {
                        nextCast = Time.time + CAST_EVERY;
                        var b = books[castIdx++ % books.Count];
                        ForgeBattle.ResetCooldowns();
                        var foe = monsts.FirstOrDefault(x => x != null && !x.isDie);
                        var dir = foe != null ? (Vector2)foe.transform.position - (Vector2)p.transform.position : Vector2.right;
                        ForgeBattle.Cast(p, b, p.transform.position, dir);
                    }
                    return Time.time - t0 >= LOAD_SEC;
                }, 60000, 50)
                .Step("load report", c =>
                {
                    ProfileHelper.Stop();
                    c.Info($"[load] casts of the player {ForgeBattle.CastCount - casts0}, heart arts fired {ForgePassives.Fires.Values.Sum() - fires0}, status ticks {ForgeStatuses.Ticks - ticks0}; most at once: statuses {mostStatuses}, zones {mostZones}, casts playing {mostSims}");
                    c.Info($"[load] {ProfileHelper.Report()}");
                    var others = ProfileHelper.Sections.Where(x => !x.Value.Game && !ProfileHelper.Mine(x.Key)).OrderByDescending(x => x.Value.SelfMs).Take(6)
                        .Select(x => $"{x.Key} {x.Value.SelfMs / System.Math.Max(1, x.Value.Calls):0.00} ms x {x.Value.Calls}");
                    c.Info($"[load] other mods and ModLib (own time a call): {string.Join(", ", others)}");
                    c.Info($"SUMMARY frame avg {baseFrame:0.0} -> {ProfileHelper.FrameAvgMs:0.0} ms (p95 {ProfileHelper.FrameP95Ms:0.0}); Dao of Creation a frame avg {baseMod:0.00} -> {ProfileHelper.MineAvgMs:0.00} ms, p95 {ProfileHelper.MineP95Ms:0.00}, max {ProfileHelper.MineMaxMs:0.00}; every mod {ProfileHelper.ModAvgMs:0.00} ms; the game's own work for the forged hits {ProfileHelper.GameAvgMs:0.00} ms; dramas closed {dramas}");
                    c.Info($"[load] hits sent to a later frame {ForgeBattle.Deferred - deferred0}, most game hits in a frame {ForgeBattle.MostHitsInFrame} (at most {ForgeFormula.Cfg.MaxHitsPerFrame}), waiting now {ForgeBattle.Pending}; unit list read {ForgeBattle.UnitReads - reads0} times in {ProfileHelper.Frames} frames; enemies seen by the zones' looks {ForgeZones.Scans - scans0}");
                    c.Assert(ProfileHelper.Frames > 0, "frames measured");

                    c.Assert(ForgeStatuses.Ticks - ticks0 > 100, $"the status ticks not starved ({ForgeStatuses.Ticks - ticks0})");
                    c.Assert(ForgeBattle.UnitReads - reads0 <= ProfileHelper.Frames + 5, "the unit list read once a frame at most");
                    c.Assert(ProfileHelper.MineAvgMs < MAX_AVG_MS, $"Dao of Creation takes {ProfileHelper.MineAvgMs:0.00} ms a frame on average (< {MAX_AVG_MS})");
                    c.Assert(ProfileHelper.MineP95Ms < MAX_P95_MS, $"Dao of Creation takes {ProfileHelper.MineP95Ms:0.00} ms in 95 % of the frames (< {MAX_P95_MS})");
                    c.Snap("load");
                }, 1000)
                .Wait("caught up", c => { KeepAll(); return ForgeBattle.Pending <= ForgeFormula.Cfg.MaxHitsPerFrame; }, 3000, 100)
                .Step("caught up check", c => c.Assert(ForgeBattle.Pending <= ForgeFormula.Cfg.MaxHitsPerFrame, $"the hits waiting made within 3 s after the casts ({ForgeBattle.Pending} waiting)"), 100)
                .Step("win", c =>
                {
                    ForgeStatuses.HeartsIgnoreGameStates = false;
                    foreach (var m in monsts) try { if (m != null && !m.isDie) m.Die(false, new MartialTool.HitData(m, null, 0, 0, 0)); } catch { }
                    if (InBattle) EndBattle(true);
                }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("restore", c =>
                {
                    ProfileHelper.Stop();
                    ProfileHelper.Mine = null;
                    ForgeStatuses.HeartsIgnoreGameStates = false;
                    c.Assert(OnMap, "player back on the world map");
                }, 1000);
        }
    }
}
