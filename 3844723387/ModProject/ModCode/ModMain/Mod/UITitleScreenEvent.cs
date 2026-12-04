using EGameTypeData;
using MOD_rLvJjS.Const;
using ModLib.Attributes;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;

namespace MOD_rLvJjS.Mod
{
    /// <summary>
    /// Title screen (ModLib TitleScreenKit, 2.3.17): the version button in the row of the mods (opens the cache folder of
    /// the mod), the warning when ModLib is too old, the description of the Steam Workshop page once per game start.
    /// </summary>
    [Cache(ModConst.UI_TITLE_SCREEN_EVENT, CacheType = CacheAttribute.CType.Global, WorkOn = CacheAttribute.WType.Global)]
    public class UITitleScreenEvent : ModEvent
    {
        /// <summary>The Steam Workshop page of the mod: its description is shown on the title screen.</summary>
        public const string WORKSHOP_URL = "https://steamcommunity.com/sharedfiles/filedetails/?id=3844723387";

        /// <summary>Label of the version button.</summary>
        public static string VersionText => $"Dao of Creation {ModConst.DAO_OF_CREATION_VERSION}";

        private static TitleScreenKit _kit;

        /// <summary>The title screen kit of the mod.</summary>
        public static TitleScreenKit Kit => _kit ?? (_kit = new TitleScreenKit(ModMain.ModObj?.ModId ?? "rLvJjS", () => VersionText, ModConst.MODLIB_REQUIRED_VERSION, WORKSHOP_URL)
        {
            WarningTitle = () => GameTool.LS("doc_ui_warning"),
            ModLibTooOld = (cur, req) => LocalTextHelper.LSF("doc_ui_modlib_too_old", ModConst.DAO_OF_CREATION_VERSION, cur, req),
        });

        /// <summary>The version button of the title screen (tests).</summary>
        public static UIItemButton VersionButton => Kit.VersionButton;

        /// <summary>The description window was shown in this game start (once: when the game opens).</summary>
        public static bool IntroShown => Kit.IntroShown;

        /// <summary>No description window by itself (an autotest run: AutoTestEvent.OnRequestLoaded).</summary>
        public static bool NoIntro { get => Kit.NoIntro; set => Kit.NoIntro = value; }

        /// <summary>The description of the Workshop page as rich text; empty when not reached.</summary>
        public static string GetWorkshopDescription() => Kit.WorkshopDescription();

        /// <summary>The Workshop description in a window (after the window of its type open now). True when shown now.</summary>
        public static bool ShowIntro() => Kit.ShowIntro();

        /// <summary>Login UI: the version button, the warning, the description.</summary>
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (e.uiType.uiName == UIType.Login.uiName)
                Kit.OnLogin();
        }

        /// <summary>The label of the button is set again when the title screen shows (after the character creation).</summary>
        [ErrorIgnore]
        public override void OnTimeUpdate1000ms()
        {
            base.OnTimeUpdate1000ms();
            Kit.Tick();
        }

        /// <summary>True when curVersion &gt;= reqVersion (numeric parts).</summary>
        public static bool CompareVersion(string reqVersion, string curVersion) => TitleScreenKit.CompareVersion(reqVersion, curVersion);
    }
}