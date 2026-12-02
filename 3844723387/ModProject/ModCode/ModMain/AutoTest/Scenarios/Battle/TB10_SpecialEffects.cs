using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using Vector2 = UnityEngine.Vector2;
using static MOD_rLvJjS.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static MOD_rLvJjS.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-10 (ForgeZones / ForgeSim / ForgeStatuses: the special effects, battle started by code): the player (its insight
    /// raised for the test: the special effects are dear) makes a spell of each special zone with an effect that suits it,
    /// a projectile locked on its target (and the same one homing only in front), clones (moving, bound). An effect that does
    /// not suit its special is refused. In a duel: slowed time (the opponent slowed, its cooldown rate lower, MP paid),
    /// binding (bound), gravity (pulled back in), gale (pushed out), the lock (turns back to hit; the plain homing does not),
    /// the root status, clones (made on the player's side, weaker, gone after their time or when their upkeep cannot be paid),
    /// a zone refused without MP, and a battle won with a clone alive (the player is fine on the map).
    /// </summary>
    public class TB10_SpecialEffects : IScenarioDefinition
    {
        public string Id => "TB-10";

        public Scenario Create()
        {
            WorldUnitBase npc = null;
            ForgedBook time = null, bind = null, gravity = null, gale = null, lockOn = null, front = null, clone = null, cloneStay = null;
            ForgeSim sim = null;
            int talentBase = 0, made = 0, bound = 0, ended = 0, unpaid = 0, clones = 0;
            long mpPaid = 0;
            float cdBefore = 0f, cx = 0f, cy = 0f;
            UnitCtrlBase theClone = null;
            IntPtr playerPtr = IntPtr.Zero;
            int broken = 0;
            float bindValue = 0f;

            UnitCtrlBase Foe() => BattleUnitOf(npc);

            // a spell of a special zone with an effect that suits it
            ForgedBook ZoneBook(AutoTestContext c, ForgeFieldEnum f)
            {
                var name = ForgeForms.OfField(f);
                var e = EffectCatalogHelper.All.FirstOrDefault(x => x.Kind == "Skill" && EffectCatalogHelper.IsForgeable(x) && ForgeFormula.SpecialFits(x, name));
                if (!c.Assert(e != null, $"an effect that suits {name}")) return null;
                return Forge(c, ForgeFormula.SKILL_RIGHT, e, ForgePatternEnum.Field, s => { s.Field = f; s.Radius = 3f; s.Scale = 1f; s.LifeMs = f == ForgeFieldEnum.TimeSlow ? 4000 : 8000; s.IntervalMs = 1000; });
            }

            ForgeSim CastAt(UnitCtrlBase p, ForgedBook book, Vector2 aim)
            {
                p.data.mp = p.data.maxMP.value;
                ForgeBattle.Ready(p, book);
                ForgeBattle.AimOverride = aim;
                return ForgeBattle.Cast(p, book, p.transform.position, aim - (Vector2)p.transform.position);
            }

            // 6 ahead: the aim of a cast is the enemy nearest the point 6 ahead (ForgeBattle.AimTarget): the opponent, not its pet
            void Near(UnitCtrlBase p, UnitCtrlBase foe)
            {
                if (foe == null || foe.isDie || p == null) return;
                BattleHelper.KeepAlive(foe);
                // the monsters of the place would take the shots (a shot away from the opponent must hit nothing)
                ClearWildMonsters();
                foe.MoveUnit((Vector2)p.transform.position + new Vector2(6f, 0f));
            }

            return new Scenario { Id = "TB-10", Feature = "ForgeZones", Title = "Special effects in a battle: zones, lock-on, root, clones", Overlay = false }
                .Step("prepare", c =>
                {
                    // the special effects need much insight: raised for the test
                    var talent = Player.GetDynProperty(UnitDynPropertyEnum.Talent);
                    talentBase = talent.baseValue;
                    talent.baseValue = Math.Max(talentBase, 600);
                    // bound longer for the test: a step of the runner takes about a second (screenshots)
                    bindValue = ForgeFormula.Cfg.Specials["FieldBind"].Value;
                    ForgeFormula.Cfg.Specials["FieldBind"].Value = 5f;
                    time = ZoneBook(c, ForgeFieldEnum.TimeSlow);
                    bind = ZoneBook(c, ForgeFieldEnum.Bind);
                    gravity = ZoneBook(c, ForgeFieldEnum.Gravity);
                    gale = ZoneBook(c, ForgeFieldEnum.Gale);
                    var shot = EffectCatalogHelper.All.FirstOrDefault(x => x.Kind == "Skill" && EffectCatalogHelper.IsForgeable(x) && ForgeFormula.SpecialFits(x, "Seek") && x.Usage.Contains("projectile") && x.Size == "small");
                    if (c.Assert(shot != null, "a projectile effect that suits Soul Chase"))
                    {
                        lockOn = Forge(c, ForgeFormula.SKILL_LEFT, shot, ForgePatternEnum.Projectile, s => { s.Count = 1; s.Speed = 8f; s.Range = 16f; s.HomingDeg = 180f; s.Seek = ForgeSeekEnum.LockNearest; });
                        front = Forge(c, ForgeFormula.SKILL_LEFT, shot, ForgePatternEnum.Projectile, s => { s.Count = 1; s.Speed = 8f; s.Range = 16f; s.HomingDeg = 180f; s.Seek = ForgeSeekEnum.Front; });
                    }
                    var double_ = EffectCatalogHelper.All.FirstOrDefault(x => x.Kind == "Skill" && EffectCatalogHelper.IsForgeable(x) && ForgeFormula.SpecialFits(x, "Clone"));
                    if (c.Assert(double_ != null, "an effect that suits a clone"))
                    {
                        clone = Forge(c, ForgeFormula.SKILL_RIGHT, double_, ForgePatternEnum.Clone, s => { s.LifeMs = 5000; s.SummonStay = false; });
                        cloneStay = Forge(c, ForgeFormula.SKILL_RIGHT, double_, ForgePatternEnum.Clone, s => { s.LifeMs = 8000; s.SummonStay = true; });
                    }
                    // a fire burst cannot slow time: refused
                    var burst = EffectCatalogHelper.All.FirstOrDefault(x => x.Kind == "Skill" && EffectCatalogHelper.IsForgeable(x) && x.Element.Contains("fire") && x.Usage.Contains("explosion") && !ForgeFormula.SpecialFits(x, "FieldTime"));
                    if (burst != null)
                    {
                        var st = ForgeFormula.DefaultStage(burst, ForgePatternEnum.Field);
                        st.Field = ForgeFieldEnum.TimeSlow;
                        var why = SkillForgeEvent.Instance.CannotForge(Player, ForgeFormula.SKILL_RIGHT, new List<ForgeStage> { st }, false, null, null, 100, 5f);
                        c.Info($"{burst.Name} + slowed time: {why}");
                        c.Assert(why != null && why.Contains(SkillForgeEvent.FormName("FieldTime")), "an effect that does not suit its special effect is refused");
                    }
                    var p = ForgeFormula.Points(ForgeFormula.SKILL_RIGHT, time?.Stages ?? new List<ForgeStage>());
                    c.Info($"slowed time: {p:0.#} points, {ForgeFormula.Cost(ForgeFormula.SKILL_RIGHT, time?.Stages ?? new List<ForgeStage>()):0.#} Dao Essence, upkeep {ForgeFormula.UpkeepPercent(time?.Stages?.FirstOrDefault()):0.#}%/s");
                    npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    c.Assert(npc != null, "an NPC to fight");
                }, 500)
                .Step("start duel", c => { if (npc != null) StartRealDuel(npc); })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return npc == null || InBattle; }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || StartBattle(); }, 60000, 1000)
                // ---- slowed time
                .Step("slowed time: place", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (InBattle && p != null && foe != null) { ForgeBattle.StopAll(); ForgeZones.Clear(); ProtectPlayer(); Near(p, foe); }
                }, 500)
                .Step("slowed time", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (!InBattle || p == null || foe == null || time == null) return;
                    ProtectPlayer();
                    made = ForgeZones.Made; mpPaid = ForgeZones.MpPaid + ForgeZones.SpPaid;
                    cdBefore = foe.data.skillCDRate.value;
                    // held in the zone while it is measured (it walks ~2.7 a second): NotMove for the test
                    foe.AddState(UnitStateType.NotMove, 2.5f);
                    sim = CastAt(p, time, foe.transform.position);
                    c.Assert(sim != null, "slowed time cast");
                }, 400)
                // the zone comes after its cast: waited for (the opponent held in it), not a fixed time (the steps of the runner
                // take their own time: it could have walked out)
                .Wait("slowed time: in it", c =>
                {
                    var foe = Foe();
                    if (!InBattle || foe == null || time == null) return true;
                    BattleHelper.KeepAlive(foe);
                    if (!foe.IsState(UnitStateType.NotMove)) foe.AddState(UnitStateType.NotMove, 1f);
                    return ForgeZones.IsSlowed(foe) && foe.data.skillCDRate.value < cdBefore;
                }, 3000, 100)
                .Step("slowed time result", c =>
                {
                    var foe = Foe();
                    if (!InBattle || foe == null || time == null) return;
                    BattleHelper.KeepAlive(foe);
                    c.Info($"zones made {ForgeZones.Made - made}, slowed {ForgeZones.IsSlowed(foe)}, skill cooldown rate {cdBefore} -> {foe.data.skillCDRate.value}, move {foe.data.moveSpeed.value}, upkeep paid {ForgeZones.MpPaid + ForgeZones.SpPaid - mpPaid}");
                    c.Assert(ForgeZones.Made > made, "the zone of slowed time is made");
                    c.Assert(ForgeZones.IsSlowed(foe) && foe.data.skillCDRate.value < cdBefore, "the opponent in it is slowed: its cooldowns run slower");
                    c.Assert(ForgeZones.MpPaid + ForgeZones.SpPaid > mpPaid, "the upkeep is paid");
                }, 100)
                // after the zone (4 s): back to normal
                .Wait("slowed time: zone over", c =>
                {
                    var foe = Foe();
                    if (!InBattle || foe == null || time == null) return true;
                    BattleHelper.KeepAlive(foe);
                    return !ForgeZones.IsSlowed(foe) && Math.Abs(foe.data.skillCDRate.value - cdBefore) < 0.5f;
                }, 8000, 200)
                .Step("slowed time over", c =>
                {
                    var foe = Foe();
                    if (!InBattle || foe == null || time == null) return;
                    c.Assert(!ForgeZones.IsSlowed(foe) && Math.Abs(foe.data.skillCDRate.value - cdBefore) < 0.5f, $"after the zone: back to normal ({foe.data.skillCDRate.value})");
                }, 100)
                // ---- binding
                .Step("binding: place", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (InBattle && p != null && foe != null) { ForgeBattle.StopAll(); ForgeZones.Clear(); ProtectPlayer(); Near(p, foe); }
                }, 500)
                .Step("binding", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (!InBattle || p == null || foe == null || bind == null) return;
                    ProtectPlayer();
                    bound = ForgeZones.Bound;
                    CastAt(p, bind, foe.transform.position);
                }, 400)
                .Step("binding result", c =>
                {
                    var foe = Foe();
                    if (!InBattle || foe == null || bind == null) return;
                    c.Info($"zones now {ForgeZones.Count}, last end {ForgeZones.LastEnd}; bound {UnityEngine.Time.time - ForgeZones.LastBoundAt:0.00} s ago for {ForgeZones.LastBoundSec:0.0} s, keep-bound checks {ForgeZones.KeepBoundChecks}; ");
                    c.Info($"bound {ForgeZones.Bound - bound}, cannot move {foe.IsState(UnitStateType.NotMove)}, bound again {ForgeZones.Rebound}; the unit bound is the opponent {ForgeZones.LastBound != null && ForgeZones.LastBound.Pointer == foe.Pointer} " +
                        $"({ForgeZones.LastBound?.data?.unitType}, its NotMove {ForgeZones.LastBound?.IsState(UnitStateType.NotMove)}); opponent {((Vector2)foe.transform.position - ForgeZones.LastCentre).magnitude:0.0} from the centre; units {string.Join(", ", ForgeBattle.Units().Where(u => u != null && !u.isDie).Select(u => $"{u.data?.unitType}@{((Vector2)u.transform.position - ForgeZones.LastCentre).magnitude:0.0}"))}");
                    c.Assert(ForgeZones.Bound > bound && foe.IsState(UnitStateType.NotMove), "the opponent who stands in the binding zone is bound");
                }, 800)
                // ---- gravity: the opponent moved out of the centre comes back
                .Step("gravity: place", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (InBattle && p != null && foe != null) { ForgeBattle.StopAll(); ForgeZones.Clear(); ProtectPlayer(); Near(p, foe); }
                }, 500)
                .Step("gravity", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (!InBattle || p == null || foe == null || gravity == null) return;
                    ProtectPlayer();
                    cx = foe.transform.position.x; cy = foe.transform.position.y;
                    CastAt(p, gravity, foe.transform.position);
                }, 400)
                .Step("gravity off centre", c =>
                {
                    var foe = Foe();
                    if (!InBattle || foe == null || gravity == null) return;
                    foe.MoveUnit(new Vector2(cx, cy + 2.5f));
                }, 600)
                .Step("gravity result", c =>
                {
                    var foe = Foe();
                    if (!InBattle || foe == null || gravity == null) return;
                    var d = ((Vector2)foe.transform.position - new Vector2(cx, cy)).magnitude;
                    c.Info($"distance to the centre 2.5 -> {d:0.00}, pull frames {ForgeZones.PullFrames}; zone centre {(ForgeZones.LastCentre - new Vector2(cx, cy)).magnitude:0.0} from where the opponent stood; the unit pulled is the opponent {ForgeZones.LastPulled != null && ForgeZones.LastPulled.Pointer == foe.Pointer}");
                    c.Assert(d < 1.5f, "the gravity zone pulls the opponent back to its centre");
                }, 2500)
                // ---- gale: pushed out
                .Step("gale: place", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (InBattle && p != null && foe != null) { ForgeBattle.StopAll(); ForgeZones.Clear(); ProtectPlayer(); Near(p, foe); }
                }, 500)
                .Step("gale", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (!InBattle || p == null || foe == null || gale == null) return;
                    ProtectPlayer();
                    cx = foe.transform.position.x; cy = foe.transform.position.y;
                    CastAt(p, gale, foe.transform.position);
                }, 400)
                .Step("gale result", c =>
                {
                    var foe = Foe();
                    if (!InBattle || foe == null || gale == null) return;
                    var d = ((Vector2)foe.transform.position - new Vector2(cx, cy)).magnitude;
                    c.Info($"distance from the centre {d:0.00} (radius {gale.Stages[0].AreaRadius}), push frames {ForgeZones.PushFrames}");
                    c.Assert(d >= gale.Stages[0].AreaRadius * 0.8f, "the gale pushes the opponent out of the zone");
                }, 1500)
                // ---- lock-on: shot away from the opponent, it turns back and hits; homing in front only does not
                .Step("front homing: place", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (InBattle && p != null && foe != null) { ForgeBattle.StopAll(); ForgeZones.Clear(); ProtectPlayer(); Near(p, foe); }
                }, 500)
                .Step("front homing", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (!InBattle || p == null || foe == null || front == null) return;
                    ProtectPlayer();
                    sim = CastAt(p, front, (Vector2)p.transform.position - new Vector2(6f, 0f));
                }, 400)
                .Step("front homing result", c =>
                {
                    if (!InBattle || sim == null || front == null) return;
                    c.Info($"front: hits {sim.HitCount}, locks {sim.Locks}");
                    c.Assert(sim.HitCount == 0, "homing only in front: a shot away from the opponent never turns back");
                }, 3000)
                .Step("lock-on: place", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (InBattle && p != null && foe != null) { ForgeBattle.StopAll(); ForgeZones.Clear(); ProtectPlayer(); Near(p, foe); }
                }, 500)
                .Step("lock-on", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (!InBattle || p == null || foe == null || lockOn == null) return;
                    ProtectPlayer();
                    sim = CastAt(p, lockOn, (Vector2)p.transform.position - new Vector2(6f, 0f));
                }, 400)
                .Step("lock-on result", c =>
                {
                    if (!InBattle || sim == null || lockOn == null) return;
                    c.Info($"lock: hits {sim.HitCount}, locks {sim.Locks}, turned {sim.Turned:0} degrees, steered at the target {sim.Steered} frames");
                    c.Assert(sim.Locks > 0 && sim.HitCount > 0, "Soul Chase: locked on the opponent, it turns back and hits");
                }, 3000)
                // ---- root
                .Step("root", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (!InBattle || p == null || foe == null) return;
                    BattleHelper.KeepAlive(foe);
                    ForgeStatuses.Apply(p, foe, new ForgeStage { Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Root, StatusChance = 100, StatusSec = 2f }, 100);
                    c.Assert(ForgeStatuses.Has(foe, ForgeStatusEnum.Root) && foe.IsState(UnitStateType.NotMove) && foe.IsState(UnitStateType.NotUserStep), "root: cannot move nor step");
                    c.Assert(!foe.IsState(UnitStateType.NotUserAllSkill), "root: still uses its arts");
                }, 500)
                // ---- clones
                .Step("clone", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (!InBattle || p == null || foe == null || clone == null) return;
                    ProtectPlayer(); Near(p, foe);
                    clones = ForgeZones.ClonesMade; ended = ForgeZones.ClonesEnded;
                    playerPtr = p.Pointer;
                    CastAt(p, clone, foe.transform.position);
                }, 500)
                .Step("clone made", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    theClone = ForgeZones.LastClone;
                    c.Info($"in battle {InBattle}, player unit kept {p != null && p.Pointer == playerPtr} (records put back {ForgeZones.PlayerRecordsKept}); clones made {ForgeZones.ClonesMade - clones}, " +
                        $"clone dead {theClone?.isDie}; clone hp {theClone?.data?.maxHP?.value} (player {p?.data?.maxHP?.value}), attack {theClone?.data?.attack?.value} (player {p?.data?.attack?.value})");
                    if (!c.Assert(InBattle && p != null && p.Pointer == playerPtr, "the player is still the player of the battle")) return;
                    if (!c.Assert(ForgeZones.ClonesMade > clones && theClone != null && !theClone.isDie, "a clone of the player is made")) return;
                    BattleHelper.KeepAlive(theClone);
                    c.Assert(!p.IsEnemy(theClone) && theClone.data.unitType == UnitType.PlayerNPC, "on the player's side");
                    c.Assert(theClone.data.maxHP.value < p.data.maxHP.value && theClone.data.attack.value < p.data.attack.value, "weaker than the player (a share of its values)");
                    c.Assert(!theClone.IsState(UnitStateType.NotMove), "a moving clone is not bound");
                    c.Snap("clone");
                }, 700)
                .Step("clone time over", c =>
                {
                    if (theClone == null) return;
                    c.Info($"in battle {InBattle}, clone gone {ForgeZones.IsGone(theClone)} (dead {theClone.isDie}), clones ended {ForgeZones.ClonesEnded - ended}");
                    c.Assert(ForgeZones.IsGone(theClone) && ForgeZones.ClonesEnded > ended, "the clone is gone after its time");
                    c.Assert(InBattle && !ModBattleEvent.PlayerUnit.isDie, "the battle and the player go on");
                }, 5500)
                .Step("clone killed", c =>
                {
                    // a clone killed by the enemy: only a unit of the player's side lost, the battle goes on
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (!InBattle || p == null || foe == null || clone == null) return;
                    ProtectPlayer(); Near(p, foe);
                    CastAt(p, clone, foe.transform.position);
                }, 500)
                .Step("clone kill", c =>
                {
                    var foe = Foe();
                    theClone = ForgeZones.LastClone;
                    if (!InBattle || foe == null || theClone == null || theClone.isDie) return;
                    broken = ForgeZones.ClonesBroken;
                    // its HP spent (a hit made by a test is taken off by the defense: TB-07): NotDie keeps it at 1 HP, it breaks
                    theClone.data.hp = 1;
                    c.Info($"clone HP spent: hp {theClone.data.hp}, dead {theClone.isDie}");
                }, 700)
                .Step("clone killed result", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    c.Info($"in battle {InBattle}, player {(p == null ? "none" : p.isDie ? "dead" : "alive")}, world player dead {g.world.playerUnit.isDie}, clone gone {ForgeZones.IsGone(theClone)}, broken {ForgeZones.ClonesBroken - broken}");
                    c.Assert(ForgeZones.IsGone(theClone) && ForgeZones.ClonesBroken > broken, "a clone whose HP is spent breaks (taken out, it does not die)");
                    c.Assert(InBattle && p != null && !p.isDie && p.Pointer == playerPtr, "a clone killed by the enemy: the battle and the player go on");
                }, 2000)
                .Step("clone without MP", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (!InBattle || p == null || foe == null || cloneStay == null) return;
                    ProtectPlayer(); Near(p, foe);
                    unpaid = ForgeZones.Unpaid;
                    CastAt(p, cloneStay, foe.transform.position);
                }, 500)
                .Step("clone stays", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    theClone = ForgeZones.LastClone;
                    if (!InBattle || p == null || theClone == null || cloneStay == null) return;
                    BattleHelper.KeepAlive(theClone);
                    c.Assert(!theClone.isDie && theClone.IsState(UnitStateType.NotMove), "a staying clone is bound where it appears");
                    // no more MP / SP for its upkeep
                    p.data.mp = 0;
                    if (p.data.maxSP.value > 0) p.data.sp = 0;
                }, 700)
                .Step("clone unpaid", c =>
                {
                    if (!InBattle || theClone == null || cloneStay == null) return;
                    c.Assert(ForgeZones.Unpaid > unpaid && ForgeZones.IsGone(theClone), "its upkeep cannot be paid: the clone is gone at once");
                    c.Assert(InBattle && !ModBattleEvent.PlayerUnit.isDie, "the battle goes on");
                }, 2500)
                .Step("zone without MP", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (!InBattle || p == null || foe == null || time == null) return;
                    made = ForgeZones.Made;
                    ForgeBattle.Ready(p, time);
                    p.data.mp = 0;
                    if (p.data.maxSP.value > 0) p.data.sp = 0;
                    ForgeBattle.AimOverride = foe.transform.position;
                    ForgeBattle.Cast(p, time, p.transform.position, (Vector2)(foe.transform.position - p.transform.position));
                }, 500)
                .Step("zone refused", c =>
                {
                    if (!InBattle || time == null) return;
                    c.Assert(ForgeZones.Made == made, "without MP the zone is not made");
                }, 1500)
                // ---- a battle won with a clone alive
                .Step("clone at the end", c =>
                {
                    var p = ModBattleEvent.PlayerUnit; var foe = Foe();
                    if (!InBattle || p == null || foe == null || clone == null) return;
                    ProtectPlayer();
                    CastAt(p, clone, foe.transform.position);
                    theClone = ForgeZones.LastClone;
                    c.Info($"clone alive at the end: {theClone != null && !theClone.isDie}");
                }, 500)
                .Step("win", c => { ForgeBattle.AimOverride = null; if (InBattle) EndBattle(true); }, 1000)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("restore", c =>
                {
                    ForgeBattle.AimOverride = null;
                    if (bindValue > 0f) ForgeFormula.Cfg.Specials["FieldBind"].Value = bindValue;
                    var talent = Player.GetDynProperty(UnitDynPropertyEnum.Talent);
                    if (talent != null && talentBase > 0) talent.baseValue = talentBase;
                    c.Assert(OnMap && !g.world.playerUnit.isDie, "back on the map, the player alive (a clone alive at the end of the battle changes nothing)");
                    c.Assert(ForgeZones.Count == 0, "no zone nor clone left after the battle");
                }, 1000);
        }
    }
}
