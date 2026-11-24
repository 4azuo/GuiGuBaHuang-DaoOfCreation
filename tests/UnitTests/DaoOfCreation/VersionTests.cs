using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_rLvJjS.Const;
using MOD_rLvJjS.Mod;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Text.RegularExpressions;

namespace UnitTests.DaoOfCreation
{
    /// <summary>
    /// Versions: the ModLib check of the title screen and the version read by the release scripts.
    /// </summary>
    [TestClass]
    public class VersionTests
    {
        [TestMethod, Description("UITitleScreenEvent.CompareVersion: current >= required, numeric parts")]
        public void CompareVersion_NumericParts()
        {
            Check.True(UITitleScreenEvent.CompareVersion("2.2.36", "2.2.36"), "equal versions");
            Check.True(UITitleScreenEvent.CompareVersion("2.2.36", "2.2.40"), "newer patch");
            Check.True(UITitleScreenEvent.CompareVersion("2.2.36", "2.10.0"), "newer minor (10 > 2, not text order)");
            Check.False(UITitleScreenEvent.CompareVersion("2.2.36", "2.2.9"), "older patch (9 < 36)");
            Check.False(UITitleScreenEvent.CompareVersion("2.2.36", "1.9.99"), "older major");
        }

        [TestMethod, Description("The version of ModConst is found by the release scripts (3844723387/scripts/settings.json versionPattern)")]
        public void ReleaseVersion_MatchesModConst()
        {
            var settings = JObject.Parse(File.ReadAllText(TestSetup.Repo("3844723387", "scripts", "settings.json")));
            var file = TestSetup.Repo("3844723387", (string)settings["versionFile"]);
            var m = Regex.Match(File.ReadAllText(file), (string)settings["versionPattern"]);
            Check.True(m.Success, "versionPattern matches the version file", file);
            Check.Eq(ModConst.DAO_OF_CREATION_VERSION, m.Groups[1].Value, "release version = ModConst.DAO_OF_CREATION_VERSION");
        }
    }
}
