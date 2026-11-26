using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Linq;
using Vector2 = UnityEngine.Vector2;
using static MOD_rLvJjS.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static MOD_rLvJjS.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-07 (ForgeStatuses / ForgeBattle / manuals on a real boss, battle started by code): in a duel, a boss of the game
    /// (a monster whose config makes it a BOSS: not a monster taken as one, as in TB-04) is called on the enemy side. A
    /// forged hit on it is not under the cap of the cultivators (its HP lost is only reported: a hit made by a test is taken
    /// off by the defense of the boss), a stun on it lasts less (BossControlFactor) or, when the game protects it, slows
    /// it; killed by the player it leaves a manual (chance 100 % for the test).
    /// </summary>
    public class TB07_RealBoss : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TB-07";

        /// <summary>Bosses of the game config (BattleUnitBase type 3, plain, not immortal), tried in this order: the first the
        /// game makes a BOSS is used (Lacerated Spirit in Lei Ze, Camp Leader, Maid Xuefang, Blood Puppet King, Monster Slayer,
        /// Snow Woman).</summary>
        private static readonly int[] BOSSES = { 20052, 20053, 20054, 2000221, 2000202, 3100055 };

        /// <summary>The value of a forged hit is a power (x the attack of the caster / 10000), not HP: the power of a hit of
        /// a third of the boss's HP + its defense (it does not kill it).</summary>
        private static long PowerFor(UnitCtrlBase p, UnitCtrlBase boss) =>
            Math.Max(1L, (boss.data.maxHP.value / 3L + boss.data.defense.value) * 10000L / Math.Max(1, p.data.attack.value));

        public Scenario Create()
        {
            WorldUnitBase npc = null;
            ForgedBook book = null;
            UnitCtrlBase boss = null;
            int bossId = 0, hpBefore = 0, capped = 0;
            return new Scenario { Id = "TB-07", Feature = "ForgeStatuses", Title = "A real boss of the game: forged hits, control, manual drop", Overlay = false }
                .Step("prepare", c =>
                {
                    book = Forge(c, ForgeFormula.SKILL_RIGHT, TestEffect("explosion"), ForgePatternEnum.Strike, s => { s.Hits = 1; s.Radius = 3f; });
                })
                .Step("start duel", c =>
                {
                    npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC to fight")) return;
                    StartRealDuel(npc);
                })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return npc == null || InBattle; }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || StartBattle(); }, 60000, 1000)
                .Step("boss called", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null) return;
                    var foe = BattleUnitOf(npc);
                    if (foe != null) BattleHelper.KeepAlive(foe);
                    foreach (var id in BOSSES)
                    {
                        var m = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(id, (Vector2)p.transform.position + new Vector2(4f, 1f), UnitType.Monst, 10);
                        if (m == null) { c.Info($"{id}: not made"); continue; }
                        if (m.IsBoss()) { boss = m; bossId = id; break; }
                        c.Info($"{id}: monster type {m.data?.TryCast<UnitDataMonst>()?.monstType}, not a boss");
                        m.Die(false, new MartialTool.HitData(m, null, 0, 0, 0));
                    }
                    if (!c.Assert(boss != null, "a boss of the game in the battle (its config makes it a BOSS)")) return;
                    boss.DelState(UnitStateType.Invincible);
                    c.Info($"boss {bossId}: hp {boss.data.hp}/{boss.data.maxHP.value}, defense {boss.data.defense.value}, grade {boss.GetGradeLvl()}, enemy of the player {p.IsEnemy(boss)}");
                    c.Assert(p.IsEnemy(boss), "the boss is an enemy of the player");
                }, 1500)
                .Step("forged hit on the boss", c =>
                {
                    // measured only: a hit made by a test (a HitData without a martial art of the game) is taken off by the
                    // defense of a boss called at level 10 (and mostly of the duel opponent too): see docs 05-Backlog
                    var p = ModBattleEvent.PlayerUnit;
                    if (boss == null || boss.isDie || p == null || book == null) return;
                    hpBefore = boss.data.hp;
                    capped = ForgeBattle.CappedHits;
                    ForgeBattle.Hit(p, boss, book.Stages[0], PowerFor(p, boss), book);
                    c.AssertEqual(capped, ForgeBattle.CappedHits, "a boss is not under the cap of the cultivators");
                }, 600)
                .Step("hit result", c =>
                {
                    if (boss == null) return;
                    c.Info($"forged hit of power {PowerFor(ModBattleEvent.PlayerUnit, boss)}: boss hp {hpBefore} -> {boss.data.hp} (measured, not checked)");
                }, 100)
                .Step("control of the boss", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (boss == null || boss.isDie || p == null) return;
                    var stage = new ForgeStage { Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Stun, StatusChance = 100, StatusSec = 2f };
                    var controlled = ForgeStatuses.BossControlled;
                    var slowed = ForgeStatuses.BossSlowed;
                    var immune = boss.IsControlImmune();
                    ForgeStatuses.Apply(p, boss, stage, 100);
                    c.Info($"control immune (game) {immune}: controlled {ForgeStatuses.BossControlled - controlled}, slowed {ForgeStatuses.BossSlowed - slowed}");
                    if (immune) c.Assert(ForgeStatuses.BossSlowed > slowed, "a protected boss is slowed instead");
                    else c.Assert(ForgeStatuses.BossControlled > controlled && boss.IsState(UnitStateType.LoseControl), $"the boss is stunned, for a shorter time (x{ForgeFormula.Cfg.BossControlFactor})");
                }, 800)
                .Step("boss killed: manual", c =>
                {
                    if (boss == null) return;
                    SkillForgeEvent.ManualChanceOverride = 1f;
                    var dropped = SkillForgeEvent.ManualsDropped;
                    var bag = SkillForgeEvent.ManualsInBag().Count;
                    boss.DelState(UnitStateType.NotDie);
                    PlayerKill(boss);
                    SkillForgeEvent.ManualChanceOverride = null;
                    c.Info($"boss dead {boss.isDie}, manual {SkillForgeEvent.LastManual}");
                    c.Assert(boss.isDie, "the boss is dead");
                    c.Assert(SkillForgeEvent.ManualsDropped > dropped && SkillForgeEvent.ManualsInBag().Count == bag + 1, "the boss killed by the player leaves a manual");
                }, 1500)
                .Step("win", c => { if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("restore", c =>
                {
                    SkillForgeEvent.ManualChanceOverride = null;
                    c.Assert(ForgeStatuses.Count == 0, "no status left after the battle");
                    c.Assert(OnMap, "player back on the world map");
                }, 1000);
        }
    }
}
