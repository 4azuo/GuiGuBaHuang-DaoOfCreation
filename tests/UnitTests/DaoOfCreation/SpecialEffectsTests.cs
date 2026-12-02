using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Object;
using ModLib.Object;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace UnitTests.DaoOfCreation
{
    /// <summary>
    /// The special effects of Dao Insight (docs/DaoOfCreation/06-Special-Effects-Survey.md): zones (slowed time, binding,
    /// gravity, gale), lock-on, root, clone - their price (above any status), duration and upkeep, their manuals (rare,
    /// hard), and which effects of the catalog suit them (the look matches what it does).
    /// </summary>
    [TestClass]
    public class SpecialEffectsTests
    {
        private static ForgeStage Zone(ForgeFieldEnum f, string path = "Effect\\Battle\\Skill\\test") =>
            new ForgeStage { EffectPath = path, Pattern = ForgePatternEnum.Field, Field = f, Radius = 3f, LifeMs = 6000, IntervalMs = 1000 };

        private static List<EffectCatalogItem> _catalog;

        /// <summary>The effect catalog of the mod read from its file (EffectCatalogHelper needs the game).</summary>
        private static List<EffectCatalogItem> Catalog()
        {
            if (_catalog != null) return _catalog;
            var dir = AppDomain.CurrentDomain.BaseDirectory;
            string file = null;
            for (var d = new DirectoryInfo(dir); d != null && file == null; d = d.Parent)
            {
                var f = Path.Combine(d.FullName, "3844723387", "ModProject", "ModConf", "skillforge_effectcatalog.json");
                if (File.Exists(f)) file = f;
            }
            Assert.IsNotNull(file, "skillforge_effectcatalog.json found");
            _catalog = JsonConvert.DeserializeObject<List<EffectCatalogItem>>(File.ReadAllText(file));
            return _catalog;
        }

        private static EffectCatalogItem Find(string path) => Catalog().FirstOrDefault(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));

        [TestMethod, Description("Every special effect costs more insight and Dao Essence than the dearest status, and more the longer it lasts")]
        public void Specials_DearerThanAnyStatus()
        {
            var cfg = ForgeFormula.Cfg;
            var dearest = cfg.Statuses.Values.Max(x => x.Points);
            var dearestEssence = cfg.Statuses.Values.Max(x => x.Essence);
            foreach (var kv in cfg.Specials)
            {
                Check.True(kv.Value.Points > dearest, $"{kv.Key}: {kv.Value.Points} points > {dearest} (dearest status)");
                Check.True(kv.Value.Essence > dearestEssence, $"{kv.Key}: {kv.Value.Essence} Dao Essence > {dearestEssence}");
            }
            var shortZone = Zone(ForgeFieldEnum.TimeSlow);
            shortZone.LifeMs = 2000;
            var longZone = Zone(ForgeFieldEnum.TimeSlow);
            longZone.LifeMs = 8000;
            Check.True(ForgeFormula.SpecialPoints(longZone) > ForgeFormula.SpecialPoints(shortZone), "a longer zone needs more points");
            Check.True(ForgeFormula.Points(ForgeFormula.SKILL_RIGHT, new[] { longZone }) - ForgeFormula.Points(ForgeFormula.SKILL_RIGHT, new[] { Zone(ForgeFieldEnum.Steady) }) >= cfg.Specials["FieldTime"].Points,
                "the zone's points are in the points of the art");
            Check.True(ForgeFormula.Cost(ForgeFormula.SKILL_RIGHT, new[] { longZone }) > ForgeFormula.Cost(ForgeFormula.SKILL_RIGHT, new[] { Zone(ForgeFieldEnum.Steady) }) + cfg.Specials["FieldTime"].Essence - 0.05,
                "and its Dao Essence in the cost");
            Check.True(cfg.Statuses["Root"].Points > cfg.Statuses["Freeze"].Points, "root dearer than freeze (it lasts longer)");
        }

        [TestMethod, Description("The longest of each special effect can still be made: its Dao Essence within MaxEssence (dear, not impossible)")]
        public void Specials_LongestIsMakeable()
        {
            var cfg = ForgeFormula.Cfg;
            // with Taoist the extra hits of a field cost more (ExtraHitMul): checked both ways
            foreach (var taoist in new[] { false, true })
            {
            ForgeFormula.TaoistOverride = taoist;
            try
            {
            foreach (var f in new[] { ForgeFieldEnum.TimeSlow, ForgeFieldEnum.Bind, ForgeFieldEnum.Gravity, ForgeFieldEnum.Gale })
            {
                var z = Zone(f);
                z.LifeMs = (int)(cfg.Specials[ForgeForms.OfField(f)].MaxSec * 1000);
                var cost = ForgeFormula.Cost(ForgeFormula.SKILL_RIGHT, new[] { z });
                Check.Info($"{(taoist ? "with Taoist, " : "")}{f} {z.LifeMs / 1000} s: {cost} Dao Essence, {ForgeFormula.Points(ForgeFormula.SKILL_RIGHT, new[] { z })} points");
                Check.True(cost <= cfg.MaxEssence, $"{f} at its longest: {cost} <= {cfg.MaxEssence} Dao Essence", cost);
            }
            var clone = new ForgeStage { EffectPath = "Effect\\Battle\\Skill\\test", Pattern = ForgePatternEnum.Clone, LifeMs = (int)(cfg.Specials["Clone"].MaxSec * 1000) };
            var cloneCost = ForgeFormula.Cost(ForgeFormula.SKILL_RIGHT, new[] { clone });
            Check.Info($"clone {clone.LifeMs / 1000} s: {cloneCost} Dao Essence, {ForgeFormula.Points(ForgeFormula.SKILL_RIGHT, new[] { clone })} points");
            Check.True(cloneCost <= cfg.MaxEssence, $"a clone at its longest: {cloneCost} <= {cfg.MaxEssence}", cloneCost);
            }
            finally { ForgeFormula.TaoistOverride = null; }
            }
        }

        [TestMethod, Description("Duration of a special effect: at most its MaxSec (played and priced so); upkeep only while it lasts; weapon arts pay SP")]
        public void Specials_DurationAndUpkeep()
        {
            var cfg = ForgeFormula.Cfg;
            var z = Zone(ForgeFieldEnum.Bind);
            z.LifeMs = 20000;
            Check.Eq((double)cfg.Specials["FieldBind"].MaxSec, ForgeFormula.SpecialSec(z), 1e-5, "capped at MaxSec");
            Check.Eq((int)(cfg.Specials["FieldBind"].MaxSec * 1000), ForgeFormula.PlayedStages(new[] { z }, null)[0].LifeMs, "played for MaxSec");
            Check.Eq(20000, z.LifeMs, "the book keeps its number");
            Check.Eq((double)cfg.Specials["FieldBind"].UpkeepPercent, ForgeFormula.UpkeepPercent(z), 1e-5, "upkeep a second");
            var steady = Zone(ForgeFieldEnum.Steady);
            Check.Eq(0.0, ForgeFormula.UpkeepPercent(steady), 1e-9, "a plain field: no upkeep");
            Check.Eq(6000, ForgeFormula.PlayedStages(new[] { steady }, null)[0].LifeMs, "a plain field plays its own time");
            var lockOn = new ForgeStage { Pattern = ForgePatternEnum.Projectile, HomingDeg = 90, Seek = ForgeSeekEnum.LockWeakest };
            Check.Eq(0.0, ForgeFormula.SpecialSec(lockOn), 1e-9, "a lock lasts no time");
            Check.Eq(0.0, ForgeFormula.UpkeepPercent(lockOn), 1e-9, "a lock has no upkeep");
            Check.True(ForgeFormula.UpkeepUsesSp(new EffectCatalogItem { Element = new List<string> { "sword" } }), "a sword art pays SP");
            Check.False(ForgeFormula.UpkeepUsesSp(new EffectCatalogItem { Element = new List<string> { "frost" } }), "a frost art pays MP");
        }

        [TestMethod, Description("Zones are not support fields, they hit; a clone does not hit; a lock needs homing")]
        public void Specials_Kinds()
        {
            foreach (var f in new[] { ForgeFieldEnum.TimeSlow, ForgeFieldEnum.Bind, ForgeFieldEnum.Gravity, ForgeFieldEnum.Gale })
            {
                var z = Zone(f);
                Check.True(z.IsZone, $"{f} is a zone");
                Check.False(z.IsSupport, $"{f} is not a support field");
                Check.True(z.DoesHit, $"{f} hits");
            }
            Check.True(Zone(ForgeFieldEnum.Heal).IsSupport && !Zone(ForgeFieldEnum.Heal).IsZone, "heal: support, not a zone");
            var clone = new ForgeStage { Pattern = ForgePatternEnum.Clone, LifeMs = 8000 };
            Check.False(clone.DoesHit, "a clone does not hit");
            Check.Eq("Clone", ForgeFormula.SpecialOf(clone), "the special of a clone");
            var noHoming = new ForgeStage { Pattern = ForgePatternEnum.Projectile, Seek = ForgeSeekEnum.LockNearest };
            Check.Eq(ForgeSeekEnum.Front, ForgeFormula.SeekOf(noHoming), "no homing: no lock");
            Check.Null(ForgeFormula.SpecialOf(noHoming), "and no special");
            noHoming.HomingDeg = 60;
            Check.Eq("Seek", ForgeFormula.SpecialOf(noHoming), "homing + lock: Soul Chase");
            Check.True(ForgeFormula.IsControl(ForgeStatusEnum.Root), "root is a control (shorter on a boss)");
            Check.True(ForgeFormula.STATUS_OF["earth"].Contains(ForgeStatusEnum.Root) && ForgeFormula.STATUS_OF["wood"].Contains(ForgeStatusEnum.Root), "root: earth and wood");
        }

        [TestMethod, Description("Manuals: each special effect needs its own manual (never sold, hardest to study, items after the others), only strong bosses leave them")]
        public void Specials_Manuals()
        {
            var cfg = ForgeFormula.Cfg;
            Check.SetEq(new[] { "FieldTime", "FieldBind", "FieldGravity", "FieldGale", "Seek", "Root", "Clone" }, ForgeForms.SPECIAL, "special forms");
            foreach (var f in ForgeForms.SPECIAL)
            {
                Check.True(ForgeForms.ItemOf(f) > 0 && ForgeForms.FormOf(ForgeForms.ItemOf(f)) == f, $"{f}: an item");
                Check.False(ForgeForms.BASIC.Contains(f), $"{f}: not sold");
                Check.True(ForgeForms.InsightFor(f) > cfg.ManualInsightMaster && ForgeForms.RealmFor(f) > cfg.ManualRealmMaster, $"{f}: harder than a master manual");
                Check.Eq(f == "FieldTime" ? cfg.ManualRealmTimeSpace : cfg.ManualRealmSpecial, ForgeForms.RealmFor(f), $"{f}: realm to study it");
            }
            Check.True(ForgeForms.Needed(ForgeFormula.SKILL_RIGHT, new[] { Zone(ForgeFieldEnum.Gravity) }).Contains("FieldGravity"), "a gravity zone needs its manual");
            var lockOn = new ForgeStage { Pattern = ForgePatternEnum.Projectile, HomingDeg = 90, Seek = ForgeSeekEnum.LockMarked };
            Check.True(ForgeForms.Needed(ForgeFormula.SKILL_LEFT, new[] { lockOn }).Contains("Seek"), "a lock needs Soul Chase");
            var root = new ForgeStage { Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Root };
            Check.True(ForgeForms.Needed(ForgeFormula.SKILL_RIGHT, new[] { root }).Contains("Root"), "the root status needs its manual");
            Check.True(ForgeForms.Needed(ForgeFormula.SKILL_RIGHT, new[] { new ForgeStage { Pattern = ForgePatternEnum.Clone } }).Contains("Clone"), "a clone needs its manual");
            Check.Eq(8, ForgeForms.RealmFor("FieldTime"), "slowed time (time and space): realm 8");
            // drops: a boss leaves only manuals of its realm or below; a weak boss never a special one, a strong one sometimes
            var rnd = new Random(7);
            Check.False(Enumerable.Range(0, 2000).Any(_ => ForgeForms.IsSpecial(ForgeForms.Draw(rnd, cfg.ManualSpecialMinGrade - 1))), "a boss below ManualSpecialMinGrade: never");
            var strong = Enumerable.Range(0, 4000).Count(_ => ForgeForms.IsSpecial(ForgeForms.Draw(rnd, 8))) / 4000.0;
            Check.Eq(cfg.ManualSpecialChance, strong, 0.03, "a strong boss: ManualSpecialChance of its manuals");
            for (var grade = 1; grade <= 10; grade++)
            {
                var g = grade;
                var drawn = Enumerable.Range(0, 3000).Select(_ => ForgeForms.Draw(rnd, g)).ToList();
                var forms = drawn.Where(f => f != null).ToList();
                var above = forms.Where(f => ForgeForms.RealmFor(f) > g).Distinct().ToList();
                var below = forms.Where(f => ForgeForms.RealmFor(f) < g - cfg.ManualRealmBelow).Distinct().ToList();
                Check.Info($"boss of realm {g}: {forms.Count}/3000 manuals, realms {string.Join(" ", forms.Select(ForgeForms.RealmFor).Distinct().OrderBy(x => x))}");
                Check.Eq(0, above.Count, $"a boss of realm {g} leaves no manual above its realm ({string.Join(", ", above)})");
                Check.Eq(0, below.Count, $"a boss of realm {g} leaves no manual more than {cfg.ManualRealmBelow} realms below it ({string.Join(", ", below)})");
            }
            Check.True(ForgeForms.Draw(rnd, 1) != null && ForgeForms.Draw(rnd, 3) != null, "a weak boss always has manuals of its band");
            Check.False(Enumerable.Range(0, 5000).Any(_ => ForgeForms.Draw(rnd, 7) == "FieldTime"), "slowed time: never from a boss below realm 8");
            Check.True(Enumerable.Range(0, 20000).Any(_ => ForgeForms.Draw(rnd, 8) == "FieldTime"), "slowed time: from a boss of realm 8");
        }

        [TestMethod, Description("The look of the effect must match the special effect: a fire burst cannot slow time; each special has effects that suit it")]
        public void Specials_FitTheirEffects()
        {
            var fireBurst = new EffectCatalogItem { Path = "x", Element = new List<string> { "fire" }, Usage = new List<string> { "explosion", "aoe" }, Tags = new List<string> { "red", "burst" } };
            var frostMist = new EffectCatalogItem { Path = "y", Element = new List<string> { "frost" }, Usage = new List<string> { "field" }, Tags = new List<string> { "mist" } };
            Check.False(ForgeFormula.SpecialFits(fireBurst, "FieldTime"), "a fire burst does not slow time");
            Check.True(ForgeFormula.SpecialFits(frostMist, "FieldTime"), "a frost mist field does");
            Check.False(ForgeFormula.SpecialFits(fireBurst, "FieldGravity"), "a fire burst does not pull");
            Check.False(ForgeFormula.SpecialFits(null, "FieldTime"), "no effect: no");
            Check.False(ForgeFormula.SpecialFits(frostMist, "Unknown"), "unknown special: no");

            // the catalog: every special has a fair number of effects that suit it (not none, not all)
            var forgeable = Catalog().Where(x => x.Kind == "Skill" || x.Kind == "Unit").ToList();
            foreach (var name in ForgeFormula.Cfg.Specials.Keys)
            {
                var fits = forgeable.Where(x => ForgeFormula.SpecialFits(x, name)).ToList();
                Check.Info($"{name}: {fits.Count} effects, e.g. {string.Join(", ", fits.Take(6).Select(x => x.Name))}");
                Check.True(fits.Count >= 8, $"{name}: at least 8 effects suit it", fits.Count);
                Check.True(fits.Count < forgeable.Count / 2, $"{name}: not most of the catalog", fits.Count);
            }

            // a stage whose effect does not suit its special is refused (CannotForge: doc_special_err_misfit)
            var burst = forgeable.First(x => x.Kind == "Skill" && x.Element.Contains("fire") && x.Usage.Contains("explosion") && !ForgeFormula.SpecialFits(x, "FieldTime"));
            var mist = forgeable.First(x => ForgeFormula.SpecialFits(x, "FieldTime"));
            Check.SetEq(new[] { "FieldTime" }, ForgeFormula.Misfits(new[] { Zone(ForgeFieldEnum.TimeSlow, burst.Path) }, Find), $"{burst.Name} cannot slow time");
            Check.Eq(0, ForgeFormula.Misfits(new[] { Zone(ForgeFieldEnum.TimeSlow, mist.Path) }, Find).Count, $"{mist.Name} can");
            Check.Eq(0, ForgeFormula.Misfits(new[] { Zone(ForgeFieldEnum.Steady, burst.Path) }, Find).Count, "a plain field: any effect");
        }
    }
}
