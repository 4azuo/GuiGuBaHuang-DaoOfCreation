using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using System.Collections.Generic;
using System.Linq;

namespace UnitTests.DaoOfCreation
{
    /// <summary>
    /// Numbers of Dao Insight (ForgeFormula, default settings of ModStts): creation points (insight), statuses by element,
    /// flaws, conditions of the stages of a fusion.
    /// </summary>
    [TestClass]
    public class ForgeFormulaTests
    {
        private static ForgeStage Stage(ForgePatternEnum p = ForgePatternEnum.Projectile, int count = 3) =>
            new ForgeStage { EffectPath = "Effect\\Battle\\Skill\\test", Pattern = p, Count = count, Hits = 1 };

        private static EffectCatalogItem Effect(params string[] elements) =>
            new EffectCatalogItem { Path = "Effect\\Battle\\Skill\\test", Element = elements.ToList(), Usage = new List<string> { "projectile" }, Tags = new List<string>(), Ideas = new List<string>() };

        [TestMethod, Description("Creation points: kind + hits beyond the first; a status, power options add; flaws give back; at least 1")]
        public void Points_AddUpAndFlawsGiveBack()
        {
            var cfg = ForgeFormula.Cfg;
            var plain = ForgeFormula.Points(ForgeFormula.SKILL_LEFT, new[] { Stage() });
            Check.Eq(cfg.PointsSkillLeft + 2 * cfg.PointsPerExtraProjectile, plain, 0.05, "attack, 3 projectiles");

            var burn = Stage();
            burn.Status = ForgeStatusEnum.Burn;
            burn.StatusChance = 100;
            burn.StatusSec = cfg.Statuses["Burn"].DefaultSec;
            Check.Eq(plain + cfg.Statuses["Burn"].Points, ForgeFormula.Points(ForgeFormula.SKILL_LEFT, new[] { burn }), 0.05, "burn 100 % for its default time: its full points");
            burn.StatusChance = 30;
            Check.True(ForgeFormula.Points(ForgeFormula.SKILL_LEFT, new[] { burn }) < plain + cfg.Statuses["Burn"].Points, "a smaller chance needs fewer points");

            var boosts = new ForgeBoosts { MpPercent = 20 };
            Check.True(ForgeFormula.Points(ForgeFormula.SKILL_LEFT, new[] { Stage() }, boosts) > plain, "power options need points");

            var flaws = new[] { ForgeFlawEnum.Backlash, ForgeFlawEnum.Unstable };
            Check.Eq(plain - cfg.Flaws["Backlash"].Points - cfg.Flaws["Unstable"].Points, ForgeFormula.Points(ForgeFormula.SKILL_LEFT, new[] { Stage() }, null, flaws), 0.05, "flaws give points back");
            Check.Eq(1.0, ForgeFormula.Points(ForgeFormula.STEP, new[] { Stage() }, null, ForgeFormula.FLAWS), 0.05, "at least 1 point");
            Check.Eq(69.0, ForgeFormula.PointsLimit(69), 0.05, "the limit is the insight (factor 1)");
        }

        [TestMethod, Description("Statuses by the elements of the effect; Weaken when none; a step takes no flaw")]
        public void Statuses_ByElement()
        {
            Check.Seq(new[] { ForgeStatusEnum.Burn }, ForgeFormula.StatusesFor(Effect("fire")), "fire");
            Check.Seq(new[] { ForgeStatusEnum.Chill, ForgeStatusEnum.Freeze }, ForgeFormula.StatusesFor(Effect("frost")), "frost");
            Check.Seq(new[] { ForgeStatusEnum.Paralyze, ForgeStatusEnum.Seal, ForgeStatusEnum.Burn }, ForgeFormula.StatusesFor(Effect("thunder", "fire")), "thunder + fire");
            Check.Seq(new[] { ForgeStatusEnum.Weaken }, ForgeFormula.StatusesFor(Effect()), "no element");
            Check.True(ForgeFormula.IsControl(ForgeStatusEnum.Freeze) && !ForgeFormula.IsControl(ForgeStatusEnum.Burn), "freeze controls, burn does not");
            Check.Eq(0, ForgeFormula.FlawsFor(ForgeFormula.STEP).Count, "no flaw for a step");
            Check.Eq(ForgeFormula.FLAWS.Length, ForgeFormula.FlawsFor(ForgeFormula.SKILL_RIGHT).Count, "every flaw for a spell");
        }

