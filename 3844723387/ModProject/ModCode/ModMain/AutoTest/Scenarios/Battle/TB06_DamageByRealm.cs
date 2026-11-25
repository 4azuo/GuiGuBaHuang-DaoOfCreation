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
using static MOD_rLvJjS.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static MOD_rLvJjS.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-06 (ForgeBattle, measures): the damage of a forged hit realm by realm (1..10, the realms that have NPCs). At each
    /// realm, a duel with an NPC of that realm; the player takes the realm and the numbers of another NPC of it (attack, MP,
    /// basis) and casts a fire spell of one projectile with three builds: as that NPC, MP empty, no basis. Reported per hit:
    /// the value of the forged hit, what the game passes on, after Taoist (when loaded), what the target lost. The ratio
    /// lost / value is the estimate on a target (SkillForgeEvent.LandedRatio).
    /// </summary>
    public class TB06_DamageByRealm : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TB-06";

        private static readonly string[] BUILDS = { "as an NPC", "MP empty", "no basis" };

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            ForgedBook book = null;
            int grade0 = 0;
            var table = new List<string>();
            var sc = new Scenario { Id = "TB-06", Feature = "ForgeBattle", Title = "Damage of a forged hit realm by realm", Overlay = false }
                .Step("prepare", c =>
                {
                    book = Forge(c, ForgeFormula.SKILL_RIGHT, EffectOf("fire"), ForgePatternEnum.Projectile, s => { s.Count = 1; s.Range = 14; s.Speed = 14; });
                    grade0 = Player.GetProperty<int>(UnitPropertyEnum.GradeID);
                    c.Info($"Taoist loaded: {ForgeFormula.TaoistLoaded}; realms with 2+ NPCs: {string.Join(", ", Enumerable.Range(1, 10).Where(r => Npcs.Count(x => !x.isDie && x.GetGradeLvl() == r) >= 2))}");
                }, 300);
            for (var r = 1; r <= 10; r++)
            {
                var realm = r;
                WorldUnitBase foe = null, model = null;
                sc = sc
                    .Step($"realm {realm}", c =>
                    {
                        foe = null;
                        if (book == null) return;
                        var npcs = Npcs.Where(x => !x.isDie && x.GetGradeLvl() == realm).ToList();
                        if (npcs.Count < 2) { c.Info($"realm {realm}: fewer than 2 NPCs, skipped"); return; }
                        model = npcs[0];
                        foe = npcs[1];
                        var phase = g.conf.roleGrade._allConfList.ToArray().FirstOrDefault(x => x.grade == realm);
                        if (phase != null) Player.SetProperty<int>(UnitPropertyEnum.GradeID, phase.id);
                        StartRealDuel(foe);
                    }, 300)
                    .Wait($"realm {realm} battle", c => { if (foe == null) return true; StartBattle(); ProtectPlayer(); return InBattle && StartBattle(); }, 90000, 1000)
                    .Step($"realm {realm} hits", c =>
                    {
                        var p = ModBattleEvent.PlayerUnit;
                        var f = foe == null ? null : BattleUnitOf(foe);
                        if (foe == null || !InBattle || p == null || f == null) return;
                        var line = new List<string>();
                        // the opponent never dies (NotDie: a hit may take all its HP); the hits nullified first by Taoist
                        // (its Nullify charges) spent before the measures
                        BattleHelper.KeepAlive(f);
                        var perHit0 = ForgeFormula.PerHit(ForgeFormula.Budget(p.data.attack.value, book.MartialType, book.Level, book.Fused), book.Stages, book.Stages[0]);
                        for (var w = 0; w < 5; w++)
                        {
                            var hp0 = f.data.hp;
                            ForgeBattle.Hit(p, f, book.Stages[0], perHit0);
                            if (f.data.hp < hp0) break;
                        }
                        var maxHp = f.data.maxHP.value;
                        for (var b = 0; b < BUILDS.Length; b++)
                        {
                            Build(p, model, b);
                            f.data.hp = f.data.maxHP.value;
                            f.MoveUnit((UnityEngine.Vector2)p.transform.position + new UnityEngine.Vector2(2.5f, 0f));
                            var hp = f.data.hp;
                            var dealt = ForgeBattle.DamageDone;
                            var hits = ForgeBattle.HitCount;
                            // the hit by code at once: a strike on the target would not miss; a projectile flies (see the next step)
                            ForgeBattle.Hit(p, f, book.Stages[0], ForgeFormula.PerHit(ForgeFormula.Budget(p.data.attack.value, book.MartialType, book.Level, book.Fused), book.Stages, book.Stages[0]));
                            var value = ForgeBattle.DamageDone - dealt;
                            var lost = hp - f.data.hp;
                            var steps = TaoistLastDealt();
                            var game = steps?.FirstOrDefault().Value ?? lost;
                            var taoist = steps?.LastOrDefault().Value ?? lost;
                            var toKill = lost > 0 ? (int)Math.Ceiling(maxHp / (double)lost) : 0;
                            line.Add($"{BUILDS[b]}: value {value} -> game {game} (x{(value > 0 ? game / (double)value : 0):0.00}) -> Taoist {taoist}, lost {lost}{(lost >= maxHp ? " (all its HP)" : "")}, {toKill} hit(s) to kill");
                            if (b == 0) table.Add($"realm {realm}: attack {p.data.attack.value}, MP {p.data.mp}/{p.data.maxMP.value}; foe def {f.data.defense.value}, max HP {maxHp}; value {value} -> game {game} -> Taoist {taoist}; lost {lost}, {toKill} hit(s) to kill");
                            c.Assert(ForgeBattle.HitCount > hits, $"realm {realm}, {BUILDS[b]}: the hit landed");
                        }
                        c.Info($"realm {realm} ({model.GetName()} -> {foe.GetName()}): {string.Join(" | ", line)}");
                    }, 500)
                    .Step($"realm {realm} end", c => { if (foe != null && InBattle) EndBattle(true); }, 1500)
                    .Wait($"realm {realm} map", c => foe == null || LeaveBattle(), 90000, 2000);
            }
            return sc
                .Step("summary", c =>
                {
                    foreach (var t in table) c.Info(t);
                    c.Assert(table.Count > 0, "measured at one realm at least");
                })
                .Step("restore", c => { if (grade0 > 0) Player.SetProperty<int>(UnitPropertyEnum.GradeID, grade0); }, 500);
        }

        /// <summary>The player in a battle with the numbers of an NPC (attack, MP, basis), MP emptied, or without basis.</summary>
        private static void Build(UnitCtrlBase p, WorldUnitBase model, int build)
        {
            var d = p.data.TryCast<UnitDataHuman>();
            if (d == null || model == null) return;
            d.attack.baseValue = model.GetDynProperty(UnitDynPropertyEnum.Attack).value;
            d.maxMP.baseValue = Math.Max(1, model.GetDynProperty(UnitDynPropertyEnum.MpMax).value);
            d.mp = build == 1 ? 0 : d.maxMP.value;
            // in the method: Create() must not touch the types of the game (unit tests)
            var basis = new[]
            {
                UnitDynPropertyEnum.BasisBlade, UnitDynPropertyEnum.BasisSpear, UnitDynPropertyEnum.BasisSword, UnitDynPropertyEnum.BasisFist,
                UnitDynPropertyEnum.BasisPalm, UnitDynPropertyEnum.BasisFinger, UnitDynPropertyEnum.BasisFire, UnitDynPropertyEnum.BasisFroze,
                UnitDynPropertyEnum.BasisThunder, UnitDynPropertyEnum.BasisWind, UnitDynPropertyEnum.BasisEarth, UnitDynPropertyEnum.BasisWood,
            };
            foreach (var e in basis)
            {
                var v = build == 2 ? 0 : model.GetDynProperty(e).value;
                (d.GetValue(e.PropName) as DynInt).baseValue = v;
            }
        }

        private static List<KeyValuePair<string, int>> TaoistLastDealt()
        {
            try
            {
                var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("MOD_nE7UL2.Mod.DamageInfo", false)).FirstOrDefault(x => x != null);
                var hit = t?.GetProperty("LastDealt")?.GetValue(null);
                var steps = hit?.GetType().GetProperty("Steps")?.GetValue(hit) as List<Tuple<string, int>>;
                return steps?.Select(x => new KeyValuePair<string, int>(x.Item1, x.Item2)).ToList();
            }
            catch { return null; }
        }
    }
}
