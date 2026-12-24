using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Object;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using M = MOD_rLvJjS.Helper.ForgeMastery;

namespace UnitTests.DaoOfCreation
{
    /// <summary>Mastery books: items, limits by level, the levels a martial art needs, shop and bosses.</summary>
    [TestClass]
    public class ForgeMasteryTests
    {
        private static ForgeStage Stance(int attack, int lifeMs = 6000, bool stack = false) => new ForgeStage { Pattern = ForgePatternEnum.Stance, AttackPercent = attack, LifeMs = lifeMs, StanceStack = stack };

        private static Dictionary<string, int> Need(ForgeStage s) => M.Needed(ForgeFormula.SKILL_RIGHT, new[] { s });

        [TestMethod, Description("Every level is an item of manual_itemProps.json and back, after the items of the forms")]
        public void Items()
        {
            var items = new HashSet<string>(JArray.Parse(File.ReadAllText(TestSetup.Repo("3844723387", "ModProject", "ModConf", "manual_itemProps.json"))).Select(x => (string)x["id"]));
            Check.Eq(ForgeForms.FIRST_ITEM + ForgeForms.ALL.Length, M.FIRST_ITEM, "the first item follows the forms");
            foreach (var s in M.KEYS)
                for (var l = 1; l <= M.Levels(s); l++)
                {
                    var id = M.ItemOf(s, l);
                    Check.True(items.Contains(id.ToString()) && M.Of(id) == (s, l) && ForgeForms.FormOf(id) == null, $"{s} {l}: item {id}");
                }
            Check.Eq(ForgeForms.ALL.Length + M.SERIES.Sum(x => x.Levels), items.Count, "no item without a book");
            Check.True(M.ItemOf("Attack", 0) == 0 && M.ItemOf("Attack", 5) == 0 && M.Of(1) == null, "no other item");
        }

        [TestMethod, Description("Settings: a limit for every level, each wider than the one before; the tiers used exist, each harder")]
        public void Settings()
        {
            var c = ForgeFormula.Cfg;
            foreach (var s in M.SERIES)
            {
                var limits = c.MasteryLimits[s.Key];
                Check.Eq(s.Levels + 1, limits.Count, $"{s.Key}: limits");
                for (var l = 1; l < limits.Count; l++) Check.True(M.IsMinimum(s.Key) ? limits[l] < limits[l - 1] : limits[l] > limits[l - 1], $"{s.Key} {l} is wider");
                for (var l = 1; l <= s.Levels; l++) Check.True(c.MasteryTiers.ContainsKey(M.TierOf(s.Key, l).ToString()), $"{s.Key} {l}: tier {M.TierOf(s.Key, l)}");
            }
            for (var t = 2; t <= c.MasteryTiers.Count; t++)
                Check.True(c.MasteryTiers[$"{t}"].Realm > c.MasteryTiers[$"{t - 1}"].Realm && c.MasteryTiers[$"{t}"].Insight > c.MasteryTiers[$"{t - 1}"].Insight, $"tier {t} is harder");
        }

        [TestMethod, Description("The level a design needs: 10 % attack none, 20 % level 1, 30 % level 2...; duration, stacking, projectiles, status, power options, cooldown")]
        public void Needed()
        {
            foreach (var x in new[] { (10, 0), (11, 1), (20, 1), (21, 2), (30, 2), (40, 3), (50, 4) })
                Check.Eq(x.Item2, Need(Stance(x.Item1)).TryGetValue(M.ATTACK, out var l) ? l : 0, $"{x.Item1} % attack");
            Check.Eq(3, Need(Stance(10, 20000))[M.DURATION], "20 s");
            Check.Eq(1, Need(Stance(10, 6000, true))[M.STACK], "stacking");
            Check.Eq(0, M.Needed(ForgeFormula.STEP, new[] { Stance(50, 20000, true) }).Count, "a step: none");
            Check.Eq(3, Need(new ForgeStage { Pattern = ForgePatternEnum.Projectile, Count = 15 })[M.COUNT], "15 projectiles");
            Check.False(Need(new ForgeStage { Pattern = ForgePatternEnum.Projectile, Count = 5, LifeMs = 20000 }).Any(), "the life of a projectile is no stance");
            Check.Eq(3, Need(new ForgeStage { Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Burn, StatusChance = 100 })[M.STATUS], "a status of 100 %");
            Check.Eq(2, M.Needed(ForgeFormula.SKILL_LEFT, new[] { new ForgeStage() }, new ForgeBoosts { CooldownMul = ForgeFormula.Cfg.MaxCooldownMul })[M.BOOSTS], "the longest cooldown");
            var heart = new[] { Stance(10) };
            Check.Eq(3, M.Needed(ForgeFormula.ABILITY, heart, null, ForgeTriggerEnum.Periodic, 1f)[M.COOLDOWN], "a heart art every second");
            Check.Eq(0, M.Needed(ForgeFormula.ABILITY, heart, null, ForgeTriggerEnum.BattleStart, 1f).Count, "once at the start: its cooldown is nothing");
        }