        [TestMethod, Description("Dao Essence: a status adds, flaws cut (at least FlawMinEssence of the price); duration capped")]
        public void Cost_StatusAndFlaws()
        {
            var cfg = ForgeFormula.Cfg;
            var plain = ForgeFormula.Cost(ForgeFormula.SKILL_RIGHT, new[] { Stage() });
            var freeze = Stage();
            freeze.Status = ForgeStatusEnum.Freeze;
            freeze.StatusChance = 100;
            freeze.StatusSec = 99f;
            Check.Eq(cfg.Statuses["Freeze"].MaxSec, ForgeFormula.StatusSec(freeze), 0.001, "duration capped at MaxSec");
            Check.True(ForgeFormula.Cost(ForgeFormula.SKILL_RIGHT, new[] { freeze }) > plain, "a status costs Dao Essence");
            Check.Eq(cfg.Statuses["Freeze"].MpPercent, ForgeFormula.StatusMpPercent(new[] { freeze }), "freeze costs MP per cast");
            var cut = ForgeFormula.Cost(ForgeFormula.SKILL_RIGHT, new[] { Stage() }, new[] { ForgeFlawEnum.Exposed });
            Check.Eq(System.Math.Round(plain * (1 - cfg.Flaws["Exposed"].EssenceCut), 1), cut, 0.05, "a flaw cuts the price");
            var all = ForgeFormula.Cost(ForgeFormula.SKILL_RIGHT, new[] { Stage() }, ForgeFormula.FLAWS);
            Check.Eq(System.Math.Round(plain * cfg.FlawMinEssence, 1), all, 0.05, "at most 1 - FlawMinEssence off");
            Check.True(ForgeFormula.FlawQuality(new[] { ForgeFlawEnum.Backlash }) > 0, "a flaw raises the quality score");
        }

        [TestMethod, Description("Damage of a hit: the damage cut of a status, the bonus of a condition")]
        public void PerHit_StatusCutAndCondition()
        {
            var cfg = ForgeFormula.Cfg;
            var a = Stage(ForgePatternEnum.Strike);
            Check.Eq(1000L, ForgeFormula.PerHit(1000, new[] { a }, a), "one stage, one hit: the whole budget");
            a.Status = ForgeStatusEnum.Burn;
            Check.Eq((long)System.Math.Round(1000 * (1 - cfg.Statuses["Burn"].DamageCut)), ForgeFormula.PerHit(1000, new[] { a }, a), "burn cuts the damage");
            var b = Stage(ForgePatternEnum.Strike);
            b.Condition = ForgeConditionEnum.TargetLowHp;
            var stages = new[] { Stage(ForgePatternEnum.Strike), b };
            Check.Eq((long)System.Math.Round(500 * cfg.ConditionTargetLowHp), ForgeFormula.PerHit(1000, stages, b), "a stage under a condition hits harder");
        }

        [TestMethod, Description("Arts Fusion: the first stage always plays, the conditions chosen go to the next ones; flaws of both")]
        public void Fusion_ConditionsAndFlaws()
        {
            var a = new ForgedBook { MartialType = ForgeFormula.SKILL_RIGHT, Stages = new List<ForgeStage> { Stage() }, Flaws = new List<ForgeFlawEnum> { ForgeFlawEnum.Wild } };
            var b = new ForgedBook { MartialType = ForgeFormula.SKILL_RIGHT, Stages = new List<ForgeStage> { Stage(), Stage() }, Flaws = new List<ForgeFlawEnum> { ForgeFlawEnum.Wild, ForgeFlawEnum.Rooted } };
            b.Stages[0].Condition = ForgeConditionEnum.PrevHit;
            var stages = SkillForgeEvent.FusedStages(a, b, new[] { ForgeConditionEnum.TargetHasStatus });
            Check.Eq(3, stages.Count, "3 stages");
            Check.Eq(ForgeConditionEnum.Always, stages[0].Condition, "first: always");
            Check.Eq(ForgeConditionEnum.TargetHasStatus, stages[1].Condition, "second: the condition chosen");
            Check.Eq(ForgeConditionEnum.Always, stages[2].Condition, "third: none chosen");
            Check.Eq(ForgeConditionEnum.PrevHit, SkillForgeEvent.FusedStages(a, b)[1].Condition, "no choice: the condition the stage had");
            Check.Seq(new[] { ForgeFlawEnum.Wild, ForgeFlawEnum.Rooted }, SkillForgeEvent.FusedFlaws(a, b), "flaws of both, once");
        }

