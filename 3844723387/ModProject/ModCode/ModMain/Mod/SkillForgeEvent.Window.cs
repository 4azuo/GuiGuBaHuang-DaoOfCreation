using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Object;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static MOD_rLvJjS.Helper.ForgeUIHelper;

namespace MOD_rLvJjS.Mod
{
    /// <summary>
    /// The Dao Insight window (UICustom1), three pages (tabs at the top left, Dao Essence at the top right):
    /// 1. Effect: the comprehended effects filtered by the kind of martial art they suit, search, list down to the
    ///    bottom of the window; the selected effect plays on the arena and is described with icons;
    /// 2. Settings: kind (those the effect suits), pattern (attacks), one row per number of the pattern (label, slider,
    ///    value), name; the cast plays live from the player to a target;
    /// 3. Show: the cast with the hit numbers over the target, its hit power, quality chances, cost; Create.
    /// </summary>
    public partial class SkillForgeEvent
    {
        /// <summary>Pages: effect, settings, trade-offs (status, power options, flaws), show.</summary>
        public const int PAGES = 4, TAB_EFFECT = 1, TAB_SETTINGS = 2, TAB_TRADE = 3, TAB_SHOW = 4;

        /// <summary>Page 3: the status of the stage, the flaws (and the power options) of the martial art being made.</summary>
        public static List<ForgeFlawEnum> DraftFlaws { get; private set; } = new List<ForgeFlawEnum>();
        public static List<ForgeStatusEnum> DraftStatuses { get; private set; } = new List<ForgeStatusEnum>();
        private static UIItemSelect _statusSelect;
        private static UIItemText _statusLabel, _tradeText, _statusPoints, _desperatePoints;
        private static ParamRow _statusChanceRow, _statusSecRow, _dotTickRow, _dotFlatRow, _dotAtkRow;
        private static readonly Dictionary<ForgeFlawEnum, UIItemText> _flawLabels = new Dictionary<ForgeFlawEnum, UIItemText>();
        private static readonly Dictionary<ForgeFlawEnum, UIItemToggle> _flawToggles = new Dictionary<ForgeFlawEnum, UIItemToggle>();
        /// <summary>Page 3: the insight a flaw gives back, after its box; the flaws that do nothing to the draft (disabled).</summary>
        private static readonly Dictionary<ForgeFlawEnum, UIItemText> _flawPoints = new Dictionary<ForgeFlawEnum, UIItemText>();
        private static readonly HashSet<ForgeFlawEnum> _flawIdle = new HashSet<ForgeFlawEnum>();
        /// <summary>Page 3: the space between the two columns of flaws.</summary>
        private const float FLAW_COL = 375f;

        /// <summary>Page 1: the drafts are listed instead of the effects; the selected draft (-1: none).</summary>
        public static bool DraftsMode { get; private set; }
        public static int SelectedDraft { get; private set; } = -1;
        private static UIItemButton _manualsButton;
        private static UIItemButton _draftsButton, _deleteDraftButton, _searchButton, _copyCodeButton, _pasteCodeButton, _uploadButton, _libraryButton;

        /// <summary>The open window (null: closed), its preview, the page shown (1-4).</summary>
        public static UICustom1 Window { get; private set; }
        public static EffectPreview Preview { get; private set; }
        public static int Tab { get; private set; } = 1;

        /// <summary>Page 1: the effects of the search, the list page, the selected effect, the kind filter (0: all).</summary>
        public static List<EffectCatalogItem> Results { get; private set; } = new List<EffectCatalogItem>();
        public static int Page { get; private set; }
        public static EffectCatalogItem Selected { get; private set; }
        public static int TypeFilter { get; private set; }
        /// <summary>Rows of the list (fills the window down to its bottom).</summary>
        public static int PageSize { get; private set; } = 12;

        /// <summary>Pages 2-3: the martial art being made.</summary>
        public static int DraftType { get; private set; } = ForgeFormula.SKILL_LEFT;
        public static ForgeStage Draft { get; private set; }
        public static string DraftName { get; private set; }
        public static List<int> DraftTypes { get; private set; } = new List<int>();
        public static List<ForgePatternEnum> DraftPatterns { get; private set; } = new List<ForgePatternEnum>();

        private static readonly List<UIItemBase>[] _pages = { new List<UIItemBase>(), new List<UIItemBase>(), new List<UIItemBase>(), new List<UIItemBase>() };
        private static UIItemSelect _filterSelect, _typeSelect, _patternSelect;
        private static UIItemInput _searchInput, _nameInput, _descInput;
        private static UIItemText _pageText, _infoText, _settingsText, _showText, _essenceText, _patternLabel, _desperateLabel;
        private static UIItemToggle _desperateToggle;
        /// <summary>Page 3: the status stacks (lowered values, damage ticks).</summary>
        private static UIItemText _stackLabel, _stackPoints;
        /// <summary>Page 3: what the status Seal seals.</summary>
        private static UIItemText _sealLabel;
        private static UIItemSelect _sealSelect;
        public static readonly ForgeSealEnum[] SEALS = (ForgeSealEnum[])System.Enum.GetValues(typeof(ForgeSealEnum));
        private static UIItemToggle _stackToggle;
        private static UIItemText _recastLabel, _recastPoints;
        private static UIItemSelect _recastSelect;
        /// <summary>Page 3: the icons of the bases of the kind (the icon of the book), their page, the base chosen (0: random).</summary>
        public static int DraftBaseId { get; private set; }
        public static List<int> IconBases { get; private set; } = new List<int>();
        public const int ICONS = 8;
        private static int _iconPage;
        private static readonly List<UIItemButton> _iconButtons = new List<UIItemButton>();
        private static readonly List<UIItemImage> _iconImages = new List<UIItemImage>();
        private static UIItemText _iconText;
        /// <summary>Page 4: the panels (overview, combat) and the notice band (errors, hints).</summary>
        private static UIItemText _combatText, _noticeText;
        private static float _noticeY;
        private static UIItemButton _iconPrev, _iconNext;
        private static readonly List<UIItemImage> _iconFrame = new List<UIItemImage>();
        private static UIItemImage _iconGlow;
        /// <summary>Pages 2-3: the power options and the description of the martial art being made.</summary>
        public static ForgeBoosts DraftBoosts { get; private set; } = new ForgeBoosts();
        public static string DraftDesc { get; private set; }
        /// <summary>Power options of page 2: key, text key, min, max.</summary>
        private static object[][] BOOSTS => new[]
        {
            new object[] { "MpPercent", "doc_skillforge_b_mp", 0f, (float)Cfg.MaxMpPercent },
            new object[] { "HpPercent", "doc_skillforge_b_hp", 0f, (float)Cfg.MaxHpPercent },
            new object[] { "ExtraDelayMs", "doc_skillforge_b_delay", 0f, (float)Cfg.MaxExtraDelayMs },
            new object[] { "CooldownMul", "doc_skillforge_b_cooldown", 1f, Cfg.MaxCooldownMul },
        };
        /// <summary>"?" buttons of the window by subject (texts doc_help_xxx); those of the rows follow their row (HelpX).</summary>
        private static readonly Dictionary<string, UIItemButton> _help = new Dictionary<string, UIItemButton>();
        private static float HelpX => _left + 748f;
        /// <summary>Numbers of page 2 explained by a "?".</summary>
        private static readonly string[] HELP_PARAMS = { "DelayMs", "Scale", "AngleDeg", "LifeMs", "Count", "Scatter", "HomingDeg", "Pierce", "IntervalMs", "FuseMs" };

        /// <summary>The "?" of a subject (page 0: on every page).</summary>
        private static UIItemButton Help(UICustom1 ui, int page, string subject, float x, float y)
        {
            var b = ForgeUIHelper.AddHelp(ui, subject, x, y);
            if (page > 0) _pages[page - 1].Add(b);
            _help[subject] = b;
            return b;
        }

        /// <summary>Selects of the shape of a stage (enum properties of ForgeStage): property, icon, patterns, page.</summary>
        private class ShapeSelect { public string Key, Icon; public Type Type; public ForgePatternEnum[] Patterns; public int Page; public UIItemText Label, Points; public UIItemSelect Select; }
        private static readonly List<ShapeSelect> _shapes = new List<ShapeSelect>();

        private static string ShapeText(string key, int v, Type t) => GameTool.LS($"doc_skillforge_{key.ToLowerInvariant()}_{System.Enum.GetName(t, v).ToLowerInvariant()}");

