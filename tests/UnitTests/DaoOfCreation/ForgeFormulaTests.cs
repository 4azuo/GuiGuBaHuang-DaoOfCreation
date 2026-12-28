using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Object;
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

        [TestMethod, Description("Cap of a cast: by kind, quality, realm gap; 0 = none; never a kill at the same realm for a plain quality 6 art; ticks too")]
        public void HitCap_ByKindAndRealm()
        {
            var cfg = ForgeFormula.Cfg;
            Check.Eq(cfg.HitCapSkillRight, ForgeFormula.HitCap(ForgeFormula.SKILL_RIGHT, 1, false, null, 0), 1e-5, "spell, quality 1, same realm");
            Check.True(ForgeFormula.HitCap(ForgeFormula.ULTIMATE, 6, false, null, 0) < 1f, "an ultimate of quality 6 does not kill at once");
            Check.True(ForgeFormula.HitCap(ForgeFormula.SKILL_LEFT, 1, false, null, 1) > ForgeFormula.HitCap(ForgeFormula.SKILL_LEFT, 1, false, null, 0), "more on a lower realm");
            Check.Eq(cfg.HitCapSkillLeft * cfg.HitCapMinGap, ForgeFormula.HitCap(ForgeFormula.SKILL_LEFT, 1, false, null, -5), 1e-5, "far higher realm: the least");
            Check.Eq(cfg.HitCapTick, ForgeFormula.TickCap(0.5f, 0), 1e-5, "a tick");
            var mul = cfg.HitCapMul;
            cfg.HitCapMul = 0f;
            try { Check.Eq(0.0, ForgeFormula.HitCap(ForgeFormula.ULTIMATE, 6, true, null, 0), 1e-9, "0: no cap"); }
            finally { cfg.HitCapMul = mul; }
        }

        [TestMethod, Description("Power of a cast: by the realm of the art (never by the attack: the game multiplies the power by it), kind, quality, fusion")]
        public void Budget_ByRealm()
        {
            var cfg = ForgeFormula.Cfg;
            Check.Eq(10, cfg.PowerByRealm.Length, "a power for each realm");
            for (var r = 2; r <= 10; r++) Check.True(ForgeFormula.RealmPower(r) > ForgeFormula.RealmPower(r - 1), $"realm {r}: more than the one before");
            Check.Eq(cfg.PowerByRealm[0] * cfg.PowerSkillLeft, ForgeFormula.Budget(1, ForgeFormula.SKILL_LEFT, 1, false), 1, "attack, realm 1, quality 1");
            Check.Eq(cfg.PowerByRealm[9] * cfg.PowerUltimate * (1 + 5 * cfg.DamagePerLevel) * cfg.FusionDamageBonus, ForgeFormula.Budget(10, ForgeFormula.ULTIMATE, 6, true), 1, "fused ultimate, realm 10, quality 6");
            Check.Eq(ForgeFormula.Budget(10, ForgeFormula.SKILL_LEFT, 1, false), ForgeFormula.Budget(99, ForgeFormula.SKILL_LEFT, 1, false), 0, "beyond the last realm: the last");
        }

        [TestMethod, Description("Shapes: damage given up makes the extras cheaper (a floor, higher with Taoist) and allows more; a boomerang counts two hits; a fuse hits harder; marks; a helping field hits nobody")]
        public void Shapes_Priced()
        {
            var cfg = ForgeFormula.Cfg;
            try
            {
                ForgeFormula.TaoistOverride = false;
                var s = Stage(ForgePatternEnum.Projectile, 9);
                var dear = ForgeFormula.ExtraPoints(s);
                var mul = ForgeFormula.StageMul(s);
                s.Scatter = 60;
                Check.True(ForgeFormula.ExtraPoints(s) < dear * 0.5f, "60 % given up: less than half the price");
                Check.Eq(mul * 0.4, ForgeFormula.StageMul(s), 0.01, "40 % of the damage left");
                Check.Eq(15, ForgeFormula.MaxCount(s, ForgeFormula.MAX_COUNT), "15 projectiles");
                var cheap = ForgeFormula.ScatterPrice(s);
                ForgeFormula.TaoistOverride = true;
                Check.True(ForgeFormula.ScatterPrice(s) > cheap, "with Taoist the discount is smaller");
                ForgeFormula.TaoistOverride = false;
                s.Scatter = 0; s.Count = 3; s.Path = ForgePathEnum.Boomerang;
                Check.Eq(6, s.ExpectedHits, "a boomerang may hit twice");
                var t = Stage(ForgePatternEnum.Trap, 1);
                var now = ForgeFormula.StageMul(t);
                t.FuseMs = 2000;
                Check.Eq(now * (1 + 2 * cfg.FuseDamagePerSec), ForgeFormula.StageMul(t), 0.01, "a fuse of 2 s");
                t.FuseMs = 99999;
                Check.Eq(cfg.FuseMaxMs, ForgeFormula.FuseOf(t), "bounded");
                var f = Stage(ForgePatternEnum.Field, 1);
                f.Field = ForgeFieldEnum.Heal;
                Check.True(!f.DoesHit && ForgeFormula.FieldPoints(f) > 0, "a helping field hits nobody and has a price");
                Check.Eq(1f + cfg.MarkMax * cfg.MarkDamage, ForgeFormula.MarkBurst(99), 0.001, "marks: at most MarkMax");
            }
            finally { ForgeFormula.TaoistOverride = null; }
        }

        [TestMethod, Description("Reactions of two statuses, in both orders; none for the others")]
        public void Reactions_ByPair()
        {
            string R(ForgeStatusEnum put, ForgeStatusEnum on) => ForgeStatuses.ReactionOf(put, s => s == on);
            Check.Eq("conduct", R(ForgeStatusEnum.Paralyze, ForgeStatusEnum.Freeze), "paralysis on frozen");
            Check.Eq("conduct", R(ForgeStatusEnum.Chill, ForgeStatusEnum.Paralyze), "chill on paralyzed");
            Check.Eq("wildfire", R(ForgeStatusEnum.Poison, ForgeStatusEnum.Burn), "poison on burning");
            Check.Eq("firestorm", R(ForgeStatusEnum.Knockback, ForgeStatusEnum.Burn), "knockback on burning");
            Check.True(R(ForgeStatusEnum.Bleed, ForgeStatusEnum.Burn) == null, "no reaction");
        }

        [TestMethod, Description("Manuals: every form has its item and back, the needs of a martial art, the stock of a city (basic only, the same all year), the draw of a boss")]
        public void Forms_ItemsAndNeeds()
        {
            Check.Eq(ForgeForms.ALL.Length, ForgeForms.ALL.Distinct().Count(), "forms unique");
            foreach (var f in ForgeForms.ALL) Check.Eq(f, ForgeForms.FormOf(ForgeForms.ItemOf(f)), f);
            Check.True(ForgeForms.FormOf(10001) == null, "another item is no manual");
            Check.Eq(0, ForgeForms.Needed(ForgeFormula.SKILL_LEFT, new[] { Stage() }).Count, "attack, projectiles: nothing");
            var s = Stage();
            s.Path = ForgePathEnum.Bounce; s.Rhythm = ForgeRhythmEnum.Hover; s.Scatter = 10; s.Mark = ForgeMarkEnum.Apply; s.HomingDeg = 30;
            Check.Seq(new[] { "Bounce", "Homing", "Hover", "Mark", "Scatter", "Ultimate" }, ForgeForms.Needed(ForgeFormula.ULTIMATE, new[] { s }).OrderBy(x => x, System.StringComparer.Ordinal).ToList(), "a bouncing ultimate");
            var f2 = Stage(ForgePatternEnum.Field, 1);
            f2.Field = ForgeFieldEnum.Guard; f2.FuseMs = 500;
            Check.Seq(new[] { "Field", "FieldSupport", "Fuse" }, ForgeForms.Needed(ForgeFormula.SKILL_RIGHT, new[] { f2 }).OrderBy(x => x, System.StringComparer.Ordinal).ToList(), "a guarding array");
            Check.Eq(0, ForgeForms.Needed(ForgeFormula.STEP, new[] { s }).Count, "a step needs none");
            var stock = ForgeForms.Stock("town1", 5, 4);
            Check.True(stock.Count == 4 && stock.All(ForgeForms.IsBasic), "a city sells basic manuals");
            Check.Seq(stock, ForgeForms.Stock("town1", 5, 4), "the same all year");
            Check.True(ForgeForms.ALL.Contains(ForgeForms.Draw(new System.Random(1))), "a boss leaves any of them");
            Check.True(ForgeForms.MASTER.All(ForgeForms.ADVANCED.Contains), "the master ones are advanced");
            Check.True(ForgeForms.CanStudy("Rain", ForgeFormula.Cfg.ManualInsightBasic, 1) && !ForgeForms.CanStudy("Rain", ForgeFormula.Cfg.ManualInsightBasic - 1, 10), "basic: its insight");
            Check.True(!ForgeForms.CanStudy("Summon", 999, ForgeFormula.Cfg.ManualRealmMaster - 1) && ForgeForms.CanStudy("Summon", 999, ForgeFormula.Cfg.ManualRealmMaster), "master: its realm too");
        }

        [TestMethod, Description("Homing / piercing projectiles: points and Dao Essence, bounded, only for the Projectile pattern")]
        public void Flight_Priced()
        {
            var cfg = ForgeFormula.Cfg;
            var s = Stage(ForgePatternEnum.Projectile, 1);
            var plain = ForgeFormula.Points(ForgeFormula.SKILL_LEFT, new[] { s });
            s.HomingDeg = 60; s.Pierce = 2;
            Check.Eq(plain + 2 * cfg.PointsPerHoming30 + 2 * cfg.PointsPerPierce, ForgeFormula.Points(ForgeFormula.SKILL_LEFT, new[] { s }), 0.05, "points");
            Check.Eq(2 * cfg.EssencePerHoming30 + 2 * cfg.EssencePerPierce, ForgeFormula.FlightEssence(s), 0.01, "Dao Essence");
            s.Pierce = 99;
            Check.Eq(ForgeFormula.MAX_PIERCE, ForgeFormula.PierceOf(s), "bounded");
            s.Pattern = ForgePatternEnum.Strike;
            Check.Eq(0.0, ForgeFormula.FlightPoints(s), 1e-6, "no projectile: nothing");
        }

        [TestMethod, Description("Damage statuses are worth about what the power options give for the same points (never more than twice)")]
        public void Dots_WorthTheirPoints()
        {
            var cfg = ForgeFormula.Cfg;
            foreach (var st in new[] { ForgeStatusEnum.Burn, ForgeStatusEnum.Poison, ForgeStatusEnum.Bleed })
            {
                var c = cfg.Statuses[st.ToString()];
                var s = Stage(ForgePatternEnum.Strike, 1);
                s.Status = st; s.StatusChance = 100;
                foreach (var sec in new[] { c.DefaultSec, c.MaxSec })
                {
                    s.StatusSec = sec;
                    // damage added (share of a hit), less the cut of the hit, for its points; PointsPerBoost buys x1
                    var gain = c.Value * sec - c.DamageCut;
                    var worth = ForgeFormula.StatusPoints(s) / cfg.PointsPerBoost;
                    Check.True(gain <= 2f * worth + 0.01f, $"{st} {sec} s: +{gain:0.00} for {worth:0.00}");
                }
            }
        }

        [TestMethod, Description("Stacking statuses: off by default; only lowered values and damage ticks; dearer in insight and Dao Essence; each stack weaker, bounded")]
        public void Statuses_StackingIsAnOption()
        {
            var cfg = ForgeFormula.Cfg;
            var s = Stage();
            s.Status = ForgeStatusEnum.Chill;
            s.StatusChance = 100;
            Check.False(new ForgeStage().StatusStack, "off by default (books of before: renewed only)");
            Check.False(ForgeFormula.Stacks(s), "not asked: no stack");
            Check.Eq(1, ForgeFormula.StackMax(s), "renewed only");
            Check.Eq(1.0, ForgeFormula.StackShare(s), 1e-6, "the whole status");
            var points = ForgeFormula.Points(ForgeFormula.SKILL_LEFT, new[] { s });
            var cost = ForgeFormula.Cost(ForgeFormula.SKILL_LEFT, new[] { s });

            s.StatusStack = true;
            Check.True(ForgeFormula.Stacks(s), "chill stacks");
            Check.Eq(cfg.StatusStackMax, ForgeFormula.StackMax(s), "most stacks");
            Check.True(ForgeFormula.StackShare(s) < 1f, "each stack weaker than the status");
            Check.True(ForgeFormula.StackShare(s) * cfg.Statuses["Chill"].Value * cfg.StatusStackMax < 100f, "all stacks never stop a unit");
            Check.True(ForgeFormula.Points(ForgeFormula.SKILL_LEFT, new[] { s }) > points, "dearer in insight");
            Check.True(ForgeFormula.Cost(ForgeFormula.SKILL_LEFT, new[] { s }) > cost, "dearer in Dao Essence");

            foreach (var st in new[] { ForgeStatusEnum.Burn, ForgeStatusEnum.Poison, ForgeStatusEnum.Bleed, ForgeStatusEnum.ArmorBreak, ForgeStatusEnum.Weaken })
                Check.True(ForgeFormula.CanStack(st), $"{st} may stack");
            foreach (var st in new[] { ForgeStatusEnum.Freeze, ForgeStatusEnum.Paralyze, ForgeStatusEnum.Stun, ForgeStatusEnum.Seal, ForgeStatusEnum.Knockback })
            {
                s.Status = st;
                Check.False(ForgeFormula.Stacks(s), $"{st} never stacks (option ignored)");
            }

            var burn = Stage(ForgePatternEnum.Strike, 1);
            burn.Status = ForgeStatusEnum.Burn;
            burn.StatusChance = 100;
            var dotPoints = ForgeFormula.StatusPoints(burn) + ForgeFormula.DotPoints(burn);
            burn.StatusStack = true;
            Check.Eq(dotPoints * cfg.StatusStackPoints, ForgeFormula.StatusPoints(burn) + ForgeFormula.DotPoints(burn), 0.05, "a damage status and its ticks x StatusStackPoints");
        }

        [TestMethod, Description("Choices that cannot work together are refused (art and fusion): Bound + Desperation, MP above 100 %, a heart art trigger its flaw blocks")]
        public void Conflict_RefusesWhatNeverWorks()
        {
            var plain = new[] { Stage() };
            Check.Eq(null, ForgeFormula.Conflict(ForgeFormula.SKILL_LEFT, plain, null, null, null, 0), "nothing chosen");
            Check.Eq("doc_skillforge_err_bound_desperate", ForgeFormula.Conflict(ForgeFormula.SKILL_LEFT, plain, new ForgeBoosts { Desperate = true }, new[] { ForgeFlawEnum.Bound }, null, 0), "Bound + Desperation");
            Check.Eq("doc_skillforge_err_mp", ForgeFormula.Conflict(ForgeFormula.SKILL_LEFT, plain, new ForgeBoosts { MpPercent = 60 }, null, null, 0, 50), "60 % + 50 % of a fusion");
            Check.Eq(null, ForgeFormula.Conflict(ForgeFormula.SKILL_LEFT, plain, new ForgeBoosts { MpPercent = 50 }, null, null, 0, 50), "100 %: still castable");
            var heart = new[] { Stage(ForgePatternEnum.Strike, 1) };
            Check.Eq("doc_skillforge_err_slowstart_start", ForgeFormula.Conflict(ForgeFormula.ABILITY, heart, null, new[] { ForgeFlawEnum.SlowStart }, ForgeTriggerEnum.BattleStart, 0), "SlowStart + battle start");
            Check.Eq(null, ForgeFormula.Conflict(ForgeFormula.ABILITY, heart, null, new[] { ForgeFlawEnum.SlowStart }, ForgeTriggerEnum.Periodic, 10), "SlowStart + periodic");
            Check.Eq("doc_skillforge_err_bound_lowhp", ForgeFormula.Conflict(ForgeFormula.ABILITY, heart, null, new[] { ForgeFlawEnum.Bound }, ForgeTriggerEnum.LowHp, 30), "Bound + HP below 30 %");
            Check.Eq(null, ForgeFormula.Conflict(ForgeFormula.ABILITY, heart, null, new[] { ForgeFlawEnum.Bound }, ForgeTriggerEnum.LowHp, 70), "Bound + HP below 70 %: between 50 and 70");
            Check.Eq(null, ForgeFormula.Conflict(ForgeFormula.SKILL_LEFT, plain, null, new[] { ForgeFlawEnum.SlowStart }, ForgeTriggerEnum.BattleStart, 0), "a trigger only matters for a heart art");
        }

        [TestMethod, Description("Monsters called cost MP at every cast (a heart art too); the MP of a cast adds its parts")]
        public void Summons_CostMp()
        {
            var cfg = ForgeFormula.Cfg;
            var summon = Stage(ForgePatternEnum.Summon, 2);
            Check.Eq(2 * cfg.SummonMpPercent, ForgeFormula.StageMpPercent(new[] { summon }), "two monsters");
            Check.True(cfg.SummonMaxAlive > 0, "a limit of monsters alive");
            var total = ForgeFormula.TotalMpPercent(new ForgeBoosts { MpPercent = 10 }, new[] { summon }, 5, new[] { ForgeFlawEnum.ManaBurn });
            Check.Eq(10 + 2 * cfg.SummonMpPercent + 5 + (int)ForgeFormula.FlawValue(ForgeFlawEnum.ManaBurn), total, "option + stages + extra + ManaBurn");
        }

        [TestMethod, Description("The resistance of a stance costs insight and Dao Essence (StanceResistWeight per %)")]
        public void Stance_ResistancePriced()
        {
            var plain = Stage(ForgePatternEnum.Stance, 1); plain.HealPercent = 0; plain.AttackPercent = 20; plain.DefensePercent = 0;
            var ward = plain.Clone(); ward.ResistPercent = 30;
            Check.Eq(20f + 30f * ForgeFormula.Cfg.StanceResistWeight, ForgeFormula.StancePointsPercent(ward), "priced percents");
            Check.True(ForgeFormula.Points(ForgeFormula.SKILL_RIGHT, new[] { ward }) > ForgeFormula.Points(ForgeFormula.SKILL_RIGHT, new[] { plain }), "insight");
            Check.True(ForgeFormula.Cost(ForgeFormula.SKILL_RIGHT, new[] { ward }) > ForgeFormula.Cost(ForgeFormula.SKILL_RIGHT, new[] { plain }), "Dao Essence");
        }

        [TestMethod, Description("A stance: its duration above StanceFreeSec and its stacking priced; the heal by neither")]
        public void Stance_DurationAndStackingPriced()
        {
            var cfg = ForgeFormula.Cfg;
            var s = Stage(ForgePatternEnum.Stance, 1); s.HealPercent = 10; s.AttackPercent = 50; s.DefensePercent = 50;
            Check.False(new ForgeStage().StanceStack, "off by default (books of before: renewed)");
            s.LifeMs = 1000;
            Check.Eq(110f, ForgeFormula.StancePointsPercent(s), "a short one: the plain price");
            s.LifeMs = (int)(cfg.StanceFreeSec * 1000);
            Check.Eq(110f, ForgeFormula.StancePointsPercent(s), "the free duration: the plain price");
            s.LifeMs = 20000;
            var time = 1f + cfg.StancePricePerSec * (20f - cfg.StanceFreeSec);
            Check.Eq(10f + 100f * time, ForgeFormula.StancePointsPercent(s), 0.01, "20 s: attack and defense dearer, not the heal");
            s.StanceStack = true;
            Check.Eq(10f + 100f * time * cfg.StanceStackPoints, ForgeFormula.StancePointsPercent(s), 0.01, "stacking: insight");
            Check.Eq(10f + 100f * time * cfg.StanceStackEssence, ForgeFormula.StanceEssencePercent(s), 0.01, "stacking: Dao Essence");
            s.AttackPercent = s.DefensePercent = 0;
            Check.False(ForgeFormula.StanceStacks(s), "nothing to stack");
            Check.Eq(10f, ForgeFormula.StancePointsPercent(s), "a heal alone: neither priced");
        }

        [TestMethod, Description("A plain status and stacks of the same kind: the stronger part counts, whatever came first")]
        public void Statuses_MixedStrength()
        {
            var share = 0.3f;
            Check.Eq(1f, ForgeFormula.MixedStrength(true, 0, share), "plain alone: 1");
            Check.Eq(0.3f, ForgeFormula.MixedStrength(false, 1, share), "one stack alone");
            Check.Eq(1f, ForgeFormula.MixedStrength(true, 2, share), "plain over 2 stacks: the plain counts (stacks never weaken it)");
            Check.Eq(1.5f, ForgeFormula.MixedStrength(true, 5, share), "5 stacks over plain: the stacks count");
            Check.Eq(0f, ForgeFormula.MixedStrength(false, 0, share), "nothing left");
        }

        [TestMethod, Description("A condition its own art makes sure of gives half its bonus; 'previous stage hit' needs a stage before that hits")]
        public void Conditions_SelfFedAndPrevHit()
        {
            var first = Stage(ForgePatternEnum.Strike, 1); first.Status = ForgeStatusEnum.Chill; first.StatusChance = 100;
            var second = Stage(ForgePatternEnum.Strike, 1); second.Condition = ForgeConditionEnum.TargetHasStatus;
            var full = ForgeFormula.ConditionMul(ForgeConditionEnum.TargetHasStatus);
            var fed = ForgeFormula.ConditionBonus(new[] { first, second }, second);
            Check.True(fed > 1f && fed < full, $"made sure by the stage before: a part of the bonus ({fed} < {full})");
            var plain = first.Clone(); plain.Status = ForgeStatusEnum.None;
            Check.Eq(full, ForgeFormula.ConditionBonus(new[] { plain, second }, second), "not made sure: the whole bonus");
            var low = first.Clone(); low.StatusChance = 20;
            Check.Eq(full, ForgeFormula.ConditionBonus(new[] { low, second }, second), "a rare status: the whole bonus");
            Check.True(ForgeFormula.PerHit(1000, new[] { first, second }, second) < ForgeFormula.PerHit(1000, new[] { plain, second }, second), "its hits softer when made sure");
            var stance = Stage(ForgePatternEnum.Stance, 1);
            Check.True(!ForgeFormula.PrevHitAllowed(new[] { stance, second }, 1), "after a stance: no 'previous stage hit'");
            Check.True(ForgeFormula.PrevHitAllowed(new[] { first, second }, 1), "after a strike: allowed");
        }

        [TestMethod, Description("A flaw gives back by how much it hurts the art; beyond the 2 dearest, half")]
        public void Flaws_ByRelevance()
        {
            var area = Stage(ForgePatternEnum.Area, 1);
            var shot = Stage(ForgePatternEnum.Projectile, 1);
            var stance = Stage(ForgePatternEnum.Stance, 1); stance.HealPercent = 20;
            Check.Eq(0f, ForgeFormula.FlawRelevance(ForgeFlawEnum.Wild, ForgeFormula.SKILL_LEFT, new[] { area }), "a wild aim on an area around the caster: nothing");
            Check.Eq(1f, ForgeFormula.FlawRelevance(ForgeFlawEnum.Wild, ForgeFormula.SKILL_LEFT, new[] { shot }), "on a projectile: all");
            Check.Eq(0f, ForgeFormula.FlawRelevance(ForgeFlawEnum.ShortReach, ForgeFormula.SKILL_RIGHT, new[] { stance }), "a short reach on a stance: nothing");
            Check.Eq(0f, ForgeFormula.FlawRelevance(ForgeFlawEnum.Backlash, ForgeFormula.SKILL_RIGHT, new[] { stance }), "backlash healed back by its own stance: nothing");
            Check.True(ForgeFormula.FlawRelevance(ForgeFlawEnum.SlowStart, ForgeFormula.ABILITY, new[] { shot }, ForgeTriggerEnum.LowHp) < 0.5f, "a slow start of a heart art fired at low HP: little");
            Check.Eq(1f, ForgeFormula.FlawRelevance(ForgeFlawEnum.Unstable, ForgeFormula.SKILL_LEFT, new[] { area }), "unstable: always");
            Check.Eq(0f, ForgeFormula.FlawPoints(new[] { ForgeFlawEnum.Wild }, ForgeFormula.SKILL_LEFT, new[] { area }), "a flaw that does not hurt gives nothing back");
            Check.True(ForgeFormula.Points(ForgeFormula.SKILL_LEFT, new[] { area }, null, new[] { ForgeFlawEnum.Wild }) == ForgeFormula.Points(ForgeFormula.SKILL_LEFT, new[] { area }), "the points of the art unchanged");
            // beyond the 2 dearest: half
            var three = new[] { ForgeFlawEnum.Backlash, ForgeFlawEnum.Unstable, ForgeFlawEnum.Exposed };
            var sum = three.Sum(f => ForgeFormula.FlawCfg(f).Points);
            var cheapest = three.Min(f => ForgeFormula.FlawCfg(f).Points);
            Check.Eq(sum - cheapest * (1f - ForgeFormula.Cfg.FlawExtraShare), ForgeFormula.FlawPoints(three, ForgeFormula.SKILL_LEFT, new[] { shot }), "the third gives back half");
            Check.Eq(sum - cheapest * (1f - ForgeFormula.Cfg.FlawExtraShare), ForgeFormula.FlawPoints(three), "no art known: relevance 1, the third half");
        }

        [TestMethod, Description("A seal of one slot / the heart arts / the treasures is cheaper than a seal of every art and may last longer")]
        public void Seal_KindsPriced()
        {
            var all = Stage(ForgePatternEnum.Strike, 1); all.Status = ForgeStatusEnum.Seal; all.StatusChance = 100; all.StatusSec = 2f;
            var left = all.Clone(); left.SealKind = ForgeSealEnum.SkillLeft;
            Check.Eq(1f, ForgeFormula.StatusPriceMul(all), "every art: full price");
            Check.True(ForgeFormula.StatusPoints(left) < ForgeFormula.StatusPoints(all) * 0.6f, "one slot: cheaper insight");
            Check.True(ForgeFormula.StatusMpPercent(new[] { left }) < ForgeFormula.StatusMpPercent(new[] { all }), "one slot: less MP");
            Check.True(ForgeFormula.StageMul(left) > ForgeFormula.StageMul(all), "one slot: less damage cut");
            Check.Eq(ForgeFormula.StatusCfg(ForgeStatusEnum.Seal).MaxSec * 2f, ForgeFormula.StatusMaxSec(left), "one slot: twice as long at most");
            left.StatusSec = 99f;
            Check.Eq(ForgeFormula.StatusMaxSec(left), ForgeFormula.StatusSec(left), "within its longest");
            var chill = Stage(ForgePatternEnum.Strike, 1); chill.Status = ForgeStatusEnum.Chill; chill.SealKind = ForgeSealEnum.Heart;
            Check.Eq(1f, ForgeFormula.StatusPriceMul(chill), "another status: a seal kind means nothing");
        }

        [TestMethod, Description("A stronger monster (HP rank of the catalog) costs more insight, Dao Essence and MP")]
        public void Summons_PricedByTier()
        {
            SummonCatalogHelper.Use(new List<SummonCatalogHelper.Summon>
            {
                new SummonCatalogHelper.Summon { Id = 1, Hp = 1, Atk = 100, MoveSpeed = 100 },
                new SummonCatalogHelper.Summon { Id = 2, Hp = 8, Atk = 100, MoveSpeed = 100 },
                new SummonCatalogHelper.Summon { Id = 3, Hp = 100, Atk = 100, MoveSpeed = 0 },
            });
            try
            {
                Check.Eq(1f, ForgeFormula.SummonTier(1), "the weakest: x1");
                Check.Eq(1f, ForgeFormula.SummonTier(99), "unknown: x1");
                Check.True(ForgeFormula.SummonTier(2) > 1.5f && ForgeFormula.SummonTier(3) > ForgeFormula.SummonTier(2), "stronger, dearer");
                var weak = Stage(ForgePatternEnum.Summon, 1); weak.SummonId = 1;
                var strong = Stage(ForgePatternEnum.Summon, 1); strong.SummonId = 3;
                Check.True(ForgeFormula.Points(ForgeFormula.SKILL_LEFT, new[] { strong }) > ForgeFormula.Points(ForgeFormula.SKILL_LEFT, new[] { weak }), "insight");
                Check.True(ForgeFormula.Cost(ForgeFormula.SKILL_LEFT, new[] { strong }) > ForgeFormula.Cost(ForgeFormula.SKILL_LEFT, new[] { weak }), "Dao Essence");
                Check.True(ForgeFormula.StageMpPercent(new[] { strong }) > ForgeFormula.StageMpPercent(new[] { weak }), "MP");
            }
            finally { SummonCatalogHelper.Use(null); }
        }

        [TestMethod, Description("Statuses by the elements of the effect; Weaken when none; a step takes no flaw")]
        public void Statuses_ByElement()
        {
            Check.Seq(new[] { ForgeStatusEnum.Burn }, ForgeFormula.StatusesFor(Effect("fire")), "fire");
            Check.Seq(new[] { ForgeStatusEnum.Chill, ForgeStatusEnum.Freeze }, ForgeFormula.StatusesFor(Effect("frost")), "frost");
            Check.Seq(new[] { ForgeStatusEnum.Paralyze, ForgeStatusEnum.Seal, ForgeStatusEnum.Blind, ForgeStatusEnum.Burn }, ForgeFormula.StatusesFor(Effect("thunder", "fire")), "thunder + fire");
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
            // every flaw: beyond the 2 dearest each cuts half (FlawExtraShare), never more than 1 - FlawMinEssence
            Check.True(all < cut && all >= System.Math.Round(plain * cfg.FlawMinEssence, 1) - 0.05, $"more flaws, cheaper, at most 1 - FlawMinEssence off ({all} of {plain})");
            var weights = ForgeFormula.FlawWeights(ForgeFormula.FLAWS, ForgeFormula.SKILL_RIGHT, new[] { Stage() });
            var expectCut = System.Math.Min(1f - cfg.FlawMinEssence, weights.Sum(x => cfg.Flaws[x.Key.ToString()].EssenceCut * x.Value));
            Check.Eq(System.Math.Round(plain * (1 - expectCut), 1), all, 0.05, "the cut of every flaw, weighted");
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

        [TestMethod, Description("Kind of a hit: the first weapon / root of the effect (game weaponType / magicType 1..6); a word that is no attribute of the game: 0 / 0")]
        public void HitTypes_ByElement()
        {
            Check.Eq(3, ForgeFormula.HitTypes(new[] { "sword", "fire" }).Key, "sword: weapon 3");
            Check.Eq(0, ForgeFormula.HitTypes(new[] { "sword", "fire" }).Value, "a weapon hit has no element");
            Check.Eq(1, ForgeFormula.HitTypes(new[] { "light", "fire" }).Value, "light skipped, fire: element 1");
            Check.Eq(2, ForgeFormula.HitTypes(new[] { "frost" }).Value, "frost 2");
            Check.Eq(3, ForgeFormula.HitTypes(new[] { "thunder" }).Value, "thunder 3");
            Check.Eq(6, ForgeFormula.HitTypes(new[] { "wood" }).Value, "wood 6");
            var none = ForgeFormula.HitTypes(new[] { "light", "dark" });
            Check.True(none.Key == 0 && none.Value == 0, "light / dark: no weapon, no element (no basis in Taoist)");
            Check.True(ForgeFormula.HitTypes(null).Key == 0, "no element");
        }

        [TestMethod, Description("Bases of an attack art: the basis its effect asks (the first element with one), none for light / dark")]
        public void BasTypesOf_SameAsRequirement()
        {
            var fire = new EffectCatalogItem { Element = new List<string> { "light", "fire", "palm" }, Size = "large" };
            var frost = new EffectCatalogItem { Element = new List<string> { "frost" } };
            var light = new EffectCatalogItem { Element = new List<string> { "light", "dark" } };
            Check.Eq("basFire", string.Join(",", ForgeFormula.BasTypesOf(new[] { fire })), "fire first: a fire base, not a palm one");
            Check.Eq("basisFire", ForgeFormula.Requirement(fire, ForgeFormula.ULTIMATE).Value.Key, "the basis asked is the same");
            Check.Eq("basFire,basFroze", string.Join(",", ForgeFormula.BasTypesOf(new[] { fire, frost, fire, light, null })), "a fusion: the basis of each effect");
            Check.Eq(0, ForgeFormula.BasTypesOf(new[] { light, null }).Count, "light / dark: no basis");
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
                var normal = ForgeFormula.DotTickDamage(s, 1000, 10);
                s.StatusTickMs = cfg.DotTickMs / 2;
                var fast = ForgeFormula.DotTickDamage(s, 1000, 10);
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
                Check.Eq(normal + ForgeFormula.RealmPower(10) / 100.0 + 1, ForgeFormula.DotTickDamage(s, 1000, 10), 1, "+1 % of the power of the realm, +1 % of the attack");
                Check.True(ForgeFormula.DotPoints(s) > 0 && ForgeFormula.DotEssence(s) > 0, "flat / % of attack need points and Dao Essence");
                s.StatusFlat = -100000;
                Check.Eq(1, ForgeFormula.DotTickDamage(s, 1, 10), 0, "a tick does at least 1 (flat within its least)");
                s.Status = ForgeStatusEnum.Chill;
                Check.Eq(0, ForgeFormula.DotTickDamage(s, 1000, 10), 0, "a status that does no damage has no ticks");
                Check.Eq(0, ForgeFormula.DotPoints(s), 0.001, "nor their points");
            }
            finally { ForgeFormula.TaoistOverride = null; }
        }
        [TestMethod, Description("NPC arts of a city: the same all the year, another the next year; price by realm and quality")]
        public void NpcArtStock_AndPrice()
        {
            var books = Enumerable.Range(0, 10).Select(i => new ForgedBook { SoleId = "b" + i }).ToList();
            var a = ForgeFormula.NpcArtStock(books, "town1", 3, 2).Select(x => x.SoleId).ToList();
            var again = ForgeFormula.NpcArtStock(books.AsEnumerable().Reverse(), "town1", 3, 2).Select(x => x.SoleId).ToList();
            Check.Eq(2, a.Count, "count");
            Check.True(a.SequenceEqual(again), "same stock all the year, whatever the order of the books", string.Join(",", a) + " / " + string.Join(",", again));
            var years = Enumerable.Range(4, 6).Select(y => string.Join(",", ForgeFormula.NpcArtStock(books, "town1", y, 2).Select(x => x.SoleId))).Distinct().Count();
            Check.True(years > 1, "changes with the years", years);
            Check.Eq(0, ForgeFormula.NpcArtStock(null, "t", 1, 2).Count, "no candidate");
            var cfg = ForgeFormula.Cfg;
            Check.Eq(cfg.NpcArtPricePerGrade * 2, ForgeFormula.NpcArtPrice(2, 1), "realm 2, quality 1");
            Check.True(ForgeFormula.NpcArtPrice(2, 3) > ForgeFormula.NpcArtPrice(2, 1), "a better quality costs more");
        }

        [TestMethod, Description("Battle power of the forged arts (BattlePowerHelper contributor): doubles with the realm, grows with the quality")]
        public void ArtPower_RealmAndQuality()
        {
            Check.Eq(6000d, ForgeFormula.ArtPower(1, 1), 1e-9, "realm 1, quality 1: 2 x 3000");
            Check.Eq(2d * ForgeFormula.ArtPower(4, 3), ForgeFormula.ArtPower(5, 3), 1e-9, "a realm more: twice");
            Check.True(ForgeFormula.ArtPower(5, 6) > ForgeFormula.ArtPower(5, 1), "a better quality: more");
            Check.True(ForgeFormula.ArtPower(10, 6) < ModLib.Helper.BattlePowerHelper.Artifact(10, 1), "below an artifact of the same realm");
        }
    }
}
