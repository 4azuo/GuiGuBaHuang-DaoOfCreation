using ModLib.AutoTest;
using System;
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
        public Scenario Create()
        {
            WorldUnitBase npc = null;
            ForgedBook skillBook = null, stepBook = null, passiveBook = null, hitBook = null, stanceBook = null, summonBook = null;
            string skillId = null, stepId = null, oldLeft = null, oldStep = null, passiveId = null, oldPassive = null, hitId = null, oldPassive2 = null;
            int startFires = 0, hitFires = 0, stanceAtk = 0, stances = 0, summons = 0;
            int casts = 0, hits = 0, played = 0, insight = 0, unlocked = 0, enemyHp = 0;
            long damage = 0, dealt = 0, nativeDmg = 0;
            float chance = 0;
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
                        slots[0] = passiveId;
                        slots[1] = hitId;
                        c.Info($"heart arts in slots 1-2 of {slots.Length}: {passiveId} (battle start, {passiveBook.EffectPath}), {hitId} (when hit, {hitBook.EffectPath})");
                    }
                    ForgePassives.Fires.TryGetValue(ForgeTriggerEnum.BattleStart, out startFires);
                    ForgePassives.Fires.TryGetValue(ForgeTriggerEnum.OnHit, out hitFires);
                    // a stance (semi-active) and a summon, cast directly in the battle
                    stanceBook = Forge(c, ForgeFormula.SKILL_RIGHT, EffectFor(ForgeFormula.ABILITY), ForgePatternEnum.Stance, s => { s.AttackPercent = 30; s.HealPercent = 10; s.LifeMs = 8000; });
                    summonBook = Forge(c, ForgeFormula.ULTIMATE, TestEffect("summon"), ForgePatternEnum.Summon, s => { s.Count = 2; s.LifeMs = 10000; });
                    var a = skillBook == null ? null : Learn(c, skillBook);
                    var s2 = stepBook == null ? null : Learn(c, stepBook);
                    if (a == null || s2 == null) return;
                    skillId = a.data.soleID;
                    stepId = s2.data.soleID;
                    oldLeft = Player.data.unitData.skillRight;
                    oldStep = Player.data.unitData.step;
                    Player.data.unitData.skillRight = skillId;
                    Player.data.unitData.step = stepId;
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
                .Step("battle", c =>
                {
                    if (npc == null || !InBattle) return;
                    _nativeTries = 0;
                    _stepTries = 0;
                    casts = ForgeBattle.CastCount;
                    hits = ForgeBattle.HitCount;
                    damage = ForgeBattle.DamageDone;
                    played = ForgedSkill.PlayedCount;
                    var enemy = BattleUnitOf(npc);
                    enemyHp = enemy?.data?.hp ?? 0;
                    var p = ModBattleEvent.PlayerUnit;
                    ForgePassives.Fires.TryGetValue(ForgeTriggerEnum.BattleStart, out var started);
                    c.Info($"heart arts in the battle: {ForgePassives.Count}; battle start fires {started - startFires} (last {ForgePassives.LastFired})");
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
                    ProtectUnit(BattleUnitOf(npc));
                    dealt = Dealt();
                    hits = ForgeBattle.HitCount;
                    damage = ForgeBattle.DamageDone;
                    enemyHp = BattleUnitOf(npc)?.data?.hp ?? 0;
                }, 2500)
                .Wait("use attack", c =>
                {
                    if (skillId == null || !InBattle) return true;
                    if (ForgeBattle.CastCount > casts && ForgeBattle.LastPlayerSoleId == skillId) return true;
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
                    var enemy = BattleUnitOf(npc);
                    // HP lost by the opponent (the damage statistics of ModLib may miss hits)
                    var forged = Math.Max(Dealt() - dealt, enemyHp - (long)(enemy?.data?.hp ?? enemyHp));
                    var mul = ForgeFormula.TypeDamage(ForgeFormula.SKILL_RIGHT) / ForgeFormula.TypeDamage(ForgeFormula.SKILL_LEFT);
                    c.Info($"forged casts {ForgeBattle.CastCount - casts} (last {ForgeBattle.LastSoleId} by {ForgeBattle.LastCaster}), hits {ForgeBattle.HitCount - hits}, damage given {ForgeBattle.DamageDone - damage}, dealt (game statistics) {forged}; opponent hp {enemyHp} -> {enemy?.data?.hp}");
                    c.Info($"forged spell / game attack = {(nativeDmg > 0 ? (double)forged / nativeDmg : 0):0.##} (the spell multiplier is {mul:0.##} x the attack one)");
                    c.Info($"player casts {ForgeBattle.PlayerCasts}, NPC casts {ForgeBattle.NpcCasts}, refused by the cooldown {ForgeBattle.Refused}");
                    c.Assert(ForgeBattle.LastPlayerSoleId == skillId, "the forged attack replaced the shot of the game");
                    c.Assert(ForgeBattle.NpcCasts <= 15, $"NPC forged attacks held by the cooldown ({ForgeBattle.NpcCasts})");
                    c.Assert(ForgeBattle.HitCount > hits && ForgeBattle.DamageDone > damage, "its projectiles hit the opponent");
                    c.Assert(forged > 0, $"the opponent lost hp ({enemyHp} -> {enemy?.data?.hp})");
                    if (nativeDmg > 0 && forged > 0)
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
                    summons = ForgeBattle.SummonCount;
                    ForgeBattle.Cast(p, summonBook, p.transform.position, UnityEngine.Vector2.right);
                    c.Info($"monster {SummonCatalogHelper.NameOf(summonBook.Stages[0].SummonId)} ({summonBook.Stages[0].SummonId}) cast (it comes after its delay)");
                }, 1500)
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
                }, 1500)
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
                    if (oldLeft != null) Player.data.unitData.skillRight = oldLeft;
                    if (oldStep != null) Player.data.unitData.step = oldStep;
                    if (passiveId != null) Player.data.unitData.abilitys[0] = oldPassive ?? "";
                    if (hitId != null) Player.data.unitData.abilitys[1] = oldPassive2 ?? "";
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

        private static int _stepTries, _nativeTries;
        private static string _stepState;

        private static UnitCtrlPlayer Player0() => ModBattleEvent.PlayerUnit?.TryCast<UnitCtrlPlayer>();
    }
}
