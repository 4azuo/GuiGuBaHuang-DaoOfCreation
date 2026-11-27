using MOD_rLvJjS.Const;
using ModLib.Attributes;
using ModLib.AutoTest;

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

        /// <summary>Loaded only with a valid supporter key (ModMain.Licensed), then when a run asks for it.</summary>
        public override bool OnCacheHandler() => ModMain.Licensed && base.OnCacheHandler();

        /// <summary>A run: no description window by itself on the title screen (TT-01 opens it to check it).</summary>
        protected override void OnRequestLoaded(AutoTestRequest request) => UITitleScreenEvent.NoIntro = true;

        /// <summary>TP-01 creates the test character when the run asks for it.</summary>
        protected override void OnNewCharacterRequested(bool on) => AutoTest.Scenarios.Title.TP01_NewCharacter.Requested = on;
    }
}
