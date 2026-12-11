using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Mod;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using System;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Core
{
    /// <summary>
    /// TG-09 (Dao of Creation alone): the game started with the required mods only (ModLib and Dao of Creation; the runner's
    /// switch -RequiredModsOnly leaves the optional mods unloaded): Taoist and Myriad Races are not loaded, what Dao of
    /// Creation reads from them falls back (no Taoist damage pipeline: extra hits at their own price; no lasting resistance
    /// from a race or a constitution), its events are up, the Dao Insight window opens, and a month runs to its end with
    /// nothing thrown. With an optional mod loaded (a normal run) the scenario is skipped.
    /// </summary>
    public class TG09_Standalone : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TG-09";

        /// <summary>The optional mods of Dao of Creation: mod id -> name (their assemblies are MOD_&lt;id&gt;).</summary>
        public static readonly (string id, string name)[] OPTIONAL = { ("nE7UL2", "Taoist"), ("tzPClH", "Myriad Races") };

        /// <summary>The optional mods whose assembly is loaded.</summary>
        public static string[] LoadedOptional() =>
            OPTIONAL.Where(m => AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "MOD_" + m.id)).Select(m => m.name).ToArray();

        /// <summary>
        /// The intro of a new character (IntoGameInfo, IntoGameDrama: Taoist closes them with its option SkipIntro, alone
        /// they stay) and the artifact window it may open, closed with the dramas: they would hold the month.
        /// </summary>
        private static void CloseIntro()
        {
            CloseAll(UIType.IntoGameInfo, UIType.IntoGameDrama, UIType.GodEye, UIType.PiscesPendant, UIType.DevilDemon);
            DismissDramas();
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            var standalone = false;
            var month0 = 0;
            DateTime at = DateTime.MinValue;
            var clicked = false;
            return new Scenario { Id = Id, Feature = "Core", Title = "Dao of Creation without its optional mods (Taoist, Myriad Races)", Overlay = false }
                .Step("only the required mods", c =>
                {
                    var loaded = LoadedOptional();
                    if (loaded.Length > 0)
                    {
                        c.Skip($"optional mods loaded ({string.Join(", ", loaded)}): run with the runner's switch for the required mods only");
                        return;
                    }
                    standalone = true;
                    CloseIntro();
                    c.Assert(true, "no optional mod loaded: " + string.Join(", ", OPTIONAL.Select(x => x.name)));
                    c.Assert(!ForgeFormula.TaoistLoaded, "Taoist: its damage pipeline absent");
                    c.AssertEqual(1f, ForgeFormula.ExtraHitMul, "extra hits at their own price (no Taoist factor)");
                    c.AssertEqual(0, ForgeStatuses.UnitResistOf(Player.GetUnitId(), ForgeStatusEnum.None), "the player: no lasting resistance (no race, no constitution)");
                })
                .Step("Dao of Creation's events and window", c =>
                {
                    if (!standalone) return;
                    c.Assert(ModMain.ModObj?.ModSettings != null, "Dao of Creation loaded (mod_configs.json)");
                    c.Assert(SkillForgeEvent.Instance != null, "SkillForgeEvent cached");
                    c.Assert(DocApi.IsReady, "DocApi ready");
                    c.Info($"Dao Essence {SkillForgeEvent.Instance?.GetEssence(Player):0.0}");
                    SkillForgeEvent.OpenWindow();
                }, 1500)
                .Step("the Dao Insight window opened", c =>
                {
                    if (!standalone) return;
                    c.Assert(SkillForgeEvent.Window != null, "the Dao Insight window (screenshot of this step)");
                    SkillForgeEvent.CloseWindow();
                    CloseAll();
                })
                .Step("a month passes", c =>
                {
                    if (!standalone) return;
                    CloseIntro();
                    CloseAll();
                    month0 = GameHelper.GetGameTotalMonth();
                    at = DateTime.Now;
                    var btn = g.ui.GetUI<UIMapMain>(UIType.MapMain)?.uiPlayerInfo?.btnNextMonth;
                    if (!c.Assert(btn != null && btn.gameObject.activeInHierarchy, "the next month button")) { standalone = false; return; }
                    btn.onClick.Invoke();
                })
                .Wait("the month done", c =>
                {
                    if (!standalone) return true;
                    CloseIntro();
                    if (g.world.run.isRunning || g.ui.HasUI(UIType.LoadingBar)) return false;
                    ClickButton("Yes", "Confirm", "OK", "是", "确定");
                    if (!clicked && GameHelper.GetGameTotalMonth() == month0 && (DateTime.Now - at).TotalSeconds > 8)
                    {
                        clicked = true;
                        CloseAll();
                        g.ui.GetUI<UIMapMain>(UIType.MapMain)?.uiPlayerInfo?.btnNextMonth?.onClick.Invoke();
                    }
                    return GameHelper.GetGameTotalMonth() > month0 && !ModMaster.MonthInProgress && !GameHelper.IsSaveInProgress;
                }, 180000, 1000)
                .Step("after the month", c =>
                {
                    if (!standalone) return;
                    c.Assert(GameHelper.GetGameTotalMonth() > month0, $"month {month0} -> {GameHelper.GetGameTotalMonth()}");
                    c.Assert(!g.world.playerUnit.isDie, "the player alive");
                });
        }
    }
}