        [TestMethod, Description("The default numbers of every pattern and the highest numbers of the sliders are allowed at the level that says so")]
        public void ClampAndLimits()
        {
            for (var level = 0; level <= 4; level++)
            {
                var at = level;
                Func<string, int> levelOf = s => Math.Min(at, M.Levels(s));
                foreach (ForgePatternEnum p in Enum.GetValues(typeof(ForgePatternEnum)))
                {
                    var s = new ForgeStage { Pattern = p, Count = 15, Hits = 8, AttackPercent = 50, DefensePercent = 50, ResistPercent = 60, HealPercent = 30, LifeMs = 20000, Status = ForgeStatusEnum.Burn, StatusChance = 100 };
                    M.Clamp(s, levelOf);
                    Check.True(Need(s).All(x => x.Value <= levelOf(x.Key)), $"{p}, level {at}: within the limits ({string.Join(", ", Need(s).Select(x => $"{x.Key} {x.Value}"))})");
                    if (at == 4) Check.True(s.LifeMs == 20000 && s.Count == 15 && s.Hits == 8 && s.StatusChance == 100, $"{p}: every book, nothing cut");
                }
                var b = new ForgeBoosts { MpPercent = (int)M.BoostLimit("MpPercent", levelOf(M.BOOSTS)), HpPercent = (int)M.BoostLimit("HpPercent", levelOf(M.BOOSTS)), ExtraDelayMs = (int)M.BoostLimit("ExtraDelayMs", levelOf(M.BOOSTS)), CooldownMul = M.BoostLimit("CooldownMul", levelOf(M.BOOSTS)) };
                Check.True(M.LevelFor(M.BOOSTS, M.BoostShare(b)) <= levelOf(M.BOOSTS), $"power options, level {at}: MP {b.MpPercent}, HP {b.HpPercent}, {b.ExtraDelayMs} ms, x{b.CooldownMul}");
            }
        }

        [TestMethod, Description("A city sells next levels of the first tiers only; a boss leaves next levels of its realm or below")]
        public void ShopAndBosses()
        {
            var levels = M.KEYS.ToDictionary(x => x, x => 0);
            Func<string, int> levelOf = s => levels[s];
            var stocks = Enumerable.Range(0, 200).Select(y => M.Stock("town1", y, 3, levelOf)).ToList();
            Check.True(stocks.All(x => x.Count <= 3 && x.All(b => b.Level == 1 && M.IsSold(b.Series, 1))), "first levels");
            Check.False(stocks.Any(x => x.Any(b => b.Series == M.STACK)), "stacking: bosses only");
            Check.Seq(stocks[7], M.Stock("town1", 7, 3, levelOf), "the same all year");
            var rnd = new Random(1);
            Check.True(M.Draw(rnd, 1, levelOf) == null, "a boss of realm 1: none");
            var drawn = Enumerable.Range(0, 500).Select(_ => M.Draw(rnd, 4, levelOf).Value).Distinct().ToList();
            Check.True(drawn.All(x => x.Level == 1 && M.RealmFor(x.Series, 1) <= 4) && drawn.All(x => x.Series != M.STACK), "realm 4: its books only");
            foreach (var s in M.KEYS) levels[s] = M.Levels(s);
            Check.True(M.Draw(rnd, 10, levelOf) == null && M.Stock("town1", 1, 3, levelOf).Count == 0, "every book studied: none left");
        }
    }
}