        private static void AddShape(UICustom1 ui, int page, string key, string icon, Type type, params ForgePatternEnum[] patterns)
        {
            var s = new ShapeSelect { Key = key, Icon = icon, Type = type, Patterns = patterns, Page = page };
            s.Label = FormLabel(ui, $"{Icon(icon)} {GameTool.LS($"doc_skillforge_{key.ToLowerInvariant()}")}", page);
            s.Select = ui.AddSelect(CtrlX, _top, System.Enum.GetValues(type).Cast<int>().Select(v => ShapeText(key, v, type)).ToArray(), 0).Size(CTRL_W, 30f);
            s.Points = ui.AddText(ValueX, _top, "");
            s.Points.Align(TextAnchor.MiddleLeft).Format(PanelKit.TEXT, 14);
            s.Points.Item.Size(VALUE_W, 30f);
            _pages[page - 1].Add(s.Select);
            _pages[page - 1].Add(s.Points);
            s.Select.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetShape(key, (int)v)) });
            _shapes.Add(s);
            Help(ui, page, key, HelpX, _top);
        }

        /// <summary>A shape of the draft chosen (path, rhythm, layout, field, marks), by its value (tests).</summary>
        public static void SetShape(string key, int value)
        {
            if (_loading || Draft == null) return;
            var prop = typeof(ForgeStage).GetProperty(key);
            if (!System.Enum.IsDefined(prop.PropertyType, value)) return;
            prop.SetValue(Draft, System.Enum.ToObject(prop.PropertyType, value));
            if (key == "Rhythm" && Draft.Rhythm == ForgeRhythmEnum.Sequence) Draft.IntervalMs = 150;
            LoadDraft();
            Changed();
        }

        private static bool ShapeShown(ShapeSelect s) => Draft != null && ForgeFormula.CastsStages(DraftType) && (s.Key == "Mark" ? Draft.DoesHit
            // the target of a homing projectile: only when it homes
            : s.Key == "Seek" ? s.Patterns.Contains(Draft.Pattern) && ForgeFormula.HomingOf(Draft) > 0f : s.Patterns.Contains(Draft.Pattern));

        /// <summary>" (does not suit the effect)" after a special shape that does not suit the look of the selected effect.</summary>
        private static string MisfitMark(string key, int value)
        {
            var form = ForgeForms.OfShape(key, value);
            return form != null && ForgeForms.IsSpecial(form) && !ForgeFormula.SpecialFits(Selected, form) ? $" {GameTool.LS("doc_special_misfit_mark")}" : "";
        }

        /// <summary>Shapes shown now (tests).</summary>
        public static List<string> ShapesShown => _shapes.Where(x => x.Select.IsActive()).Select(x => x.Key).ToList();

        private static float ShapePoints(string key)
        {
            switch (key)
            {
                case "Path": return ForgeFormula.PathPoints(Draft) - ForgeFormula.RhythmPoints(Draft);
                case "Rhythm": return ForgeFormula.RhythmPoints(Draft);
                case "Field": return ForgeFormula.FieldPoints(Draft) + (Draft.IsZone ? ForgeFormula.SpecialPoints(Draft) : 0f);
                case "Seek": return ForgeFormula.SeekOf(Draft) != ForgeSeekEnum.Front ? ForgeFormula.SpecialPoints(Draft) : 0f;
                case "Mark": return ForgeFormula.MarkPoints(Draft);
                default: return 0f;
            }
        }

        /// <summary>Rows of the shapes of a page placed from y; the next y.</summary>
        private static float PlaceShapes(int page, float y, float row)
        {
            foreach (var s in _shapes.Where(x => x.Page == page))
            {
                var show = ShapeShown(s);
                s.Label.Active(show);
                s.Select.Active(show);
                s.Points.Active(show);
                PlaceHelp(s.Key, show, y);
                if (!show) continue;
                s.Label.Pos(LabelX, y);
                s.Select.Pos(CtrlX, y);
                s.Points.Pos(ValueX, y);
                y -= row;
            }
            return y;
        }

        private static void PlaceHelp(string subject, bool show, float y)
        {
            if (!_help.TryGetValue(subject, out var b)) return;
            b.Active(show);
            if (show) b.Pos(HelpX, y);
        }

        /// <summary>Subjects of the "?" shown now (tests); a click on one.</summary>
        public static List<string> HelpShown => _help.Where(x => x.Value.IsActive()).Select(x => x.Key).ToList();
        public static bool ClickHelp(string subject)
        {
            if (!_help.TryGetValue(subject, out var b) || !b.IsActive()) return false;
            b.Item.onClick.Invoke();
            return true;
        }

        private static readonly List<UIItemButton> _listButtons = new List<UIItemButton>();
        private static UIItemImage _listGlow;
        /// <summary>The pages, left of the window.</summary>
        public static UISideRail Rail { get; private set; }
        private static UIItemButton _createButton, _nextButton;
        /// <summary>A row of page 2: label, slider, value.</summary>
        private class ParamRow { public UIItemText Label, Value; public UIItemSlider Slider; }
        private static readonly Dictionary<string, ParamRow> _rows = new Dictionary<string, ParamRow>();
        private static float _left, _right, _top, _bottom;
        private static bool _loading;

        /// <summary>Numbers of a stage: key, text key, min, max, shown for these patterns (null: all).</summary>
        private static readonly object[][] PARAMS =
        {
            new object[] { "DelayMs", "doc_skillforge_p_delay", 0f, 1500f, null },
            new object[] { "Scale", "doc_skillforge_p_scale", ForgeFormula.MIN_SCALE, ForgeFormula.MAX_SCALE, null },
            new object[] { "AngleDeg", "doc_skillforge_p_angle", -180f, 180f, null },
            new object[] { "LifeMs", "doc_skillforge_p_life", 300f, 20000f, null },
            new object[] { "Count", "doc_skillforge_p_count", 1f, 15f, new[] { ForgePatternEnum.Projectile, ForgePatternEnum.Rain, ForgePatternEnum.Summon, ForgePatternEnum.Trap } },
            new object[] { "Scatter", "doc_skillforge_p_scatter", 0f, 60f, new[] { ForgePatternEnum.Projectile, ForgePatternEnum.Rain, ForgePatternEnum.Trap } },
            new object[] { "SpreadDeg", "doc_skillforge_p_spread", 0f, 120f, new[] { ForgePatternEnum.Projectile } },
            new object[] { "Speed", "doc_skillforge_p_speed", 4f, 20f, new[] { ForgePatternEnum.Projectile } },
            new object[] { "Range", "doc_skillforge_p_range", 4f, 16f, new[] { ForgePatternEnum.Projectile } },
            new object[] { "HomingDeg", "doc_skillforge_p_homing", 0f, ForgeFormula.MAX_HOMING, new[] { ForgePatternEnum.Projectile } },
            new object[] { "Pierce", "doc_skillforge_p_pierce", 0f, (float)ForgeFormula.MAX_PIERCE, new[] { ForgePatternEnum.Projectile } },
            // a summon: only when its monsters stay (the radius they are spread in)
            new object[] { "Radius", "doc_skillforge_p_radius", 1f, 6f, new[] { ForgePatternEnum.Strike, ForgePatternEnum.Rain, ForgePatternEnum.Area, ForgePatternEnum.Trap, ForgePatternEnum.Field, ForgePatternEnum.Summon } },
            new object[] { "Hits", "doc_skillforge_p_hits", 1f, 8f, new[] { ForgePatternEnum.Strike, ForgePatternEnum.Area } },
            new object[] { "IntervalMs", "doc_skillforge_p_interval", 50f, 2000f, new[] { ForgePatternEnum.Projectile, ForgePatternEnum.Strike, ForgePatternEnum.Rain, ForgePatternEnum.Area, ForgePatternEnum.Field } },
            new object[] { "FuseMs", "doc_skillforge_p_fuse", 0f, 3000f, new[] { ForgePatternEnum.Trap, ForgePatternEnum.Field } },
            new object[] { "HealPercent", "doc_skillforge_p_heal", 0f, 30f, new[] { ForgePatternEnum.Stance } },
            new object[] { "AttackPercent", "doc_skillforge_p_attack", 0f, 50f, new[] { ForgePatternEnum.Stance } },
            new object[] { "DefensePercent", "doc_skillforge_p_defense", 0f, 50f, new[] { ForgePatternEnum.Stance } },
            new object[] { "ResistPercent", "doc_skillforge_p_resist", 0f, 60f, new[] { ForgePatternEnum.Stance } },
        };

        /// <summary>Most monsters a summon stage calls.</summary>
        public const int MAX_SUMMONS = 3;
        /// <summary>Most traps a trap stage lays.</summary>
        public const int MAX_TRAPS = 5;

        /// <summary>Page 2: trigger of a heart art (kind, chance %, cooldown s, value), the monster of a summon.</summary>
        public static ForgeTriggerEnum DraftTrigger { get; private set; }
        public static int DraftTriggerChance { get; private set; } = 100;
        public static float DraftTriggerCooldown { get; private set; } = 5f;
        public static int DraftTriggerValue { get; private set; }
        private static UIItemSelect _triggerSelect, _summonSelect, _summonMoveSelect;
        private static UIItemText _triggerLabel, _summonLabel, _summonMoveLabel;
        private static ParamRow _chanceRow, _cdRow, _valueRow;
        private static readonly ForgeTriggerEnum[] TRIGGERS = (ForgeTriggerEnum[])System.Enum.GetValues(typeof(ForgeTriggerEnum));

        /// <summary>Range and default of the value of a trigger (null: no value).</summary>
        private static float[] TriggerRange(ForgeTriggerEnum t)
        {
            switch (t)
            {
                case ForgeTriggerEnum.Periodic: return new[] { 3f, 30f, 8f };
                case ForgeTriggerEnum.LowHp: return new[] { 10f, 70f, 30f };
                case ForgeTriggerEnum.LowMp: return new[] { 10f, 70f, 20f };
                case ForgeTriggerEnum.EveryHits: return new[] { 2f, 20f, 5f };
                default: return null;
            }
        }

        public static string TriggerName(ForgeTriggerEnum t) => GameTool.LS($"doc_skillforge_trigger_{t.ToString().ToLowerInvariant()}");
        /// <summary>Numbers of a step / passive (only looks).</summary>
        private static readonly string[] LOOK_PARAMS = { "Scale", "LifeMs" };

        // ------------------------------------------------------------------ layout

        /// <summary>Row height of the forms and lists.</summary>
        public const float ROW = 36f;
        /// <summary>Pages 2-3, the card of the form: its width; centres of its columns (label, control, box, value), all left aligned.</summary>
        private const float FORM_W = 770f, LABEL_W = 210f, CTRL_W = 260f, VALUE_W = 210f;
        private static float LabelX => _left + 12f + LABEL_W / 2f;
        private static float CtrlX => _left + 230f + CTRL_W / 2f;
        private static float ToggleX => _left + 245f;
        private static float ValueX => _left + 510f + VALUE_W / 2f;

        /// <summary>
        /// Page 4 / fusion step 3 (a window of about 1200 x 700): column A (preview, name, description), B and C (panels),
        /// a band under B-C (icons, notice). x of the left edge / width of each column, y of the top of the panels.
        /// </summary>
        public const float COL_A = 10f, COL_A_W = 390f, COL_B = 430f, COL_B_W = 360f, COL_C = 826f, PANEL_TOP = -40f;
        public const float PANEL_H = 398f, PREVIEW_SIZE = 400f;
        /// <summary>The band under B-C (its label line): its frame (BAND_H high) starts level with the top of the name box and
        /// ends level with the bottom of the description box of column A; NOTICE_UP: the notice moved up when there is no icon row.</summary>
        public const float BAND_Y = -471f, BAND_H = 161f, NOTICE_UP = 60f;

        /// <summary>The card of a panel (its title at top, PANEL_H of text) and the line under its title.</summary>
        public static UIItemImage[] AddPanelCard(UICustom1 ui, float left, float top, float width) => new[]
        {
            ForgeLook.Card(ui, left - 10f, top + 18f, width + 10f, PANEL_H + 30f),
            ui.AddRect(left + width / 2f - 5f, top - 15f, width - 6f, 2f, PanelKit.LINE),
        };

        /// <summary>A panel title (icon + bold text) at the top of a column.</summary>
        public static UIItemText AddPanelTitle(UICustom1 ui, float left, float top, float width, string icon, string key)
        {
            var t = ui.AddText(left + width / 2f, top, "");
            t.Align(TextAnchor.MiddleLeft).Format(Color.black, 15);
            t.Item.Size(width, 28f);
            t.Set(Title(icon, GameTool.LS(key)));
            return t;
        }

        /// <summary>
        /// The frame of the icon picker (band under B-C: its label and its row of icons), added before them so it lies
        /// under them: a dark border and a light inside, as the frame of the preview. Returns both images.
        /// </summary>
        public static UIItemImage[] AddIconFrame(UICustom1 ui, float left, float top, int icons)
        {
            var width = 70f + icons * 62f + 30f;
            const float height = BAND_H;
            var cx = left + width / 2f - 5f;
            var cy = top + 14f - height / 2f;
            var border = ui.AddImage(cx, cy, null).Size(width, height);
            border.Item.color = new Color(0.27f, 0.18f, 0.10f, 0.85f);
            border.Item.raycastTarget = false;
            var inside = ui.AddImage(cx, cy, null).Size(width - 4f, height - 4f);
            inside.Item.color = new Color(0.93f, 0.89f, 0.80f, 1f);
            inside.Item.raycastTarget = false;
            return new[] { border, inside };
        }

        /// <summary>The label of the icon picker: the page shown, how many icons suit the effects (random when none is chosen).</summary>
        public static string IconPickText(bool chosen, int page, int pages, int count) =>
            LocalTextHelper.LSF(chosen ? "doc_skillforge_icon_pick" : "doc_skillforge_icon_pick_random", page + 1, Math.Max(1, pages), count);

        /// <summary>A text block of a panel: top-left anchored at (left, top), wrapped.</summary>
        public static UIItemText AddPanelText(UICustom1 ui, float left, float top, float width, float height, int size = 13)
        {
            var t = ui.AddText(left + width / 2f, top - height / 2f, "");
            t.Align(TextAnchor.UpperLeft, VerticalWrapMode.Truncate, HorizontalWrapMode.Wrap).Format(Color.black, size);
            t.Item.Size(width, height);
            return t;
        }


        // ------------------------------------------------------------------ open / close

        /// <summary>Opens the Dao Insight window (martial art tab of the player window).</summary>
        public static void OpenWindow()
        {
            CloseWindow();
            CloseFusion();
            if (EffectCatalogHelper.All.Count == 0)
            {
                g.ui.MsgBox(GameTool.LS("doc_ui_warning"), GameTool.LS("doc_skillforge_no_catalog"));
                return;
            }
            Instance?.GiveStarterEffects();
            // a UITextInfoLong of the game: made once no other one is open (it would get these texts over its own)
            UICustom1.WhenFree(BuildWindow);
        }

        /// <summary>The Dao Insight window made and filled (UICustom1.WhenFree: no other UITextInfoLong open).</summary>
        private static void BuildWindow()
        {
            var ui = Window = new UICustom1(GameTool.LS("doc_skillforge_title"), GameTool.LS("doc_skillforge_close"), CloseWindow);
            foreach (var p in _pages) p.Clear();
            _listButtons.Clear();
            _rows.Clear();
            _iconButtons.Clear();
            _iconImages.Clear();
            _iconFrame.Clear();
            _flawLabels.Clear();
            _flawToggles.Clear();
            _flawPoints.Clear();
            _flawIdle.Clear();
            _help.Clear();
            _shapes.Clear();
            DraftsMode = false;
            SelectedDraft = -1;
            Draft = null;
            Selected = null;
            _left = ui.Columns[ui.FirstCol];
            _right = ui.Columns[ui.LastCol];
            _top = ui.Rows[ui.FirstRow] + ForgeLook.TOP_UP;
            _bottom = ui.Rows[ui.LastRow];

            // the pages in a rail left of the window, Dao Essence at the top right (the line of the title)
            Rail = ForgeLook.Rail(ui, GameTool.LS("doc_skillforge_title"), Enumerable.Range(1, PAGES).Select(i => GameTool.LS($"doc_skillforge_tab{i}")), i => ShowTab(i + 1));
            Help(ui, 0, "essence", _right - 12f, _top + ForgeLook.HEAD_Y);
            _essenceText = ui.AddText(_right - 192f, _top + ForgeLook.HEAD_Y, "");
            _essenceText.Align(TextAnchor.MiddleRight).Format(Color.black, 15);
            _essenceText.Item.Size(320f, 34f);

            Preview = new EffectPreview(ui.UI.canvas.transform, Vector2.zero, 380f);
            BuildPage1(ui);
            BuildPage2(ui);
            BuildPage3(ui);
            BuildPage4(ui);
            ui.IsAutoUpdate = true;
            Tab = 1;
            TypeFilter = 0;
            Search();
            ShowTab(1);
            ForgeLook.Theme(WindowTheme.Cultivation);
            BackToDrafts();
        }

        /// <summary>Closes the window and its preview.</summary>
        public static void CloseWindow()
        {
            if (Window != null)
            {
                Preview?.Dispose();
                Preview = null;
                var w = Window;
                Window = null;
                if (UIHelper.IsAlive(w)) w.Dispose();
            }
            Selected = null;
            Draft = null;
        }

        /// <summary>The preview is removed when a window was closed another way; the story of Arts Fusion.</summary>
        public override void OnTimeUpdate1000ms()
        {
            base.OnTimeUpdate1000ms();
            var forgeOpen = Window != null && Window.UI.IsExists();
            var fusionOpen = FusionWindow != null && FusionWindow.UI.IsExists();
            var libraryOpen = LibraryWindow != null && LibraryWindow.UI.IsExists();
            if (Preview != null && !forgeOpen && !fusionOpen && !libraryOpen)
            {
                Preview.Dispose();
                Preview = null;
                Window = null;
                FusionWindow = null;
                LibraryWindow = null;
                Selected = null;
            }
            CheckFusionStory();
        }

        /// <summary>Shows page <paramref name="tab"/> (1-3): items of the other pages hidden, the preview placed.</summary>
        public static void ShowTab(int tab)
        {
            if (Window == null) return;
            if (tab > 1 && Selected == null) tab = 1;
            if (tab > 1 && Draft == null) StartDraft();
            Tab = tab;
            for (var i = 0; i < PAGES; i++)
                foreach (var item in _pages[i]) item.Active(i + 1 == tab);
            Rail?.Select(tab - 1);
            _essenceText.Set(EssenceLine());
            if (tab == 1)
            {
                Preview.Place(new Vector2(_left + 563f, _top - 240f), 430f);
                if (Selected != null) Preview.Show(Selected);
                _filterSelect.Active(!DraftsMode);
                _searchInput.Active(!DraftsMode);
                _searchButton.Active(!DraftsMode);
                _deleteDraftButton.Active(DraftsMode);
                _copyCodeButton.Active(DraftsMode);
                _pasteCodeButton.Active(DraftsMode);
                _uploadButton.Active(DraftsMode && LibraryOffered);
                _libraryButton.Active(DraftsMode && LibraryOffered);
                ShowPage(Page);
            }
            else
            {
                if (tab == TAB_SETTINGS) { Preview.Place(new Vector2(_right - SIDE_W / 2f, _top - 230f), 380f); LayoutForm(); }
                else if (tab == TAB_TRADE) { Preview.Place(new Vector2(_right - SIDE_W / 2f, _top - 230f), 380f); LayoutTrade(); }
                else { Preview.Place(new Vector2(_left + COL_A + COL_A_W / 2f, _top + PANEL_TOP - PREVIEW_SIZE / 2f), PREVIEW_SIZE); LoadIcons(); }
                Simulate();
                RefreshTexts();
            }
        }

        private static string EssenceLine()
        {
            var w = g.world.playerUnit;
            var essence = Line("daodian", GameTool.LS("doc_skillforge_essence"), $"{Instance?.GetEssence(w):0.0}/{Cfg.MaxEssence:0}");
            if (Draft == null || Tab == TAB_EFFECT) return essence;
            var points = DraftPoints();
            var limit = ForgeFormula.PointsLimit(Talent(w));
            return $"{Line("wuxing", GameTool.LS("doc_skillforge_points_short"), Paint(points <= limit ? GOOD : BAD, $"{points:0.#}/{limit:0.#}"))}   {essence}";
        }

        // ------------------------------------------------------------------ page 1: effect

        private static T P1<T>(T item) where T : UIItemBase { _pages[0].Add(item); return item; }
        private static T P2<T>(T item) where T : UIItemBase { _pages[1].Add(item); return item; }
        private static T P3<T>(T item) where T : UIItemBase { _pages[2].Add(item); return item; }
        private static T P4<T>(T item) where T : UIItemBase { _pages[3].Add(item); return item; }

        private static void BuildPage1(UICustom1 ui)
        {
            var listX = _left + 165f;
            P1(ForgeLook.Card(ui, _left, _top - 20f, 330f, _top - 20f - (_bottom + 68f)));
            P1(ForgeLook.Card(ui, _right - 402f, _top - 20f, 402f, _top - 20f - (_bottom + 68f)));
            var filters = new[] { GameTool.LS("doc_skillforge_kind_all") }.Concat(ForgeFormula.TYPES.Select(TypeName)).ToArray();
            _filterSelect = P1(ui.AddSelect(listX - 17f, _top - 40f, filters, 0).Size(266f, 30f));
            _filterSelect.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((item, v) => { TypeFilter = (int)v; Search(); }) });
            Help(ui, TAB_EFFECT, "effects", listX + 135f, _top - 40f);
            Help(ui, TAB_EFFECT, "drafts", _left + 226f, _bottom + 40f);
            _searchInput = P1(ui.AddInput(listX - 45f, _top - 76f, "").Size(210f, 30f));
            _searchButton = P1(ui.AddButton(listX + 108f, _top - 76f, Search, GameTool.LS("doc_skillforge_search")).Size(84f, 32f).Align(TextAnchor.MiddleCenter));

            // the list down to the bottom of the window
            const float rowH = 33f;
            var firstY = _top - 116f;
            // the page row stays above the buttons of the bottom (drafts, next)
            var lastY = _bottom + 118f;
            PageSize = Math.Max(5, (int)((firstY - lastY) / rowH) + 1);
            _listGlow = P1(UIGlowHelper.Add(ui, 310f, 37f));
            for (var i = 0; i < PageSize; i++)
            {
                var index = i;
                _listButtons.Add(P1(ForgeLook.Flat(ui.AddButton(listX, firstY - i * rowH, () => Select(index), ""), 300f, 30f)));
            }
            var navY = firstY - PageSize * rowH - 4f;
            P1(ui.AddButton(listX - 115f, navY, () => ShowPage(Page - 1), "<").Size(60f, 30f).Align(TextAnchor.MiddleCenter));
            _pageText = P1(ui.AddText(listX, navY, ""));
            _pageText.Align(TextAnchor.MiddleCenter).Format(Color.black, 14);
            _pageText.Item.Size(160f, 30f);
            P1(ui.AddButton(listX + 115f, navY, () => ShowPage(Page + 1), ">").Size(60f, 30f).Align(TextAnchor.MiddleCenter));

            _infoText = P1(ui.AddText(_right - 201f, (_top - 34f + _bottom + 74f) / 2f, ""));
            _infoText.Align(TextAnchor.UpperLeft, VerticalWrapMode.Truncate, HorizontalWrapMode.Wrap).Format(Color.black, 14);
            _infoText.Item.Size(380f, _top - 34f - (_bottom + 74f));
            // the preview plays again by itself (no replay button): an effect that ends is shown again
            _infoText.SetWork(new UIItemWork { UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => { if (Tab == 1) Preview?.Tick(); }) });
            _nextButton = P1(ui.AddButton(_right - 110f, _bottom + 40f, () => NextFromEffect(), GameTool.LS("doc_skillforge_next_settings")).Size(200f, 38f).Align(TextAnchor.MiddleCenter));
            _nextButton.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => DraftsMode ? SelectedDraft >= 0 : Selected != null) });
            // drafts: listed instead of the effects, loaded on page 2, deleted
            _draftsButton = P1(ui.AddButton(_left + 110f, _bottom + 40f, () => ShowDrafts(!DraftsMode), "").Size(200f, 38f).Align(TextAnchor.MiddleCenter));
            _draftsButton.SetWork(new UIItemWork { UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => ((UIItemButton)x).Set(DraftsButtonText())) });
            _manualsButton = P1(ui.AddButton(_left + 600f, _bottom + 40f, () => ClickManuals(), "").Size(220f, 38f).Align(TextAnchor.MiddleCenter));
            _manualsButton.SetWork(new UIItemWork { UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => ((UIItemButton)x).Set(ManualsButtonText())) });
            Help(ui, TAB_EFFECT, "manuals", _left + 728f, _bottom + 40f);
            _deleteDraftButton = P1(ui.AddButton(_left + 350f, _bottom + 40f, () => DeleteSelectedDraft(), GameTool.LS("doc_skillforge_draft_delete")).Size(200f, 38f).Align(TextAnchor.MiddleCenter));
            _deleteDraftButton.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => DraftsMode && SelectedDraft >= 0) });
            // draft codes, in the place of the filter and the search (hidden while the drafts are listed)
            _copyCodeButton = P1(ui.AddButton(listX - 78f, _top - 40f, () => ClickCopyCode(), GameTool.LS("doc_skillforge_draft_copy")).Size(146f, 32f).Align(TextAnchor.MiddleCenter));
            _copyCodeButton.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => DraftsMode && SelectedDraft >= 0) });
            _pasteCodeButton = P1(ui.AddButton(listX + 78f, _top - 40f, () => ClickPasteCode(), GameTool.LS("doc_skillforge_draft_paste")).Size(146f, 32f).Align(TextAnchor.MiddleCenter));
            // the art library of the website: under "Copy code" / "Paste code", in the place of the search (only when the website is open)
            _uploadButton = P1(ui.AddButton(listX - 78f, _top - 76f, () => ClickUpload(), GameTool.LS("doc_web_upload")).Size(146f, 32f).Align(TextAnchor.MiddleCenter));
            _uploadButton.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => DraftsMode && SelectedDraft >= 0 && !Uploading) });
            // the library window (browse, learn, like, the player's own arts)
            _libraryButton = P1(ui.AddButton(listX + 78f, _top - 76f, () => ClickLibrary(), GameTool.LS("doc_web_library")).Size(146f, 32f).Align(TextAnchor.MiddleCenter));
            _libraryButton.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => DraftsMode) });
            _copyCodeButton.Active(false);
            _pasteCodeButton.Active(false);
            _uploadButton.Active(false);
            _libraryButton.Active(false);
        }

        /// <summary>The code copied / pasted last (tests).</summary>
        public static string LastCode { get; private set; }

        /// <summary>"Copy code" of page 1: the code of the selected draft in the clipboard (tests: LastCode).</summary>
        public static string ClickCopyCode()
        {
            var d = SelectedDraft >= 0 && SelectedDraft < (Instance?.Drafts.Count ?? 0) ? Instance.Drafts[SelectedDraft] : null;
            if (d == null) return null;
            LastCode = d.ToCode();
            try { GUIUtility.systemCopyBuffer = LastCode; } catch (Exception ex) { DebugHelper.WriteLine(ex); }
            UITipItem.AddTip(LocalTextHelper.LSF("doc_skillforge_draft_copied", d.Name ?? "-"));
            return LastCode;
        }

        /// <summary>"Paste code" of page 1: a draft from the code in the clipboard (<paramref name="code"/>: that code instead, tests).</summary>
        public static ForgeDraft ClickPasteCode(string code = null)
        {
            if (Instance == null) return null;
            if (code == null) try { code = GUIUtility.systemCopyBuffer; } catch (Exception ex) { DebugHelper.WriteLine(ex); }
            LastCode = code;
            var d = Instance.ImportDraft(code, out var error);
            if (d == null)
            {
                g.ui.MsgBox(GameTool.LS("doc_ui_warning"), error ?? GameTool.LS("doc_skillforge_draft_bad_code"));
                return null;
            }
            UITipItem.AddTip(LocalTextHelper.LSF("doc_skillforge_draft_imported", d.Name));
            ShowDrafts(true);
            var i = Instance.Drafts.FindIndex(x => x.Name == d.Name);
            if (i >= 0) Select(i);
            return d;
        }

        private static string DraftsButtonText() => DraftsMode
            ? GameTool.LS("doc_skillforge_draft_back")
            : LocalTextHelper.LSF("doc_skillforge_drafts", Instance?.Drafts.Count ?? 0, Cfg.MaxDrafts);

        /// <summary>Page 1 lists the drafts (true) or the effects (false) (tests).</summary>
        public static void ShowDrafts(bool on)
        {
            if (Window == null) return;
            DraftsMode = on;
            SelectedDraft = -1;
            _filterSelect.Active(!on && Tab == TAB_EFFECT);
            _searchInput.Active(!on && Tab == TAB_EFFECT);
            _searchButton.Active(!on && Tab == TAB_EFFECT);
            _deleteDraftButton.Active(on && Tab == TAB_EFFECT);
            _copyCodeButton.Active(on && Tab == TAB_EFFECT);
            _pasteCodeButton.Active(on && Tab == TAB_EFFECT);
            _uploadButton.Active(on && Tab == TAB_EFFECT && LibraryOffered);
            _libraryButton.Active(on && Tab == TAB_EFFECT && LibraryOffered);
            if (on)
            {
                Preview?.Clear();
                _infoText.Set((Instance?.Drafts.Count ?? 0) == 0 ? GameTool.LS("doc_skillforge_draft_none") : GameTool.LS("doc_skillforge_draft_hint"));
                ShowPage(0);
                if ((Instance?.Drafts.Count ?? 0) > 0) Select(0);
            }
            else Search();
        }

        /// <summary>"Next" of page 1: the selected effect (a new martial art) or the selected draft (its settings).</summary>
        public static void NextFromEffect()
        {
            if (DraftsMode)
            {
                var d = SelectedDraft >= 0 && SelectedDraft < (Instance?.Drafts.Count ?? 0) ? Instance.Drafts[SelectedDraft] : null;
                if (d == null || !LoadSavedDraft(d)) return;
            }
            ShowTab(TAB_SETTINGS);
        }

        /// <summary>"Delete draft" of page 1 (tests).</summary>
        public static void ClickDeleteDraft() => DeleteSelectedDraft();

        private static void DeleteSelectedDraft()
        {
            if (Instance == null || !Instance.DeleteDraft(SelectedDraft)) return;
            ShowDrafts(true);
        }

        /// <summary>
        /// Info of a draft (page 1), in sections: what it is (kind, effect, element, trigger), its stage (numbers, area,
        /// status, at the player's realm and the quality expected), its power options and flaws, then what it costs and
        /// whether it can be made now (insight, Dao Essence, manuals, the reason).
        /// </summary>
        private static string DraftInfo(ForgeDraft d)
        {
            var e = EffectCatalogHelper.Find(d.Stage?.EffectPath);
            var w = g.world.playerUnit;
            var stages = d.Stage == null ? new List<ForgeStage>() : new List<ForgeStage> { d.Stage };
            var lines = new List<string>
            {
                $"{Icon(TypeIcon(d.MartialType))} <size=120%><b>{Paint(TITLE, d.Name ?? "-")}</b></size>",
            };
            if (d.FromNpc) lines.Add(Paint(GOLD, LocalTextHelper.LSF("doc_skillforge_draft_from", d.Source ?? "?")));
            if (!string.IsNullOrEmpty(d.Desc)) lines.Add($"<i>{d.Desc}</i>");

            // what it is
            lines.Add(Section("jineng", GameTool.LS("doc_tip_sec_art")));
            lines.Add($"{Line(TypeIcon(d.MartialType), GameTool.LS("doc_skillforge_martial_type"), TypeName(d.MartialType))}   {Line(ElementIcon(e), GameTool.LS("doc_skillforge_effect_label"), e?.Name ?? d.Stage?.EffectPath)}");
            if (d.MartialType == ForgeFormula.ABILITY)
            {
                var el = HeartBases.ElementOfEffect(e);
                lines.Add($"{Line("gailv", GameTool.LS("doc_bp_trigger"), $"{TriggerName(d.Trigger)} ({d.TriggerChance}%, {d.TriggerCooldown:0.#} s)")}");
                lines.Add(Line("jineng", GameTool.LS("doc_skillforge_icon_heart_label"), HeartBases.ElementName(el)));
            }

            // the stage at the player's realm
            if (d.Stage != null)
            {
                lines.Add(Section("diejiacengshu", GameTool.LS("doc_skillforge_stages")));
                var played = ForgeFormula.PlayedStages(stages, d.Flaws);
                var level = Math.Max(1, ExpectedLevel());
                var budget = ForgeFormula.CastsStages(d.MartialType) ? PlayerBudget(d.MartialType, level, false, ForgeFormula.IsAttack(d.MartialType) ? d.Boosts : null) : 0L;
                foreach (var st in played)
                {
                    lines.Add($"<b>{StageText(st)}</b>");
                    var numbers = st.DoesHit && budget > 0 ? LocalTextHelper.LSF("doc_skillforge_stage_numbers", ForgeFormula.PerHit(budget, played, st), st.ExpectedHits, AreaText(st)) : AreaText(st);
                    lines.Add($"   {Paint(LABEL, numbers)}");
                    if (st.Status != ForgeStatusEnum.None && st.DoesHit)
                        lines.Add($"   {Icon(StatusIcon(st.Status))} {Paint(LABEL, $"{StatusText(st)} {st.StatusChance}% {ForgeFormula.StatusSec(st):0.#} s{(ForgeFormula.Stacks(st) ? " +" : "")}")}");
                }
                if (budget > 0) lines.Add(Line("shanghaiweili", GameTool.LS("doc_bp_damage"), $"{budget:#,##0}"));
                var mp = ForgeFormula.TotalMpPercent(d.Boosts, stages, 0, d.Flaws);
                lines.Add(Line("lingli", GameTool.LS("doc_bp_mp_cast"), $"{mp}%"));
            }
            if (d.Flaws != null && d.Flaws.Count > 0)
            {
                lines.Add(Section("huixin", GameTool.LS("doc_skillforge_flaws")));
                foreach (var f in d.Flaws) lines.Add($"{Paint(BAD, ForgeUIHelper.FlawText(f))}: {Paint(LABEL, FlawDetail(f))}");
            }

            // what it costs, whether it can be made now
            lines.Add(Section("daodian", GameTool.LS("doc_draft_sec_cost")));
            var points = ForgeFormula.Points(d.MartialType, stages, d.Boosts, d.Flaws, d.TriggerChance, d.TriggerCooldown, d.Trigger, d.TriggerValue);
            var limit = ForgeFormula.PointsLimit(Talent(w));
            var cost = ForgeFormula.Cost(d.MartialType, stages, d.Flaws, d.Trigger, d.TriggerValue);
            var essence = Instance?.GetEssence(w) ?? 0f;
            lines.Add(Line("wuxing", GameTool.LS("doc_skillforge_points_short"), Paint(points <= limit ? GOOD : BAD, $"{points:0.#}/{limit:0.#}")));
            lines.Add(Line("daodian", GameTool.LS("doc_skillforge_cost"), Paint(essence + 0.001f >= cost ? GOOD : BAD, $"{cost:0.0}/{essence:0.0}")));
            var missing = Instance?.MissingForms(d.MartialType, stages) ?? new List<string>();
            if (missing.Count > 0) lines.Add(Paint(BAD, LocalTextHelper.LSF("doc_draft_needs_manuals", string.Join(", ", missing.Select(FormName)))));
            var error = d.Stage == null || Instance == null ? null
                : Instance.CannotForge(w, d.MartialType, stages, true, d.Boosts, d.Flaws, d.TriggerChance, d.TriggerCooldown, d.Trigger, d.TriggerValue);
            lines.Add(error == null ? Paint(GOOD, GameTool.LS("doc_draft_can_make")) : Paint(BAD, error));
            if (!string.IsNullOrEmpty(d.SavedAt)) lines.Add($"<size=85%>{Paint(LABEL, LocalTextHelper.LSF("doc_draft_saved_at", d.SavedAt))}</size>");
            return string.Join("\n", lines);
        }

        /// <summary>A section of an info text: a gap, then its icon and title (a line under it drawn by the text's color).</summary>
        private static string Section(string icon, string title) => $"\n{Icon(icon)} <b>{Paint(GOLD, title)}</b>";

        /// <summary>Search as the player does: kind filter (0 all, then ForgeFormula.TYPES), words (tests).</summary>
        public static void SearchFor(int typeFilter, string text)
        {
            if (Window == null) return;
            TypeFilter = typeFilter;
            _filterSelect.SelectIndex(typeFilter, true);
            _searchInput.Set(text ?? "");
            Search();
        }

        private static void Search()
        {
            if (DraftsMode) return;
            var type = TypeFilter <= 0 ? 0 : ForgeFormula.TYPES[TypeFilter - 1];
            Results = EffectCatalogHelper.Search(null, _searchInput.Get()?.ToString())
                .Where(x => Instance?.IsUnlocked(x.Path) ?? false)
                .Where(x => type == 0 || ForgeFormula.SuitableTypes(x).Contains(type))
                .ToList();
            ShowPage(0);
            if (Results.Count > 0) Select(0);
            else
            {
                Selected = null;
                Preview?.Clear();
                _infoText.Set(GameTool.LS("doc_skillforge_none_found"));
            }
        }

        private static int ListCount => DraftsMode ? Instance?.Drafts.Count ?? 0 : Results.Count;
        private static int PageCount => Math.Max(1, (ListCount + PageSize - 1) / PageSize);

        private static void ShowPage(int page)
        {
            Page = Math.Max(0, Math.Min(PageCount - 1, page));
            var glowAt = -1;
            for (var i = 0; i < PageSize; i++)
            {
                var k = Page * PageSize + i;
                var btn = _listButtons[i];
                if (DraftsMode && k < ListCount && Tab == 1)
                {
                    var d = Instance.Drafts[k];
                    btn.Set($"{Icon(d.FromNpc ? "shengwang" : TypeIcon(d.MartialType))} {d.Name}");
                    ForgeLook.Choose(btn, k == SelectedDraft, 13);
                    if (k == SelectedDraft) glowAt = i;
                    btn.Active(true);
                }
                else if (!DraftsMode && k < Results.Count && Tab == 1)
                {
                    var e = Results[k];
                    btn.Set($"{Icon(ElementIcon(e))} {e.Name}");
                    ForgeLook.Choose(btn, e == Selected, 13);
                    if (e == Selected) glowAt = i;
                    btn.Active(true);
                }
                else btn.Active(false);
            }
            // the chosen effect / draft glows (when it is on this page)
            UIGlowHelper.Place(_listGlow, glowAt >= 0 ? _listButtons[glowAt] : null, glowAt >= 0 && Tab == 1);
            _pageText.Set(LocalTextHelper.LSF("doc_skillforge_page", Page + 1, PageCount, ListCount));
        }

        /// <summary>Clicks row <paramref name="index"/> of the list (tests).</summary>
        public static void ClickRow(int index)
        {
            if (Window == null || index < 0 || index >= _listButtons.Count) return;
            _listButtons[index].Item.onClick.Invoke();
        }

        /// <summary>Selects the effect of row <paramref name="index"/> of the page: preview and info.</summary>
        private static void Select(int index)
        {
            var k = Page * PageSize + index;
            if (DraftsMode)
            {
                if (k < 0 || k >= ListCount) return;
                SelectedDraft = k;
                var d = Instance.Drafts[k];
                Selected = EffectCatalogHelper.Find(d.Stage?.EffectPath);
                Draft = null;
                if (Selected != null) PreviewDraft(d);
                _infoText.Set(DraftInfo(d));
                ForgeLook.Fit(_infoText, 14);
                ShowPage(Page);
                return;
            }
            if (k < 0 || k >= Results.Count) return;
            if (Selected != Results[k]) Draft = null;
            Selected = Results[k];
            var shown = Preview?.Show(Selected) ?? false;
            _infoText.Set(Info(Selected, shown));
            ForgeLook.Fit(_infoText, 14);
            ShowPage(Page);
        }

        /// <summary>Page 1, a draft chosen: its cast played in the arena (its stage, flaws and delay), else its effect.</summary>
        private static void PreviewDraft(ForgeDraft d)
        {
            try
            {
                if (Preview == null || d?.Stage == null) return;
                var played = ForgeFormula.PlayedStages(new List<ForgeStage> { d.Stage }, d.Flaws);
                var budget = ForgeFormula.CastsStages(d.MartialType) ? PlayerBudget(d.MartialType, Math.Max(1, ExpectedLevel()), false, d.Boosts) : 0L;
                Preview.Simulate(played, budget, d.Boosts?.ExtraDelayMs ?? 0);
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"Dao Insight: preview of the draft {d?.Name}: {ex.Message}");
                Preview?.Show(Selected);
            }
        }

        /// <summary>The text of the info panel of page 1 (tests).</summary>
        public static string InfoText => _infoText?.Get()?.ToString();

        private static string Info(EffectCatalogItem e, bool shown)
        {
            var lines = new List<string> { $"{Icon(ElementIcon(e))} <size=120%><b>{Paint(TITLE, e.Name)}</b></size>" };
            if (!shown) lines.Add(Paint(BAD, GameTool.LS("doc_skillforge_no_preview")));
            if (!string.IsNullOrEmpty(e.Note)) lines.Add($"<i>{e.Note}</i>");
            lines.Add("");
            lines.Add(Line("jineng", GameTool.LS("doc_skillforge_suits"), string.Join(", ", ForgeFormula.SuitableTypes(e).Select(t => $"{Icon(TypeIcon(t))}{TypeName(t)}"))));
            if (ForgeFormula.SuitableTypes(e).Any(ForgeFormula.IsAttack))
                lines.Add(Line("shifafangshi", GameTool.LS("doc_skillforge_patterns_label"), string.Join(", ", ForgeFormula.AllowedPatterns(e).Select(PatternName))));
            if (e.Element.Count > 0) lines.Add(Line(ElementIcon(e), GameTool.LS("doc_skillforge_element_label"), string.Join(", ", e.Element)));
            var req = ForgeFormula.Requirement(e, TypeFilter > 0 ? ForgeFormula.TYPES[TypeFilter - 1] : 0);
            if (req != null)
            {
                var have = Basis(g.world.playerUnit, req.Value.Key);
                lines.Add(Line(ElementIcon(e), GameTool.LS("doc_skillforge_requires"), $"{BasisName(req.Value.Key)} {Paint(have >= req.Value.Value ? GOOD : BAD, $"{have}/{req.Value.Value}")}"));
            }
            if (e.Usage.Count > 0) lines.Add(Line("zhandouxiaoguo", GameTool.LS("doc_skillforge_usage_label"), string.Join(", ", e.Usage)));
            lines.Add(Line("chixushijian", GameTool.LS("doc_skillforge_duration_label"), e.Loop || e.DurationMs <= 0 ? "∞" : $"{e.DurationMs / 1000f:0.0} s"));
            if (e.Tags.Count > 0) lines.Add(Line("citiaoqianzhui_2", GameTool.LS("doc_skillforge_tags_label"), string.Join(", ", e.Tags)));
            if (e.Ideas.Count > 0)
            {
                lines.Add("");
                lines.Add(Title("wuxing", GameTool.LS("doc_skillforge_ideas_label")));
                lines.AddRange(e.Ideas.Select(x => $"  · {x}"));
            }
            return string.Join("\n", lines);
        }

        public static string PatternName(ForgePatternEnum p) => $"{Icon(PatternIcon(p))}{PatternText(p)}";
        /// <summary>Name of a pattern without icon (selects).</summary>
        public static string PatternText(ForgePatternEnum p) => GameTool.LS($"doc_skillforge_pattern_{p.ToString().ToLowerInvariant()}");
        public static string TypeName(int type) => ((MartialType)type).GetMartialTypeName();

        // ------------------------------------------------------------------ page 2: settings

        private static UIItemText FormLabel(UICustom1 ui, string text, int page = TAB_SETTINGS)
        {
            var t = ui.AddText(LabelX, _top, "");
            _pages[page - 1].Add(t);
            t.Align(TextAnchor.MiddleLeft).Format(new Color(0.35f, 0.24f, 0.13f), 14);
            // the size before the text: Size resizes every child, the TextMeshPro twin of a text with icons too
            t.Item.Size(LABEL_W, 32f);
            t.Set(text);
            return t;
        }

        /// <summary>A slider of the form, as wide as its selects.</summary>
        private static UIItemSlider FormSlider(UIItemSlider s)
        {
            var rt = s.Item.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(CTRL_W, rt.sizeDelta.y);
            return s;
        }

        /// <summary>Pages 2-3: the card of the form and the card under the preview (its insight bar in it), y of the texts of the latter.</summary>
        private static float SideLeft => _right - SIDE_W;
        private const float SIDE_W = 396f, SIDE_TOP = 446f;
        private static ForgeLook.Meter _settingsMeter, _tradeMeter;
        private static ForgeLook.Stripes _settingsStripes, _tradeStripes;
        private static ForgeLook.Section _boostTitle, _flawTitle;

        private static void FormCards(UICustom1 ui, int page, out ForgeLook.Stripes stripes, out ForgeLook.Meter meter)
        {
            var bottom = _bottom + 68f;
            void Add(UIItemBase x) => _pages[page - 1].Add(x);
            Add(ForgeLook.Card(ui, _left, _top - 20f, FORM_W, _top - 20f - bottom));
            stripes = new ForgeLook.Stripes(ui, _left + 2f, FORM_W - 4f, 26, Add);
            Add(ForgeLook.Card(ui, SideLeft, _top - SIDE_TOP, SIDE_W, _top - SIDE_TOP - bottom));
            meter = new ForgeLook.Meter(ui, SideLeft + 10f, _top - SIDE_TOP - 8f, SIDE_W - 20f, 20f, Add);
        }

        private static void BuildPage2(UICustom1 ui)
        {
            FormCards(ui, TAB_SETTINGS, out _settingsStripes, out _settingsMeter);
            FormLabel(ui, $"{Icon("jineng")} {GameTool.LS("doc_skillforge_martial_type")}").Pos(LabelX, _top - 40f);
            _typeSelect = P2(ui.AddSelect(CtrlX, _top - 40f, new[] { "-" }, 0).Size(CTRL_W, 30f));
            _typeSelect.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetType((int)v)) });
            Help(ui, TAB_SETTINGS, "type", HelpX, _top - 40f);
            Help(ui, TAB_SETTINGS, "pattern", HelpX, _top - 40f - ROW);
            Help(ui, TAB_SETTINGS, "trigger", HelpX, _top);
            Help(ui, TAB_SETTINGS, "summon", HelpX, _top);
            foreach (var k in HELP_PARAMS) Help(ui, TAB_SETTINGS, k, HelpX, _top);
            _patternLabel = FormLabel(ui, $"{Icon("shifafangshi")} {GameTool.LS("doc_skillforge_pattern")}");
            _patternLabel.Pos(LabelX, _top - 40f - ROW);
            _patternSelect = P2(ui.AddSelect(CtrlX, _top - 40f - ROW, new[] { "-" }, 0).Size(CTRL_W, 30f));
            _patternSelect.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetPattern((int)v)) });
            // heart art: its trigger
            _triggerLabel = FormLabel(ui, $"{Icon("zhandouxiaoguo")} {GameTool.LS("doc_skillforge_trigger")}");
            _triggerSelect = P2(ui.AddSelect(CtrlX, _top, TRIGGERS.Select(TriggerName).ToArray(), 0).Size(CTRL_W, 30f));
            _triggerSelect.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetTrigger((int)v)) });
            _chanceRow = TriggerRow(ui, "gailv", "doc_skillforge_t_chance", 5f, 100f, v => DraftTriggerChance = (int)Math.Round(v));
            _cdRow = TriggerRow(ui, "jinenglengque", "doc_skillforge_t_cooldown", 1f, 30f, v => DraftTriggerCooldown = Math.Max(CooldownLeast, (float)Math.Round(v)));
            _valueRow = TriggerRow(ui, "diejiacengshu", "doc_skillforge_t_value", 1f, 100f, v => DraftTriggerValue = (int)Math.Round(v));
            // summon: the monster
            _summonLabel = FormLabel(ui, $"{Icon("zhaohuanwu")} {GameTool.LS("doc_skillforge_summon_monster")}");
            _summonSelect = P2(ui.AddSelect(CtrlX, _top, SummonCatalogHelper.All.Select(x => SummonCatalogHelper.NameOf(x.Id) + (x.StandsStill ? GameTool.LS("doc_skillforge_summon_still") : "") + $" ×{ForgeFormula.SummonTier(x.Id):0.##}").DefaultIfEmpty("-").ToArray(), 0).Size(CTRL_W, 30f));
            _summonSelect.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetSummon((int)v)) });
            // summon: the monsters move to fight, or stay (a random spot within the radius)
            _summonMoveLabel = FormLabel(ui, $"{Icon("shenfa")} {GameTool.LS("doc_skillforge_summon_move")}");
            _summonMoveSelect = P2(ui.AddSelect(CtrlX, _top, new[] { GameTool.LS("doc_skillforge_summon_moves"), GameTool.LS("doc_skillforge_summon_stays") }, 0).Size(CTRL_W, 30f));
            _summonMoveSelect.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetSummonStay((int)v == 1)) });
            // stance: cast again while it lasts, renewed or added
            _recastLabel = FormLabel(ui, $"{Icon("diejiacengshu")} {GameTool.LS("doc_skillforge_stance_recast")}");
            _recastSelect = P2(ui.AddSelect(CtrlX, _top, new[] { GameTool.LS("doc_skillforge_stance_renew"), GameTool.LS("doc_skillforge_stance_stack") }, 0).Size(CTRL_W, 30f));
            _recastSelect.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetStanceStack((int)v == 1)) });
            _recastPoints = P2(ui.AddText(ValueX, _top, ""));
            _recastPoints.Align(TextAnchor.MiddleLeft).Format(PanelKit.TEXT, 14);
            _recastPoints.Item.Size(VALUE_W, 30f);
            Help(ui, TAB_SETTINGS, "stance", HelpX, _top);
            AddShape(ui, TAB_SETTINGS, "Path", "dandaosudu", typeof(ForgePathEnum), ForgePatternEnum.Projectile);
            AddShape(ui, TAB_SETTINGS, "Rhythm", "gongsu", typeof(ForgeRhythmEnum), ForgePatternEnum.Projectile);
            AddShape(ui, TAB_SETTINGS, "Layout", "fengshui", typeof(ForgeLayoutEnum), ForgePatternEnum.Trap);
            AddShape(ui, TAB_SETTINGS, "Field", "fanwei", typeof(ForgeFieldEnum), ForgePatternEnum.Field);
            AddShape(ui, TAB_SETTINGS, "Seek", "qianyin", typeof(ForgeSeekEnum), ForgePatternEnum.Projectile);
            foreach (var p in PARAMS)
            {
                var key = (string)p[0];
                var row = new ParamRow
                {
                    Label = FormLabel(ui, $"{Icon(ParamIcon(key))} {GameTool.LS((string)p[1])}"),
                    Slider = P2(FormSlider(ui.AddSlider(CtrlX, _top, (float)p[2], (float)p[3], (float)p[2]))),
                    Value = P2(ui.AddText(ValueX, _top, "")),
                };
                row.Value.Align(TextAnchor.MiddleLeft).Format(PanelKit.TEXT, 14);
                row.Value.Item.Size(VALUE_W, 30f);
                row.Slider.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetParam(key, Convert.ToSingle(v))) });
                _rows[key] = row;
            }
            _settingsText = P2(ui.AddText(_right - SIDE_W / 2f, _top - SIDE_TOP - 34f - 80f, ""));
            _settingsText.Align(TextAnchor.UpperLeft, VerticalWrapMode.Truncate, HorizontalWrapMode.Wrap).Format(Color.black, 14);
            _settingsText.Item.Size(376f, 160f);
            P2(ui.AddButton(_left + 110f, _bottom + 40f, () => ShowTab(1), GameTool.LS("doc_skillforge_back_effect")).Size(200f, 38f).Align(TextAnchor.MiddleCenter));
            P2(ui.AddButton(_right - 110f, _bottom + 40f, () => ShowTab(TAB_TRADE), GameTool.LS("doc_skillforge_next_trade")).Size(200f, 38f).Align(TextAnchor.MiddleCenter));
        }

        private static ParamRow TriggerRow(UICustom1 ui, string icon, string text, float min, float max, Action<float> set)
        {
            var row = new ParamRow
            {
                Label = FormLabel(ui, $"{Icon(icon)} {GameTool.LS(text)}"),
                Slider = P2(FormSlider(ui.AddSlider(CtrlX, _top, min, max, min))),
                Value = P2(ui.AddText(ValueX, _top, "")),
            };
            row.Value.Align(TextAnchor.MiddleLeft).Format(PanelKit.TEXT, 14);
            row.Value.Item.Size(VALUE_W, 30f);
            row.Slider.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) =>
            {
                if (_loading || Draft == null) return;
                set(Convert.ToSingle(v));
                RefreshTriggerTexts();
                Changed();
            }) });
            return row;
        }

        /// <summary>Page 2: the special effect of the draft - its name, how long it lasts, its upkeep a second (MP or SP).</summary>
        private static string SpecialLine()
        {
            var sp = ForgeFormula.SpecialOf(Draft);
            if (sp == null || !ForgeFormula.CastsStages(DraftType)) return "";
            var sec = ForgeFormula.SpecialSec(Draft);
            var upkeep = ForgeFormula.UpkeepPercent(Draft);
            var res = GameTool.LS(ForgeFormula.UpkeepUsesSp(Selected) ? "doc_special_sp" : "doc_special_mp");
            var value = sec <= 0f ? FormName(sp) : LocalTextHelper.LSF("doc_special_value", FormName(sp), sec.ToString("0.#"), upkeep.ToString("0.#"), res);
            return Line("chixushijian", GameTool.LS("doc_special_line"), value);
        }

        private static void RefreshTriggerTexts()
        {
            _chanceRow.Value.Set($"{DraftTriggerChance}%");
            _cdRow.Value.Set($"{DraftTriggerCooldown:0} s");
            var unit = DraftTrigger == ForgeTriggerEnum.Periodic ? " s" : DraftTrigger == ForgeTriggerEnum.EveryHits ? "" : "%";
            _valueRow.Value.Set($"{DraftTriggerValue}{unit}");
            _valueRow.Label.Set($"{Icon("diejiacengshu")} {GameTool.LS(DraftTrigger == ForgeTriggerEnum.Periodic ? "doc_skillforge_t_every" : DraftTrigger == ForgeTriggerEnum.EveryHits ? "doc_skillforge_t_hits" : "doc_skillforge_t_below")}");
        }

        /// <summary>The trigger of the heart art (page 2, tests): its value set to its default.</summary>
        public static void SetTrigger(int index)
        {
            if (_loading || Draft == null || index < 0 || index >= TRIGGERS.Length) return;
            DraftTrigger = TRIGGERS[index];
            var r = TriggerRange(DraftTrigger);
            DraftTriggerValue = r == null ? 0 : (int)r[2];
            LoadDraft();
            Changed();
        }

        /// <summary>The monster of the summon (page 2, tests).</summary>
        public static void SetSummon(int index)
        {
            if (_loading || Draft == null || index < 0 || index >= SummonCatalogHelper.All.Count) return;
            Draft.SummonId = SummonCatalogHelper.All[index].Id;
            RefreshSummonMove();
            Changed();
        }

        /// <summary>The monsters of the summon move to fight or stay where they are called (page 2, tests).</summary>
        public static void SetSummonStay(bool stay)
        {
            if (_loading || Draft == null) return;
            Draft.SummonStay = stay;
            RefreshSummonMove();
            Changed();
        }

        /// <summary>The stance cast again adds its attack / defense once more, or is only renewed (page 2, tests).</summary>
        public static void SetStanceStack(bool stack)
        {
            if (_loading || Draft == null) return;
            Draft.StanceStack = stack;
            LoadDraft();
            Changed();
        }

        /// <summary>The movement of the summon: locked on "stays" for a monster that stands still in the game.</summary>
        private static void RefreshSummonMove()
        {
            if (_summonMoveSelect == null || Draft == null) return;
            var still = SummonCatalogHelper.All.FirstOrDefault(x => x.Id == Draft.SummonId)?.StandsStill ?? false;
            _summonMoveSelect.SelectIndex(ForgeFormula.SummonStays(Draft) ? 1 : 0, true);
            _summonMoveSelect.SetEnable(!still);
            LayoutForm();
        }

        /// <summary>The monsters of the summon stay where they are called (the choice, or a monster that stands still).</summary>
        public static bool SummonStays => ForgeFormula.SummonStays(Draft);
        public static bool SummonMoveEnabled => _summonMoveSelect != null && _summonMoveSelect.Enable;

        /// <summary>The trigger rows / summon row are shown (tests).</summary>
        public static bool TriggerShown => _triggerSelect != null && _triggerSelect.IsActive();
        public static bool SummonShown => _summonSelect != null && _summonSelect.IsActive();
        public static bool SummonMoveShown => _summonMoveSelect != null && _summonMoveSelect.IsActive();

        /// <summary>A new draft for the selected effect: its first suitable kind (the filter's when set), first pattern, default numbers, default name.</summary>
        private static void StartDraft()
        {
            DraftTypes = ForgeFormula.SuitableTypes(Selected);
            var wanted = TypeFilter > 0 ? ForgeFormula.TYPES[TypeFilter - 1] : 0;
            DraftType = DraftTypes.Contains(wanted) ? wanted : DraftTypes[0];
            DraftPatterns = ForgeFormula.PatternsFor(Selected, DraftType);
            Draft = ForgeFormula.DefaultStage(Selected, ForgeFormula.CastsStages(DraftType) ? DraftPatterns[0] : ForgePatternEnum.Area);
            ForgeMastery.Clamp(Draft, LevelOf);
            DraftName = DefaultName(Selected, Draft.Pattern, DraftType);
            DraftTrigger = ForgeTriggerEnum.BattleStart;
            DraftTriggerChance = 100;
            DraftTriggerCooldown = Math.Max(5f, CooldownLeast);
            DraftTriggerValue = 0;
            DraftBoosts = new ForgeBoosts();
            DraftFlaws = new List<ForgeFlawEnum>();
            DraftDesc = null;
            DraftBaseId = 0;
            LoadDraft();
        }

        /// <summary>A draft of the player loaded: its effect selected, its settings on pages 2-4 (page 1, tests).</summary>
        public static bool LoadSavedDraft(ForgeDraft d)
        {
            if (Window == null || d?.Stage == null) return false;
            var e = EffectCatalogHelper.Find(d.Stage.EffectPath);
            if (e == null) return false;
            Selected = e;
            DraftTypes = ForgeFormula.SuitableTypes(e);
            if (!DraftTypes.Contains(d.MartialType)) DraftTypes.Add(d.MartialType);
            DraftType = d.MartialType;
            DraftPatterns = ForgeFormula.PatternsFor(e, DraftType);
            if (!DraftPatterns.Contains(d.Stage.Pattern)) DraftPatterns.Add(d.Stage.Pattern);
            Draft = d.Stage.Clone();
            Draft.Condition = ForgeConditionEnum.Always;
            DraftName = d.Name ?? DefaultName(e, Draft.Pattern, DraftType);
            DraftDesc = d.Desc;
            DraftBoosts = (d.Boosts ?? new ForgeBoosts()).Clone();
            DraftFlaws = (d.Flaws ?? new List<ForgeFlawEnum>()).ToList();
            DraftTrigger = d.Trigger;
            DraftTriggerChance = d.TriggerChance;
            DraftTriggerCooldown = d.TriggerCooldown;
            DraftTriggerValue = d.TriggerValue;
            DraftBaseId = d.BaseId;
            LoadDraft();
            return true;
        }

        /// <summary>The martial art being made as a draft.</summary>
        public static ForgeDraft CurrentDraft() => Draft == null ? null : new ForgeDraft
        {
            MartialType = DraftType,
            Stage = Draft.Clone(),
            Boosts = DraftBoosts.Clone(),
            Flaws = DraftFlaws.ToList(),
            Trigger = DraftTrigger,
            TriggerChance = DraftTriggerChance,
            TriggerCooldown = DraftTriggerCooldown,
            TriggerValue = DraftTriggerValue,
            BaseId = DraftBaseId,
            Name = DraftName,
            Desc = DraftDesc,
        };

        /// <summary>"Save draft" (page 4): the draft saved (null: message with the reason).</summary>
        public static ForgeDraft ClickSaveDraft()
        {
            if (Instance == null || Draft == null) return null;
            var d = Instance.SaveDraft(CurrentDraft(), out var error);
            if (d == null) g.ui.MsgBox(GameTool.LS("doc_ui_warning"), error ?? GameTool.LS("doc_skillforge_failed"));
            else UITipItem.AddTip(LocalTextHelper.LSF("doc_skillforge_draft_saved", d.Name, Instance.Drafts.Count, Cfg.MaxDrafts));
            return d;
        }

        /// <summary>The controls of page 2 from the draft.</summary>
        private static void LoadDraft()
        {
            _loading = true;
            try
            {
                _typeSelect.SetSelections(DraftTypes.Select(x => TypeName(x) + LockedMark(ForgeForms.OfType(x))).ToArray());
                _typeSelect.SelectIndex(Math.Max(0, DraftTypes.IndexOf(DraftType)), true);
                _patternSelect.SetSelections(DraftPatterns.Select(x => PatternText(x) + LockedMark(ForgeForms.OfPattern(x))).ToArray());
                _patternSelect.SelectIndex(Math.Max(0, DraftPatterns.IndexOf(Draft.Pattern)), true);
                foreach (var p in PARAMS)
                {
                    var key = (string)p[0];
                    LimitSlider(_rows[key], (float)p[3], ParamMost(key), GetParam(key));
                    _rows[key].Slider.Set(GetParam(key));
                    _rows[key].Value.Set(ParamText(key));
                }
                foreach (var b in BOOSTS)
                {
                    var key = (string)b[0];
                    LimitSlider(_rows[key], (float)b[3], BoostMost(key), GetBoost(key));
                    _rows[key].Slider.Set(GetBoost(key));
                    _rows[key].Value.Set(BoostText(key));
                }
                _desperateToggle.Set(DraftBoosts.Desperate);
                DraftStatuses = ForgeFormula.StatusesFor(Selected);
                if (Draft.Status != ForgeStatusEnum.None && !DraftStatuses.Contains(Draft.Status)) DraftStatuses.Add(Draft.Status);
                _statusSelect.SetSelections(new[] { GameTool.LS("doc_skillforge_status_none") }.Concat(DraftStatuses.Select(x => ForgeUIHelper.StatusText(x) + LockedMark(ForgeForms.OfStatus(x)))).ToArray());
                _statusSelect.SelectIndex(Draft.Status == ForgeStatusEnum.None ? 0 : DraftStatuses.IndexOf(Draft.Status) + 1, true);
                var scfg = ForgeFormula.StatusCfg(Draft.Status);
                if (scfg != null) _statusSecRow.Slider.SetMax(ForgeFormula.StatusMaxSec(Draft));
                _sealSelect.SelectIndex(Math.Max(0, Array.IndexOf(SEALS, Draft.SealKind)), true);
                LimitSlider(_statusChanceRow, 100f, StatusChanceMost, Draft.StatusChance);
                _statusChanceRow.Slider.Set((float)Draft.StatusChance);
                _statusSecRow.Slider.Set(Draft.StatusSec);
                _stackToggle.Set(Draft.StatusStack);
                _dotTickRow.Slider.Set((float)ForgeFormula.DotTickMs(Draft));
                _dotFlatRow.Slider.Set((float)ForgeFormula.DotFlat(Draft));
                _dotAtkRow.Slider.Set(ForgeFormula.DotAtkPercent(Draft));
                RefreshStatusTexts();
                foreach (var f in _flawToggles) f.Value.Set(DraftFlaws.Contains(f.Key));
                _triggerSelect.SelectIndex(Array.IndexOf(TRIGGERS, DraftTrigger), true);
                _chanceRow.Slider.Set((float)DraftTriggerChance);
                _cdRow.Slider.SetMin(Math.Min(CooldownLeast, DraftTriggerCooldown));
                _cdRow.Slider.Set(DraftTriggerCooldown);
                var range = TriggerRange(DraftTrigger);
                if (range != null) { _valueRow.Slider.SetMin(range[0]); _valueRow.Slider.SetMax(range[1]); _valueRow.Slider.Set((float)DraftTriggerValue); }
                RefreshTriggerTexts();
                var si = SummonCatalogHelper.All.FindIndex(x => x.Id == Draft.SummonId);
                if (si >= 0) _summonSelect.SelectIndex(si, true);
                foreach (var s in _shapes) s.Select.SetSelections(System.Enum.GetValues(s.Type).Cast<int>().Select(v => ShapeText(s.Key, v, s.Type) + LockedMark(ForgeForms.OfShape(s.Key, v)) + MisfitMark(s.Key, v)).ToArray());
                foreach (var s in _shapes) s.Select.SelectIndex(Convert.ToInt32(typeof(ForgeStage).GetProperty(s.Key).GetValue(Draft)), true);
                RefreshSummonMove();
                _recastSelect.SetSelections(new[] { GameTool.LS("doc_skillforge_stance_renew"), GameTool.LS("doc_skillforge_stance_stack") + (LevelOf(ForgeMastery.STACK) > 0 ? "" : $" {GameTool.LS("doc_form_locked")}") });
                _recastSelect.SelectIndex(Draft.StanceStack ? 1 : 0, true);
                _nameInput?.Set(DraftName ?? "");
                _descInput?.Set(DraftDesc ?? "");
            }
            finally { _loading = false; }
            LayoutForm();
            LayoutTrade();
        }

        /// <summary>Numbers the draft shows: the pattern's (attacks), size and duration (step, passive).</summary>
        private static bool ShowsParam(string key)
        {
            if (Draft == null) return false;
            if (!ForgeFormula.CastsStages(DraftType)) return LOOK_PARAMS.Contains(key);
            var pats = (ForgePatternEnum[])PARAMS.First(p => (string)p[0] == key)[4];
            if (key == "IntervalMs" && Draft.Pattern == ForgePatternEnum.Projectile) return Draft.Rhythm == ForgeRhythmEnum.Sequence;
            if (key == "Radius" && Draft.Pattern == ForgePatternEnum.Summon) return ForgeFormula.SummonStays(Draft);
            return pats == null || pats.Contains(Draft.Pattern);
        }

        /// <summary>The rows of page 2, one under the other: kind, pattern (attacks), numbers, name.</summary>
        private static void LayoutForm()
        {
            if (Draft == null || Tab != 2) return;
            var casts = ForgeFormula.CastsStages(DraftType);
            var heart = DraftType == ForgeFormula.ABILITY;
            // the rows fit above the buttons: closer when there are many
            var rowsShown = 2 + (heart ? 4 : 0) + (Draft.Pattern == ForgePatternEnum.Summon ? 2 : Draft.Pattern == ForgePatternEnum.Clone || Draft.Pattern == ForgePatternEnum.Stance ? 1 : 0) + _shapes.Count(x => x.Page == TAB_SETTINGS && ShapeShown(x)) + PARAMS.Count(p => ShowsParam((string)p[0]));
            var ROW = Math.Min(SkillForgeEvent.ROW, (_top - 40f - (_bottom + 85f)) / Math.Max(1, rowsShown));
            _patternLabel.Active(casts);
            _patternSelect.Active(casts);
            PlaceHelp("pattern", casts, _top - 40f - ROW);
            _patternLabel.Pos(LabelX, _top - 40f - ROW);
            _patternSelect.Pos(CtrlX, _top - 40f - ROW);
            var y = _top - 40f - ROW * (casts ? 2 : 1);
            // heart art: trigger, chance, cooldown, value
            var range = TriggerRange(DraftTrigger);
            _triggerLabel.Active(heart);
            _triggerSelect.Active(heart);
            foreach (var r in new[] { _chanceRow, _cdRow, _valueRow })
            {
                var show = heart && (r != _valueRow || range != null);
                r.Label.Active(show);
                r.Slider.Active(show);
                r.Value.Active(show);
            }
            PlaceHelp("trigger", heart, y);
            if (heart)
            {
                _triggerLabel.Pos(LabelX, y);
                _triggerSelect.Pos(CtrlX, y);
                y -= ROW;
                foreach (var r in new[] { _chanceRow, _cdRow, _valueRow })
                {
                    if (r == _valueRow && range == null) continue;
                    r.Label.Pos(LabelX, y);
                    r.Slider.Pos(CtrlX, y);
                    r.Value.Pos(ValueX, y);
                    y -= ROW;
                }
            }
            // summon: the monster
            var summon = casts && Draft.Pattern == ForgePatternEnum.Summon;
            // a clone: only whether it moves or stays bound where it appears
            var clone = casts && Draft.Pattern == ForgePatternEnum.Clone;
            _summonLabel.Active(summon);
            _summonSelect.Active(summon);
            _summonMoveLabel.Active(summon || clone);
            _summonMoveSelect.Active(summon || clone);
            PlaceHelp("summon", summon, y);
            if (summon)
            {
                _summonLabel.Pos(LabelX, y);
                _summonSelect.Pos(CtrlX, y);
                y -= ROW;
            }
            if (summon || clone)
            {
                _summonMoveLabel.Pos(LabelX, y);
                _summonMoveSelect.Pos(CtrlX, y);
                y -= ROW;
            }
            var stance = casts && Draft.Pattern == ForgePatternEnum.Stance;
            _recastLabel.Active(stance);
            _recastSelect.Active(stance);
            _recastPoints.Active(stance);
            PlaceHelp("stance", stance, y);
            if (stance)
            {
                _recastLabel.Pos(LabelX, y);
                _recastSelect.Pos(CtrlX, y);
                _recastPoints.Pos(ValueX, y);
                y -= ROW;
            }
            y = PlaceShapes(TAB_SETTINGS, y, ROW);
            foreach (var p in PARAMS)
            {
                var key = (string)p[0];
                var row = _rows[key];
                var show = ShowsParam(key);
                row.Label.Active(show);
                row.Slider.Active(show);
                row.Value.Active(show);
                PlaceHelp(key, show, y);
                if (!show) continue;
                row.Label.Pos(LabelX, y);
                row.Slider.Pos(CtrlX, y);
                row.Value.Pos(ValueX, y);
                y -= ROW;
            }
            _settingsStripes.Clear();
            _settingsStripes.Rows(_top - 40f, y, ROW);
        }

        // ------------------------------------------------------------------ page 3: trade-offs

        private static ParamRow TradeRow(UICustom1 ui, string icon, string text, float min, float max, Action<float> set)
        {
            var row = new ParamRow
            {
                Label = FormLabel(ui, $"{Icon(icon)} {GameTool.LS(text)}", TAB_TRADE),
                Slider = P3(FormSlider(ui.AddSlider(CtrlX, _top, min, max, min))),
                Value = P3(ui.AddText(ValueX, _top, "")),
            };
            row.Value.Align(TextAnchor.MiddleLeft).Format(PanelKit.TEXT, 14);
            row.Value.Item.Size(VALUE_W, 30f);
            row.Slider.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => { if (!_loading && Draft != null) set(Convert.ToSingle(v)); }) });
            return row;
        }

        /// <summary>Page 3: status of the stage (by its element), power options (attacks), flaws (two columns).</summary>
        private static void BuildPage3(UICustom1 ui)
        {
            FormCards(ui, TAB_TRADE, out _tradeStripes, out _tradeMeter);
            _statusLabel = FormLabel(ui, $"{Icon("zhandouxiaoguo")} {GameTool.LS("doc_skillforge_status")}", TAB_TRADE);
            foreach (var k in new[] { "status", "dot", "boosts", "flaws" }) Help(ui, TAB_TRADE, k, HelpX, _top);
            AddShape(ui, TAB_TRADE, "Mark", "huixin", typeof(ForgeMarkEnum));
            _statusSelect = P3(ui.AddSelect(CtrlX, _top, new[] { "-" }, 0).Size(CTRL_W, 30f));
            _statusSelect.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetStatus((int)v)) });
            _statusPoints = P3(ui.AddText(ValueX, _top, ""));
            _statusPoints.Align(TextAnchor.MiddleLeft).Format(PanelKit.TEXT, 14);
            _statusPoints.Item.Size(VALUE_W, 30f);
            _statusChanceRow = TradeRow(ui, "gailv", "doc_skillforge_status_chance", 10f, 100f, v => SetStatusNumbers((int)Math.Round(v / 5f) * 5, Draft.StatusSec));
            _statusSecRow = TradeRow(ui, "chixushijian", "doc_skillforge_status_sec", 0.5f, 10f, v => SetStatusNumbers(Draft.StatusChance, (float)Math.Round(v * 2f) / 2f));
            _stackLabel = FormLabel(ui, $"{Icon("diejiacengshu")} {GameTool.LS("doc_skillforge_status_stack")}", TAB_TRADE);
            _stackToggle = P3(ui.AddToggle(ToggleX, _top, false));
            _stackPoints = P3(ui.AddText(ValueX, _top, ""));
            _stackPoints.Align(TextAnchor.MiddleLeft).Format(PanelKit.TEXT, 14);
            _stackPoints.Item.Size(VALUE_W, 30f);
            _stackToggle.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetStatusStack((bool)v)) });
            _sealLabel = FormLabel(ui, $"{Icon("zhandouxiaoguo")} {GameTool.LS("doc_skillforge_seal")}", TAB_TRADE);
            _sealSelect = P3(ui.AddSelect(CtrlX, _top, SEALS.Select(k => $"{ForgeUIHelper.SealText(k)} (x{ForgeFormula.SealPrice(k):0.##})").ToArray(), 0).Size(CTRL_W, 30f));
            _sealSelect.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetSealKind((int)v)) });
            // a damage status: time between two ticks, damage added to each tick (flat, % of attack)
            var cfg = ForgeFormula.Cfg;
            _dotTickRow = TradeRow(ui, "jinenglengque", "doc_skillforge_dot_tick", cfg.DotTickMinMs, cfg.DotTickMaxMs, v => SetDotNumbers((int)Math.Round(v / 50f) * 50, Draft.StatusFlat, Draft.StatusAtkPercent));
            _dotFlatRow = TradeRow(ui, "shanghaiweili", "doc_skillforge_dot_flat", cfg.DotFlatMin, cfg.DotFlatMax, v => SetDotNumbers(Draft.StatusTickMs, (int)Math.Round(v / 10f) * 10, Draft.StatusAtkPercent));
            _dotAtkRow = TradeRow(ui, "gongji", "doc_skillforge_dot_atk", cfg.DotAtkPercentMin, cfg.DotAtkPercentMax, v => SetDotNumbers(Draft.StatusTickMs, Draft.StatusFlat, (float)Math.Round(v * 4f) / 4f));

            _boostTitle = new ForgeLook.Section(ui, _left + 10f, FORM_W - 20f, Title("shanghaiweili", GameTool.LS("doc_skillforge_boosts")), x => P3(x));
            foreach (var b in BOOSTS)
            {
                var key = (string)b[0];
                var row = new ParamRow
                {
                    Label = FormLabel(ui, $"{Icon(BoostIcon(key))} {GameTool.LS((string)b[1])}", TAB_TRADE),
                    Slider = P3(FormSlider(ui.AddSlider(CtrlX, _top, (float)b[2], (float)b[3], (float)b[2]))),
                    Value = P3(ui.AddText(ValueX, _top, "")),
                };
                row.Value.Align(TextAnchor.MiddleLeft).Format(PanelKit.TEXT, 14);
                row.Value.Item.Size(VALUE_W, 30f);
                row.Slider.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetBoost(key, Convert.ToSingle(v))) });
                _rows[key] = row;
            }
            _desperateLabel = FormLabel(ui, $"{Icon("huixin")} {GameTool.LS("doc_skillforge_b_desperate")}", TAB_TRADE);
            _desperateToggle = P3(ui.AddToggle(ToggleX, _top, false));
            _desperatePoints = P3(ui.AddText(ValueX, _top, ""));
            _desperatePoints.Align(TextAnchor.MiddleLeft).Format(PanelKit.TEXT, 14);
            _desperatePoints.Item.Size(VALUE_W, 30f);
            _desperateToggle.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetBoost("Desperate", (bool)v ? 1f : 0f)) });

            _flawTitle = new ForgeLook.Section(ui, _left + 10f, FORM_W - 20f, Title("huixin", GameTool.LS("doc_skillforge_flaws")), x => P3(x));
            foreach (var f in ForgeFormula.FLAWS)
            {
                var flaw = f;
                var label = P3(ui.AddText(LabelX, _top, ""));
                label.Align(TextAnchor.MiddleLeft).Format(new Color(0.35f, 0.24f, 0.13f), 13);
                label.Item.Size(240f, 28f);
                label.Set(ForgeUIHelper.FlawText(f));
                var toggle = P3(ui.AddToggle(ToggleX, _top, false));
                // a flaw that does nothing to the draft cannot be taken (FlawRelevance)
                toggle.SetWork(new UIItemWork
                {
                    ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetFlaw(flaw, (bool)v)),
                    EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => !_flawIdle.Contains(flaw)),
                });
                var points = P3(ui.AddText(ValueX, _top, ""));
                points.Align(TextAnchor.MiddleLeft).Format(PanelKit.TEXT, 13);
                points.Item.Size(60f, 28f);
                _flawLabels[f] = label;
                _flawToggles[f] = toggle;
                _flawPoints[f] = points;
            }

            // under the preview (its bottom: _top - 420), above the buttons
            _tradeText = P3(ui.AddText(_right - SIDE_W / 2f, _top - SIDE_TOP - 34f - 85f, ""));
            _tradeText.Align(TextAnchor.UpperLeft, VerticalWrapMode.Truncate, HorizontalWrapMode.Wrap).Format(Color.black, 13);
            _tradeText.Item.Size(376f, 170f);
            P3(ui.AddButton(_left + 110f, _bottom + 40f, () => ShowTab(TAB_SETTINGS), GameTool.LS("doc_skillforge_back_settings")).Size(200f, 38f).Align(TextAnchor.MiddleCenter));
            P3(ui.AddButton(_right - 110f, _bottom + 40f, () => ShowTab(TAB_SHOW), GameTool.LS("doc_skillforge_next_show")).Size(200f, 38f).Align(TextAnchor.MiddleCenter));
        }

        /// <summary>The rows of page 3, one under the other: status (a stage that hits), power options (attacks), flaws (a cast).</summary>
        private static void LayoutTrade()
        {
            if (Draft == null || Tab != TAB_TRADE) return;
            var hits = ForgeFormula.CastsStages(DraftType) && Draft.DoesHit;
            var attack = ForgeFormula.IsAttack(DraftType) && Draft.DoesHit;
            var flaws = ForgeFormula.FlawsFor(DraftType);
            // the rows of the ticks of a damage status: the others closer (the flaws stay above the buttons)
            var ROW = hits && ForgeFormula.IsDot(Draft.Status) ? 27.5f : 33f;
            var y = _top - 40f;
            void Row(ParamRow r, bool show)
            {
                r.Label.Active(show);
                r.Slider.Active(show);
                r.Value.Active(show);
                if (!show) return;
                r.Label.Pos(LabelX, y);
                r.Slider.Pos(CtrlX, y);
                r.Value.Pos(ValueX, y);
                y -= ROW;
            }
            _statusLabel.Active(hits);
            _statusSelect.Active(hits);
            _statusPoints.Active(hits);
            PlaceHelp("status", hits, y);
            if (hits)
            {
                _statusLabel.Pos(LabelX, y);
                _statusSelect.Pos(CtrlX, y);
                _statusPoints.Pos(ValueX, y);
                y -= ROW;
            }
            var status = hits && Draft.Status != ForgeStatusEnum.None;
            Row(_statusChanceRow, status);
            Row(_statusSecRow, status);
            var stackable = status && ForgeFormula.CanStack(Draft.Status) && ForgeFormula.Cfg.StatusStackMax > 1;
            _stackLabel.Active(stackable);
            _stackToggle.Active(stackable);
            _stackPoints.Active(stackable);
            if (stackable)
            {
                _stackLabel.Pos(LabelX, y);
                _stackToggle.Pos(ToggleX, y);
                _stackPoints.Pos(ValueX, y);
                y -= ROW;
            }
            var seal = status && Draft.Status == ForgeStatusEnum.Seal;
            _sealLabel.Active(seal);
            _sealSelect.Active(seal);
            if (seal)
            {
                _sealLabel.Pos(LabelX, y);
                _sealSelect.Pos(CtrlX, y);
                y -= ROW;
            }
            var dot = status && ForgeFormula.IsDot(Draft.Status);
            PlaceHelp("dot", dot, y);
            Row(_dotTickRow, dot);
            Row(_dotFlatRow, dot);
            Row(_dotAtkRow, dot);
            y = PlaceShapes(TAB_TRADE, y, ROW);
            _tradeStripes.Clear();
            _tradeStripes.Rows(_top - 40f, y, ROW);
            // power options (attacks)
            _boostTitle.Active(attack);
            _desperateLabel.Active(attack);
            _desperateToggle.Active(attack);
            _desperatePoints.Active(attack);
            foreach (var b in BOOSTS)
            {
                var row = _rows[(string)b[0]];
                row.Label.Active(attack);
                row.Slider.Active(attack);
                row.Value.Active(attack);
            }
            PlaceHelp("boosts", attack, y - 6f);
            if (attack)
            {
                y -= 6f;
                _boostTitle.Pos(y, ROW);
                y -= ROW;
                var first = y;
                foreach (var b in BOOSTS)
                {
                    var row = _rows[(string)b[0]];
                    row.Label.Pos(LabelX, y);
                    row.Slider.Pos(CtrlX, y);
                    row.Value.Pos(ValueX, y);
                    y -= ROW;
                }
                _desperateLabel.Pos(LabelX, y);
                _desperateToggle.Pos(ToggleX, y);
                _desperatePoints.Pos(ValueX, y);
                y -= ROW;
                _tradeStripes.Rows(first, y, ROW);
            }
            // flaws: two columns
            _flawTitle.Active(flaws.Count > 0);
            PlaceHelp("flaws", flaws.Count > 0, y - 6f);
            if (flaws.Count > 0)
            {
                y -= 6f;
                _flawTitle.Pos(y, ROW);
                y -= ROW;
            }
            var i = 0;
            foreach (var f in ForgeFormula.FLAWS)
            {
                var show = flaws.Contains(f);
                _flawLabels[f].Active(show);
                _flawToggles[f].Active(show);
                _flawPoints[f].Active(show);
                if (!show) continue;
                var col = i % 2;
                var rowY = y - (i / 2) * (ROW - 6f);
                // box | name | insight given back
                _flawToggles[f].Pos(_left + 28f + col * FLAW_COL, rowY);
                _flawLabels[f].Pos(_left + 170f + col * FLAW_COL, rowY);
                _flawPoints[f].Pos(_left + 325f + col * FLAW_COL, rowY);
                i++;
            }
            if (i > 0) _tradeStripes.Rows(y, y - (i + 1) / 2 * (ROW - 6f), ROW - 6f);
        }

        /// <summary>The status of the stage (page 3, tests): index in the select (0: none).</summary>
        public static void SetStatus(int index)
        {
            if (_loading || Draft == null || index < 0 || index > DraftStatuses.Count) return;
            Draft.Status = index == 0 ? ForgeStatusEnum.None : DraftStatuses[index - 1];
            var cfg = ForgeFormula.StatusCfg(Draft.Status);
            if (cfg != null) Draft.StatusSec = ForgeFormula.StatusDefaultSec(Draft);
            LoadDraft();
            Changed();
        }

        /// <summary>What the status Seal seals (page 3, tests): index in SEALS; its duration moved to the default of the kind.</summary>
        public static void SetSealKind(int index)
        {
            if (_loading || Draft == null || index < 0 || index >= SEALS.Length) return;
            Draft.SealKind = SEALS[index];
            Draft.StatusSec = ForgeFormula.StatusDefaultSec(Draft);
            LoadDraft();
            Changed();
        }

        /// <summary>Chance (%) and duration (s) of the status (page 3, tests).</summary>
        public static void SetStatusNumbers(int chance, float sec)
        {
            if (Draft == null) return;
            Draft.StatusChance = Math.Max(10, Math.Min(StatusChanceMost, chance));
            var cfg = ForgeFormula.StatusCfg(Draft.Status);
            Draft.StatusSec = cfg == null ? sec : Math.Max(0.5f, Math.Min(ForgeFormula.StatusMaxSec(Draft), sec));
            _loading = true;
            try
            {
                _statusChanceRow.Slider.Set((float)Draft.StatusChance);
                _statusSecRow.Slider.Set(Draft.StatusSec);
                RefreshStatusTexts();
            }
            finally { _loading = false; }
            Changed();
        }

        /// <summary>The status of the stage stacks (page 3, tests).</summary>
        public static void SetStatusStack(bool on)
        {
            if (_loading || Draft == null) return;
            Draft.StatusStack = on;
            LoadDraft();
            Changed();
        }

        /// <summary>Insight points the stacking of the status needs (page 3).</summary>
        private static float StackPoints()
        {
            if (Draft == null || !ForgeFormula.Stacks(Draft)) return 0f;
            var without = Draft.Clone();
            without.StatusStack = false;
            return ForgeFormula.StatusPoints(Draft) + ForgeFormula.DotPoints(Draft) - ForgeFormula.StatusPoints(without) - ForgeFormula.DotPoints(without);
        }

        private static void RefreshStatusTexts()
        {
            _statusChanceRow.Value.Set($"{Draft.StatusChance}%{MostMark(Draft.StatusChance, StatusChanceMost, 100f)}");
            _statusSecRow.Value.Set($"{ForgeFormula.StatusSec(Draft):0.#} s");
            var rate = ForgeFormula.DotRateUp(Draft);
            _dotTickRow.Value.Set($"{ForgeFormula.DotTickMs(Draft)} ms ({(rate >= 0 ? "+" : "")}{rate * 100f:0}%)");
            _dotFlatRow.Value.Set($"{(ForgeFormula.DotFlat(Draft) >= 0 ? "+" : "")}{ForgeFormula.DotFlat(Draft) / 100f:0.0}%");
            _dotAtkRow.Value.Set($"{(ForgeFormula.DotAtkPercent(Draft) >= 0 ? "+" : "")}{ForgeFormula.DotAtkPercent(Draft):0.##}%");
        }

        /// <summary>The ticks of a damage status (page 3, tests): time between two (ms), flat damage, % of attack added.</summary>
        public static void SetDotNumbers(int tickMs, int flat, float atkPercent)
        {
            if (Draft == null) return;
            var c = ForgeFormula.Cfg;
            Draft.StatusTickMs = Math.Max(c.DotTickMinMs, Math.Min(c.DotTickMaxMs, tickMs));
            Draft.StatusFlat = Math.Max(c.DotFlatMin, Math.Min(c.DotFlatMax, flat));
            Draft.StatusAtkPercent = Math.Max(c.DotAtkPercentMin, Math.Min(c.DotAtkPercentMax, atkPercent));
            _loading = true;
            try
            {
                _dotTickRow.Slider.Set((float)Draft.StatusTickMs);
                _dotFlatRow.Slider.Set((float)Draft.StatusFlat);
                _dotAtkRow.Slider.Set(Draft.StatusAtkPercent);
                RefreshStatusTexts();
            }
            finally { _loading = false; }
            Changed();
        }

        /// <summary>The rows of the ticks of a damage status are shown (tests).</summary>
        public static bool DotRowsShown => _dotTickRow != null && _dotTickRow.Slider.IsActive();

        /// <summary>A flaw taken / given up (page 3, tests).</summary>
        public static void SetFlaw(ForgeFlawEnum f, bool on)
        {
            if (_loading || Draft == null) return;
            if (on && _flawIdle.Contains(f)) on = false;
            if (on && !DraftFlaws.Contains(f)) DraftFlaws.Add(f);
            if (!on) DraftFlaws.Remove(f);
            if (_flawToggles.TryGetValue(f, out var t))
            {
                _loading = true;
                try { t.Set(on); } finally { _loading = false; }
            }
            Changed();
        }

        /// <summary>Statuses / flaws offered on page 3 (tests).</summary>
        public static bool StatusShown => _statusSelect != null && _statusSelect.IsActive();
        public static List<ForgeFlawEnum> FlawsShown => _flawToggles.Where(x => x.Value.IsActive()).Select(x => x.Key).ToList();

        // ------------------------------------------------------------------ page 2: settings (continued)

        private static string BoostIcon(string key)
        {
            switch (key)
            {
                case "MpPercent": return "lingli";
                case "HpPercent": return "jiankang";
                case "ExtraDelayMs": return "gongsu";
                default: return "jinenglengque";
            }
        }

        private static float GetBoost(string key) => Convert.ToSingle(typeof(ForgeBoosts).GetProperty(key).GetValue(DraftBoosts));

        /// <summary>A power option of the draft set (page 2, tests): MpPercent, HpPercent, ExtraDelayMs, CooldownMul, Desperate (0/1).</summary>
        public static void SetBoost(string key, float value)
        {
            if (_loading || Draft == null) return;
            var prop = typeof(ForgeBoosts).GetProperty(key);
            value = Math.Min(value, BoostMost(key));
            if (prop.PropertyType == typeof(bool)) prop.SetValue(DraftBoosts, value > 0.5f);
            else if (prop.PropertyType == typeof(int)) prop.SetValue(DraftBoosts, (int)Math.Round(key == "ExtraDelayMs" ? Math.Round(value / 100f) * 100f : value));
            else prop.SetValue(DraftBoosts, (float)Math.Round(value * 4f) / 4f);
            if (_rows.TryGetValue(key, out var row))
            {
                _loading = true;
                try { row.Slider.Set(GetBoost(key)); row.Value.Set(BoostText(key)); }
                finally { _loading = false; }
            }
            Changed();
        }

        private static string BoostText(string key)
        {
            var v = GetBoost(key);
            return key == "CooldownMul" ? $"x{v:0.00}" : key == "ExtraDelayMs" ? $"+{v:0} ms" : $"{v:0}%";
        }

        /// <summary>Numbers shown on page 2 for the draft (tests).</summary>
        public static List<string> ShownParams => PARAMS.Select(p => (string)p[0]).Where(k => _rows.ContainsKey(k) && _rows[k].Slider.IsActive()).ToList();
        /// <summary>The power options are shown (tests).</summary>
        public static bool BoostsShown => _rows.ContainsKey("MpPercent") && _rows["MpPercent"].Slider.IsActive();

        private static void SetType(int index)
        {
            if (_loading || Draft == null || index < 0 || index >= DraftTypes.Count) return;
            DraftType = DraftTypes[index];
            DraftPatterns = ForgeFormula.PatternsFor(Selected, DraftType);
            var wanted = ForgeFormula.CastsStages(DraftType) ? (DraftPatterns.Contains(Draft.Pattern) ? Draft.Pattern : DraftPatterns[0]) : ForgePatternEnum.Area;
            if (wanted != Draft.Pattern)
            {
                var keepScale = Draft.Scale;
                Draft = ForgeFormula.DefaultStage(Selected, wanted);
                ForgeMastery.Clamp(Draft, LevelOf);
                Draft.Scale = keepScale;
            }
            DraftName = DefaultName(Selected, Draft.Pattern, DraftType);
            LoadDraft();
            Changed();
        }

        private static void SetPattern(int index)
        {
            if (_loading || Draft == null || index < 0 || index >= DraftPatterns.Count) return;
            var old = Draft;
            Draft = ForgeFormula.DefaultStage(Selected, DraftPatterns[index]);
            ForgeMastery.Clamp(Draft, LevelOf);
            Draft.DelayMs = old.DelayMs;
            Draft.Scale = old.Scale;
            Draft.Status = old.Status;
            Draft.StatusChance = old.StatusChance;
            Draft.StatusSec = old.StatusSec;
            Draft.StatusTickMs = old.StatusTickMs;
            Draft.StatusFlat = old.StatusFlat;
            Draft.StatusAtkPercent = old.StatusAtkPercent;
            Draft.StatusStack = old.StatusStack;
            Draft.Mark = old.Mark;
            DraftName = DefaultName(Selected, Draft.Pattern, DraftType);
            LoadDraft();
            Changed();
        }

        private static float GetParam(string key) => Convert.ToSingle(typeof(ForgeStage).GetProperty(key).GetValue(Draft));

        /// <summary>A number of the draft set (page 2 slider, tests).</summary>
        public static void SetParam(string key, float value)
        {
            if (_loading || Draft == null) return;
            var prop = typeof(ForgeStage).GetProperty(key);
            if (key == "Count" && Draft.Pattern == ForgePatternEnum.Summon) value = Math.Min(value, MAX_SUMMONS);
            if (key == "Count" && Draft.Pattern == ForgePatternEnum.Trap) value = Math.Min(value, ForgeFormula.MaxCount(Draft, MAX_TRAPS));
            if (key == "Count" && Draft.Pattern != ForgePatternEnum.Trap) value = Math.Min(value, ForgeFormula.MaxCount(Draft, ForgeFormula.MAX_COUNT));
            // no further than the mastery books studied
            value = Math.Min(value, ParamMost(key));
            if (key == "Scatter") value = (float)Math.Round(Math.Min(value, Cfg.ScatterMax) / 5f) * 5f;
            if (key == "AngleDeg") value = (float)Math.Round(Math.Max(-180f, Math.Min(180f, value)) / 5f) * 5f;
            if (prop.PropertyType == typeof(int)) prop.SetValue(Draft, (int)Math.Round(value));
            else prop.SetValue(Draft, (float)Math.Round(value, 2));
            if (_rows.TryGetValue(key, out var row))
            {
                _loading = true;
                try { row.Slider.Set(GetParam(key)); row.Value.Set(ParamText(key)); }
                finally { _loading = false; }
            }
            // less damage given up: fewer allowed
            if (key == "Scatter" && ForgeFormula.CanScatter(Draft.Pattern))
            {
                var most = ForgeFormula.MaxCount(Draft, Draft.Pattern == ForgePatternEnum.Trap ? MAX_TRAPS : ForgeFormula.MAX_COUNT);
                if (Draft.Count > most) SetParam("Count", most);
            }
            // the row of the target of a homing projectile comes / goes with the homing
            if (key == "HomingDeg") LayoutForm();
            Changed();
        }

        private static string ParamText(string key)
        {
            var v = GetParam(key);
            if (key == "Scale" && Draft != null && Draft.DoesHit && ForgeFormula.CastsStages(DraftType))
            {
                // the size: area, damage and MP with it
                var dmg = (ForgeFormula.ScaleMul(Draft) - 1f) * 100f;
                var mp = ForgeFormula.ScaleMpPercent(Draft);
                return $"x{v:0.00} ({(dmg >= 0 ? "+" : "")}{dmg:0}% {GameTool.LS("doc_skillforge_dmg_short")}{(mp > 0 ? $", +{mp}% MP" : "")})";
            }
            if (ForgeFormula.TaoistLoaded && Draft != null && ForgeFormula.CastsStages(DraftType) && (key == "Count" || key == "Hits" || (key == "IntervalMs" && Draft.Pattern == ForgePatternEnum.Field)))
                return $"{(key.EndsWith("Ms") ? $"{v:0} ms" : v.ToString("0.#"))} {LocalTextHelper.LSF("doc_skillforge_taoist_mul", ForgeFormula.ExtraHitMul)}";
            return key == "Scale" ? $"x{v:0.00}" : key.EndsWith("Ms") ? $"{v:0} ms" : key == "SpreadDeg" ? $"{v:0}°" : key == "AngleDeg" ? $"{v:+0;-0;0}°" : key == "HomingDeg" ? $"{v:0}°/s" : key == "Scatter" ? (v <= 0 ? "0%" : $"-{v:0}% {GameTool.LS("doc_skillforge_dmg_short")}, x{ForgeFormula.ScatterPrice(Draft):0.0#}") :
                key == "FuseMs" && v > 0 ? $"{v / 1000f:0.0} s (+{Cfg.FuseDamagePerSec * v / 10f:0}% {GameTool.LS("doc_skillforge_dmg_short")})" : key.EndsWith("Percent") ? $"{v:0}%" : v.ToString("0.#");
        }

        /// <summary>Kind / pattern of the draft as the player sets them on page 2 (tests).</summary>
        public static void SetDraft(int type, ForgePatternEnum pattern)
        {
            if (Window == null || Selected == null) return;
            if (Draft == null) StartDraft();
            var t = DraftTypes.IndexOf(type);
            if (t >= 0) _typeSelect.SelectIndex(t, false);
            var i = DraftPatterns.IndexOf(pattern);
            if (i >= 0 && ForgeFormula.CastsStages(DraftType)) _patternSelect.SelectIndex(i, false);
        }

        /// <summary>The draft changed: the cast plays again, texts refreshed.</summary>
        private static void Changed()
        {
            Simulate();
            RefreshTexts();
        }

        private static void Simulate()
        {
            if (Preview == null || Draft == null || Tab == 1) return;
            // as it plays with its flaws (ShortReach)
            Preview.Simulate(ForgeFormula.PlayedStages(new List<ForgeStage> { Draft }, DraftFlaws), PlayerBudget(DraftType, ExpectedLevel(), false, DraftBoosts), DraftBoosts.ExtraDelayMs);
        }

        /// <summary>Attack of the player in a battle (attack of the world unit x BattleAttackScale).</summary>
        public static long PlayerAttack() => (long)Math.Round((g.world.playerUnit?.GetDynProperty(UnitDynPropertyEnum.Attack)?.value ?? 0) * Cfg.BattleAttackScale);

        public static long PlayerBudget(int type, int level, bool fused, ForgeBoosts boosts = null, int grade = 0) => ForgeFormula.Budget(grade > 0 ? grade : Math.Max(MIN_GRADE, Math.Min(MAX_GRADE, g.world.playerUnit?.GetGradeLvl() ?? 1)), type, level, fused, boosts);

        /// <summary>Damage before the defense of the target: power x attack of the player.</summary>
        public static double BareDamage(long power) => power * (double)PlayerAttack() / 10000.0;

        /// <summary>Quality score of the draft: the player's, + its flaws, + the insight it leaves unused.</summary>
        public static float DraftQualityScore()
        {
            var w = g.world.playerUnit;
            if (Draft == null) return QualityScore(w);
            return QualityScore(w) + DraftFlawQuality() + ForgeFormula.LeftoverQuality(DraftPoints(), ForgeFormula.PointsLimit(Talent(w)));
        }

        /// <summary>Most likely quality of the draft.</summary>
        public static int ExpectedLevel()
        {
            var odds = ForgeFormula.QualityOdds(DraftQualityScore());
            return Array.IndexOf(odds, odds.Max()) + 1;
        }

        // ------------------------------------------------------------------ page 3: show

        private static int _shownRuns = -1;

        private static void BuildPage4(UICustom1 ui)
        {
            var brown = new Color(0.35f, 0.24f, 0.13f);
            // column A: the preview (placed by ShowTab), the name and the description under it
            var nameY = _top + PANEL_TOP - PREVIEW_SIZE - 32f;
            var nameLabel = P4(ui.AddText(_left + COL_A + 45f, nameY, ""));
            nameLabel.Align(TextAnchor.MiddleRight).Format(brown, 14);
            nameLabel.Item.Size(90f, 30f);
            nameLabel.Set($"{Icon("shengwang")} {GameTool.LS("doc_skillforge_name_label")}");
            _nameInput = P4(ui.AddInput(_left + COL_A + 245f, nameY, "").Size(290f, 30f));
            _nameInput.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => { if (!_loading) { DraftName = v?.ToString(); RefreshTexts(); } }) });
            var descLabel = P4(ui.AddText(_left + COL_A + 45f, nameY - 38f, ""));
            descLabel.Align(TextAnchor.MiddleRight).Format(brown, 14);
            descLabel.Item.Size(90f, 30f);
            descLabel.Set($"{Icon("citiaoqianzhui_2")} {GameTool.LS("doc_skillforge_desc_label")}");
            // several lines: the description is long text, down to the buttons
            _descInput = P4(ui.AddInput(_left + COL_A + 245f, nameY - 38f - 50f, "").Size(290f, 116f));
            _descInput.Item.lineType = InputField.LineType.MultiLineNewline;
            _descInput.Item.characterLimit = 300;
            _descInput.Item.textComponent.alignment = TextAnchor.UpperLeft;
            _descInput.Item.textComponent.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (_descInput.Item.placeholder is Text ph) ph.alignment = TextAnchor.UpperLeft;
            _descInput.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => { if (!_loading) DraftDesc = v?.ToString(); }) });

            // column B: what the martial art is (name, kind, realm, quality, insight, Dao Essence)
            foreach (var x in AddPanelCard(ui, _left + COL_B, _top + PANEL_TOP, COL_B_W).Concat(AddPanelCard(ui, _left + COL_C, _top + PANEL_TOP, _right - _left - COL_C))) P4(x);
            P4(AddPanelTitle(ui, _left + COL_B, _top + PANEL_TOP, COL_B_W, "huafu", "doc_skillforge_panel_overview"));
            _showText = P4(AddPanelText(ui, _left + COL_B, _top + PANEL_TOP - 24f, COL_B_W, PANEL_H));
            Help(ui, TAB_SHOW, "overview", _left + COL_B + COL_B_W - 20f, _top + PANEL_TOP);
            Help(ui, TAB_SHOW, "combat", _right - 20f, _top + PANEL_TOP);
            // column C: how it fights (damage, cooldown, MP, status, flaws, the cast of the preview)
            var widthC = _right - _left - COL_C - 8f;
            P4(AddPanelTitle(ui, _left + COL_C, _top + PANEL_TOP, widthC, "shanghaiweili", "doc_skillforge_panel_combat"));
            _combatText = P4(AddPanelText(ui, _left + COL_C, _top + PANEL_TOP - 24f, widthC, PANEL_H));
            _showText.SetWork(new UIItemWork { UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => { if (Tab == TAB_SHOW && Preview != null && Preview.SimRuns != _shownRuns) RefreshTexts(); }) });

            // band under B-C: the icon of the book = its base martial art (framed), then the notice (why it cannot be made)
            foreach (var x in AddIconFrame(ui, _left + COL_B, _top + BAND_Y, ICONS)) { P4(x); _iconFrame.Add(x); }
            _iconGlow = P4(UIGlowHelper.Add(ui));
            _iconText = P4(ui.AddText(_left + COL_B + 300f, _top + BAND_Y, ""));
            _iconText.Align(TextAnchor.MiddleLeft).Format(brown, 14);
            _iconText.Item.Size(600f, 26f);
            Help(ui, TAB_SHOW, "icon", _left + COL_B + 70f + ICONS * 62f + 48f, _top + BAND_Y);
            var iconsY = _top + BAND_Y - 42f;
            _iconPrev = P4(ui.AddButton(_left + COL_B + 20f, iconsY, () => ShowIcons(_iconPage - 1), "<").Size(32f, 52f).Align(TextAnchor.MiddleCenter));
            for (var i = 0; i < ICONS; i++)
            {
                var index = i;
                var x = _left + COL_B + 70f + i * 62f;
                _iconButtons.Add(P4(ui.AddButton(x, iconsY, () => ClickIcon(index), "").Size(56f, 56f)));
                var img = P4(ui.AddImage(x, iconsY, null).Size(46f, 46f));
                img.Item.raycastTarget = false;
                _iconImages.Add(img);
            }
            _iconNext = P4(ui.AddButton(_left + COL_B + 70f + ICONS * 62f - 12f, iconsY, () => ShowIcons(_iconPage + 1), ">").Size(32f, 52f).Align(TextAnchor.MiddleCenter));
            // the notice: inside the frame, under the icons
            _noticeText = P4(AddPanelText(ui, _left + COL_B + 5f, iconsY - 34f, 70f + ICONS * 62f + 10f, 64f, 14));
            _noticeY = _noticeText.Item.rectTransform.anchoredPosition.y;

            P4(ui.AddButton(_left + 110f, _bottom + 40f, () => ShowTab(TAB_TRADE), GameTool.LS("doc_skillforge_back_trade")).Size(200f, 38f).Align(TextAnchor.MiddleCenter));
            // a draft of the martial art (loaded back from page 1)
            P4(ui.AddButton(_left + 330f, _bottom + 40f, () => ClickSaveDraft(), GameTool.LS("doc_skillforge_draft_save")).Size(200f, 38f).Align(TextAnchor.MiddleCenter));
            _createButton = P4(ui.AddButton(_right - 120f, _bottom + 40f, () => ClickCreate(), GameTool.LS("doc_skillforge_create")).Size(220f, 40f).Align(TextAnchor.MiddleCenter));
            _createButton.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => Draft != null && DraftError() == null) });
        }

        private static void RefreshTexts()
        {
            if (Draft == null || Window == null) return;
            var w = g.world.playerUnit;
            var stages = new List<ForgeStage> { Draft };
            var cost = ForgeFormula.Cost(DraftType, stages, DraftFlaws, DraftTrigger, DraftTriggerValue);
            var essence = Instance?.GetEssence(w) ?? 0;
            var points = DraftPoints();
            var limit = ForgeFormula.PointsLimit(Talent(w));
            var pointsLine = Line("wuxing", GameTool.LS("doc_skillforge_points"), $"{Paint(points <= limit ? GOOD : BAD, points.ToString("0.#"))} / {limit:0.#}");
            var odds = ForgeFormula.QualityOdds(DraftQualityScore());
            var oddsText = string.Join("  ", odds.Select((p, i) => p >= 0.005 ? $"{i + 1}:{Paint(i >= 4 ? GOLD : LABEL, $"{p * 100:0}%")}" : null).Where(x => x != null));
            var level = ExpectedLevel();
            var realm0 = Math.Max(MIN_GRADE, Math.Min(MAX_GRADE, w.GetGradeLvl()));
            var attack = ForgeFormula.IsAttack(DraftType);
            var hits = ForgeFormula.CastsStages(DraftType) && Draft.DoesHit;
            var budget = PlayerBudget(DraftType, level, false, attack ? DraftBoosts : null);
            var perHit = ForgeFormula.PerHit(budget, stages, Draft);
            var error = DraftError();
            var costLine = Line("daodian", GameTool.LS("doc_skillforge_cost"), $"{Paint(error != null && essence < cost ? BAD : GOOD, cost.ToString("0.0"))} / {essence:0.0}");
            var damageLine = Draft.Pattern == ForgePatternEnum.Summon && ForgeFormula.CastsStages(DraftType)
                ? Line("zhaohuanwu", GameTool.LS("doc_skillforge_summon_line"), LocalTextHelper.LSF("doc_skillforge_summon_value", SummonCatalogHelper.NameOf(Draft.SummonId), Math.Max(1, Draft.Count), Draft.LifeMs / 1000f)
                    + " · " + (ForgeFormula.SummonStays(Draft) ? LocalTextHelper.LSF("doc_skillforge_summon_stay_line", Draft.Radius) : GameTool.LS("doc_skillforge_summon_moves")))
                : Draft.Pattern == ForgePatternEnum.Clone && ForgeFormula.CastsStages(DraftType)
                ? Line("zhaohuanwu", GameTool.LS("doc_special_clone_line"), LocalTextHelper.LSF("doc_special_clone_value", ForgeFormula.SpecialCfg("Clone")?.Value ?? 0f, ForgeFormula.SpecialSec(Draft))
                    + " · " + GameTool.LS(Draft.SummonStay ? "doc_special_clone_stays" : "doc_special_clone_moves"))
                : Draft.Pattern == ForgePatternEnum.Stance && ForgeFormula.CastsStages(DraftType)
                ? Line("hudun", GameTool.LS("doc_skillforge_stance_line"), LocalTextHelper.LSF("doc_skillforge_stance_value", Draft.HealPercent, Draft.AttackPercent, Draft.DefensePercent, Draft.LifeMs / 1000f)
                    + (Draft.ResistPercent > 0 ? LocalTextHelper.LSF("doc_skillforge_stance_resist", Draft.ResistPercent) : "")
                    + $" · {GameTool.LS("doc_skillforge_stance_recast")}: {GameTool.LS(ForgeFormula.StanceStacks(Draft) ? "doc_skillforge_stance_stack" : "doc_skillforge_stance_renew")}")
                : hits
                ? Line("shanghaiweili", GameTool.LS("doc_skillforge_hit_power"), LocalTextHelper.LSF("doc_skillforge_hit_power_value", perHit, Draft.ExpectedHits, budget))
                : Line("huxin", GameTool.LS("doc_skillforge_effect_kind"), GameTool.LS("doc_skillforge_step_note"));
            var triggerLine = DraftType == ForgeFormula.ABILITY
                ? Line("zhandouxiaoguo", GameTool.LS("doc_skillforge_trigger"), LocalTextHelper.LSF("doc_skillforge_trigger_value", TriggerName(DraftTrigger), DraftTriggerChance, DraftTriggerCooldown))
                : "";
            var boostLine = attack && hits ? Line("shanghaiweili", GameTool.LS("doc_skillforge_boost_power"), $"x{ForgeFormula.BoostMul(DraftBoosts):0.00}") : "";
            var priceLine = hits ? PriceLine() : "";
            var statusLine = hits && Draft.Status != ForgeStatusEnum.None
                ? Line(ForgeUIHelper.StatusIcon(Draft.Status), GameTool.LS("doc_skillforge_status"), LocalTextHelper.LSF("doc_skillforge_status_value", ForgeUIHelper.StatusText(Draft), Draft.StatusChance, ForgeFormula.StatusSec(Draft), $"{(1f - ForgeFormula.StageMul(Draft)) * 100f:0}")
                    + (ForgeFormula.IsDot(Draft.Status) ? "; " + LocalTextHelper.LSF("doc_skillforge_dot_line", (long)Math.Max(1, Math.Round(ForgeFormula.DotTickDamage(Draft, ForgeFormula.PerHit(budget, new List<ForgeStage> { Draft }, Draft), realm0) * ForgeFormula.StackShare(Draft))), ForgeFormula.DotTickMs(Draft) / 1000f) : "")
                    + (ForgeFormula.Stacks(Draft) ? "; " + LocalTextHelper.LSF("doc_skillforge_status_stack_value", ForgeFormula.StackMax(Draft), $"{ForgeFormula.StackShare(Draft) * 100f:0}") : ""))
                : "";
            var left = Math.Max(0f, limit - points);
            var leftLine = Line("huafu", GameTool.LS("doc_skillforge_leftover"), LocalTextHelper.LSF("doc_skillforge_leftover_value", left.ToString("0.#"), ForgeFormula.LeftoverQuality(points, limit).ToString("0.#"), DraftFlawQuality().ToString("0.#")));
            var flawLine = DraftFlaws.Count > 0 ? Line("huixin", GameTool.LS("doc_skillforge_flaws"), string.Join(", ", DraftFlaws.Select(ForgeUIHelper.FlawText))) : "";
            // the insight used is at the top of the window
            _settingsText?.Set(string.Join("\n", new[] { costLine, damageLine, SpecialLine(), triggerLine, error != null ? Paint(BAD, error) : "" }.Where(x => !string.IsNullOrEmpty(x))));
            _tradeText?.Set(string.Join("\n", new[] { costLine, statusLine, boostLine, priceLine, flawLine, leftLine, error != null ? Paint(BAD, error) : "" }.Where(x => !string.IsNullOrEmpty(x))));
            foreach (var m in new[] { _settingsMeter, _tradeMeter })
                m?.Set(points, limit, $"{Icon("wuxing")} {GameTool.LS("doc_skillforge_points_short")} {points:0.#} / {limit:0.#}");
            ForgeLook.Fit(_settingsText, 14);
            ForgeLook.Fit(_tradeText, 13);
            RefreshPointTags();
            _essenceText?.Set(EssenceLine());
            if (Preview != null) _shownRuns = Preview.SimRuns;
            // column B: what it is
            var realm = Math.Max(MIN_GRADE, Math.Min(MAX_GRADE, w.GetGradeLvl()));
            var overview = new List<string>
            {
                $"{Icon(TypeIcon(DraftType))} <size=125%><b>{Paint(TITLE, DraftName)}</b></size>",
                $"{Paint(LABEL, TypeName(DraftType))}{(attack ? $" · {PatternName(Draft.Pattern)}" : "")} · {Icon(ElementIcon(Selected))}{Selected?.Name}",
                "",
                Line("jingli", GameTool.LS("doc_skillforge_realm"), realm),
                Line("wuxing", GameTool.LS("doc_skillforge_insight_luck"), $"{Talent(w):0} / {Icon("xingyun")}{Luck(w):0}"),
                Line("huafu", GameTool.LS("doc_skillforge_quality_odds"), $"{GameTool.LS("doc_skillforge_likely_quality")} {level}"),
                $"   {oddsText}",
                "",
                pointsLine,
                leftLine,
                costLine,
            };
            if (!string.IsNullOrEmpty(triggerLine)) overview.Add(triggerLine);
            // column C: how it fights
            var combat = new List<string>();
            if (ForgeFormula.CastsStages(DraftType) && hits)
            {
                combat.Add(Line("gongji", GameTool.LS("doc_skillforge_attack"), PlayerAttack()));
                combat.Add(Line("shanghaiweili", GameTool.LS("doc_skillforge_breakdown"), DamageBreakdown(level, attack)));
                combat.Add(damageLine);
                combat.Add(EstimateLine(perHit, budget));
                if (Preview != null && Preview.SimRuns > 0)
                    combat.Add(Line("zhijieshanghai", GameTool.LS("doc_skillforge_on_target"), LocalTextHelper.LSF("doc_skillforge_on_target_value", Preview.LastRunHits, Draft.ExpectedHits, Preview.LastRunDamage)));
                var cap = ForgeFormula.HitCap(DraftType, level, false, attack ? DraftBoosts : null, 0);
                if (cap > 0f) combat.Add($"   {Paint(LABEL, LocalTextHelper.LSF("doc_skillforge_hit_cap", $"{cap * 100f:0}"))}");
                combat.Add(Line("fanwei", GameTool.LS("doc_skillforge_area"), AreaText(Draft)));
                combat.Add(Line("jinenglengque", GameTool.LS("doc_skillforge_cooldown"), $"{ForgeFormula.Cooldown(DraftType, stages, DraftBoosts):0.#} s"));
                if (!string.IsNullOrEmpty(priceLine)) combat.Add(priceLine);
                var mpNow = MpNow();
                if (mpNow > 0) combat.Add($"   {Paint(LABEL, LocalTextHelper.LSF("doc_skillforge_mp_now", mpNow))}");
            }
            else combat.Add(damageLine);
            if (!string.IsNullOrEmpty(statusLine)) combat.Add(statusLine);
            if (!string.IsNullOrEmpty(flawLine))
            {
                combat.Add(flawLine);
                foreach (var f in DraftFlaws) combat.Add($"   · {Paint(LABEL, FlawDetail(f))}");
            }
            _showText?.Set(string.Join("\n", overview));
            _combatText?.Set(string.Join("\n", combat));
            ForgeLook.Fit(_showText, 13);
            ForgeLook.Fit(_combatText, 13);
            // the notice band: why it cannot be made, else what happens
            _noticeText?.Set(error != null ? Paint(BAD, $"{Icon("huixin")} {error}") : Paint(GOOD, GameTool.LS("doc_skillforge_ready")));
        }

        /// <summary>How the damage of a cast is made: attack x kind x quality x options (x fusion) = the cast.</summary>
        /// <summary>
        /// The estimate on a target of the player's realm: the hit value x the share a target loses (measured in the
        /// player's battles, else the default), before the mods that add to every hit (Taoist).
        /// </summary>
        public static string EstimateLine(long perHit, long budget)
        {
            var n = 0;
            var ratio = (Instance != null ? Instance.LandedRatio(0, out n) : ForgeFormula.Cfg.DefaultLandedRatio) * PlayerAttack() / 10000.0;
            var from = n > 0 ? LocalTextHelper.LSF("doc_skillforge_estimate_measured", n) : GameTool.LS("doc_skillforge_estimate_default");
            return Line("zhijieshanghai", GameTool.LS("doc_skillforge_estimate"),
                LocalTextHelper.LSF("doc_skillforge_estimate_value", Math.Max(1, (long)Math.Round(perHit * ratio)), Math.Max(1, (long)Math.Round(budget * ratio)), from));
        }

        /// <summary>The estimate of a hit of the draft (tests).</summary>
        public static long EstimateOfHit(long perHit) => Math.Max(1, (long)Math.Round(BareDamage(perHit) * (Instance?.LandedRatio(0, out _) ?? ForgeFormula.Cfg.DefaultLandedRatio)));

        private static string DamageBreakdown(int level, bool attack)
        {
            var c = Cfg;
            var quality = 1 + c.DamagePerLevel * (Math.Max(1, level) - 1);
            var boost = attack ? ForgeFormula.BoostMul(DraftBoosts) : 1f;
            var budget = PlayerBudget(DraftType, level, false, attack ? DraftBoosts : null);
            return $"{ForgeFormula.RealmPower(g.world.playerUnit?.GetGradeLvl() ?? 1):0} x{ForgeFormula.TypeDamage(DraftType):0.##} x{quality:0.##}{(boost != 1f ? $" x{boost:0.##}" : "")} = {budget}" +
                (Math.Abs(ForgeFormula.StageMul(Draft) - 1f) > 0.005f ? $" ({GameTool.LS("doc_skillforge_stage_mul")} x{ForgeFormula.StageMul(Draft):0.##})" : "");
        }

        /// <summary>Where a stage hits: radius of its area (x its size) / reach of its projectiles.</summary>
        public static string AreaText(ForgeStage s)
        {
            if (s == null) return "-";
            if (s.Pattern == ForgePatternEnum.Projectile) return LocalTextHelper.LSF("doc_skillforge_area_projectile", s.Range.ToString("0.#"), ForgeSim.HitRadiusOf(s).ToString("0.#"));
            return LocalTextHelper.LSF("doc_skillforge_area_radius", s.AreaRadius.ToString("0.#"), s.Scale.ToString("0.##"));
        }

        /// <summary>MP a cast takes now from the player (the % of max MP of the options, statuses and size).</summary>
        private static int MpNow()
        {
            var maxMp = g.world.playerUnit?.GetDynProperty(UnitDynPropertyEnum.MpMax)?.value ?? 0;
            var pct = ForgeFormula.TotalMpPercent(DraftBoosts, new[] { Draft }, 0, DraftFlaws);
            return (int)(maxMp * pct / 100L);
        }

        /// <summary>What a flaw does (its text with its value).</summary>
        public static string FlawDetail(ForgeFlawEnum f) => LocalTextHelper.LSF($"doc_skillforge_flawd_{f.ToString().ToLowerInvariant()}", ForgeFormula.FlawValue(f).ToString("0.#"), (ForgeFormula.FlawCfg(f)?.Sec ?? 0f).ToString("0.#"));

        /// <summary>"+6" (needs insight, red) / "-6" (gives it back, green); empty when about 0.</summary>
        public static string PointsTag(float delta) =>
            Math.Abs(delta) < 0.05f ? "" : Paint(delta > 0 ? BAD : GOOD, delta > 0 ? $"+{delta:0.#}" : $"-{-delta:0.#}");

        /// <summary>Insight points a number of the stage needs (page 2).</summary>
        private static float ParamPoints(string key)
        {
            var c = Cfg;
            if (Draft == null || !ForgeFormula.CastsStages(DraftType)) return 0f;
            switch (key)
            {
                case "Count":
                    if (Draft.Pattern == ForgePatternEnum.Summon) return c.PointsPerSummon * ForgeFormula.SummonWeight(new[] { Draft });
                    return ForgeFormula.CanScatter(Draft.Pattern) ? ForgeFormula.ExtraPoints(Draft) : 0f;
                case "LifeMs" when Draft.Pattern == ForgePatternEnum.Stance:
                    return StancePoints(false, Draft.LifeMs) - StancePoints(false, 0);
                case "IntervalMs":
                case "LifeMs":
                    // the hits of a field: its duration / its interval
                    return Draft.Pattern == ForgePatternEnum.Field && key == "IntervalMs" ? c.PointsPerExtra * Math.Max(0, Draft.FieldTicks - 1) : 0f;
                case "Hits":
                    return Draft.Pattern == ForgePatternEnum.Strike || Draft.Pattern == ForgePatternEnum.Area ? c.PointsPerExtra * Math.Max(0, Draft.Hits - 1) : 0f;
                case "Scale": return ForgeFormula.ScalePoints(Draft);
                case "HomingDeg": return ForgeFormula.HomingPoints(Draft);
                case "FuseMs": return ForgeFormula.FusePoints(Draft);
                case "Pierce": return ForgeFormula.PiercePoints(Draft);
                case "HealPercent": return Draft.Pattern == ForgePatternEnum.Stance ? c.PointsPerStance10 * Draft.HealPercent / 10f : 0f;
                case "AttackPercent": return Draft.Pattern == ForgePatternEnum.Stance ? c.PointsPerStance10 * Draft.AttackPercent / 10f : 0f;
                case "DefensePercent": return Draft.Pattern == ForgePatternEnum.Stance ? c.PointsPerStance10 * Draft.DefensePercent / 10f : 0f;
                case "ResistPercent": return Draft.Pattern == ForgePatternEnum.Stance ? c.PointsPerStance10 * Draft.ResistPercent * c.StanceResistWeight / 10f : 0f;
                default: return 0f;
            }
        }

        /// <summary>Creation points of the draft's stance with this option and duration (page 2: what each adds).</summary>
        private static float StancePoints(bool stack, int lifeMs)
        {
            var s = Draft.Clone();
            s.StanceStack = stack;
            s.LifeMs = lifeMs;
            return Cfg.PointsPerStance10 * ForgeFormula.StancePointsPercent(s) / 10f;
        }

        /// <summary>Insight points a power option needs (the draft with it - without it).</summary>
        private static float BoostPoints(string key)
        {
            if (Draft == null || !ForgeFormula.IsAttack(DraftType)) return 0f;
            var without = DraftBoosts.Clone();
            var prop = typeof(ForgeBoosts).GetProperty(key);
            prop.SetValue(without, prop.PropertyType == typeof(bool) ? (object)false : prop.PropertyType == typeof(float) ? (object)(key == "CooldownMul" ? 1f : 0f) : 0);
            return ForgeFormula.Points(DraftType, new[] { Draft }, DraftBoosts) - ForgeFormula.Points(DraftType, new[] { Draft }, without);
        }

        /// <summary>Every row shows the insight its value needs (+) or gives back (-).</summary>
        private static void RefreshPointTags()
        {
            if (Draft == null || Window == null) return;
            foreach (var p in PARAMS)
            {
                var key = (string)p[0];
                if (_rows.TryGetValue(key, out var r)) r.Value.Set($"{ParamText(key)}{MostMark(GetParam(key), ParamMost(key), (float)p[3])}  {PointsTag(ParamPoints(key))}");
            }
            foreach (var b in BOOSTS)
            {
                var key = (string)b[0];
                if (_rows.TryGetValue(key, out var r)) r.Value.Set($"{BoostText(key)}{MostMark(GetBoost(key), BoostMost(key), (float)b[3])}  {PointsTag(BoostPoints(key))}");
            }
            _recastPoints?.Set(PointsTag(ForgeFormula.StanceStacks(Draft) ? StancePoints(true, Draft.LifeMs) - StancePoints(false, Draft.LifeMs) : 0f));
            foreach (var s in _shapes) s.Points.Set(PointsTag(ShapePoints(s.Key)));
            _desperatePoints?.Set(PointsTag(BoostPoints("Desperate")));
            _statusPoints?.Set(PointsTag(ForgeFormula.StatusPoints(Draft) / ForgeFormula.StackPointsMul(Draft)));
            _stackPoints?.Set(PointsTag(StackPoints()));
            foreach (var f in _flawLabels)
            {
                // what it gives back to this draft; one that does nothing to it is greyed out and cannot be taken (one
                // taken before - a draft loaded, the art changed since - is given up: it gave nothing back)
                var idle = Draft != null && ForgeFormula.FlawRelevance(f.Key, DraftType, new[] { Draft }, DraftTrigger, DraftTriggerValue) < 0.05f;
                if (idle) _flawIdle.Add(f.Key); else _flawIdle.Remove(f.Key);
                if (idle && DraftFlaws.Remove(f.Key) && _flawToggles.TryGetValue(f.Key, out var t))
                {
                    var was = _loading;
                    _loading = true;
                    try { t.Set(false); } finally { _loading = was; }
                }
                f.Value.Set(idle ? Paint(IDLE, $"{ForgeUIHelper.FlawText(f.Key)} {GameTool.LS("doc_skillforge_flaw_idle")}") : ForgeUIHelper.FlawText(f.Key));
                if (_flawPoints.TryGetValue(f.Key, out var pt)) pt.Set(idle ? "" : PointsTag(-FlawGivesBack(f.Key)));
                if (_flawToggles.TryGetValue(f.Key, out var tg))
                {
                    tg.SetEnable(!idle);
                    if (idle && tg.Item.isOn)
                    {
                        var was = _loading;
                        _loading = true;
                        try { tg.Set(false); } finally { _loading = was; }
                    }
                    // the box dimmed; its tick shown only when taken (a disabled toggle keeps the alpha of its last fade)
                    if (tg.Item.targetGraphic != null) tg.Item.targetGraphic.color = idle ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
                    if (tg.Item.graphic != null) tg.Item.graphic.canvasRenderer.SetAlpha(DraftFlaws.Contains(f.Key) ? 1f : 0f);
                }
            }
            if (DraftType == ForgeFormula.ABILITY)
            {
                _chanceRow.Value.Set($"{DraftTriggerChance}%  {PointsTag(Cfg.PointsPerTriggerChance10 * DraftTriggerChance / 10f)}");
                _cdRow.Value.Set($"{DraftTriggerCooldown:0} s{(CooldownLeast > 1f && DraftTriggerCooldown <= CooldownLeast ? $" {GameTool.LS("doc_mastery_min")}" : "")}  {PointsTag(Cfg.PointsPerFastTrigger * Math.Max(0f, 10f - DraftTriggerCooldown))}");
            }
        }

        /// <summary>The value text of a row of page 2-3 (tests).</summary>
        public static string RowText(string key) => _rows.TryGetValue(key, out var r) ? r.Value.Get()?.ToString() : null;
        /// <summary>The name of a flaw and the insight it gives back (tests).</summary>
        public static string FlawLabel(ForgeFlawEnum f) => _flawLabels.TryGetValue(f, out var t) ? $"{t.Get()} {(_flawPoints.TryGetValue(f, out var p) ? p.Get() : "")}" : null;
        /// <summary>A flaw that does nothing to the draft: greyed out, it cannot be taken (tests).</summary>
        /// <summary>The box of a flaw is ticked (tests).</summary>
        public static bool FlawTicked(ForgeFlawEnum f) => _flawToggles.TryGetValue(f, out var t) && t.Item.isOn;
        public static bool FlawDisabled(ForgeFlawEnum f) => _flawIdle.Contains(f) && _flawToggles.TryGetValue(f, out var t) && !t.IsEnable();

        /// <summary>Creation points of the draft (tests).</summary>
        public static float DraftPoints() => Draft == null ? 0f : ForgeFormula.Points(DraftType, new[] { Draft }, ForgeFormula.IsAttack(DraftType) ? DraftBoosts : null, DraftFlaws, DraftTriggerChance, DraftTriggerCooldown, DraftTrigger, DraftTriggerValue);

        /// <summary>Quality score the flaws of the draft add (each by how much it hurts the draft).</summary>
        private static float DraftFlawQuality() => Draft == null ? 0f : ForgeFormula.FlawQuality(DraftFlaws, DraftType, new[] { Draft }, DraftTrigger, DraftTriggerValue);

        /// <summary>Insight a flaw gives back to the draft now (with it taken or not: what it changes).</summary>
        public static float FlawGivesBack(ForgeFlawEnum f)
        {
            if (Draft == null) return 0f;
            var with = DraftFlaws.Where(x => x != f).Concat(new[] { f }).ToList();
            var without = DraftFlaws.Where(x => x != f).ToList();
            var stages = new[] { Draft };
            return ForgeFormula.FlawPoints(with, DraftType, stages, DraftTrigger, DraftTriggerValue) - ForgeFormula.FlawPoints(without, DraftType, stages, DraftTrigger, DraftTriggerValue);
        }

        /// <summary>Why the draft cannot be created now (null: it can).</summary>
        public static string DraftError() => Draft == null || Instance == null ? null
            : Instance.CannotForge(g.world.playerUnit, DraftType, new List<ForgeStage> { Draft }, true, ForgeFormula.IsAttack(DraftType) ? DraftBoosts : null, DraftFlaws, DraftTriggerChance, DraftTriggerCooldown, DraftTrigger, DraftTriggerValue);

        /// <summary>Price of a cast of the draft (power options, statuses): MP, HP, desperation; empty: none.</summary>
        private static string PriceLine()
        {
            var b = DraftBoosts;
            var parts = new List<string>();
            var mp = ForgeFormula.CastsStages(DraftType) ? ForgeFormula.TotalMpPercent(b, new[] { Draft }, 0, DraftFlaws) : b.MpPercent;
            // an attack: the game still takes the MP of its base martial art; the options add a share of the max MP
            if (ForgeFormula.IsAttack(DraftType)) parts.Add($"{Icon("lingli")}{GameTool.LS("doc_skillforge_price_base_mp")}");
            if (mp > 0) parts.Add($"+{mp}% {GameTool.LS("doc_skillforge_price_max_mp")}");
            if (b.HpPercent > 0) parts.Add($"{Icon("jiankang")}{b.HpPercent}% HP");
            if (b.Desperate) parts.Add($"{Icon("huixin")}{GameTool.LS("doc_skillforge_b_desperate_short")}");
            return parts.Count == 0 ? "" : Line("diejiacengshu", GameTool.LS("doc_skillforge_price"), string.Join("  ", parts));
        }

        /// <summary>The bases of the kind at the player's realm (page 3): the chosen one kept when it is still one of them.</summary>
        private static void LoadIcons()
        {
            var grade = Math.Max(MIN_GRADE, Math.Min(MAX_GRADE, g.world.playerUnit.GetGradeLvl()));
            // only the bases that suit the effect (an attack: of its basis; else by their pictures), all when none does
            IconBases = SuitedBases(SkillHelper.GetMartialBaseIds((MartialType)DraftType, grade), DraftType, new[] { Selected });
            if (!IconBases.Contains(DraftBaseId)) DraftBaseId = 0;
            ShowIcons(DraftBaseId > 0 ? IconBases.IndexOf(DraftBaseId) / ICONS : 0);
        }


        /// <summary>Page <paramref name="page"/> of the icons; the chosen one framed in gold.</summary>
        private static void ShowIcons(int page)
        {
            var pages = Math.Max(1, (IconBases.Count + ICONS - 1) / ICONS);
            _iconPage = Math.Max(0, Math.Min(pages - 1, page));
            // a heart art has no skill icon in the game (it is shown as its book): nothing to choose
            var heart = DraftType == ForgeFormula.ABILITY;
            var glowAt = -1;
            // the arrows only with more than one page; no frame for a heart art (nothing to choose)
            _iconPrev?.Active(Tab == TAB_SHOW && !heart && pages > 1);
            _iconNext?.Active(Tab == TAB_SHOW && !heart && pages > 1);
            foreach (var f in _iconFrame) f.Active(Tab == TAB_SHOW && !heart);
            // no icon row (heart art): the notice moves up under the label (the element of the effect)
            if (_noticeText != null)
            {
                var rt = _noticeText.Item.rectTransform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, _noticeY + (heart ? NOTICE_UP : 0f));
            }
            var level = ExpectedLevel();
            for (var i = 0; i < ICONS; i++)
            {
                var k = _iconPage * ICONS + i;
                var show = k < IconBases.Count && Tab == TAB_SHOW && !heart;
                _iconButtons[i].Active(show);
                _iconImages[i].Active(show);
                if (!show) continue;
                var sprite = SkillIcon(IconBases[k], DraftType, level);
                _iconImages[i].Item.sprite = sprite;
                _iconButtons[i].Item.image.color = Color.white;
                if (IconBases[k] == DraftBaseId) glowAt = i;
            }
            // the chosen icon glows (when it is on this page); the label: the page, how many suit
            UIGlowHelper.Place(_iconGlow, glowAt >= 0 ? _iconButtons[glowAt] : null, glowAt >= 0 && Tab == TAB_SHOW && !heart);
            if (heart) { _iconText?.Set(Line("jineng", GameTool.LS("doc_skillforge_icon_heart_label"), HeartElementText())); return; }
            _iconText?.Set(Line("jineng", GameTool.LS("doc_skillforge_icon"), IconPickText(DraftBaseId > 0, _iconPage, pages, IconBases.Count)));
        }

        /// <summary>The element of the heart art being made: that of its effect (HeartBases.ElementOfEffect) (tests).</summary>
        public static string HeartElement => DraftType == ForgeFormula.ABILITY ? HeartBases.ElementOfEffect(EffectCatalogHelper.Find(Draft?.EffectPath)) : null;

        /// <summary>The label of a heart art: the element of its effect, the basis it asks to be learnt and the player's (red: short).</summary>
        private static string HeartElementText()
        {
            var el = HeartElement;
            var text = LocalTextHelper.LSF("doc_skillforge_icon_heart", HeartBases.ElementName(el));
            var grade = Math.Max(MIN_GRADE, Math.Min(MAX_GRADE, g.world.playerUnit.GetGradeLvl()));
            var req = HeartBases.ElementRequirement(el, grade);
            if (req.Key == null) return text;
            var w = g.world.playerUnit;
            var ok = HeartBases.CanLearnElement(w, el, grade);
            return $"{text}  {Paint(ok ? GOOD : BAD, LocalTextHelper.LSF("doc_heart_el_needs", req.Value, HeartBases.Have(w, req.Key)))}";
        }

        private static UnityEngine.U2D.SpriteAtlas _skillAtlas;

        /// <summary>The "icon" of the config of a base martial art (null: none; a heart art has none).</summary>
        public static string IconName(int baseId, int type)
        {
            try
            {
                string name = null;
                if (type == ForgeFormula.STEP) name = g.conf.battleStepBase.GetItem(baseId)?.icon;
                else if (type != ForgeFormula.ABILITY) name = g.conf.battleSkillAttack.GetItem(baseId)?.icon;
                return string.IsNullOrEmpty(name) || name == "0" ? null : name;
            }
            catch { return null; }
        }

        /// <summary>
        /// The skill icon of a base martial art: the "icon" of its config (BattleSkillAttack, BattleStepBase) in the atlas
        /// CommonSkillIcon of the game; a heart art (no icon in its config): the icon of its book.
        /// </summary>
        public static Sprite SkillIcon(int baseId, int type, int level)
        {
            try
            {
                var name = IconName(baseId, type);
                if (!string.IsNullOrEmpty(name))
                {
                    var sp = SpriteTool.GetSprite("CommonSkillIcon", name);
                    if (sp != null) return sp;
                    if (_skillAtlas == null) _skillAtlas = g.res.Load<UnityEngine.U2D.SpriteAtlas>("SpriteAtlas/CommonSkillIcon");
                    sp = _skillAtlas?.GetSprite(name);
                    if (sp != null) return sp;
                }
                return SpriteTool.GetMartialPropIcon(baseId, (MartialType)type, level);
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"Dao Insight: icon {baseId}: {ex.Message}");
                return null;
            }
        }

        /// <summary>Distinct icons among the icons shown (tests).</summary>
        public static int DistinctIconsShown => _iconImages.Where(x => x.IsActive() && x.Item.sprite != null).Select(x => x.Item.sprite.name).Distinct().Count();

        /// <summary>Clicks icon <paramref name="index"/> of the page: the book takes that base (again: random) (tests).</summary>
        public static void ClickIcon(int index)
        {
            var k = _iconPage * ICONS + index;
            if (Window == null || k < 0 || k >= IconBases.Count) return;
            DraftBaseId = DraftBaseId == IconBases[k] ? 0 : IconBases[k];
            ShowIcons(_iconPage);
        }

        /// <summary>Icons shown with a sprite on page 3 (tests).</summary>
        public static int IconsShown => _iconImages.Count(x => x.IsActive() && x.Item.sprite != null);

        /// <summary>
        /// Name and description typed on page 4 (tests): put in the inputs as the player types them, the draft reads them
        /// from the inputs (ChangeAct of UIItemInput, ModLib 2.4.14).
        /// </summary>
        public static void SetNameDesc(string name, string desc)
        {
            if (Window == null) return;
            _nameInput.Set(name ?? "");
            _descInput.Set(desc ?? "");
        }

        /// <summary>The name input selected with its caret, as a click of the player does (tests: the keys of the game while typing).</summary>
        public static void FocusNameInput()
        {
            if (Window == null || _nameInput?.Item == null) return;
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(_nameInput.Item.gameObject);
            _nameInput.Item.ActivateInputField();
        }

        /// <summary>The name input left (tests).</summary>
        public static void BlurNameInput()
        {
            _nameInput?.Item?.DeactivateInputField();
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
        }

        /// <summary>The texts of pages 2 and 3 (tests).</summary>
        public static string SettingsText => _settingsText?.Get()?.ToString();
        public static string TradeText => _tradeText?.Get()?.ToString();
        // ------------------------------------------------------------------ layout checks (tests)

        /// <summary>The top / bottom of an item on screen (world y of its rect).</summary>
        public static Vector2 EdgesY(UIItemBase item)
        {
            var c = UIHelper.GetWorldCorners(((Component)item.Component).GetComponent<RectTransform>());
            return new Vector2(c[1].y, c[0].y);
        }

        /// <summary>Page 4: the icon (of this page) that glows; page 1: the row that glows.</summary>
        public static int IconGlowed => UIGlowHelper.FramedIndex(_iconGlow, _iconButtons);
        public static int RowGlowed => UIGlowHelper.FramedIndex(_listGlow, _listButtons);
        /// <summary>Page 4: the frame of the icon picker is shown (not for a heart art).</summary>
        public static bool IconPickerShown => _iconFrame.Count > 0 && _iconFrame[0].Item.gameObject.activeInHierarchy;
        /// <summary>Page 4: how far the notice is moved up (NOTICE_UP for a heart art: no icon row).</summary>
        public static float NoticeRaised => _noticeText == null ? 0f : _noticeText.Item.rectTransform.anchoredPosition.y - _noticeY;
        /// <summary>Page 4: the frame of the icons starts level with the top of the name box and ends level with the bottom
        /// of the description box (screen units, 1 unit of the window tolerated).</summary>
        public static bool IconBandAligned => BandAligned(_iconFrame.FirstOrDefault(), _nameInput, _descInput);

        public static bool BandAligned(UIItemImage frame, UIItemBase name, UIItemBase desc)
        {
            if (frame == null || name == null || desc == null) return false;
            var tol = 1.5f * Math.Abs(frame.Item.rectTransform.lossyScale.y);
            var f = EdgesY(frame);
            return Math.Abs(f.x - EdgesY(name).x) <= tol && Math.Abs(f.y - EdgesY(desc).y) <= tol;
        }

        /// <summary>Page 4: the label of the icons (of a heart art: the element of its effect) (tests).</summary>
        public static string IconLabel => _iconText?.Get()?.ToString();
        public static string ShowText => string.Join("\n", new[] { _showText, _combatText, _noticeText }.Select(x => x?.Get()?.ToString() ?? ""));
        public static bool CreateEnabled => _createButton?.IsEnable() ?? false;

        /// <summary>The last book made by the window.</summary>
        public static ForgedBook LastForged { get; private set; }
        /// <summary>The draft kept by the last book made (null: the drafts were full).</summary>
        public static ForgeDraft LastSavedDraft { get; private set; }
        public static string LastError { get; private set; }

        /// <summary>"Create" of page 3: the book made (null: see LastError).</summary>
        public static ForgedBook ClickCreate()
        {
            LastError = null;
            if (Draft == null || Instance == null) return null;
            var book = Instance.Forge(g.world.playerUnit, DraftType, new List<ForgeStage> { Draft }, DraftName, out var error, true, DraftDesc, DraftBoosts, DraftBaseId,
                DraftTrigger, DraftTriggerChance, DraftTriggerCooldown, DraftTriggerValue, DraftFlaws);
            LastForged = book;
            LastError = error;
            if (book == null)
            {
                g.ui.MsgBox(GameTool.LS("doc_ui_warning"), error ?? GameTool.LS("doc_skillforge_failed"));
                RefreshTexts();
                return null;
            }
            // the art made: its draft kept (under the name of the book: made again, it replaces the draft of that name) to
            // be loaded again from page 1, then the window closed
            var draft = CurrentDraft();
            draft.Name = book.Name;
            var saved = Instance.SaveDraft(draft, out var draftError);
            LastSavedDraft = saved;
            CloseWindow();
            var text = LocalTextHelper.LSF("doc_skillforge_created", book.Name, TypeName(book.MartialType), book.Grade, book.Level);
            text += "\n\n" + (saved != null
                ? LocalTextHelper.LSF("doc_skillforge_created_draft", Instance.Drafts.Count, Cfg.MaxDrafts)
                : LocalTextHelper.LSF("doc_skillforge_created_nodraft", draftError ?? GameTool.LS("doc_skillforge_failed")));
            // told once the window is closed (a message opened with it would close with it)
            ModLib.Mod.ModDelayEvent.Instance.DelayEvent(Instance, () => g.ui.MsgBox(GameTool.LS("doc_skillforge_title"), text), 300);
            return book;
        }
    }
}
