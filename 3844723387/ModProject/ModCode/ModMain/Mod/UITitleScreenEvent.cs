using EGameTypeData;
using MOD_rLvJjS.Const;
using MOD_rLvJjS.Helper;
using ModLib.Attributes;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace MOD_rLvJjS.Mod
{
    /// <summary>
    /// Title screen: version button (opens the cache folder of the mod), ModLib version check.
    /// The button is one row below the Taoist one, so both mods can be loaded together.
    /// </summary>
    [Cache(ModConst.UI_TITLE_SCREEN_EVENT, CacheType = CacheAttribute.CType.Global, WorkOn = CacheAttribute.WType.Global)]
    public class UITitleScreenEvent : ModEvent
    {
        /// <summary>Label of the version button.</summary>
        public static string VersionText => $"Dao of Creation {ModConst.DAO_OF_CREATION_VERSION}";

        /// <summary>The version button of the title screen (tests).</summary>
        public static UIItemButton VersionButton { get; private set; }

        /// <summary>
        /// Login UI: adds the version button and warns when ModLib is too old.
        /// </summary>
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (e.uiType.uiName == UIType.Login.uiName)
            {
                var ui = new UICover<UILogin>(e.ui);
                var parentTransform = ui.UI.btnSet.transform.parent;
                VersionButton = ui.AddButton(ui.MidCol, ui.FirstRow + 3, () => Process.Start("explorer.exe", CacheHelper.GetCacheFolderName(ModId)), VersionText, ui.UI.btnPaperChange);
                VersionButton.Align(TextAnchor.MiddleCenter)
                    .Format(Color.white, 18)
                    .SetParentTransform(parentTransform);
                VersionButton.Size(280f, 40f);
                PlaceOverMenu(VersionButton, ui.UI.btnSet, ui.UI);

                if (!CompareVersion(ModConst.MODLIB_REQUIRED_VERSION, ModMaster.ModObj.Version))
                {
                    var uiWarning = g.ui.OpenUISafe<UITextInfo>(UIType.TextInfo);
                    uiWarning.InitData(GameTool.LS("doc_ui_warning"), ModTextHelper.LSF("doc_ui_modlib_too_old", ModConst.DAO_OF_CREATION_VERSION, ModMaster.ModObj.Version, ModConst.MODLIB_REQUIRED_VERSION));
                }
            }
        }

        /// <summary>
        /// The version button one row above the menu of the game (the column of Settings: Enter World, Achievements, Mod,
        /// Settings, Quit), away from the version of Taoist (top centre); left where it is when the menu is not found.
        /// </summary>
        private static void PlaceOverMenu(UIItemButton button, UnityEngine.UI.Button menuButton, Component root)
        {
            try
            {
                var own = ((Component)button.Component).transform;
                if (menuButton == null || root == null) return;
                var x = menuButton.transform.position.x;
                // the buttons of the menu: the same column (world x) as Settings, top first
                var column = root.GetComponentsInChildren<UnityEngine.UI.Button>(false)
                    .Where(b => b != null && b.transform != own && b.gameObject.activeInHierarchy && Mathf.Abs(b.transform.position.x - x) < 0.05f * Mathf.Max(1f, Mathf.Abs(x)) + 0.1f)
                    .OrderByDescending(b => b.transform.position.y).ToList();
                DebugHelper.WriteLine($"Dao of Creation: menu column {column.Count}: {string.Join(", ", column.Select(b => $"{b.name} {b.transform.position.y:0.00}"))}");
                if (column.Count < 2) return;
                var step = column[0].transform.position.y - column[1].transform.position.y;
                own.position = new Vector3(column[0].transform.position.x, column[0].transform.position.y + step, own.position.z);
            }
            catch (System.Exception ex) { DebugHelper.WriteLine($"Dao of Creation: version button: {ex.Message}"); }
        }

        /// <summary>The label of the button is set again when the title screen shows (after the character creation).</summary>
        [ErrorIgnore]
        public override void OnTimeUpdate1000ms()
        {
            base.OnTimeUpdate1000ms();
            if (!g.ui.HasUI(UIType.Login)) return;
            if (VersionButton?.ButtonLabel != null && string.IsNullOrEmpty(VersionButton.ButtonLabel.text))
                VersionButton.Set(VersionText);
        }

        /// <summary>
        /// True when curVersion &gt;= reqVersion (numeric parts).
        /// </summary>
        public static bool CompareVersion(string reqVersion, string curVersion)
        {
            var reqIndexes = Regex.Split(reqVersion, @"\D");
            var curIndexes = Regex.Split(curVersion, @"\D");
            for (int i = 0; i < reqIndexes.Length && i < curIndexes.Length; i++)
            {
                var reqIndex = reqIndexes[i].Parse<int>();
                var curIndex = curIndexes[i].Parse<int>();
                if (curIndex < reqIndex)
                    return false;
                if (curIndex > reqIndex)
                    return true;
            }
            return true;
        }
    }
}
