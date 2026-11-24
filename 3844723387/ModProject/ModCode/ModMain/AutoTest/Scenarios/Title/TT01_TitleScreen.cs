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
                });
        }
    }
}
