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
using Vector2 = UnityEngine.Vector2;
using Time = UnityEngine.Time;
using static MOD_rLvJjS.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static MOD_rLvJjS.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-11 (tool: a probe of the combos of Dao Insight, docs/DaoOfCreation/05-Backlog.md "Measured and decided"). In a duel with the
    /// weakest NPC: (1) a heart art on low HP with a 10 % chance: drawn once a cooldown, not every frame; (2) a use of a
    /// forged attack told twice to the heart arts? - the game's event (with the martial art it names) and ForgeBattle.Cast,
    /// how far apart (ForgePassives.UseLog); (3) a control state of the game put again while it lasts (AddState twice;
    /// DelState + AddState), timed frame by frame (AutoTestEvent.EveryFrame); (4) stacking statuses on a monster that
    /// stands still (no AI move change): chill stacked 6 times, a plain chill 6 times, ModLib's timed value, sampled until
    /// they end, burn stacked against a plain burn; (5) the monsters of one caster (SummonMaxAlive) and their MP.
    /// Reported as INFO lines (SUMMARY at the end), with a few checks.
    /// </summary>
    public class TB11_CombosProbe : IScenarioDefinition
    {
        public string Id => "TB-11";

        public Scenario Create()
        {
            WorldUnitBase npc = null;
            ForgedBook spellBook = null, npcBook = null, summonBook = null, lowBook = null, everyBook = null;
            UnitCtrlBase dummy = null;
            string spellId = null, lowId = null, everyId = null, oldRight = null, oldAbility = null, oldAbility2 = null, oldNpcLeft = null, npcArtId = null;
            float t0 = 0f, nextSample = 0f;
            int ticks0 = 0, hits0 = 0, foeDef = 0, everyFires0 = 0, seen0 = 0, skipped0 = 0, dismissed0 = 0, missed0 = 0, lowFires0 = 0, mp0 = 0, firesAtStart = 0;
            long tickDmg0 = 0;
            var lines = new List<string>();
            var samples = new List<string>();
            // control timing: when the state was last seen on, the frames it was on
            float lastOn = -1f;
            var phase = 0;

            UnitCtrlBase Foe() => BattleUnitOf(npc);

            void Note(AutoTestContext c, string line) { lines.Add(line); c.Info(line); }

            ForgeStage StatusStage(ForgeStatusEnum s, bool stack) => new ForgeStage
            {
                EffectPath = TestEffect("explosion")?.Path, Pattern = ForgePatternEnum.Strike, Status = s, StatusChance = 100,
                StatusSec = 3f, StatusStack = stack,
            };

            // the control test, frame by frame: AddState 2 s at 0, again 3 s at 0.5 (B: DelState first), the end seen
            Action ControlFrame(int mode) => () =>
            {
                var foe = Foe();
                if (!InBattle || foe == null) return;
                var t = Time.time - t0;
                if (phase == 0) { foe.DelState(UnitStateType.NotMove); foe.AddState(UnitStateType.NotMove, 2f); phase = 1; }
                else if (phase == 1 && t >= 0.5f) { if (mode == 1) foe.DelState(UnitStateType.NotMove); foe.AddState(UnitStateType.NotMove, mode == 2 ? 0.3f : 3f); phase = 2; }
                if (foe.IsState(UnitStateType.NotMove)) lastOn = t;
            };

            // a value sampled every 0.5 s while statuses end
            Action SampleFrame(Func<string> read) => () =>
            {
                if (!InBattle || Time.time < nextSample) return;
                nextSample = Time.time + 0.5f;
                samples.Add($"{Time.time - t0:0.0}s {read()}");
            };

            return new Scenario { Id = "TB-11", Feature = "CombosProbe", Title = "Probe of the combos: uses told twice, control put again, stacking, summons, low HP chance", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("prepare", c =>
                {
                    npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC to fight")) return;
                    spellBook = Forge(c, ForgeFormula.SKILL_RIGHT, TestEffect("projectile"), ForgePatternEnum.Projectile, s => { s.Count = 1; s.Range = 12; s.Speed = 14; });
                    var ls = spellBook == null ? null : Learn(c, spellBook);
                    if (ls != null) { spellId = ls.data.soleID; oldRight = Player.data.unitData.skillRight; Il2CppWriteHelper.SetField(Player.data.unitData, "skillRight", spellId); }
                    lowBook = Forge(c, ForgeFormula.ABILITY, TestEffect("explosion"), ForgePatternEnum.Strike, null, null, ForgeTriggerEnum.LowHp, 10, 2f, 30);
                    var ll = lowBook == null ? null : Learn(c, lowBook);
                    var slots = Player.data.unitData.abilitys;
                    if (ll != null && slots != null && slots.Length > 0) { lowId = ll.data.soleID; oldAbility = slots[0]; Il2CppWriteHelper.SetItem(slots, 0, lowId); }
                    // a heart art every 3 hits of the player, a field of many hits (before: its own hits fired it again)
                    everyBook = Forge(c, ForgeFormula.ABILITY, TestEffect("explosion"), ForgePatternEnum.Field, s => { s.Radius = 5f; s.LifeMs = 2000; s.IntervalMs = 400; }, null, ForgeTriggerEnum.EveryHits, 100, 1f, 3);
                    var le = everyBook == null ? null : Learn(c, everyBook);
                    if (le != null && slots != null && slots.Length > 1) { everyId = le.data.soleID; oldAbility2 = slots[1]; Il2CppWriteHelper.SetItem(slots, 1, everyId); }
                    summonBook = Forge(c, ForgeFormula.ULTIMATE, TestEffect("summon"), ForgePatternEnum.Summon, s => { s.Count = 3; s.LifeMs = 30000; s.SummonId = 1304; s.DelayMs = 0; });
                    npcBook = Forge(c, ForgeFormula.SKILL_LEFT, TestEffect("explosion"), ForgePatternEnum.Strike, s => { s.Hits = 1; s.Radius = 3f; },
                        null, ForgeTriggerEnum.BattleStart, 100, 5f, 0, null, npc);
                    var prop = npcBook == null ? null : npc.GetUnitProps().FirstOrDefault(x => x.soleID == npcBook.SoleId);
                    var learnt = prop == null ? null : npc.data.unitData.StudyActionMartialProp(prop);
                    if (learnt != null) { npcArtId = learnt.data.soleID; oldNpcLeft = npc.data.unitData.skillLeft; Il2CppWriteHelper.SetField(npc.data.unitData, "skillLeft", npcArtId); }
                    c.Info($"opponent {npc.GetName()}; player spell {spellId}, heart art (low HP 30 %, 10 %, cd 2 s) {lowId}, summons {summonBook?.SoleId}, NPC forged attack {npcArtId} (left slot; right: {npc.data.unitData.skillRight})");
                }, 500)
                .Step("start duel", c => { if (npc != null) StartRealDuel(npc); })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return npc == null || InBattle; }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || StartBattle(); }, 60000, 1000)
                .Step("heart arts started", c =>
                {
                    if (InBattle) BattleHelper.KeepAlive(Foe());
                    ProtectPlayer();
                    ForgePassives.Fires.TryGetValue(ForgeTriggerEnum.LowHp, out firesAtStart);
                    c.Info($"heart arts in the battle: {ForgePassives.Count}");
                }, 2500)

                // (1) low HP heart art, 10 % chance, cooldown 2 s: 8 s below 30 % HP, first thing of the battle
                .Step("low HP: start", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null) return;
                    if (!p.IsState(UnitStateType.NotDie)) p.AddState(UnitStateType.NotDie, float.MaxValue);
                    missed0 = ForgePassives.Missed;
                    ForgePassives.Fires.TryGetValue(ForgeTriggerEnum.LowHp, out lowFires0);
                    c.Info($"low HP fires before the test: {lowFires0 - firesAtStart} since the battle started");
                    p.data.hp = Math.Max(1, p.data.maxHP.value / 4);
                    t0 = Time.time;
                }, 0)
                .Wait("low HP: 8 s", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null) return true;
                    if (p.data.hp * 100L >= p.data.maxHP.value * 30L) p.data.hp = Math.Max(1, p.data.maxHP.value / 4);
                    BattleHelper.KeepAlive(Foe());
                    return Time.time - t0 >= 8f;
                }, 30000, 100)
                .Step("low HP: report", c =>
                {
                    ForgePassives.Fires.TryGetValue(ForgeTriggerEnum.LowHp, out var fires);
                    Note(c, $"[low HP] {Time.time - t0:0.0} s below 30 % HP, chance 10 %, cooldown 2 s: chances missed {ForgePassives.Missed - missed0}, fired {fires - lowFires0} (fires once a battle; before the fix: drawn every frame, fired at once)");
                    if (lowId != null) c.Assert(ForgePassives.Missed - missed0 + (fires - lowFires0) <= 6, "drawn about once a cooldown, not every frame");
                    ProtectPlayer();
                }, 0)

                // (1b) a heart art every 3 hits: 3 hits of the player's spell fire it once; its own field hits do not
                .Step("every hits: 3 casts", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    var foe = Foe();
                    if (!InBattle || p == null || foe == null || spellBook == null) return;
                    ProtectPlayer();
                    ForgePassives.Fires.TryGetValue(ForgeTriggerEnum.EveryHits, out everyFires0);
                    seen0 = ForgePassives.ForgedHitsSeen;
                    skipped0 = ForgePassives.HeartHitsSkipped;
                    hits0 = ForgeBattle.HitCount;
                    foe.AddState(UnitStateType.NotMove, 8f);
                    // the duel opponent's defense takes all of a test hit: none while measured (its hits must count)
                    foeDef = foe.data.defense.baseValue;
                    foe.data.defense.baseValue = 0;
                    foe.MoveUnit((Vector2)p.transform.position + new Vector2(3f, 0f));
                    var book = SkillForgeEvent.GetBook(spellId);
                    var each = new List<string>();
                    for (var i = 0; i < 3; i++)
                    {
                        p.data.mp = p.data.maxMP.value;
                        var hp = foe.data.hp;
                        var seen = ForgePassives.ForgedHitsSeen;
                        ForgeBattle.Hit(p, foe, book.Stages[0], ForgeFormula.Budget(book.Grade, book.MartialType, book.Level, book.Fused, book.Boosts), book);
                        each.Add($"hp -{hp - foe.data.hp}, events {ForgePassives.ForgedHitsSeen - seen}");
                    }
                    c.Info($"[every hits] the player's 3 hits: {string.Join("; ", each)}");
                    t0 = Time.time;
                }, 0)
                .Wait("every hits: 6 s", c => { ProtectPlayer(); BattleHelper.KeepAlive(Foe()); return Time.time - t0 >= 6f; }, 20000, 100)
                .Step("every hits: report", c =>
                {
                    ForgePassives.Fires.TryGetValue(ForgeTriggerEnum.EveryHits, out var fires);
                    Note(c, $"[every hits] 3 forged hits of the player, heart art every 3 hits (a field of ~5 hits, chance 100 %, cooldown 1 s), 6 s: fired {fires - everyFires0}; forged hits seen by the heart arts {ForgePassives.ForgedHitsSeen - seen0}, hits of heart arts that fired none {ForgePassives.HeartHitsSkipped - skipped0}; forged hits made {ForgeBattle.HitCount - hits0}, last heart art fired {ForgePassives.LastFired} (every hits {everyId})");
                    Foe()?.DelState(UnitStateType.NotMove);
                    if (Foe() != null) Foe().data.defense.baseValue = foeDef;
                    // a test hit on the duel opponent takes nothing and raises no hit event (TB-07): the loop cannot be built here, only reported
                    c.Assert(ForgePassives.ForgedHitsSeen > seen0, "the hit event comes while the forged hit is made (its source is known)");
                }, 0)

                // (2) uses of a forged attack told to the heart arts: the NPC's AI for 15 s, then 3 casts of the player
                .Step("uses: start", c => { ForgePassives.UseLog = new List<ForgePassives.UseSeen>(); t0 = Time.time; }, 0)
                .Wait("uses: the NPC fights", c =>
                {
                    if (!InBattle) return true;
                    ProtectPlayer();
                    var foe = Foe();
                    BattleHelper.KeepAlive(foe);
                    var p = ModBattleEvent.PlayerUnit;
                    if (foe != null && p != null && ((Vector2)(foe.transform.position - p.transform.position)).magnitude > 5f)
                        foe.MoveUnit((Vector2)p.transform.position + new Vector2(3f, 0f));
                    return Time.time - t0 >= 15f;
                }, 60000, 200)
                .Step("uses: report", c =>
                {
                    var log = ForgePassives.UseLog ?? new List<ForgePassives.UseSeen>();
                    ForgePassives.UseLog = null;
                    var foe = Foe();
                    if (foe == null) return;
                    var mine = log.Where(x => x.Unit == foe.Pointer).ToList();
                    var casts = mine.Where(x => x.FromCast).ToList();
                    var events = mine.Where(x => !x.FromCast).ToList();
                    var forgedEvents = events.Where(x => x.SoleId != null && SkillForgeEvent.GetBook(x.SoleId) != null).ToList();
                    var gaps = new List<string>();
                    var paired = 0;
                    foreach (var e in forgedEvents)
                    {
                        var k = casts.OrderBy(x => Math.Abs(x.At - e.At)).FirstOrDefault();
                        if (k == null || Math.Abs(k.At - e.At) > 0.5f) continue;
                        paired++;
                        if (gaps.Count < 8) gaps.Add($"{(e.At - k.At) * 1000f:0} ms / {e.Frame - k.Frame} fr");
                    }
                    Note(c, $"[uses] NPC in 15 s: forged casts (ForgeBattle.Cast) {casts.Count}; game events (UseSkill) {events.Count}, of them naming a forged art {forgedEvents.Count}, other arts {events.Count - forgedEvents.Count}; forged events with a cast within 0.5 s {paired} (event - cast: {string.Join(", ", gaps)}); dedupe window {ForgePassives.USE_WINDOW * 1000f:0} ms");
                    c.Assert(log.Count > 0, "uses noted");
                }, 0)

                // (3) a control state put again while it lasts, frame by frame
                .Step("control A", c => { phase = 0; lastOn = -1f; t0 = Time.time; AutoTestEvent.EveryFrame = ControlFrame(0); }, 0)
                .Wait("control A: 5 s", c => { BattleHelper.KeepAlive(Foe()); return Time.time - t0 >= 5f; }, 20000, 100)
                .Step("control A report", c =>
                {
                    AutoTestEvent.EveryFrame = null;
                    Note(c, $"[control A] AddState(NotMove, 2 s) at 0 s, AddState(NotMove, 3 s) at 0.5 s: NotMove last seen at {lastOn:0.00} s (2.0: the first end takes it off; 3.5: the second one counts)");
                    Foe()?.DelState(UnitStateType.NotMove);
                }, 500)
                .Step("control B", c => { phase = 0; lastOn = -1f; t0 = Time.time; AutoTestEvent.EveryFrame = ControlFrame(1); }, 0)
                .Wait("control B: 5 s", c => { BattleHelper.KeepAlive(Foe()); return Time.time - t0 >= 5f; }, 20000, 100)
                .Step("control B report", c =>
                {
                    AutoTestEvent.EveryFrame = null;
                    Note(c, $"[control B] AddState(NotMove, 2 s) at 0 s, DelState + AddState(NotMove, 3 s) at 0.5 s: NotMove last seen at {lastOn:0.00} s (3.5 expected)");
                    Foe()?.DelState(UnitStateType.NotMove);
                }, 500)

                .Step("control C", c => { phase = 0; lastOn = -1f; t0 = Time.time; AutoTestEvent.EveryFrame = ControlFrame(2); }, 0)
                .Wait("control C: 5 s", c => { BattleHelper.KeepAlive(Foe()); return Time.time - t0 >= 5f; }, 20000, 100)
                .Step("control C report", c =>
                {
                    AutoTestEvent.EveryFrame = null;
                    Note(c, $"[control C] AddState(NotMove, 2 s) at 0 s, AddState(NotMove, 0.3 s) at 0.5 s (a short one on a long one: flaw Rooted on a frozen unit): NotMove last seen at {lastOn:0.00} s (2.0: kept; 0.8: cut short)");
                    Foe()?.DelState(UnitStateType.NotMove);
                }, 500)

                // (4) stacking on a monster that stands still (its values move only by our statuses)
                .Step("dummy", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null) return;
                    var id = SummonCatalogHelper.All.First(x => !x.StandsStill).Id;
                    dummy = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(id, (Vector2)p.transform.position + new Vector2(-3f, -3f), UnitType.PlayerNPC, 10);
                    if (dummy != null) { BattleHelper.KeepAlive(dummy); dummy.AddState(UnitStateType.NotMove, 120f); }
                    c.Assert(dummy != null, "a monster to measure on (bound: NotMove does not change its move speed value)");
                    if (dummy != null) c.Info($"monster {id}: move speed {dummy.data.moveSpeed.value}, attack {dummy.data.attack.value}");
                }, 500)
                .Step("sizes", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null) return;
                    string Size(string name, UnitCtrlBase u)
                    {
                        if (u == null) return $"{name}: -";
                        string sz = "?", body = "?";
                        try { var v = u.size; sz = $"({v.x:0.00}, {v.y:0.00}, {v.z:0.00})"; } catch (Exception ex) { sz = ex.GetType().Name; }
                        try { body = u.body == null ? "null" : $"scale {u.body.localScale.x:0.00}, lossy {u.body.lossyScale.x:0.00}"; } catch (Exception ex) { body = ex.GetType().Name; }
                        return $"{name}: modelSize {u.data?.modelSize?.value}, size {sz}, body {body}, scale {u.transform.localScale.x:0.00}, boss {CUnitHelper.IsBoss(u)}, immune {CUnitHelper.IsControlImmune(u)}";
                    }
                    var parts = new List<string> { Size("player", p), Size("NPC", Foe()), Size("monster " + SummonCatalogHelper.All.First(x => !x.StandsStill).Id, dummy) };
                    // the largest monsters of the list (by HP rank), called for a moment
                    foreach (var m in SummonCatalogHelper.All.OrderByDescending(x => x.Hp).Take(4))
                    {
                        UnitCtrlBase u = null;
                        try { u = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(m.Id, (Vector2)p.transform.position + new Vector2(0f, 5f), UnitType.PlayerNPC, 10); } catch { }
                        parts.Add(Size($"{m.Name} ({m.Id}, {m.Model})", u));
                        try { u?.Die(false, new MartialTool.HitData(u, null, 0, 0, 0)); } catch { }
                    }
                    foreach (var x in parts) Note(c, "[size] " + x);
                }, 500)
                .Step("knockback", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    var foe = Foe();
                    if (!InBattle || p == null || dummy == null || foe == null) return;
                    var st = StatusStage(ForgeStatusEnum.Knockback, false);
                    Vector2 d0 = dummy.transform.position, f0 = foe.transform.position;
                    ForgeStatuses.Apply(p, dummy, st, 100);
                    ForgeStatuses.Apply(p, foe, st, 100);
                    var dd = ((Vector2)dummy.transform.position - d0).magnitude;
                    var fd = ((Vector2)foe.transform.position - f0).magnitude;
                    Note(c, $"[knockback] {ForgeFormula.Cfg.Statuses["Knockback"].Value} pushed: monster bound by NotMove moved {dd:0.0} (body {ForgeBattle.BodySize(dummy):0.00}), NPC moved {fd:0.0} (body {ForgeBattle.BodySize(foe):0.00}); refused so far {ForgeBattle.NotMoved} (boss, protected, body above {ForgeFormula.Cfg.PushMaxBodySize})");
                }, 500)
                .Step("stacking: chill x6", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null || dummy == null) return;
                    var before = dummy.data.moveSpeed.value;
                    var st = StatusStage(ForgeStatusEnum.Chill, true);
                    var each = new List<int>();
                    for (var i = 0; i < 6; i++) { ForgeStatuses.Apply(p, dummy, st, 100); each.Add(dummy.data.moveSpeed.value); }
                    Note(c, $"[stacking] chill stacked (each {ForgeFormula.Cfg.Statuses["Chill"].Value * ForgeFormula.Cfg.StatusStackValue:0}%, at most {ForgeFormula.Cfg.StatusStackMax}): move speed {before} -> after each hit {string.Join(", ", each)}; most stacks {ForgeStatuses.MostStacks}");
                    samples.Clear();
                    t0 = Time.time;
                    nextSample = 0f;
                    var d = dummy;
                    AutoTestEvent.EveryFrame = SampleFrame(() => $"{d.data.moveSpeed.value}");
                    c.Assert(ForgeStatuses.MostStacks >= ForgeFormula.Cfg.StatusStackMax, "StatusStackMax stacks reached");
                }, 0)
                .Wait("stacking: chill ends", c => { BattleHelper.KeepAlive(dummy); return Time.time - t0 >= 5f; }, 20000, 100)
                .Step("stacking: chill report", c =>
                {
                    AutoTestEvent.EveryFrame = null;
                    Note(c, $"[stacking] chill stacked, move speed sampled (status 3 s): {string.Join(" | ", samples)}");
                }, 0)
                .Step("plain chill x6", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null || dummy == null) return;
                    var before = dummy.data.moveSpeed.value;
                    var st = StatusStage(ForgeStatusEnum.Chill, false);
                    var each = new List<int>();
                    for (var i = 0; i < 6; i++) { ForgeStatuses.Apply(p, dummy, st, 100); each.Add(dummy.data.moveSpeed.value); }
                    Note(c, $"[stacking] plain chill x6 ({ForgeFormula.Cfg.Statuses["Chill"].Value:0}% once): move speed {before} -> after each hit {string.Join(", ", each)}");
                    samples.Clear();
                    t0 = Time.time;
                    nextSample = 0f;
                    var d = dummy;
                    AutoTestEvent.EveryFrame = SampleFrame(() => $"{d.data.moveSpeed.value}");
                }, 0)
                .Wait("plain chill ends", c => { BattleHelper.KeepAlive(dummy); return Time.time - t0 >= 5f; }, 20000, 100)
                .Step("plain chill report", c =>
                {
                    AutoTestEvent.EveryFrame = null;
                    Note(c, $"[stacking] plain chill, move speed sampled (status 3 s): {string.Join(" | ", samples)}");
                }, 0)
                .Step("stacking: chill x6 on the NPC", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    var foe = Foe();
                    if (!InBattle || p == null || foe == null) return;
                    var before = foe.data.moveSpeed.value;
                    var st = StatusStage(ForgeStatusEnum.Chill, true);
                    var each = new List<int>();
                    for (var i = 0; i < 6; i++) { ForgeStatuses.Apply(p, foe, st, 100); each.Add(foe.data.moveSpeed.value); }
                    Note(c, $"[stacking] chill stacked on the NPC: move speed {before} -> after each hit {string.Join(", ", each)}");
                    samples.Clear();
                    t0 = Time.time;
                    nextSample = 0f;
                    var f = foe;
                    AutoTestEvent.EveryFrame = SampleFrame(() => $"{f.data.moveSpeed.value}");
                }, 0)
                .Wait("NPC chill ends", c => { BattleHelper.KeepAlive(Foe()); ProtectPlayer(); return Time.time - t0 >= 5f; }, 20000, 100)
                .Step("NPC chill report", c =>
                {
                    AutoTestEvent.EveryFrame = null;
                    Note(c, $"[stacking] chill stacked on the NPC, move speed sampled (status 3 s): {string.Join(" | ", samples)}");
                }, 0)
                .Step("ModLib timed value", c =>
                {
                    if (!InBattle || dummy == null) return;
                    var before = dummy.data.attack.value;
                    var added = ForgeBattle.AddFor(dummy.data.attack, -25, Time.time + 3f);
                    Note(c, $"[timed] ModLib AddPercentUntil -25 % attack for 3 s: {before} -> {dummy.data.attack.value} (added {added})");
                    samples.Clear();
                    t0 = Time.time;
                    nextSample = 0f;
                    var d = dummy;
                    AutoTestEvent.EveryFrame = SampleFrame(() => $"{d.data.attack.value}");
                }, 0)
                .Wait("timed value ends", c => { BattleHelper.KeepAlive(dummy); return Time.time - t0 >= 5f; }, 20000, 100)
                .Step("timed value report", c =>
                {
                    AutoTestEvent.EveryFrame = null;
                    Note(c, $"[timed] attack sampled: {string.Join(" | ", samples)}");
                }, 0)
                .Step("stacking: plain burn", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null || dummy == null) return;
                    ticks0 = ForgeStatuses.Ticks;
                    tickDmg0 = ForgeStatuses.TickDamage;
                    ForgeStatuses.Apply(p, dummy, StatusStage(ForgeStatusEnum.Burn, false), 2000);
                    t0 = Time.time;
                }, 0)
                .Wait("plain burn 3 s", c => { BattleHelper.KeepAlive(dummy); return Time.time - t0 >= 3.2f; }, 20000, 100)
                .Step("stacking: burn x3", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null || dummy == null) return;
                    Note(c, $"[stacking] plain burn (hit 2000): {ForgeStatuses.Ticks - ticks0} ticks, {ForgeStatuses.TickDamage - tickDmg0} damage");
                    ticks0 = ForgeStatuses.Ticks;
                    tickDmg0 = ForgeStatuses.TickDamage;
                    var st = StatusStage(ForgeStatusEnum.Burn, true);
                    for (var i = 0; i < 3; i++) ForgeStatuses.Apply(p, dummy, st, 2000);
                    t0 = Time.time;
                }, 0)
                .Wait("burn x3 3 s", c => { BattleHelper.KeepAlive(dummy); return Time.time - t0 >= 3.2f; }, 20000, 100)
                .Step("stacking: burn report", c =>
                {
                    Note(c, $"[stacking] burn stacked x3 (each {ForgeFormula.Cfg.StatusStackValue * 100f:0}%, hit 2000): {ForgeStatuses.Ticks - ticks0} ticks, {ForgeStatuses.TickDamage - tickDmg0} damage");
                    try { dummy?.DelState(UnitStateType.NotDie); dummy?.Die(false, new MartialTool.HitData(dummy, null, 0, 0, 0)); } catch { }
                    dummy = null;
                }, 500)

                // (5) monsters of one caster
                .Step("summons: 3 casts of 3", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    var foe = Foe();
                    if (!InBattle || p == null || foe == null || summonBook == null) return;
                    ProtectPlayer();
                    dismissed0 = ForgeBattle.SummonsDismissed;
                    var alive0 = ForgeBattle.SummonsAlive;
                    var paid = new List<int>();
                    for (var i = 0; i < 3; i++)
                    {
                        p.data.mp = p.data.maxMP.value;
                        mp0 = p.data.mp;
                        ForgeBattle.Ready(p, summonBook);
                        ForgeBattle.Cast(p, summonBook, p.transform.position, (Vector2)(foe.transform.position - p.transform.position));
                        paid.Add(mp0 - p.data.mp);
                    }
                    Note(c, $"[summons] MP of each cast of 3: {string.Join(", ", paid)} of {p.data.maxMP.value} (expected {ForgeFormula.TotalMpPercent(summonBook.Boosts, summonBook.Stages, summonBook.ExtraMpPercent, summonBook.Flaws)} %); alive before {alive0}");
                }, 2500)
                .Step("summons: report", c =>
                {
                    if (!InBattle || summonBook == null) return;
                    Note(c, $"[summons] 9 called in 3 casts: alive {ForgeBattle.SummonsAlive}, sent away {ForgeBattle.SummonsDismissed - dismissed0} (most alive {ForgeFormula.Cfg.SummonMaxAlive})");
                    c.Assert(ForgeBattle.SummonsAlive <= ForgeFormula.Cfg.SummonMaxAlive, "at most SummonMaxAlive monsters alive");
                    ForgeBattle.StopAll();
                }, 1000)
                .Step("summary", c => { foreach (var l in lines) c.Info("SUMMARY " + l); }, 100)
                .Step("win", c => { AutoTestEvent.EveryFrame = null; if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("restore", c =>
                {
                    AutoTestEvent.EveryFrame = null;
                    ForgePassives.UseLog = null;
                    if (spellId != null) Il2CppWriteHelper.SetField(Player.data.unitData, "skillRight", oldRight ?? "");
                    var slots = Player.data.unitData.abilitys;
                    if (lowId != null && slots != null && slots.Length > 0) Il2CppWriteHelper.SetItem(slots, 0, oldAbility ?? "");
                    if (everyId != null && slots != null && slots.Length > 1) Il2CppWriteHelper.SetItem(slots, 1, oldAbility2 ?? "");
                    if (npc != null && oldNpcLeft != null) Il2CppWriteHelper.SetField(npc.data.unitData, "skillLeft", oldNpcLeft);
                    c.Assert(OnMap, "player back on the world map");
                }, 1000);
        }
    }
}
