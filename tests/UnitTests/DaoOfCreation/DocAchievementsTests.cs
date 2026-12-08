using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_rLvJjS.Helper;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Linq;
using M = MOD_rLvJjS.Helper.DocAchievements;

namespace UnitTests.DaoOfCreation
{
    /// <summary>The achievements of Dao of Creation (DocAchievements): their milestones, values and texts.</summary>
    [TestClass]
    public class DocAchievementsTests
    {
        [TestMethod, Description("Every milestone: a unique id, a level 1-6, a stat of Dao of Creation (doc:), a name and a condition text")]
        public void Milestones()
        {
            Assert.AreEqual(M.MILESTONES.Length, M.MILESTONES.Select(x => x.key).Distinct().Count(), "unique keys");
            foreach (var m in M.MILESTONES)
            {
                Assert.IsTrue(m.level >= 1 && m.level <= 6, m.key);
                Assert.IsTrue(m.stat.StartsWith("doc:") && M.PER_LEVEL.ContainsKey(m.stat), $"{m.key}: {m.stat} is a stat of Dao of Creation");
                Assert.IsTrue(M.TargetOf(m.measure, m.target) > 0, $"{m.key}: a target");
            }
            Assert.AreEqual(ForgeForms.ALL.Length, M.TargetOf(M.Measure.Forms, 0), "every form");
        }

        [TestMethod, Description("The value grows with the level; an unknown stat gives nothing")]
        public void Values()
        {
            Assert.AreEqual(1.5, M.ValueOf(M.QUALITY, 1), 1e-9);
            Assert.AreEqual(18, M.ValueOf(M.COMPREHEND, 6), 1e-9);
            Assert.AreEqual(30, M.ValueOf(M.ESSENCE, 9), 1e-9, "level at most 6");
            Assert.AreEqual(0, M.ValueOf("EvadeChance", 3), 1e-9, "not a stat of Dao of Creation");
        }

        [TestMethod, Description("Met: the count reaches its target (a target 0 never)")]
        public void Met()
        {
            Assert.IsTrue(M.Met(5, 5));
            Assert.IsFalse(M.Met(4, 5));
            Assert.IsFalse(M.Met(10, 0));
        }

        [TestMethod, Description("Every text of the achievements is in achievement_localText.json (en/ch/tc/kr)")]
        public void Texts()
        {
            var keys = JArray.Parse(File.ReadAllText(TestSetup.Repo("3844723387", "ModProject", "ModConf", "achievement_localText.json"))).Select(x => (string)x["key"]).ToList();
            foreach (var m in M.MILESTONES)
            {
                Assert.IsTrue(keys.Contains($"doc_ach_{m.key}"), m.key);
                Assert.IsTrue(keys.Contains($"doc_ach_cond_{m.measure.ToString().ToLowerInvariant()}"), m.measure.ToString());
            }
            foreach (var s in M.PER_LEVEL.Keys)
                Assert.IsTrue(keys.Contains($"doc_ach_stat_{s.Substring(4).ToLowerInvariant()}"), s);
        }
    }
}
