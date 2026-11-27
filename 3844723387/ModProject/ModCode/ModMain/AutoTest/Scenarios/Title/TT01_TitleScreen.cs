using ModLib.AutoTest;
using MOD_rLvJjS.Const;
using MOD_rLvJjS.Mod;
using ModLib.Helper;
using ModLib.Mod;
using System.Linq;
using static MOD_rLvJjS.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.TownTestHelper;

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
            return new Scenario { Id = "TT-01", Feature = "UITitleScreenEvent", Title = "Title screen shows the Dao of Creation button and ModLib is compatible", Scope = ScenarioScope.Title, Overlay = false }
                .Step("login", c =>
                {
                    c.Info($"popups shown on the title screen (closed by the runner before the scenarios): {string.Join(", ", TitlePopups)}");
                    c.Assert(FindButtons(UIType.Login, UITitleScreenEvent.VersionText).Count == 1, $"button '{UITitleScreenEvent.VersionText}' exists");
                    c.Assert(VersionGreaterOrEqual(ModMaster.ModObj.Version, ModConst.MODLIB_REQUIRED_VERSION), $"ModLib {ModMaster.ModObj.Version} >= required {ModConst.MODLIB_REQUIRED_VERSION} (no warning popup)");
                })
                .Step("title buttons", c =>
                {
                    // the popups closed: the row of the buttons of the mods at the bottom (ModLib TitleModHelper)
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo, UIType.CheckPopup);
                    var b = UITitleScreenEvent.VersionButton;
                    var rt = b == null ? null : ((UnityEngine.Component)b.Component).GetComponent<UnityEngine.RectTransform>();
                    var cam = UnityEngine.Camera.main;
                    var screen = rt == null ? UnityEngine.Vector2.zero : UnityEngine.RectTransformUtility.WorldToScreenPoint(null, rt.position);
                    var canvas = rt?.GetComponentInParent<UnityEngine.Canvas>();
                    var cam2 = canvas == null || canvas.renderMode == UnityEngine.RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                    var at = rt == null ? UnityEngine.Vector2.zero : UnityEngine.RectTransformUtility.WorldToScreenPoint(cam2, rt.position);
                    c.Info($"version button: screen {at.x:0},{at.y:0} of {UnityEngine.Screen.width}x{UnityEngine.Screen.height}; row: {ModLib.Helper.TitleModHelper.Buttons.Count} button(s), {ModLib.Helper.TitleModHelper.LastLayout}");
                    c.Assert(rt != null && at.y > 0 && at.y < UnityEngine.Screen.height * 0.3f && UnityEngine.Mathf.Abs(at.x - UnityEngine.Screen.width / 2f) < UnityEngine.Screen.width * 0.25f, "the version button at the bottom, centered");
                }, 800)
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
                    // closed by its button, unless another window took its place (a notice of a mod opened directly)
                    var answer = typeof(ModTitleEvent).GetMethod("AnswerConsent");
                    var closed = answer != null && (bool)answer.Invoke(null, new object[] { false });
                    if (!closed) c.Info("the consent window was already closed (replaced by another window)");
                    t.CrashReportConsent = (ModLib.Enum.CrashReportConsentEnum)_consent;
                    t.CrashReportConsentKey = _consentKey;
                    ModLib.Helper.CacheHelper.SaveGlobalCache(t);
                    c.Info($"the player's answer put back: {t.CrashReportConsent} ({t.CrashReportConsentKey})");
                }, 800)
                .Step("description window", c =>
                {
                    // not opened by itself in a run (UITitleScreenEvent.NoIntro): opened here, with the supporter of the key
                    c.Assert(!UITitleScreenEvent.IntroShown, "not opened by itself during the autotest (it would come up in a scenario)");
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo);
                    c.Assert(UITitleScreenEvent.ReadDescription(ModMain.ModObj.ModId).Length > 1000, "the description of ModAssets is read");
                    c.Assert(UITitleScreenEvent.ShowIntro(ModMain.ModObj.ModId), "opened now (no other window of its type)");
                }, 1000)
                .Step("description window: supporter", c =>
                {
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong), "the window is open");
                    c.Assert(UITitleScreenEvent.SupporterText != null, "the supporter of the key at the top right");
                    c.Assert(UITitleScreenEvent.LicenseLink != null, "the link to the key window under it");
                    var sp = UITitleScreenEvent.SupporterText?.Pos() ?? UnityEngine.Vector2.zero;
                    var lp = UITitleScreenEvent.LicenseLink?.Pos() ?? UnityEngine.Vector2.zero;
                    c.Assert(sp.x > 0f && sp.y > 0f, $"the supporter in the top right quarter, not the center ({sp})");
                    c.Assert(lp.y < sp.y && lp.x > 0f, $"the link under the supporter ({lp})");
                    c.Info($"supporter: {UITitleScreenEvent.SupporterText?.Item?.text?.Replace("\n", " | ")}; link: {UITitleScreenEvent.LicenseLink?.ButtonLabel?.text}");
                    c.Snap("description");
                    CloseAll(UIType.TextInfoLong);
                }, 800);
        }

        /// <summary>A static property of ModTitleEvent (null: not in the ModLib loaded).</summary>
        private static System.Reflection.PropertyInfo Static(string name) => typeof(ModTitleEvent).GetProperty(name);

        // the player's answer to the error reports, put back after the window was shown
        private static int _consent;
        private static string _consentKey;
    }
}
