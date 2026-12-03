using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using ModLib.Mod;
using System.Collections.Generic;
using System.Linq;
using Vector2 = UnityEngine.Vector2;
using static MOD_rLvJjS.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static MOD_rLvJjS.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-04 (ForgeStatuses / ForgeBattle flaws / technique noting, battle started by code): the player makes a fire
    /// spell that burns (flaws Backlash + Exposed, equipped), a frost spell that freezes, an attack with the flaws
    /// Unstable + Bound; an NPC makes an attack of its own. In a duel: the exposed player's defense is lowered, burn
    /// deals damage every second, freeze stops the NPC, the backlash costs HP, an unstable cast fails, a bound art is
    /// refused below half HP, and the player hit by the NPC's forged attack notes its structure (a draft).
    /// </summary>
    public class TB04_ForgeStatusesFlaws : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TB-04";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            WorldUnitBase npc = null;
            ForgedBook burnBook = null, freezeBook = null, flawBook = null, npcBook = null, trapBook = null, fieldBook = null;
            ForgeSim trapSim = null, fieldSim = null;
            string oldRight = null, burnId = null;
            int exposed = 0, drafts = 0, ticks = 0, fizzled = 0, unpaid = 0;
            long tickDamage = 0, backlash = 0;
            int mpBefore = 0, slowed = 0;
            return new Scenario { Id = "TB-04", Feature = "ForgeStatuses", Title = "Statuses, flaws and noted techniques in a battle", Overlay = false }
                .Step("prepare", c =>
                {
                    var fire = EffectOf("fire");
                    var frost = EffectOf("frost", "water");
                    burnBook = Forge(c, ForgeFormula.SKILL_RIGHT, fire, ForgePatternEnum.Strike, s =>
                    {
                        s.Hits = 1;
                        s.Radius = 3f;
                        s.Status = ForgeStatusEnum.Burn;
                        s.StatusChance = 100;
                        s.StatusSec = 4f;
                    }, null, ForgeTriggerEnum.BattleStart, 100, 5f, 0, new List<ForgeFlawEnum> { ForgeFlawEnum.Backlash, ForgeFlawEnum.Exposed });
                    freezeBook = Forge(c, ForgeFormula.SKILL_RIGHT, frost, ForgePatternEnum.Strike, s =>
                    {
                        s.Hits = 1;
                        s.Radius = 3f;
                        s.Status = ForgeStatusEnum.Freeze;
                        s.StatusChance = 100;
                        s.StatusSec = 2f;
                    }, null, ForgeTriggerEnum.BattleStart, 100, 5f, 0, new List<ForgeFlawEnum> { ForgeFlawEnum.Sluggish, ForgeFlawEnum.ManaBurn });
                    trapBook = Forge(c, ForgeFormula.SKILL_RIGHT, TestEffect("explosion"), ForgePatternEnum.Trap, s => { s.Count = 2; s.Radius = 1.5f; s.LifeMs = 8000; });
                    fieldBook = Forge(c, ForgeFormula.SKILL_RIGHT, TestEffect("explosion"), ForgePatternEnum.Field, s => { s.Radius = 3f; s.LifeMs = 3000; s.IntervalMs = 500; });
                    flawBook = Forge(c, ForgeFormula.SKILL_LEFT, TestEffect("hit"), ForgePatternEnum.Strike, s => s.Hits = 1,
                        null, ForgeTriggerEnum.BattleStart, 100, 5f, 0, new List<ForgeFlawEnum> { ForgeFlawEnum.Unstable, ForgeFlawEnum.Bound });
                    c.Info($"burn {burnBook?.EffectPath} ({string.Join(", ", burnBook?.Flaws ?? new List<ForgeFlawEnum>())}), freeze {freezeBook?.EffectPath}, flaws {string.Join(", ", flawBook?.Flaws ?? new List<ForgeFlawEnum>())}");
                    // the burning spell is equipped (Exposed: lower defense in the battle)
                    var learnt = burnBook == null ? null : Learn(c, burnBook);
                    if (learnt != null)
                    {
                        burnId = learnt.data.soleID;
                        burnBook = SkillForgeEvent.GetBook(burnId);
                        oldRight = Player.data.unitData.skillRight;
                        Il2CppWriteHelper.SetField(Player.data.unitData, "skillRight", burnId);
                    }
                    npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC to fight")) return;
                    // the NPC's own forged attack (its structure may be noted by the player)
                    npcBook = Forge(c, ForgeFormula.SKILL_LEFT, TestEffect("explosion"), ForgePatternEnum.Strike, s => { s.Hits = 1; s.Radius = 3f; },
                        null, ForgeTriggerEnum.BattleStart, 100, 5f, 0, null, npc);
                    exposed = ForgePassives.ExposedUnits;
                    drafts = SkillForgeEvent.Instance.Drafts.Count;
                    SkillForgeEvent.TechniqueChanceOverride = 1f;
                    c.Info($"opponent {npc.GetName()} (insight {SkillForgeEvent.Talent(npc)}), its art {npcBook?.Name}; drafts {drafts}");
                }, 500)
                .Step("start duel", c =>
                {
                    if (npc == null || burnId == null) return;
                    StartRealDuel(npc);
                })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return npc == null || InBattle; }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || StartBattle(); }, 60000, 1000)
                .Step("exposed", c =>
                {
                    if (!InBattle) return;
                    // the opponent is kept alive: a strong forged spell may kill it before the statuses are checked
                    BattleHelper.KeepAlive(BattleUnitOf(npc));
                    c.Info($"units exposed: {ForgePassives.ExposedUnits - exposed}");
                    c.Assert(ForgePassives.ExposedUnits > exposed, "the equipped art with the flaw Exposed lowers the player's defense");
                }, 2500)
                .Step("MP of a cast", c =>
                {
                    // the shot of the game is replaced: is the MP cost of the base martial art still paid? (no power option, no status MP)
                    var p = ModBattleEvent.PlayerUnit?.TryCast<UnitCtrlPlayer>();
                    if (!InBattle || p == null || burnBook == null) return;
                    ForgeBattle.Clear();
                    p.data.mp = p.data.maxMP.value;
                    mpBefore = p.data.mp;
                    var foe = BattleUnitOf(npc);
                    if (foe != null) ForgeBattle.AimOverride = foe.transform.position;
                    p.CreateSkillAttack(MartialType.SkillRight);
                }, 600)
                .Step("MP paid", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null || burnBook == null) return;
                    var m = Player.data.unitData.GetActionMartial(burnId)?.data?.To<DataProps.MartialData>();
                    var conf = m == null ? null : g.conf.battleSkillAttack.GetItem(m.baseID);
                    c.Info($"MP {mpBefore} -> {p.data.mp} (max {p.data.maxMP.value}) after a forged spell; its base {m?.baseID} costs '{conf?.mpCost}' in the config; last attack {ForgeBattle.LastPlayerSoleId}");
                }, 300)
                .Step("burn", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    var foe = BattleUnitOf(npc);
                    if (!InBattle || p == null || foe == null || burnBook == null) return;
                    Near(p, foe);
                    p.data.mp = p.data.maxMP.value;
                    ticks = ForgeStatuses.Ticks;
                    tickDamage = ForgeStatuses.TickDamage;
                    backlash = ForgeBattle.Backlash;
                    ForgeBattle.AimOverride = foe.transform.position;
                    var sim = ForgeBattle.Cast(p, burnBook, p.transform.position, (Vector2)(foe.transform.position - p.transform.position));
                    c.Assert(sim != null, "the burning spell is cast");
                }, 3500)
                .Step("burn result", c =>
                {
                    var foe = BattleUnitOf(npc);
                    if (!InBattle || foe == null || burnBook == null) return;
                    ForgeStatuses.Applied.TryGetValue(ForgeStatusEnum.Burn, out var burns);
                    c.Info($"burns put {burns}, ticks {ForgeStatuses.Ticks - ticks}, tick damage {ForgeStatuses.TickDamage - tickDamage}; backlash {ForgeBattle.Backlash - backlash} HP");
                    c.Assert(burns > 0, "the target burns");
                    c.Assert(ForgeStatuses.Ticks > ticks && ForgeStatuses.TickDamage > tickDamage, "burn deals damage every second");
                    c.Assert(ForgeBattle.Backlash > backlash, "backlash: the caster lost HP");
                }, 300)
                .Step("freeze", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    var foe = BattleUnitOf(npc);
                    if (!InBattle || p == null || foe == null || freezeBook == null) return;
                    ProtectPlayer();
                    Near(p, foe);
                    p.data.mp = p.data.maxMP.value;
                    slowed = ForgeBattle.Slowed;
                    mpBefore = p.data.mp;
                    ForgeBattle.AimOverride = foe.transform.position;
                    ForgeBattle.Cast(p, freezeBook, p.transform.position, (Vector2)(foe.transform.position - p.transform.position));
                }, 700)
                .Step("frozen", c =>
                {
                    var foe = BattleUnitOf(npc);
                    if (!InBattle || foe == null || freezeBook == null) return;
                    var frozen = ForgeStatuses.Has(foe, ForgeStatusEnum.Freeze);
                    var notMove = foe.IsState(UnitStateType.NotMove);
                    c.Info($"freeze on the opponent: {frozen}, cannot move {notMove}, cannot use martial arts {foe.IsState(UnitStateType.NotUserAllSkill)}");
                    c.Assert(frozen, "the target is frozen");
                    c.Assert(notMove, "a frozen target cannot move (state of the game)");
                    // flaws of the freezing spell: sluggish (the caster slower), mana burn (MP of the status + of the flaw)
                    var p = ModBattleEvent.PlayerUnit;
                    var mpPct = ForgeFormula.StatusMpPercent(freezeBook.Stages) + (int)ForgeFormula.FlawValue(ForgeFlawEnum.ManaBurn);
                    c.Info($"sluggish casts {ForgeBattle.Slowed - slowed}; MP {mpBefore} -> {p?.data?.mp} ({mpPct}% of {p?.data?.maxMP?.value})");
                    c.Assert(ForgeBattle.Slowed > slowed, "sluggish: the caster moves slower after the cast");
                    c.Assert(p != null && mpBefore - p.data.mp >= (int)(p.data.maxMP.value * mpPct / 100.0 * 0.6), "mana burn + freeze: their MP is paid (some comes back meanwhile)");
                }, 300)
                .Step("trap and field", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    var foe = BattleUnitOf(npc);
                    if (!InBattle || p == null || foe == null || trapBook == null || fieldBook == null) return;
                    ProtectPlayer();
                    Near(p, foe);
                    p.data.mp = p.data.maxMP.value;
                    ForgeBattle.Clear();
                    // traps laid on the opponent (it stands near), a field on it
                    ForgeBattle.AimOverride = foe.transform.position;
                    trapSim = ForgeBattle.Cast(p, trapBook, p.transform.position, (Vector2)(foe.transform.position - p.transform.position));
                    fieldSim = ForgeBattle.Cast(p, fieldBook, p.transform.position, (Vector2)(foe.transform.position - p.transform.position));
                    c.Assert(trapSim != null && fieldSim != null, "trap and field cast");
                }, 2500)
                .Step("trap and field result", c =>
                {
                    if (!InBattle || trapSim == null || fieldSim == null) return;
                    c.Info($"traps laid {trapSim.TrapsLaid}, burst {trapSim.TrapsBurst}, trap hits {trapSim.HitCount}; field hits {fieldSim.HitCount} (of {fieldBook.Stages[0].FieldTicks})");
                    c.Assert(trapSim.TrapsLaid == 2, "2 traps laid");
                    c.Assert(trapSim.TrapsBurst >= 1 && trapSim.HitCount >= 1, "a trap bursts when the opponent is near");
                    c.Assert(fieldSim.HitCount >= 2, "the field hits again and again");
                    c.AssertBetween(ForgeFormula.Cooldown(trapBook.MartialType, trapBook.Stages), 8f, 99f, "a trap waits: its cooldown is at least its time");
                }, 300)
                .Step("marks and reactions", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    var foe = BattleUnitOf(npc);
                    if (!InBattle || p == null || foe == null) return;
                    BattleHelper.KeepAlive(foe);
                    ForgeStatuses.TakeMarks(p, foe);
                    for (var i = 0; i < 9; i++) ForgeStatuses.AddMark(p, foe);
                    c.AssertEqual(ForgeFormula.Cfg.MarkMax, ForgeStatuses.TakeMarks(p, foe), "at most MarkMax marks on a unit");
                    c.AssertEqual(0, ForgeStatuses.TakeMarks(p, foe), "burst: none left");
                    // frost + paralysis on the opponent: it spreads to an enemy near
                    var m = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(SummonCatalogHelper.All.First(x => !x.StandsStill).Id, (Vector2)foe.transform.position + new Vector2(1f, 1f), foe.data.unitType, 10);
                    if (m != null) BattleHelper.KeepAlive(m);
                    // a unit made this frame: the units read again (ForgeBattle reads them once a frame)
                    ForgeBattle.UnitsChanged();
                    ForgeStatuses.ReactionsDone.TryGetValue("conduct", out var before);
                    ForgeStatuses.Apply(p, foe, new ForgeStage { Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Chill, StatusChance = 100, StatusSec = 3f }, 100);
                    ForgeStatuses.Apply(p, foe, new ForgeStage { Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Paralyze, StatusChance = 100, StatusSec = 1f }, 100);
                    ForgeStatuses.ReactionsDone.TryGetValue("conduct", out var after);
                    c.Assert(after == before + 1, "frost + paralysis: conduct");
                    if (m != null && p.IsEnemy(m)) c.Assert(ForgeStatuses.Has(m, ForgeStatusEnum.Paralyze), "the paralysis spread to an enemy near");
                    m?.Die(false, new MartialTool.HitData(m, null, 0, 0, 0));
                }, 800)
                .Step("control of a boss", c =>
                {
                    // a monster taken as a boss: its control lasts less; protected by the game (Stoic): slowed instead
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null) return;
                    var m = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(SummonCatalogHelper.All.First(x => !x.StandsStill).Id, (Vector2)p.transform.position + new Vector2(4f, 2f), UnitType.Monst, 10);
                    var d = m?.data?.TryCast<UnitDataMonst>();
                    if (!c.Assert(d != null, "a monster")) return;
                    d.monstType = MonstType.BOSS;
                    BattleHelper.KeepAlive(m);
                    var stage = new ForgeStage { Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Stun, StatusChance = 100, StatusSec = 2f };
                    var controlled = ForgeStatuses.BossControlled;
                    var bossSlowed = ForgeStatuses.BossSlowed;
                    ForgeStatuses.Apply(p, m, stage, 100);
                    c.Assert(ForgeStatuses.BossControlled > controlled && m.IsState(UnitStateType.LoseControl), $"a boss is stunned, for a shorter time (x{ForgeFormula.Cfg.BossControlFactor})");
                    var speed = d.moveSpeed.value;
                    m.AddState(UnitStateType.Stoic, 5f);
                    ForgeStatuses.Apply(p, m, stage, 100);
                    c.Assert(ForgeStatuses.BossSlowed > bossSlowed && d.moveSpeed.value <= speed, $"a protected boss is slowed instead ({speed} -> {d.moveSpeed.value})");
                    // its death by the player leaves a manual (chance 100 % for the test)
                    SkillForgeEvent.ManualChanceOverride = 1f;
                    var dropped = SkillForgeEvent.ManualsDropped;
                    var bag = SkillForgeEvent.ManualsInBag().Count;
                    m.DelState(UnitStateType.NotDie);
                    m.DelState(UnitStateType.Stoic);
                    PlayerKill(m);
                    if (!m.isDie) m.Die(false, new MartialTool.HitData(p, null, 0, 0, 0));
                    SkillForgeEvent.ManualChanceOverride = null;
                    c.Info($"boss dead {m.isDie}, manual {SkillForgeEvent.LastManual}");
                    c.Assert(SkillForgeEvent.ManualsDropped > dropped && SkillForgeEvent.ManualsInBag().Count == bag + 1, "a boss killed by the player leaves a manual");
                }, 800)
                .Step("unstable and bound", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null || flawBook == null) return;
                    fizzled = ForgeBattle.Fizzled;
                    unpaid = ForgeBattle.Unpaid;
                    p.data.hp = p.data.maxHP.value;
                    ForgeBattle.FizzleOverride = true;
                    c.Assert(ForgeBattle.Cast(p, flawBook, p.transform.position, UnityEngine.Vector2.right) == null && ForgeBattle.Fizzled > fizzled, "unstable: the cast failed");
                    ForgeBattle.FizzleOverride = null;
                    ForgeBattle.Clear();
                    p.data.hp = p.data.maxHP.value / 4;
                    c.Assert(ForgeBattle.Cast(p, flawBook, p.transform.position, UnityEngine.Vector2.right) == null && ForgeBattle.Unpaid > unpaid, "bound: refused below half HP");
                    p.data.hp = p.data.maxHP.value;
                }, 500)
                .Step("NPC technique", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    var foe = BattleUnitOf(npc);
                    if (!InBattle || p == null || foe == null || npcBook == null) return;
                    ProtectPlayer();
                    Near(p, foe);
                    foe.data.mp = foe.data.maxMP.value;
                    ForgeBattle.Cast(foe, npcBook, foe.transform.position, (Vector2)(p.transform.position - foe.transform.position));
                }, 2500)
                .Step("technique noted", c =>
                {
                    if (InBattle && npcBook != null) c.Assert(ForgeBattle.NpcAimed > 0, $"the casts of an NPC are aimed at its nearest enemy ({ForgeBattle.NpcAimed})");
                    if (!InBattle || npcBook == null) return;
                    var ev = SkillForgeEvent.Instance;
                    var d = ev.Drafts.LastOrDefault();
                    c.Info($"drafts {drafts} -> {ev.Drafts.Count}; last noted {SkillForgeEvent.LastTechnique} (from {d?.Source})");
                    c.Assert(ev.Drafts.Count > drafts && d != null && d.FromNpc, "the structure of the NPC's art is noted as a draft");
                    c.AssertEqual(npcBook.Stages[0].Pattern, d?.Stage?.Pattern, "its pattern noted");
                }, 300)
                .Step("win", c => { ForgeBattle.AimOverride = null; if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("restore", c =>
                {
                    SkillForgeEvent.TechniqueChanceOverride = null;
                    ForgeBattle.FizzleOverride = null;
                    ForgeBattle.AimOverride = null;
                    if (burnId != null) Il2CppWriteHelper.SetField(Player.data.unitData, "skillRight", oldRight ?? "");
                    SkillForgeEvent.Instance.Drafts.RemoveAll(x => x.FromNpc);
                    c.Assert(ForgeStatuses.Count == 0, "no status left after the battle");
                    c.Assert(OnMap, "player back on the world map");
                }, 1000);
        }

        /// <summary>The opponent kept alive (its HP not refilled) and placed 2.5 in front of the player.</summary>
        private static void Near(UnitCtrlBase p, UnitCtrlBase foe)
        {
            if (foe == null || foe.isDie || p == null) return;
            BattleHelper.KeepAlive(foe);
            foe.MoveUnit((UnityEngine.Vector2)p.transform.position + new UnityEngine.Vector2(2.5f, 0f));
        }
    }
}
