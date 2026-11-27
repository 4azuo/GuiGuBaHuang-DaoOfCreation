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
    /// The button is in the row of the buttons of the mods at the bottom of the title screen (ModLib TitleModHelper).
    /// </summary>
    [Cache(ModConst.UI_TITLE_SCREEN_EVENT, CacheType = CacheAttribute.CType.Global, WorkOn = CacheAttribute.WType.Global)]
    public class UITitleScreenEvent : ModEvent
    {
        /// <summary>Label of the version button.</summary>
        public static string VersionText => $"Dao of Creation {ModConst.DAO_OF_CREATION_VERSION}";

        /// <summary>The version button of the title screen (tests).</summary>
        public static UIItemButton VersionButton { get; private set; }

        /// <summary>The description of the mod (Steam BBCode, ModAssets of the mod: as the Workshop description).</summary>
        public const string DESCRIPTION_FILE = "doc_description.bbcode";
        /// <summary>Width of the supporter block, right of the description (UI units).</summary>
        public const float SUPPORTER_WIDTH = 300f;

        /// <summary>The description window was shown in this game start (once: when the game opens).</summary>
        public static bool IntroShown { get; private set; }
        /// <summary>
        /// No description window by itself (an autotest run: AutoTestEvent.OnRequestLoaded). It waits in the queue of the
        /// UITextInfoLong (UICustom1.WhenFree): opened after a window the runner closes, it would come up in a scenario.
        /// </summary>
        public static bool NoIntro { get; set; }
        /// <summary>The supporter (name, e-mail) and the license link of the description window (tests).</summary>
        public static UIItemText SupporterText { get; private set; }
        public static UIItemButton LicenseLink { get; private set; }

        /// <summary>The description of ModAssets as rich text; empty when the file is missing.</summary>
        public static string ReadDescription(string modId)
        {
            var f = System.IO.Path.Combine(AssemblyHelper.GetModPathRoot(modId), "ModAssets", DESCRIPTION_FILE);
            return System.IO.File.Exists(f) ? HttpHelper.BBCodeRichText(System.IO.File.ReadAllText(f)) : string.Empty;
        }

        /// <summary>
        /// The description of the mod (the game's UITextInfoLong, as Taoist shows its Workshop description) when the game
        /// opens with a valid key: the supporter of the key (name, e-mail) at the top right, a link to the key window under
        /// it. True when shown now (it waits for the other windows of its type: UICustom1.WhenFree).
        /// </summary>
        public static bool ShowIntro(string modId) => UICustom1.WhenFree(() =>
        {
            var ui = g.ui.OpenUISafe<UITextInfoLong>(UIType.TextInfoLong);
            ui.InitData(VersionText, ReadDescription(modId));
            try { AddSupporter(ui, modId); }
            catch (System.Exception ex) { DebugHelper.WriteLine($"DaoOfCreation-Intro: supporter not shown ({ex.Message})"); }
        });

        /// <summary>
        /// The supporter block of the description window: a column at the right of the text area (the text is narrowed by
        /// as much, so it never goes under it): "Supporter: name" and the e-mail, then the link to the key window (it
        /// closes the description: one UITextInfoLong at a time). LicenseHelper only here: ModLib 2.3.05+ (Licensed).
        /// </summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void AddSupporter(UITextInfoLong ui, string modId)
        {
            var info = LicenseHelper.Get(modId);
            var r = info?.Result;
            if (r == null || !r.IsUnlocked) return;
            var tmp = ui.ptextInfo;
            if (tmp != null)
            {
                var m = tmp.margin;
                tmp.margin = new Vector4(m.x, m.y, m.z + SUPPORTER_WIDTH, m.w);
            }
            // placed in the grid of the dialog (UICoverTextInfoLong: anchored positions, as ModLib's notes on this
            // window), never from the world corners of goInfo: in the frame the window opens its layout is not built
            // yet (size 0 at the center), both lines landed in the middle of the description
            var cover = new UICoverTextInfoLong(ui);
            var w = SUPPORTER_WIDTH - 30f;
            Vector2 At(float left, float down) => new Vector2(cover.MaxWidth - left, cover.MinHeight - down);

            var brown = new Color(0.35f, 0.24f, 0.13f);
            SupporterText = cover.AddText(0f, 0f, LocalTextHelper.LSF("doc_ui_supporter", r.Name, string.IsNullOrEmpty(r.Email) ? "-" : r.Email));
            SupporterText.Align(TextAnchor.UpperRight, VerticalWrapMode.Overflow, HorizontalWrapMode.Wrap).Format(brown, 16);
            SupporterText.Item.rectTransform.sizeDelta = new Vector2(w, 56f);
            var p = At(15f + w / 2f, 10f + 28f);
            SupporterText.Pos(p.x, p.y);

            var until = r.Expires.HasValue ? r.Expires.Value.ToLocalTime().ToString("yyyy-MM-dd") : "∞";
            LicenseLink = cover.AddButton(0f, 0f, () =>
            {
                g.ui.CloseUI(ui);
                LicenseHelper.OpenKeyWindow(info);
            }, LocalTextHelper.LSF("doc_ui_license_link", until));
            LicenseLink.Align(TextAnchor.MiddleRight).Format(new Color(0.1f, 0.3f, 0.75f), 15).Size(w, 26f);
            // a link: no frame (the images of the button and of its children: the black border is a child), the label
            // filling the button (Size gives every child the size of the button, the label of the sample button is
            // anchored off its center: the text went right and down of the button)
            foreach (var img in LicenseLink.Item.GetComponentsInChildren<UnityEngine.UI.Image>())
                img.color = new Color(1f, 1f, 1f, 0f);
            var label = LicenseLink.ButtonLabel?.rectTransform;
            if (label != null)
            {
                label.anchorMin = Vector2.zero;
                label.anchorMax = Vector2.one;
                label.pivot = new Vector2(0.5f, 0.5f);
                label.offsetMin = Vector2.zero;
                label.offsetMax = Vector2.zero;
                label.anchoredPosition = Vector2.zero;
            }
            p = At(15f + w / 2f, 10f + 56f + 16f);
            LicenseLink.Pos(p.x, p.y);
            cover.UpdateUI();
            DebugHelper.WriteLine($"DaoOfCreation-Intro: supporter {r.Name}, until {until}");
        }

        /// <summary>
        /// Login UI: adds the version button and warns when ModLib is too old.
        /// </summary>
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (e.uiType.uiName == UIType.Login.uiName)
            {
                // the row of the buttons of the mods at the bottom of the title screen (ModLib TitleModHelper: side by side, centered)
                VersionButton = TitleModHelper.AddModButton(VersionText, () => Process.Start("explorer.exe", CacheHelper.GetCacheFolderName(ModId)));

                if (!ModMain.Licensed)
                {
                    // loaded without a valid key: only with a ModLib older than 2.3.05 (a newer one loads nothing of the
                    // mod and shows its own key button)
                    UICustom2.WhenFree(() =>
                    {
                        var uiWarning = g.ui.OpenUISafe<UITextInfo>(UIType.TextInfo);
                        uiWarning.InitData(GameTool.LS("doc_ui_warning"), LocalTextHelper.LSF("doc_ui_license_inactive", ModConst.MODLIB_REQUIRED_VERSION));
                    });
                }
                else if (!CompareVersion(ModConst.MODLIB_REQUIRED_VERSION, ModMaster.ModObj.Version))
                {
                    // a UITextInfo of the game: once no other one is open (UICustom2.WhenFree)
                    UICustom2.WhenFree(() =>
                    {
                        var uiWarning = g.ui.OpenUISafe<UITextInfo>(UIType.TextInfo);
                        uiWarning.InitData(GameTool.LS("doc_ui_warning"), LocalTextHelper.LSF("doc_ui_modlib_too_old", ModConst.DAO_OF_CREATION_VERSION, ModMaster.ModObj.Version, ModConst.MODLIB_REQUIRED_VERSION));
                    });
                }
                else if (!IntroShown && !NoIntro)
                {
                    // the description of the mod with the supporter of the key, once when the game opens (without a valid
                    // key ModLib shows its key window instead: nothing of the mod is loaded)
                    IntroShown = true;
                    ShowIntro(ModId);
                }
            }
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
