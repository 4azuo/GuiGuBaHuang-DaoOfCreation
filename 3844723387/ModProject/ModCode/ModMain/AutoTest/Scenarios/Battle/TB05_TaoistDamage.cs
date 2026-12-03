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
using static MOD_rLvJjS.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static MOD_rLvJjS.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-05 (ForgeBattle with Taoist, skipped without it): the damage of forged hits through the damage pipeline of
    /// Taoist (BattleModifyEvent, its steps read from DamageInfo.LastDealt): a fire spell of one projectile cast by the game
    /// (its weapon type / element: fire; the martial art of the game as skillBase: Taoist counts its mastery), its burn
    /// ticks, the same spell with 5 projectiles; the numbers of each step are reported (what Taoist adds to a forged hit).
    /// </summary>
    public class TB05_TaoistDamage : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TB-05";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            WorldUnitBase npc = null;
            ForgedBook oneBook = null, fiveBook = null, plainBook = null;
            string oneId = null, oldRight = null;
            long dealt = 0;
            int hitsBefore = 0, skillHits = 0, fireMagic = 0;
            var notes = new List<string>();
            return new Scenario { Id = "TB-05", Feature = "ForgeBattle", Title = "Forged hits through the damage pipeline of Taoist", Overlay = false }
                .Step("prepare", c =>
                {
                    if (!ForgeFormula.TaoistLoaded) { c.Skip("Taoist is not loaded"); return; }
                    var fire = EffectOf("fire");
                    fireMagic = ForgeFormula.HitTypes(fire?.Element).Value;
                    oneBook = Forge(c, ForgeFormula.SKILL_RIGHT, fire, ForgePatternEnum.Projectile, s =>
                    {
                        s.Count = 1; s.Range = 14; s.Speed = 14;
                        s.Status = ForgeStatusEnum.Burn; s.StatusChance = 100; s.StatusSec = 3f; s.StatusTickMs = 500;
                    });
                    // an effect of no root (light, dark, spirit...): a hit of no kind, the game needs one
                    var plain = EffectCatalogHelper.All.FirstOrDefault(x => x.Kind == "Skill" && !x.Loop && x.DurationMs > 300 && EffectCatalogHelper.IsForgeable(x)
                        && ForgeFormula.HitTypes(x.Element).Key == 0 && ForgeFormula.HitTypes(x.Element).Value == 0 && ForgeFormula.AllowedPatterns(x).Contains(ForgePatternEnum.Projectile));
                    if (plain != null) plainBook = Forge(c, ForgeFormula.SKILL_RIGHT, plain, ForgePatternEnum.Projectile, s => { s.Count = 1; s.Range = 14; s.Speed = 14; });
                    fiveBook = Forge(c, ForgeFormula.SKILL_RIGHT, fire, ForgePatternEnum.Projectile, s => { s.Count = 5; s.SpreadDeg = 10; s.Range = 14; s.Speed = 14; });
                    var learnt = oneBook == null ? null : Learn(c, oneBook);
                    if (learnt == null) return;
                    oneId = learnt.data.soleID;
                    oneBook = SkillForgeEvent.GetBook(oneId);
                    oldRight = Player.data.unitData.skillRight;
                    Il2CppWriteHelper.SetField(Player.data.unitData, "skillRight", oneId);
                    npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    c.Assert(npc != null, "an NPC to fight");
                    c.Info($"fire spell {oneBook?.EffectPath}; points 1 projectile {(oneBook == null ? 0 : ForgeFormula.Points(oneBook.MartialType, oneBook.Stages))}, 5 projectiles {(fiveBook == null ? 0 : ForgeFormula.Points(fiveBook.MartialType, fiveBook.Stages))} (Taoist x{ForgeFormula.ExtraHitMul:0.#} an extra hit)");
                }, 500)
                .Step("start duel", c => { if (npc != null && oneId != null) StartRealDuel(npc); })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return npc == null || oneId == null || InBattle; }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || oneId == null || StartBattle(); }, 60000, 1000)
                .Step("cast by the game", c =>
                {
                    // the spell cast as the game casts it (SkillAttack.Create replaced: the hit counts as that martial art)
                    var p = ModBattleEvent.PlayerUnit?.TryCast<UnitCtrlPlayer>();
                    var foe = BattleUnitOf(npc);
                    if (!InBattle || p == null || foe == null) return;
                    BattleHelper.KeepAlive(foe);
                    foe.MoveUnit((UnityEngine.Vector2)p.transform.position + new UnityEngine.Vector2(3f, 0f));
                    p.data.mp = p.data.maxMP.value;
                    ForgeBattle.AimOverride = foe.transform.position;
                    hitsBefore = ForgeBattle.HitCount;
                    dealt = ForgeBattle.DamageDone;
                    skillHits = ForgeBattle.SkillHits;
                    p.CreateSkillAttack(MartialType.SkillRight);
                }, 1500)
                .Step("one hit", c =>
                {
                    if (!InBattle || oneId == null) return;
                    c.Assert(ForgeBattle.HitCount > hitsBefore, "the projectile hit");
                    c.AssertEqual(fireMagic, ForgeBattle.LastHitMagic, "the element of the hit: the first root of the effect (Taoist adds that basis)");
                    c.Assert(ForgeBattle.SkillHits > skillHits, "the hit counts as the martial art of the game (skillBase: Taoist adds its mastery)");
                    Report(c, notes, "1 projectile", ForgeBattle.DamageDone - dealt);
                }, 300)
                .Step("burn ticks", c =>
                {
                    if (!InBattle || oneId == null) return;
                    c.Info($"burn: {ForgeStatuses.Ticks} ticks, {ForgeStatuses.TickDamage} damage before Taoist");
                    Report(c, notes, "1 burn tick", 0);
                }, 2500)
                .Step("five projectiles", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    var foe = BattleUnitOf(npc);
                    if (!InBattle || p == null || foe == null || fiveBook == null) return;
                    BattleHelper.KeepAlive(foe);
                    p.data.mp = p.data.maxMP.value;
                    hitsBefore = ForgeBattle.HitCount;
                    dealt = ForgeBattle.DamageDone;
                    skillHits = ForgeBattle.SkillHits;
                    ForgeBattle.AimOverride = null;
                    var sim = ForgeBattle.Cast(p, fiveBook, p.transform.position, (UnityEngine.Vector2)foe.transform.position - (UnityEngine.Vector2)p.transform.position);
                    c.Info($"5 projectiles cast: {(sim != null ? "yes" : $"no (refused {ForgeBattle.Refused}, unpaid {ForgeBattle.Unpaid})")}");
                }, 2500)
                .Step("five hits", c =>
                {
                    if (!InBattle || fiveBook == null) return;
                    var n = ForgeBattle.HitCount - hitsBefore;
                    c.Info($"5 projectiles: {n} hits, {ForgeBattle.DamageDone - dealt} damage before Taoist");
                    Report(c, notes, "1 of 5 projectiles", (ForgeBattle.DamageDone - dealt) / Math.Max(1, n));
                    c.AssertEqual(skillHits, ForgeBattle.SkillHits, "cast by code: no martial art of the game behind it");
                    c.Info("summary: " + string.Join(" | ", notes));
                }, 300)
                .Step("hit of no kind", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    var foe = BattleUnitOf(npc);
                    if (!InBattle || p == null || foe == null || plainBook == null) return;
                    BattleHelper.KeepAlive(foe);
                    p.data.mp = p.data.maxMP.value;
                    hitsBefore = ForgeBattle.HitCount;
                    ForgeBattle.Cast(p, plainBook, p.transform.position, (UnityEngine.Vector2)foe.transform.position - (UnityEngine.Vector2)p.transform.position);
                }, 2000)
                .Step("hit of no kind landed", c =>
                {
                    if (!InBattle || plainBook == null) return;
                    c.Info($"{plainBook.EffectPath} ({string.Join(", ", EffectCatalogHelper.Find(plainBook.EffectPath)?.Element ?? new List<string>())}): {ForgeBattle.HitCount - hitsBefore} hit(s), weapon {ForgeBattle.LastHitWeapon}, element {ForgeBattle.LastHitMagic}");
                    c.Assert(ForgeBattle.HitCount > hitsBefore, "a hit of no kind lands (the game gets a kind: no error)");
                    c.AssertEqual(ForgeBattle.NO_KIND_MAGIC, ForgeBattle.LastHitMagic, "cast by code (no martial art of the game): fire");
                }, 300)
                .Step("pipeline probe", c =>
                {
                    // what the game makes of a hit value before Taoist: plain hits of 100 / 1000 / 10000, with the opponent's
                    // defense, then with none (the first step of Taoist's pipeline = what the game passes on)
                    var p = ModBattleEvent.PlayerUnit;
                    var foe = BattleUnitOf(npc);
                    if (!InBattle || p == null || foe == null) return;
                    BattleHelper.KeepAlive(foe);
                    var def = foe.data.defense.baseValue;
                    c.Info($"opponent defense {foe.data.defense.value} (base {def}), hp {foe.data.hp}/{foe.data.maxHP.value}; player attack {p.data.attack.value}");
                    // one by one: defense, resistance (magicFree / phycicalFree), the crit of the player; each measured on 3 values
                    var free = foe.data.magicFree.baseValue;
                    var crit = p.data.crit.baseValue;
                    var rate = p.data.critRateAdd.baseValue;
                    c.Info($"opponent magicFree {foe.data.magicFree.value}, phycicalFree {foe.data.phycicalFree.value}, guard {foe.data.guard.value}/{foe.data.guardValue.value}, basisFire {foe.data.basisFire.value}, grade {foe.data.grade.value}; player crit {p.data.crit.value}/{p.data.critValue.value}, critRateAdd {p.data.critRateAdd.value}, basisFire {p.data.basisFire.value}, skillDmg {p.data.skillDmg.value}, grade {p.data.grade.value}");
                    double Ratio(string what)
                    {
                        var line = new List<string>();
                        var ratios = new List<double>();
                        foreach (var v in new[] { 1000, 10000, 10000, 10000, 100000 })
                        {
                            foe.data.hp = foe.data.maxHP.value;
                            var hd = new MartialTool.HitData(p, null, 0, 1, v);
                            MartialTool.HitDanagePow(hd, foe);
                            var first = TaoistLastDealt()?.FirstOrDefault().Value ?? 0;
                            if (first <= 0) continue;
                            ratios.Add(first / (double)v);
                            line.Add($"{v} -> {first}{(hd.isCrit ? " crit" : "")}{(hd.isDissolve ? " dissolve" : "")} (coefficient {hd.basCoefficient:0.##})");
                        }
                        var low = ratios.Count == 0 ? 0 : ratios.Min();
                        c.Info($"{what}: {string.Join(" | ", line)}: at least x{low:0.000}");
                        return low;
                    }
                    var plainRatio = Ratio("as it is");
                    p.data.crit.baseValue = 0;
                    p.data.critRateAdd.baseValue = 0;
                    Ratio("no crit");
                    foe.data.defense.baseValue = 0;
                    var noDefRatio = Ratio("no crit, no defense");
                    foe.data.magicFree.baseValue = 0;
                    var bareRatio = Ratio("no crit, no defense, no resistance");
                    foe.data.defense.baseValue = def;
                    Ratio("no crit, no resistance");
                    foe.data.magicFree.baseValue = free;
                    p.data.crit.baseValue = crit;
                    p.data.critRateAdd.baseValue = rate;
                    foreach (var fac in new[] { 0, 1, 10, 100 })
                    {
                        // the share the defense takes, by the attack of the player
                        var atk = p.data.attack.baseValue;
                        p.data.attack.baseValue = Math.Max(1, atk * fac);
                        Ratio($"attack x{fac} ({p.data.attack.value})");
                        p.data.attack.baseValue = atk;
                    }
                    c.Assert(plainRatio > 0 && bareRatio > 0, $"the game passes on x{plainRatio:0.000}; x{noDefRatio:0.000} without defense; x{bareRatio:0.000} without defense and resistance");
                    foe.data.defense.baseValue = def;
                }, 500)
                .Step("win", c => { ForgeBattle.AimOverride = null; if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map", c => oneId == null || LeaveBattle(), 90000, 2000)
                .Step("restore", c =>
                {
                    ForgeBattle.AimOverride = null;
                    if (oneId != null) Il2CppWriteHelper.SetField(Player.data.unitData, "skillRight", oldRight ?? "");
                }, 500);
        }

        /// <summary>The steps of the last hit the player dealt through Taoist's pipeline (DamageInfo.LastDealt, read by reflection).</summary>
        private static void Report(AutoTestContext c, List<string> notes, string what, long before)
        {
            var steps = TaoistLastDealt();
            if (steps == null) { c.Skip($"{what}: no hit recorded by Taoist"); return; }
            var text = string.Join(" -> ", steps.Select(x => $"{x.Key} {x.Value}"));
            c.Info($"{what} (DOC {before}): {text}");
            var first = steps.FirstOrDefault().Value;
            var last = steps.LastOrDefault().Value;
            notes.Add($"{what}: {first} -> {last} (x{(first > 0 ? last / (double)first : 0):0.0})");
            c.Assert(steps.Count >= 2, $"{what}: the steps of Taoist's pipeline recorded");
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
            catch (Exception ex) { DebugHelper.WriteLine($"TB-05: Taoist DamageInfo: {ex.Message}"); return null; }
        }
    }
}