        [TestMethod, Description("Icons of page 4: only those whose tags share an element of the effect (water = frost), the best first; all when none")]
        public void SkillIcons_SuitedToTheEffect()
        {
            SkillIconHelper.Tags = new Dictionary<string, List<string>>
            {
                ["a"] = new List<string> { "blade", "fire" }, ["b"] = new List<string> { "fire" }, ["c"] = new List<string> { "frost" }, ["d"] = new List<string> { "sword" },
            };
            var icon = new Dictionary<int, string> { [1] = "a", [2] = "b", [3] = "c", [4] = "d" };
            var bases = new List<int> { 1, 2, 3, 4 };
            Check.Seq(new[] { 1, 2 }, SkillIconHelper.Suited(bases, Effect("fire", "blade"), b => icon[b]), "fire + blade: 'a' (2 tags) then 'b'");
            Check.Seq(new[] { 3 }, SkillIconHelper.Suited(bases, Effect("water"), b => icon[b]), "water shows the frost icons");
            Check.Seq(new[] { 1, 2, 3, 4 }, SkillIconHelper.Suited(bases, Effect("none"), b => icon[b]), "no element: every icon");
            SkillIconHelper.Tags = null;
        }

        [TestMethod, Description("Arts Fusion: realm / quality the mean, power options the higher of each, MP of both + FusionMpPercent, cooldown the longest x FusionCooldownMul, Dao Essence by the fused art")]
        public void Fusion_Numbers()
        {
            var cfg = ForgeFormula.Cfg;
            var a = new ForgedBook { MartialType = ForgeFormula.SKILL_RIGHT, Grade = 2, Level = 3, Stages = new List<ForgeStage> { Stage() }, Boosts = new ForgeBoosts { MpPercent = 10, CooldownMul = 2f }, ExtraMpPercent = 5 };
            var b = new ForgedBook { MartialType = ForgeFormula.SKILL_RIGHT, Grade = 3, Level = 6, Stages = new List<ForgeStage> { Stage(ForgePatternEnum.Field) }, Boosts = new ForgeBoosts { MpPercent = 20, HpPercent = 5 } };
            Check.Eq(3, SkillForgeEvent.FusedGrade(a, b), "realm (2 + 3) / 2 = 2.5 -> 3");
            Check.Eq(5, SkillForgeEvent.FusedLevel(a, b), "quality (3 + 6) / 2 = 4.5 -> 5");
            var boosts = SkillForgeEvent.FusedBoosts(a, b);
            Check.True(boosts.MpPercent == 20 && boosts.HpPercent == 5 && boosts.CooldownMul == 2f, "the higher of each power option");
            Check.Eq(5 + cfg.FusionMpPercent, SkillForgeEvent.FusedMpPercent(a, b), "MP of both + the fusion's");
            var longest = System.Math.Max(ForgeFormula.BookCooldown(a), ForgeFormula.BookCooldown(b));
            Check.Eq(System.Math.Round(longest * cfg.FusionCooldownMul, 1), SkillForgeEvent.FusedCooldownSec(a, b), 0.01, "cooldown: the longest x the factor");
            Check.True(ForgeFormula.BookCooldown(b) >= b.Stages[0].LifeMs / 1000f, "a field lasts: its cooldown is at least its time");
            Check.True(SkillForgeEvent.FusionEssence(a, b) >= cfg.FusionCost, "Dao Essence of the fused art, at least FusionCost");
        }

