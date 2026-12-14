using EGameTypeData;
using MOD_rLvJjS.Const;
using ModLib.Attributes;
using ModLib.AutoTest;
using ModLib.Helper;

namespace MOD_rLvJjS.Mod
{
    /// <summary>
    /// In-game test runner of Dao of Creation: the runner of ModLib (ModLib.AutoTest.AutoTestRunner, driven by
    /// GuiGuBaHuang-ModLib/scripts/game/run-autotest.ps1) with what is specific to this mod. Loaded only when
    /// &lt;mod cache&gt;\autotest\request.json exists (never for normal players). The scenarios: AutoTest/Scenarios
    /// (IScenarioDefinition classes of this assembly) and the tools of ModLib (effect galleries TE-xx, run only when asked
    /// by id). A record of the mod's features that a scenario must not leak into the next one: CaptureModState /
    /// RestoreModState (see the Taoist runner of GuiGuBaHuang-Taoist).
    /// </summary>
    [Cache(ModConst.AUTOTEST_EVENT, CacheType = CacheAttribute.CType.Global, WorkOn = CacheAttribute.WType.All)]
    public class AutoTestEvent : AutoTestRunner
    {
        /// <summary>Dao of Creation version in results.json.</summary>
        protected override string ModVersion => ModConst.DAO_OF_CREATION_VERSION;

        /// <summary>
        /// Local stand-in of BugSplat for the whole run: the errors the scenarios cause on purpose (e.g. TB-03, a banned
        /// effect of Dao Insight) never reach the server of the players' reports (BugSplat, the Endpoint fpage.site).
        /// </summary>
        private static MockBugSplatServer _bugSplat;

        /// <summary>
        /// A run: no description window by itself on the title screen (TT-01 opens it to check it); error reports go to
        /// a local stand-in of BugSplat.
        /// </summary>
        protected override void OnRequestLoaded(AutoTestRequest request)
        {
            _testRun = true;
            UITitleScreenEvent.NoIntro = true;
            if (_bugSplat == null) _bugSplat = new MockBugSplatServer();
            CrashReportHelper.ServerUrlOverride = _bugSplat.BaseUrl;
            // the reports of the run never reach the real Endpoint (fpage.site) either: the local stand-in gets them
            // (it answers 404: the report fails and is logged, nothing leaves the machine)
            try
            {
                foreach (var s in CrashReportHelper.Mods.Values)
                    if (!string.IsNullOrEmpty(s.Endpoint)) s.Endpoint = _bugSplat.BaseUrl + "/api/crash";
            }
            catch (System.Exception ex) { DebugHelper.WriteLine($"[AUTOTEST] crash report endpoints not redirected: {ex.Message}"); }
        }

        private static bool _testRun;

        /// <summary>
        /// The Eye of Providence window (GodEye) the game opens by itself after the intro of a new character: closed at once
        /// (it covered the screenshots of the first scenario after TP-01, as in Taoist).
        /// </summary>
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (!_testRun || e?.uiType?.uiName != "GodEye") return;
            try { g.ui.CloseUI(e.ui); DebugHelper.WriteLine("[AUTOTEST] GodEye opened by the game: closed"); } catch { }
        }

        /// <summary>TP-01 creates the test character when the run asks for it.</summary>
        protected override void OnNewCharacterRequested(bool on) => AutoTest.Scenarios.Title.TP01_NewCharacter.Requested = on;

        /// <summary>Called on every frame while set (a scenario that measures something frame by frame, TB-09); an error
        /// clears it.</summary>
        public static System.Action EveryFrame { get; set; }

        /// <summary>The runner's frame work, then <see cref="EveryFrame"/>.</summary>
        public override void OnMonoUpdate()
        {
            base.OnMonoUpdate();
            var f = EveryFrame;
            if (f == null) return;
            try { f(); }
            catch (System.Exception ex) { EveryFrame = null; DebugHelper.WriteLine($"[AUTOTEST] frame hook: {ex.Message}"); }
        }
    }
}
