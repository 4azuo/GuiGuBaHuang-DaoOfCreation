using ModLib.AutoTest;
using System;
using System.Collections.Generic;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using ModLib.Mod;
using System.Linq;
using static MOD_rLvJjS.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static MOD_rLvJjS.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-03 (ForgeBattle / ForgedSkill, started by code): the player learns and equips a forged attack (3 projectiles) and
    /// a forged step, duels an NPC and uses both: the attack replaces the shot of the game by its stages and damages the
    /// NPC, the step plays its effect, comprehension points are given; effects shown by the NPC's martial arts may be
    /// comprehended (chance raised for the test). Then the battle is won and the equipped martial arts restored.
    /// </summary>
    public class TB03_ForgedSkillBattle : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TB-03";

        /// <summary>Builds the scenario and its steps.</summary>
        /// <summary>A monster that moves and fights (Wild Dog; Arachnid ends itself: its skill kills it).</summary>
        private const int WILD_DOG = 1304;

        public Scenario Create()
        {
            WorldUnitBase npc = null;
            ForgedBook skillBook = null, stepBook = null, passiveBook = null, hitBook = null, stanceBook = null, summonBook = null, stayBook = null, shortBook = null;
            string skillId = null, stepId = null, oldLeft = null, oldStep = null, passiveId = null, oldPassive = null, hitId = null, oldPassive2 = null;
            int npcCasts = 0;
            int recalled = 0;
            int startFires = 0, hitFires = 0, stanceAtk = 0, stances = 0, summons = 0;
            int casts = 0, hits = 0, played = 0, insight = 0, unlocked = 0, enemyHp = 0;
            long damage = 0, dealt = 0, nativeDmg = 0;
            float chance = 0;
            // positions as floats: Create() must not touch the types of the game (the closure keeps them)
            float summonX = 0, summonY = 0, castX = 0, castY = 0;
            return new Scenario { Id = "TB-03", Feature = "ForgeBattle", Title = "Forged martial arts in a battle: the shot replaced, damage, step effect, comprehension", Overlay = false }
                .Step("prepare", c =>
                {
                    // a spell (right slot): the attack of the game stays in the left slot to compare the damage
                    skillBook = Forge(c, ForgeFormula.SKILL_RIGHT, TestEffect("projectile"), ForgePatternEnum.Projectile, s => { s.Count = 3; s.SpreadDeg = 20; s.Range = 14; s.Speed = 14; });
                    stepBook = Forge(c, ForgeFormula.STEP, TestEffect("aoe"), ForgePatternEnum.Area);
                    // heart arts (Mind slots): one when the battle starts (aura), one when the player is hit
                    passiveBook = Forge(c, ForgeFormula.ABILITY, EffectFor(ForgeFormula.ABILITY), ForgePatternEnum.Area, null, null, ForgeTriggerEnum.BattleStart);
                    hitBook = Forge(c, ForgeFormula.ABILITY, TestEffect("explosion"), ForgePatternEnum.Strike, null, null, ForgeTriggerEnum.OnHit, 100, 1f);
                    var pa = passiveBook == null ? null : Learn(c, passiveBook);
                    var ph = hitBook == null ? null : Learn(c, hitBook);
                    var slots = Player.data.unitData.abilitys;
                    if (pa != null && ph != null && slots != null && slots.Length > 1)
                    {
                        passiveId = pa.data.soleID;
                        hitId = ph.data.soleID;
                        oldPassive = slots[0];
                        oldPassive2 = slots[1];
                        Il2CppWriteHelper.SetItem(slots, 0, passiveId);
                        Il2CppWriteHelper.SetItem(slots, 1, hitId);
                        c.Info($"heart arts in slots 1-2 of {slots.Length}: {passiveId} (battle start, {passiveBook.EffectPath}), {hitId} (when hit, {hitBook.EffectPath})");
                    }
                    ForgePassives.Fires.TryGetValue(ForgeTriggerEnum.BattleStart, out startFires);
                    ForgePassives.Fires.TryGetValue(ForgeTriggerEnum.OnHit, out hitFires);
                    // a stance (semi-active) and a summon, cast directly in the battle
                    stanceBook = Forge(c, ForgeFormula.SKILL_RIGHT, EffectFor(ForgeFormula.ABILITY), ForgePatternEnum.Stance, s => { s.AttackPercent = 30; s.HealPercent = 10; s.LifeMs = 8000; });
                    summonBook = Forge(c, ForgeFormula.ULTIMATE, TestEffect("summon"), ForgePatternEnum.Summon, s => { s.Count = 2; s.LifeMs = 20000; s.SummonId = WILD_DOG; });
                    // monsters that stay: each at a random spot within the radius around the caster
                    stayBook = Forge(c, ForgeFormula.ULTIMATE, TestEffect("summon"), ForgePatternEnum.Summon, s => { s.Count = 2; s.LifeMs = 20000; s.SummonStay = true; s.Radius = 3f; });
                    // a monster for a short while: it ends in the battle (the game removes it), the battle goes on
                    shortBook = Forge(c, ForgeFormula.ULTIMATE, TestEffect("summon"), ForgePatternEnum.Summon, s => { s.Count = 1; s.LifeMs = 2000; });
                    var a = skillBook == null ? null : Learn(c, skillBook);
                    var s2 = stepBook == null ? null : Learn(c, stepBook);
                    if (a == null || s2 == null) return;
                    skillId = a.data.soleID;
                    stepId = s2.data.soleID;
                    oldLeft = Player.data.unitData.skillRight;
                    oldStep = Player.data.unitData.step;
                    Il2CppWriteHelper.SetField(Player.data.unitData, "skillRight", skillId);
                    Il2CppWriteHelper.SetField(Player.data.unitData, "step", stepId);
                    c.Info($"equipped: attack {skillId} ({skillBook.EffectPath}), step {stepId} ({stepBook.EffectPath}); before: {oldLeft}, {oldStep}");
                    c.AssertEqual(skillId, Player.GetMartialSpecial()?.data?.soleID, "forged spell equipped");
                    c.Info($"left slot (game attack): {Player.GetMartialAttack()?.martialInfo?.name}");
                    // comprehension: every effect shown by a martial art in this battle is learnt (test only)
                    chance = ForgeFormula.Cfg.UnlockChance;
                    ForgeFormula.Cfg.UnlockChance = 100f;
                    unlocked = SkillForgeEvent.Instance.Unlocked.Count;
                    insight = SkillForgeEvent.Instance.Insight;
                })
                .Step("start duel", c =>
                {
                    if (skillId == null) return;
                    npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC to fight")) return;
                    c.Info($"opponent {npc.GetName()} grade {npc.GetGradeLvl()}");
                    StartRealDuel(npc);
                })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return npc == null || InBattle; }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || StartBattle(); }, 60000, 1000)
                // the heart art of the battle start fires once the opening of the battle lets the arts be used
                .Wait("battle start heart art", c =>
                {
                    ProtectPlayer();
                    return passiveId == null || (ForgePassives.Fires.TryGetValue(ForgeTriggerEnum.BattleStart, out var n) ? n : 0) > startFires;
                }, 12000, 200)
                .Step("battle", c =>
                {
                    if (npc == null || !InBattle) return;
                    _nativeTries = 0;
                    _stepTries = 0;
                    _attackTries = 0;
                    _attackState = "not tried";
                    casts = ForgeBattle.CastCount;
                    npcCasts = ForgeBattle.NpcCasts;
                    hits = ForgeBattle.HitCount;
                    damage = ForgeBattle.DamageDone;
                    played = ForgedSkill.PlayedCount;
                    var enemy = BattleUnitOf(npc);
                    enemyHp = enemy?.data?.hp ?? 0;
                    var p = ModBattleEvent.PlayerUnit;
                    ForgePassives.Fires.TryGetValue(ForgeTriggerEnum.BattleStart, out var started);
                    c.Info($"heart arts in the battle: {ForgePassives.Count}; battle start fires {started - startFires} (last {ForgePassives.LastFired}; fired late, after the opening {ForgePassives.StartRetried})");
                    if (p != null && passiveId != null)
                    {
                        var pb = SkillForgeEvent.GetBook(passiveId);
                        c.Info($"player: NotUserAllSkill {p.IsState(UnitStateType.NotUserAllSkill)}, LoseControl {p.IsState(UnitStateType.LoseControl)}; heart arts blocked {ForgeStatuses.Blocks(p, ForgeFormula.ABILITY)}; the battle start art: {(pb == null ? "no book" : ForgeBattle.Check(p, pb, out var cdl)?.Key ?? "castable")}, mp {p.data.mp}/{p.data.maxMP.value}");
                        c.Info($"passives: {ForgePassives.Describe()}; last told '{ForgeBattle.LastTold}'; battle start: frames blocked {ForgePassives.StartBlocked}, tries {ForgePassives.StartTries}, fired late {ForgePassives.StartRetried}, moved to the player's unit {ForgePassives.Rebound}, last block: {ForgePassives.LastStartBlock} (now {UnityEngine.Time.time:0.0}); casts refused: cooling {ForgeBattle.Refused}, sealed {ForgeBattle.SealRefused}, unpaid {ForgeBattle.Unpaid}");
                    }
                    if (passiveId != null)
                        c.Assert(started > startFires, "the heart art of the battle start fired");
                    c.Info($"opponent hp {enemyHp}; attack in battle {p?.data?.attack?.value}, on the map {SkillForgeEvent.PlayerAttack()}");
                    // the price of the power options
                    if (p != null)
                    {
                        p.data.mp = p.data.maxMP.value;
                        p.data.hp = p.data.maxHP.value;
                        var mp0 = p.data.mp;
                        var hp0 = p.data.hp;
                        c.Assert(ForgeBattle.PayPrice(p, new ForgeBoosts { MpPercent = 10, HpPercent = 5 }), "a price the player can pay is paid");
                        c.Info($"price 10% MP, 5% HP: mp {mp0} -> {p.data.mp}, hp {hp0} -> {p.data.hp}");
                        c.Assert(p.data.mp < mp0 && p.data.hp < hp0, "MP and HP spent");
                        c.Assert(!ForgeBattle.PayPrice(p, new ForgeBoosts { Desperate = true }), "desperation: refused above half HP");
                        p.data.mp = 0;
                        c.Assert(!ForgeBattle.PayPrice(p, new ForgeBoosts { MpPercent = 10 }), "not enough MP: refused");
                        p.data.mp = p.data.maxMP.value;
                        p.data.hp = p.data.maxHP.value;
                    }
                    // the opponent stays alive for the measures
                    if (enemy != null) ProtectUnit(enemy);
                    dealt = Dealt();
                }, 1500)
                .Wait("game attack", c =>
                {
                    if (skillId == null || !InBattle) return true;
                    ProtectPlayer();
                    ClearWildMonsters();
                    Close(BattleUnitOf(npc));
                    // the attack of the game flies to the mouse (not moved by a test): given up after ~15 s
                    if (Dealt() > dealt || ++_nativeTries > 22) return true;
                    var p = ModBattleEvent.PlayerUnit;
                    p.data.mp = p.data.maxMP.value;
                    Player0()?.CreateSkillAttack(MartialType.SkillLeft);
                    return false;
                }, 20000, 700)
                .Step("game attack damage", c =>
                {
                    nativeDmg = Dealt() - dealt;
                    if (nativeDmg == 0) c.Skip("the attack of the game missed (it flies to the mouse): no damage comparison");
                    c.Info($"attack of the game ({Player.GetMartialAttack()?.martialInfo?.name}): {nativeDmg} damage (2.5 s after the first hit)");
                    // the battle panel: the cooldown left of an art of the game, from its last shot (lastShotTime + cdTime)
                    var pl = ModBattleEvent.PlayerUnit;
                    var cd = BattlePanel.GameCooldown(pl, Player.data.unitData.skillLeft, out var last, out var total);
                    c.Info($"[panel] the game attack: last shot at {last:0.00} (now {UnityEngine.Time.time:0.00}), cooldown {total:0.00} s, left {cd:0.00} s");
                    if (last > 0f) c.Assert(last <= UnityEngine.Time.time && UnityEngine.Time.time - last < 10f && cd <= total, "the last shot of the game attack read on the clock of the battle (its cooldown left right)");
                    ProtectUnit(BattleUnitOf(npc));
                    dealt = Dealt();
                    hits = ForgeBattle.HitCount;
                    damage = ForgeBattle.DamageDone;
                    enemyHp = BattleUnitOf(npc)?.data?.hp ?? 0;
                }, 2500)
                .Wait("use attack", c =>
                {
                    if (skillId == null || !InBattle) return true;
                    ClearWildMonsters();
                    if (ForgeBattle.CastCount > casts && ForgeBattle.LastPlayerSoleId == skillId) return true;
                    // why a cast is not made (TB-03 once failed here): what the game did with the tries
                    if (_attackTries++ == 0) _shotsAt = SkillForgePatches.SkillAttackCreatePatch.Calls;
                    _attackState = AttackState(skillBook, skillId, _attackTries, _shotsAt);
                    if (_attackTries % 6 == 0) DebugHelper.WriteLine($"TB-03 use attack: {_attackState}");
                    var target = BattleUnitOf(npc);
                    if (target != null) ForgeBattle.AimOverride = target.transform.position;
                    ProtectPlayer();
                    Close(BattleUnitOf(npc));
                    var p = ModBattleEvent.PlayerUnit;
                    p.data.mp = p.data.maxMP.value;
                    Player0()?.CreateSkillAttack(MartialType.SkillRight);
                    return false;
                }, 20000, 700)
                .Wait("projectiles hit", c =>
                {
                    // a hit can be dodged: cast again until the game counts damage; aimed at the opponent (the mouse is not moved)
                    var hpNow = BattleUnitOf(npc)?.data?.hp ?? enemyHp;
                    if (skillId == null || !InBattle || (ForgeBattle.HitCount > hits && hpNow < enemyHp)) { ForgeBattle.AimOverride = null; return true; }
                    var foe = BattleUnitOf(npc);
                    if (foe != null) ForgeBattle.AimOverride = foe.transform.position;
                    // the opponent may be out of the line: cast again
                    ProtectPlayer();
                    Close(BattleUnitOf(npc));
                    var p = ModBattleEvent.PlayerUnit;
                    p.data.mp = p.data.maxMP.value;
                    Player0()?.CreateSkillAttack(MartialType.SkillRight);
                    return false;
                }, 20000, 900)
                .Step("attack result", c =>
                {
                    if (skillId == null) return;
                    c.Info($"[arts probe] {ArtsProbe(ModBattleEvent.PlayerUnit)}; monsters of the place cleared {WildCleared}");
                    var enemy = BattleUnitOf(npc);
                    // HP lost by the opponent (the damage statistics of ModLib may miss hits)
                    var forged = Math.Max(Dealt() - dealt, enemyHp - (long)(enemy?.data?.hp ?? enemyHp));
                    var mul = ForgeFormula.TypeDamage(ForgeFormula.SKILL_RIGHT) / ForgeFormula.TypeDamage(ForgeFormula.SKILL_LEFT);
                    c.Info($"forged casts {ForgeBattle.CastCount - casts} (last {ForgeBattle.LastSoleId} by {ForgeBattle.LastCaster}), hits {ForgeBattle.HitCount - hits}, damage given {ForgeBattle.DamageDone - damage}, dealt (game statistics) {forged}; opponent hp {enemyHp} -> {enemy?.data?.hp}");
                    c.Info($"forged spell / game attack = {(nativeDmg > 0 ? (double)forged / nativeDmg : 0):0.##} (the spell multiplier is {mul:0.##} x the attack one)");
                    c.Info($"tries of the forged spell: {_attackState}");
                    c.Info($"player casts {ForgeBattle.PlayerCasts}, NPC casts {ForgeBattle.NpcCasts}, refused by the cooldown {ForgeBattle.Refused}, unpaid {ForgeBattle.Unpaid}, failed {ForgeBattle.Fizzled}; last attack of the player {ForgeBattle.LastPlayerSoleId}");
                    c.Assert(ForgeBattle.LastPlayerSoleId == skillId, "the forged attack replaced the shot of the game");
                    // the opponent may have forged arts of its own (NPCs create some): at most one cast per cooldown of an attack (+ a margin)
                    var elapsed = UnityEngine.Time.time - ForgeBattle.BattleStartTime;
                    var most = (int)(elapsed / System.Math.Max(0.5f, ForgeFormula.Cfg.CooldownSkillLeft)) + 3;
                    c.Assert(ForgeBattle.NpcCasts - npcCasts <= most, $"NPC forged attacks held by the cooldown ({ForgeBattle.NpcCasts - npcCasts} in {elapsed:0} s, at most {most})");
                    c.Assert(ForgeBattle.HitCount > hits && ForgeBattle.DamageDone > damage, "its projectiles hit the opponent");
                    c.Assert(forged > 0, $"the opponent lost hp ({enemyHp} -> {enemy?.data?.hp})");
                    // the attack of the game flies to the mouse: mostly missed (a few points), it says nothing of the forged damage
                    if (nativeDmg > 0 && nativeDmg < MIN_NATIVE_DAMAGE) c.Info($"the attack of the game dealt only {nativeDmg} (missed): no damage comparison");
                    else if (nativeDmg > 0 && forged > 0)
                        c.AssertBetween((double)forged / nativeDmg / mul, 0.25, 4, "forged damage in the range of the game's (per kind multiplier)");
                }, 300)
                .Step("step state", c =>
                {
                    var st = Player0()?.step;
                    c.Info($"player step: {(st == null ? "none" : $"{st.data?.stepData?.data?.soleID}, can create {st.IsCreate()}, cost ok {st.IsCost()}, in use {st.isUseStep}")}");
                }, 1000)
                .Wait("use step", c =>
                {
                    if (stepId == null || !InBattle) return true;
                    if (ForgedSkill.LastSoleId == stepId && ForgedSkill.PlayedCount > played) return true;
                    ProtectPlayer();
                    var p = ModBattleEvent.PlayerUnit;
                    p.data.mp = p.data.maxMP.value;
                    p.data.sp = p.data.maxSP.value;
                    // the two ways of the game, one after the other (one may be refused while an attack still plays)
                    var st = Player0()?.step;
                    if ((++_stepTries % 2 == 1) && st != null && st.IsCreate()) st.Create();
                    else Player0()?.CreateStep();
                    _stepState = st == null ? "no step" : $"can create {st.IsCreate()}, cost ok {st.IsCost()}, in use {st.isUseStep}, tries {_stepTries}";
                    return false;
                }, 25000, 600)
                .Step("heart art when hit", c =>
                {
                    if (hitId == null || !InBattle) return;
                    var foe = BattleUnitOf(npc);
                    var p = ModBattleEvent.PlayerUnit;
                    // the opponent hits the player (a small hit of the game: UnitHit); the player kept alive (a unit at 0 HP is not hit)
                    ProtectPlayer();
                    if (foe != null && p != null) BattleHelper.Hit(p, 1, foe);
                    ForgePassives.Fires.TryGetValue(ForgeTriggerEnum.OnHit, out var n);
                    c.Info($"when hit fires {n - hitFires} (last {ForgePassives.LastFired})");
                    c.Assert(n > hitFires, "the heart art 'when hit' fired when the player was hit");
                }, 1500)
                .Step("stance", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (stanceBook == null || p == null || !InBattle) return;
                    ProtectPlayer();
                    stanceAtk = p.data.attack.value;
                    stances = ForgeBattle.StanceCount;
                    // the stages play from the next frame
                    ForgeBattle.Cast(p, stanceBook, p.transform.position, UnityEngine.Vector2.right);
                }, 1500)
                .Step("stance taken", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (stanceBook == null || p == null || !InBattle) return;
                    c.Info($"stance: attack {stanceAtk} -> {p.data.attack.value} (+{ForgeBattle.LastStanceAttack})");
                    c.Assert(ForgeBattle.StanceCount > stances, "stance taken (semi-active)");
                    c.Assert(p.data.attack.value > stanceAtk, "attack up while the stance lasts");
                }, 500)
                .Step("summon", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (summonBook == null || p == null || !InBattle) return;
                    // the player at full HP (kept alive by NotDie, its HP may be 0 after the duel: its monsters would end with it)
                    p.data.hp = p.data.maxHP.value;
                    summons = ForgeBattle.SummonCount;
                    ForgeBattle.Cast(p, summonBook, p.transform.position, UnityEngine.Vector2.right);
                    c.Info($"monster {SummonCatalogHelper.NameOf(summonBook.Stages[0].SummonId)} ({summonBook.Stages[0].SummonId}) cast (it comes after its delay)");
                }, 100)
                .Wait("monster called", c =>
                {
                    // the opponent must not kill the monster before it is checked
                    var strong = BattleUnitOf(npc);
                    if (strong?.data != null) strong.data.attack.baseValue = 1;
                    // the monster comes after the delay of the stage: its HP full (no NotDie state on it: see the backlog)
                    var s = ForgeBattle.LastSummon;
                    if (summonBook == null || !InBattle) return true;
                    if (s == null || ForgeBattle.SummonCount <= summons) return false;
                    if (!s.isDie) s.data.hp = s.data.maxHP.value;
                    return true;
                }, 5000, 100)
                .Step("summon fights", c =>
                {
                    var s = ForgeBattle.LastSummon;
                    var p = ModBattleEvent.PlayerUnit;
                    if (summonBook == null || p == null || !InBattle) return;
                    c.Assert(s != null && ForgeBattle.SummonCount > summons, $"monsters called: {ForgeBattle.SummonCount - summons}");
                    if (s == null) return;
                    c.Info($"summon: alive {!s.isDie}, enemy of the player {p.IsEnemy(s)}, hp {s.data?.hp}");
                    c.Assert(!s.isDie, "the monster is in the battle");
                    c.Assert(!p.IsEnemy(s), "the monster fights for the player");
                    // its numbers: exactly a share of the caster's (raised or lowered; other mods leave it alone: DocApi.IsSummoning)
                    // the attack and defense of a monster go by steps of its scale (100: 1900 x 0.3 = 570 is 600)
                    bool Near(long v, double want, double step = 0) => Math.Abs(v - want) <= Math.Max(Math.Max(2.0, want * 0.03), step);
                    var cfg = ForgeFormula.Cfg;
                    c.Info($"summon max HP {s.data.maxHP.value} (caster {p.data.maxHP.value} x {cfg.SummonHpShare}), attack {s.data.attack.value} (x {cfg.SummonAttackShare} of {p.data.attack.value}), defense {s.data.defense.value} (x {cfg.SummonDefenseShare} of {p.data.defense.value})");
                    c.Assert(Near(s.data.maxHP.value, p.data.maxHP.value * (double)cfg.SummonHpShare) && Near(s.data.attack.value, p.data.attack.value * (double)cfg.SummonAttackShare, s.data.attack.scaleGetValue) && Near(s.data.defense.value, p.data.defense.value * (double)cfg.SummonDefenseShare, s.data.defense.scaleGetValue), "the monster's HP / attack / defense: the shares of the caster's");
                    c.Assert(!ForgeBattle.Summoning, "IsSummoning only while the monster is made");
                    // a monster called to move: it can move, also one that stands still in the game (speed 0)
                    var game = SummonCatalogHelper.All.FirstOrDefault(x => x.Id == summonBook.Stages[0].SummonId)?.MoveSpeed ?? -1;
                    c.Info($"move speed in the game {game}, now {s.data?.moveSpeed?.value}; called at {ForgeBattle.LastSummonPos.x:0.0}, {ForgeBattle.LastSummonPos.y:0.0}, now {s.transform.position.x:0.0}, {s.transform.position.y:0.0}");
                    c.Assert(!ForgeBattle.LastSummonStay && (s.data?.moveSpeed?.value ?? 0) > 0, "a monster called to move can move");
                    summonX = s.transform.position.x; summonY = s.transform.position.y;
                }, 1500)
                .Step("summon moves", c =>
                {
                    var s = ForgeBattle.LastSummon;
                    if (summonBook == null || s == null || !InBattle) return;
                    // from where it was called (it may stand still once it reaches the opponent: it fights)
                    var moved = ((UnityEngine.Vector2)s.transform.position - ForgeBattle.LastSummonPos).magnitude;
                    c.Info($"the monster moved {moved:0.00} from where it was called ({ForgeBattle.LastSummonPos.x:0.0}, {ForgeBattle.LastSummonPos.y:0.0} -> {s.transform.position.x:0.0}, {s.transform.position.y:0.0})");
                    c.Assert(moved > 0.5f, "the monster moves to fight");
                }, 3000)
                .Step("summon strays", c =>
                {
                    // a moving monster far from its caster with no enemy near it comes back
                    var s = ForgeBattle.LastSummon;
                    var p = ModBattleEvent.PlayerUnit;
                    if (summonBook == null || s == null || s.isDie || p == null || !InBattle) return;
                    recalled = ForgeBattle.SummonsRecalled;
                    s.data.hp = s.data.maxHP.value;
                    var foe = ModBattleEvent.BattleUnits.ToArray().FirstOrDefault(u => u != null && !u.isDie && p.IsEnemy(u));
                    var away = foe == null ? UnityEngine.Vector2.left : ((UnityEngine.Vector2)(p.transform.position - foe.transform.position)).normalized;
                    ForgeFormula.Cfg.SummonLeash = 4f;
                    s.MoveUnit((UnityEngine.Vector2)p.transform.position + away * 8f);
                }, 100)
                .Step("summon comes back", c =>
                {
                    var s = ForgeBattle.LastSummon;
                    var p = ModBattleEvent.PlayerUnit;
                    ForgeFormula.Cfg.SummonLeash = new ModStts._SkillForge().SummonLeash;
                    if (summonBook == null || s == null || s.isDie || p == null || !InBattle) return;
                    c.Assert(ForgeBattle.SummonsRecalled > recalled, $"called back beside its caster ({((UnityEngine.Vector2)(s.transform.position - p.transform.position)).magnitude:0.0} away)");
                }, 1200)
                .Step("summon that stays", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (stayBook == null || p == null || !InBattle) return;
                    summons = ForgeBattle.SummonCount;
                    castX = p.transform.position.x; castY = p.transform.position.y;
                    ForgeBattle.Cast(p, stayBook, p.transform.position, UnityEngine.Vector2.right);
                }, 100)
                .Wait("staying monster called", c =>
                {
                    var s = ForgeBattle.LastSummon;
                    if (stayBook == null || !InBattle) return true;
                    if (s == null || ForgeBattle.SummonCount <= summons) return false;
                    if (!s.isDie) s.data.hp = s.data.maxHP.value;
                    return true;
                }, 5000, 100)
                .Step("summon stays", c =>
                {
                    var s = ForgeBattle.LastSummon;
                    if (stayBook == null || s == null || !InBattle) return;
                    var spot = ForgeBattle.LastSummonPos;
                    var at = (UnityEngine.Vector2)s.transform.position;
                    var castFrom = new UnityEngine.Vector2(castX, castY);
                    c.Info($"called at {spot.x:0.0}, {spot.y:0.0} ({(spot - castFrom).magnitude:0.00} from the caster), now at {at.x:0.0}, {at.y:0.0}, move speed {s.data?.moveSpeed?.value}");
                    c.Assert(ForgeBattle.LastSummonStay && (s.data?.moveSpeed?.value ?? 1) == 0, "a monster that stays cannot move (speed 0)");
                    c.Assert((spot - castFrom).magnitude <= stayBook.Stages[0].Radius + 0.05f, "called at a spot within the radius around the caster");
                    // a spot in an obstacle: the game puts the monster on the nearest ground it can stand on (it stays there: next step)
                    if ((at - spot).magnitude >= 0.5f) c.Info($"the monster was put {(at - spot).magnitude:0.00} from its spot by the game (an obstacle there)");
                    c.Assert((at - spot).magnitude < 4f, "the monster stands at its spot (or the nearest ground the game found)");
                    summonX = at.x; summonY = at.y;
                }, 1500)
                .Step("summon stayed", c =>
                {
                    var s = ForgeBattle.LastSummon;
                    if (stayBook == null || s == null || !InBattle) return;
                    var moved = ((UnityEngine.Vector2)s.transform.position - new UnityEngine.Vector2(summonX, summonY)).magnitude;
                    c.Info($"the staying monster moved {moved:0.00} in 3 s");
                    c.Assert(moved < 0.2f, "the monster stays where it was called");
                }, 3000)
                .Step("short summon", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (shortBook == null || p == null || !InBattle) return;
                    summons = ForgeBattle.SummonCount;
                    ForgeBattle.Cast(p, shortBook, p.transform.position, UnityEngine.Vector2.right);
                }, 100)
                .Wait("short summon called", c => shortBook == null || !InBattle || ForgeBattle.SummonCount > summons, 5000, 100)
                .Step("short summon ended", c =>
                {
                    var s = ForgeBattle.LastSummon;
                    if (shortBook == null || !InBattle) return;
                    c.Info($"after its 2 s: dead {s == null || s.isDie}, in the battle {InBattle}, monsters ended {ForgeBattle.SummonsEnded}");
                    c.Assert(s == null || s.isDie, "the monster is gone after its time");
                    c.Assert(InBattle && ModBattleEvent.PlayerUnit != null && !ModBattleEvent.PlayerUnit.isDie, "the battle goes on");
                }, 4000)
                .Step("effect commands", c =>
                {
                    // an effect of the game with unit commands, spawned alone (a stage of a forged art): its components, then
                    // the battle goes on (the game's timers keep running: the runner still steps)
                    var p = ModBattleEvent.PlayerUnit;
                    if (p == null || !InBattle) return;
                    // heluoyuciji: a tentacle of a boss (a unit of a skill), banned from Dao Insight; a book made of it before
                    // still shows it: its unit taken out, reported once
                    var path = @"Effect\Battle\Skill\heluoyuciji";
                    c.Assert(!EffectCatalogHelper.IsForgeable(EffectCatalogHelper.Find(path)), "a unit of a skill is not offered to Dao Insight");
                    var removed = ForgeBattle.UnitPartsRemoved;
                    var reported = ForgeBattle.UnitEffectsReported;
                    ForgeBattle.SpawnEffect(path, (UnityEngine.Vector2)p.transform.position + new UnityEngine.Vector2(4f, 0f), 3f);
                    c.Info($"{path}: {(ForgeBattle.SpawnedComponents.TryGetValue(path, out var names) ? names : "-")}; unit parts removed {ForgeBattle.UnitPartsRemoved - removed}, reported {ForgeBattle.UnitEffectsReported - reported}");
                    c.Assert(ForgeBattle.UnitPartsRemoved > removed, "its unit taken out when shown");
                    c.Assert(ForgeBattle.UnitEffectsReported > reported || EffectCatalogHelper.UnitEffects.Contains(path), "reported (once a session)");
                }, 12000)
                .Step("effect commands harmless", c => c.Assert(InBattle, "12 s later the steps still run in the battle"), 100)
                .Step("effect scale kept", c =>
                {
                    // the game gives back an effect already used: a scaled effect spawned again is not scaled twice (an art
                    // grew at every cast, the whole screen covered after 5 casts)
                    var p = ModBattleEvent.PlayerUnit;
                    if (p == null || !InBattle) return;
                    // an effect of a forged art of this battle (made already: its first shape is known)
                    var path = ForgeBattle.SpawnedComponents.Keys.FirstOrDefault(k => k != @"Effect\Battle\Skill\heluoyuciji");
                    c.Assert(path != null, "an effect of a forged art was spawned");
                    if (path == null) return;
                    var go = ForgeBattle.SpawnEffect(path, (UnityEngine.Vector2)p.transform.position + new UnityEngine.Vector2(3f, 0f), 1f);
                    c.Assert(go != null, $"{path} made");
                    if (go == null) return;
                    var ratios = new List<float> { ForgeBattle.ScaleRatio(go, path) };
                    // the same object shaped again, as a pooled effect cast again
                    for (var i = 0; i < 3; i++)
                    {
                        ForgeBattle.Shape(go, path, 1.5f, 30f);
                        ratios.Add(ForgeBattle.ScaleRatio(go, path));
                    }
                    c.Info($"{path}: scale ratios (spawned, then x1.5 three times) {string.Join(", ", ratios.Select(r => r.ToString("0.00")))}");
                    c.Assert(Math.Abs(ratios[0] - 1f) < 0.01f, "spawned at its first scale");
                    c.Assert(ratios.Skip(1).All(r => Math.Abs(r - 1.5f) < 0.01f), "x1.5 each time, never x2.25");
                }, 1000)
                .Step("step result", c =>
                {
                    if (stepId == null) return;
                    c.Info($"step state at the end: {_stepState}");
                    c.Info($"step effects {ForgedSkill.PlayedCount - played}, last {ForgedSkill.LastSoleId} {ForgedSkill.LastEffectPath}; last player cast {ForgedSkill.LastPlayerCast}");
                    c.AssertEqual(stepId, ForgedSkill.LastSoleId, "the forged step played its effect");
                    c.AssertEqual(stepBook.EffectPath, ForgedSkill.LastEffectPath, "the effect of the step book");
                    c.Assert(SkillForgeEvent.Instance.Insight > insight, $"comprehension points {insight} -> {SkillForgeEvent.Instance.Insight}");
                }, 4000)
                .Step("win", c => { if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("restore", c =>
                {
                    ForgeFormula.Cfg.UnlockChance = chance;
                    ForgeBattle.AimOverride = null;
                    if (oldLeft != null) Il2CppWriteHelper.SetField(Player.data.unitData, "skillRight", oldLeft);
                    if (oldStep != null) Il2CppWriteHelper.SetField(Player.data.unitData, "step", oldStep);
                    if (passiveId != null) Il2CppWriteHelper.SetItem(Player.data.unitData.abilitys, 0, oldPassive ?? "");
                    if (hitId != null) Il2CppWriteHelper.SetItem(Player.data.unitData.abilitys, 1, oldPassive2 ?? "");
                    var now = SkillForgeEvent.Instance.Unlocked.Count;
                    c.Info($"effects comprehended in the battle: {now - unlocked} (last {SkillForgeEvent.LastComprehended})");
                    c.Assert(now > unlocked, "effects shown by martial arts in the battle were comprehended (chance raised for the test)");
                    c.Assert(ForgeBattle.Active.Count == 0, "no cast left after the battle");
                    c.Assert(OnMap, "player back on the world map");
                }, 1000);
        }

        /// <summary>Damage the player dealt in this battle (ModBattleEvent statistics).</summary>
        private static long Dealt() => ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Damage));

        /// <summary>The opponent kept alive (NotDie; its HP not refilled: the damage is measured) and placed 2.5 in front of the player.</summary>
        private static void Close(UnitCtrlBase u)
        {
            if (u != null && !u.isDie) BattleHelper.KeepAlive(u);
            var p = ModBattleEvent.PlayerUnit;
            if (u != null && !u.isDie && p != null)
                u.MoveUnit((UnityEngine.Vector2)p.transform.position + new UnityEngine.Vector2(2.5f, 0f));
        }

        /// <summary>A unit kept alive and full (NotDie, hp refilled).</summary>
        private static void ProtectUnit(UnitCtrlBase u)
        {
            if (u == null || u.isDie) return;
            BattleHelper.KeepAlive(u);
            u.data.hp = u.data.maxHP.value;
        }

        /// <summary>Damage of the game's attack under which it missed (TB-03 once: 13 against 189 forged).</summary>
        private const long MIN_NATIVE_DAMAGE = 60;

        private static int _stepTries, _nativeTries, _attackTries, _shotsAt;
        private static string _stepState, _attackState;

        /// <summary>State of the player's forged spell while the test tries to cast it.</summary>
        private static string AttackState(ForgedBook book, string skillId, int tries, int shotsAt)
        {
            var p = ModBattleEvent.PlayerUnit;
            var patch = $"shots seen {SkillForgePatches.SkillAttackCreatePatch.Calls - shotsAt} (last {SkillForgePatches.SkillAttackCreatePatch.LastSoleId}, player {SkillForgePatches.SkillAttackCreatePatch.LastByPlayer})";
            if (p?.data == null) return $"tries {tries}, no player unit; {patch}";
            ForgePassives.Fires.TryGetValue(ForgeTriggerEnum.OnHit, out var hitFires);
            return $"tries {tries}; {patch}; right slot {(Player.data.unitData.skillRight == skillId ? "the forged spell" : Player.data.unitData.skillRight)}; " +
                $"cooling {(book != null && ForgeBattle.IsCooling(p, book))}, refused {ForgeBattle.Refused}, unpaid {ForgeBattle.Unpaid}, failed {ForgeBattle.Fizzled}; " +
                $"mp {p.data.mp}/{p.data.maxMP.value}, hp {p.data.hp}/{p.data.maxHP.value}; heart art 'when hit' fires {hitFires}, last player cast {ForgeBattle.LastSoleId} by {ForgeBattle.LastCaster}";
        }

        private static UnitCtrlPlayer Player0() => ModBattleEvent.PlayerUnit?.TryCast<UnitCtrlPlayer>();
    }
}