        [TestMethod, Description("Size of the effect: larger = wider area, softer hits, MP; smaller = harder hits; points either way")]
        public void Scale_AreaDamageMpPoints()
        {
            var cfg = ForgeFormula.Cfg;
            var big = Stage(ForgePatternEnum.Strike);
            big.Scale = 2f;
            var small = Stage(ForgePatternEnum.Strike);
            small.Scale = 0.5f;
            var normal = Stage(ForgePatternEnum.Strike);
            Check.Eq(big.Radius * 2f, big.AreaRadius, 0.001, "radius x the size");
            Check.Eq(System.Math.Pow(2, -cfg.ScaleDamagePow), ForgeFormula.ScaleMul(big), 0.001, "x2: the power spread, softer hits");
            Check.True(ForgeFormula.ScaleMul(small) > 1f, "x0.5: concentrated, harder hits");
            Check.Eq((int)System.Math.Round(cfg.ScaleMpPercent), ForgeFormula.ScaleMpPercent(big), "x2: MP % of max");
            Check.Eq(0, ForgeFormula.ScaleMpPercent(small), "smaller: no MP");
            var p0 = ForgeFormula.Points(ForgeFormula.SKILL_RIGHT, new[] { normal });
            Check.Eq(p0 + cfg.PointsPerScale10 * 10f, ForgeFormula.Points(ForgeFormula.SKILL_RIGHT, new[] { big }), 0.05, "x2: +10 x PointsPerScale10");
            Check.Eq(p0 + cfg.PointsPerScale10 * 5f, ForgeFormula.Points(ForgeFormula.SKILL_RIGHT, new[] { small }), 0.05, "x0.5: harder hits cost points too");
            var budget = 1000L;
            Check.True(ForgeFormula.PerHit(budget, new[] { big }, big) < ForgeFormula.PerHit(budget, new[] { normal }, normal), "a hit of the larger one is softer");
            Check.True(ForgeFormula.PerHit(budget, new[] { small }, small) > ForgeFormula.PerHit(budget, new[] { normal }, normal), "a hit of the smaller one is harder");
            var stance = Stage(ForgePatternEnum.Stance);
            stance.Scale = 2f;
            Check.Eq(1f, ForgeFormula.ScaleMul(stance), 0.001, "a stance (no hit): only looks");
        }

        [TestMethod, Description("Trap: one hit per target, its traps cost points; field: hits = duration / interval")]
        public void TrapAndField_Hits()
        {
            var trap = Stage(ForgePatternEnum.Trap, 4);
            Check.Eq(1, trap.ExpectedHits, "a target bursts one trap");
            Check.Eq(3, trap.Extras, "4 traps: 3 extras (points, Dao Essence)");
            var field = Stage(ForgePatternEnum.Field);
            field.LifeMs = 6000;
            field.IntervalMs = 1000;
            Check.Eq(6, field.ExpectedHits, "a field of 6 s every 1 s: 6 hits");
        }

        [TestMethod, Description("A draft keeps the structure of a book (first stage, options) and is copied deeply")]
        public void Draft_OfBookAndClone()
        {
            var book = new ForgedBook { Name = "X", MartialType = ForgeFormula.ABILITY, Stages = new List<ForgeStage> { Stage() }, Trigger = ForgeTriggerEnum.OnHit, Flaws = new List<ForgeFlawEnum> { ForgeFlawEnum.Bound } };
            var d = ForgeDraft.Of(book);
            Check.Eq("X", d.Name, "name");
            Check.Eq(ForgeTriggerEnum.OnHit, d.Trigger, "trigger");
            var c = d.Clone();
            c.Stage.Count = 9;
            c.Flaws.Add(ForgeFlawEnum.Wild);
            Check.Eq(3, d.Stage.Count, "the stage of the draft is its own");
            Check.Eq(1, d.Flaws.Count, "the flaws of the draft are its own");
        }

        [TestMethod, Description("Kind of a hit: the first weapon / root element of the effect (game weaponType / magicType 1..6); light, dark, none: 0 / 0")]
        public void HitTypes_ByElement()
        {
            Check.Eq(3, ForgeFormula.HitTypes(new[] { "sword", "fire" }).Key, "sword: weapon 3");
            Check.Eq(0, ForgeFormula.HitTypes(new[] { "sword", "fire" }).Value, "a weapon hit has no element");
            Check.Eq(1, ForgeFormula.HitTypes(new[] { "light", "fire" }).Value, "light skipped, fire: element 1");
            Check.Eq(2, ForgeFormula.HitTypes(new[] { "water" }).Value, "water: frost (2)");
            Check.Eq(3, ForgeFormula.HitTypes(new[] { "thunder" }).Value, "thunder 3");
            Check.Eq(6, ForgeFormula.HitTypes(new[] { "wood" }).Value, "wood 6");
            var none = ForgeFormula.HitTypes(new[] { "light", "dark" });
            Check.True(none.Key == 0 && none.Value == 0, "light / dark: no weapon, no element (no basis in Taoist)");
            Check.True(ForgeFormula.HitTypes(null).Key == 0, "no element");
        }

