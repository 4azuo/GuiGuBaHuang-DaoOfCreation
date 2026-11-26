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
    /// basis) and casts a fire spell of one projectile with five builds: as that NPC, MP empty, no basis of the player, a hit of
    /// value 1 (what the mods add to any hit), as that NPC with the cap of a cast. Each build: the median of 3 hits that took HP. Reported per hit:
    /// the value of the forged hit, what the game passes on, after Taoist (when loaded), what the target lost. The ratio
    /// lost / value is the estimate on a target (SkillForgeEvent.LandedRatio).
    /// </summary>
    public class TB06_DamageByRealm : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TB-06";

        private static readonly string[] BUILDS = { "as an NPC", "MP empty", "no basis", "value 1", "capped" };
        /// <summary>Hits that took HP wanted for each build, most tries for them.</summary>
        private const int WANTED = 3, TRIES = 25;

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
                        // the opponent never dies (NotDie: a hit may take all its HP)
                        BattleHelper.KeepAlive(f);
                        var maxHp = f.data.maxHP.value;
                        var mul = ForgeFormula.Cfg.HitCapMul;
                        // the builds in turn, again and again, until each has WANTED hits that took HP (a hit evaded or nullified by
                        // the mods is counted apart); the median of them is the measure. No crit of the player (random)
                        var got = BUILDS.Select(_ => new List<int[]>()).ToArray();
                        var missed = new int[BUILDS.Length];
                        var crit = p.data.crit.baseValue;
                        p.data.crit.baseValue = 0;
                        for (var t = 0; t < TRIES && got.Any(x => x.Count < WANTED); t++)
                            for (var i = 0; i < BUILDS.Length; i++)
                            {
                                var b = (i + t) % BUILDS.Length;
                                if (got[b].Count >= WANTED) continue;
                                Build(p, model, b);
                                f.data.hp = f.data.maxHP.value;
                                f.data.mp = f.data.maxMP.value;
                                f.MoveUnit((UnityEngine.Vector2)p.transform.position + new UnityEngine.Vector2(2.5f, 0f));
                                var hp = f.data.hp;
                                var value = b == 3 ? 1 : ForgeFormula.PerHit(ForgeFormula.Budget(realm, book.MartialType, book.Level, book.Fused), book.Stages, book.Stages[0]);
                                ForgeFormula.Cfg.HitCapMul = b == 4 ? mul : 0f;
                                try { ForgeBattle.Hit(p, f, book.Stages[0], value, book); }
                                finally { ForgeFormula.Cfg.HitCapMul = mul; }
                                var lost = hp - f.data.hp;
                                var steps = TaoistLastDealt();
                                if (lost <= 0) { missed[b]++; continue; }
                                got[b].Add(new[] { (int)value, steps?.FirstOrDefault().Value ?? lost, steps?.LastOrDefault().Value ?? lost, lost });
                            }
                        p.data.crit.baseValue = crit;
                        if (got.All(x => x.Count == 0))
                        {
                            // a target no hit gets through (the mods nullify every one): no measure at this realm, not a fault of the hits
                            var last = TaoistLastDealt();
                            c.Info($"realm {realm}: {foe.GetName()} takes no hit ({missed.Sum()} nullified / evaded; last steps {(last == null ? "-" : string.Join(" -> ", last.Select(x => $"{x.Key} {x.Value}")))}; invincible {f.IsState(UnitStateType.Invincible)}): no measure");
                            return;
                        }
                        for (var b = 0; b < BUILDS.Length; b++)
                        {
                            if (!c.Assert(got[b].Count > 0, $"realm {realm}, {BUILDS[b]}: a hit took HP ({got[b].Count} hits, {missed[b]} evaded / nullified)")) continue;
                            var m = got[b].OrderBy(x => x[3]).ElementAt(got[b].Count / 2);
                            line.Add($"{BUILDS[b]}: value {m[0]} -> game {m[1]} (x{(m[0] > 0 ? m[1] / (double)m[0] : 0):0.00}) -> Taoist {m[2]}, lost {m[3]}{(m[3] >= maxHp ? " (all its HP)" : "")}, {(int)Math.Ceiling(maxHp / (double)m[3])} hit(s) to kill; {missed[b]} missed");
                            if (b == 0) table.Add($"realm {realm}: attack {p.data.attack.value}, foe attack {f.data.attack.value}, def {f.data.defense.value}, resistance {f.data.magicFree.value}, max HP {maxHp}; value {m[0]} -> game {m[1]} -> Taoist {m[2]}; lost {m[3]}, {(int)Math.Ceiling(maxHp / (double)m[3])} hit(s) to kill");
                            if (b == 4)
                            {
                                var cap = maxHp * ForgeFormula.HitCap(book.MartialType, book.Level, book.Fused, book.Boosts, p.GetGradeLvl() - f.GetGradeLvl());
                                c.Assert(got[b].All(x => x[3] <= cap * 1.15 + 2), $"realm {realm}: capped, at most {cap:0} HP of {maxHp} ({string.Join(", ", got[b].Select(x => x[3]))}; realms {p.GetGradeLvl()} / {f.GetGradeLvl()})");
                            }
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
                    c.Assert(table.Count >= 5, $"measured at {table.Count} realms (5 at least)");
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
