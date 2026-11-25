using ModLib.AutoTest;
using MOD_rLvJjS.Const;
using MOD_rLvJjS.Mod;
using ModLib.Mod;
using System.Linq;
using static MOD_rLvJjS.AutoTest.AutoTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Title
{
    /// <summary>
    /// TT-01 (UITitleScreenEvent): the title screen shows the Dao of Creation version button and ModLib is recent enough.
    /// </summary>
    public class TT01_TitleScreen : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TT-01";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TT-01", Feature = "UITitleScreenEvent", Title = "Title screen shows the Dao of Creation button and ModLib is compatible", Scope = ScenarioScope.Title }
                .Step("login", c =>
                {
                    c.Info($"popups shown on the title screen (closed by the runner before the scenarios): {string.Join(", ", TitlePopups)}");
                    c.Assert(FindButtons(UIType.Login, UITitleScreenEvent.VersionText).Count == 1, $"button '{UITitleScreenEvent.VersionText}' exists");
                    c.Assert(VersionGreaterOrEqual(ModMaster.ModObj.Version, ModConst.MODLIB_REQUIRED_VERSION), $"ModLib {ModMaster.ModObj.Version} >= required {ModConst.MODLIB_REQUIRED_VERSION} (no warning popup)");
                })
                .Step("error reports window", c =>
                {
                    // the consent window of ModLib (BugSplat): Dao of Creation listed (ModConf/crash_reports.json); the answer of
                    // the player is put back afterwards
                    var t = ModTitleEvent.Instance;
                    if (!c.Assert(t != null, "ModLib title event")) return;
                    // the ModLib loaded may be an older copy of another mod (the first one loaded wins): its window is the old one
                    if (Static("ConsentText") == null) { _consent = -1; c.Skip("the ModLib.dll loaded (the copy of another mod, loaded first) has no consent window yet"); return; }
                    _consent = (int)t.CrashReportConsent;
                    _consentKey = t.CrashReportConsentKey;
                    t.AskCrashReportConsent(null);
                    var text = Static("ConsentText")?.GetValue(null) as string ?? "";
                    c.Info(text.Replace("\n", " | "));
                    c.Assert(Static("ConsentWindow")?.GetValue(null) != null, "the window is open");
                    c.Assert(text.Contains("Dao of Creation"), "Dao of Creation is listed among the mods sending reports");
                    c.Assert(text.Contains("BugSplat"), "the service is named");
                }, 1500)
                .Step("error reports answer kept", c =>
                {
                    var t = ModTitleEvent.Instance;
                    if (t == null || _consent < 0) return;
                    var answer = typeof(ModTitleEvent).GetMethod("AnswerConsent");
                    c.Assert(answer != null && (bool)answer.Invoke(null, new object[] { false }), "closed by its button");
                    t.CrashReportConsent = (ModLib.Enum.CrashReportConsentEnum)_consent;
                    t.CrashReportConsentKey = _consentKey;
                    ModLib.Helper.CacheHelper.SaveGlobalCache(t);
                    c.Info($"the player's answer put back: {t.CrashReportConsent} ({t.CrashReportConsentKey})");
                }, 800);
        }

        /// <summary>A static property of ModTitleEvent (null: not in the ModLib loaded).</summary>
        private static System.Reflection.PropertyInfo Static(string name) => typeof(ModTitleEvent).GetProperty(name);

        // the player's answer to the error reports, put back after the window was shown
        private static int _consent;
        private static string _consentKey;
    }
}