        [TestMethod, Description("Extra hits: a projectile costs more than another hit; with Taoist x TaoistExtraHitMul (points and Dao Essence)")]
        public void ExtraHits_ProjectileAndTaoist()
        {
            var cfg = ForgeFormula.Cfg;
            try
            {
                ForgeFormula.TaoistOverride = false;
                var p3 = Stage(ForgePatternEnum.Projectile, 3);
                var r3 = Stage(ForgePatternEnum.Rain, 3);
                Check.Eq(2 * cfg.PointsPerExtraProjectile, ForgeFormula.ExtraPoints(p3), 0.01, "2 extra projectiles");
                Check.Eq(2 * cfg.PointsPerExtra, ForgeFormula.ExtraPoints(r3), 0.01, "2 extra rain hits");
                Check.True(ForgeFormula.ExtraPoints(p3) > ForgeFormula.ExtraPoints(r3), "+1 projectile needs more insight than +1 hit");
                var plain = ForgeFormula.Points(ForgeFormula.SKILL_LEFT, new[] { p3 });
                var cost = ForgeFormula.Cost(ForgeFormula.SKILL_LEFT, new[] { p3 });
                ForgeFormula.TaoistOverride = true;
                Check.Eq(2 * cfg.PointsPerExtraProjectile * cfg.TaoistExtraHitMul, ForgeFormula.ExtraPoints(p3), 0.01, "with Taoist: x the multiplier");
                Check.True(ForgeFormula.Points(ForgeFormula.SKILL_LEFT, new[] { p3 }) > plain, "with Taoist: more creation points");
                Check.True(ForgeFormula.Cost(ForgeFormula.SKILL_LEFT, new[] { p3 }) > cost, "with Taoist: more Dao Essence");
            }
            finally { ForgeFormula.TaoistOverride = null; }
        }

        [TestMethod, Description("Damage status ticks: the same damage a second at any rate; flat / % of attack added; faster = more points (x Taoist), slower gives back")]
        public void DotTicks_RateFlatAttack()
        {
            var cfg = ForgeFormula.Cfg;
            try
            {
                ForgeFormula.TaoistOverride = false;
                var s = Stage();
                s.Status = ForgeStatusEnum.Burn;
                s.StatusChance = 100;
                s.StatusSec = cfg.Statuses["Burn"].DefaultSec;
                s.StatusTickMs = cfg.DotTickMs;
                var normal = ForgeFormula.DotTickDamage(s, 1000, 0);
                s.StatusTickMs = cfg.DotTickMs / 2;
                var fast = ForgeFormula.DotTickDamage(s, 1000, 0);
                Check.Eq(normal / 2.0, fast, 1, "twice as often: half a tick (the same damage a second)");
                Check.True(ForgeFormula.DotPoints(s) > 0, "a faster rate needs points");
                ForgeFormula.TaoistOverride = true;
                var withTaoist = ForgeFormula.DotPoints(s);
                ForgeFormula.TaoistOverride = false;
                Check.True(withTaoist > ForgeFormula.DotPoints(s), "with Taoist a faster rate costs more");
                s.StatusTickMs = cfg.DotTickMs * 2;
                Check.True(ForgeFormula.DotPoints(s) < 0 && ForgeFormula.DotEssence(s) < 0, "a slower rate gives points / Dao Essence back");
                s.StatusTickMs = cfg.DotTickMs;
                s.StatusFlat = 100;
                s.StatusAtkPercent = 1f;
                Check.Eq(normal + 100 + 20, ForgeFormula.DotTickDamage(s, 1000, 2000), 1, "+100 flat, +1 % of 2000 attack");
                Check.True(ForgeFormula.DotPoints(s) > 0 && ForgeFormula.DotEssence(s) > 0, "flat / % of attack need points and Dao Essence");
                s.StatusFlat = -100000;
                Check.Eq(1, ForgeFormula.DotTickDamage(s, 10, 0), 0, "a tick does at least 1 (flat within its least)");
                s.Status = ForgeStatusEnum.Chill;
                Check.Eq(0, ForgeFormula.DotTickDamage(s, 1000, 2000), 0, "a status that does no damage has no ticks");
                Check.Eq(0, ForgeFormula.DotPoints(s), 0.001, "nor their points");
            }
            finally { ForgeFormula.TaoistOverride = null; }
        }
    }
}
