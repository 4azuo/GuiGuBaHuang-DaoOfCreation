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
        /// <summary>The open window (null: closed), its preview, the page shown (1-3).</summary>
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

        private static readonly List<UIItemBase>[] _pages = { new List<UIItemBase>(), new List<UIItemBase>(), new List<UIItemBase>() };
        private static UIItemSelect _filterSelect, _typeSelect, _patternSelect;
        private static UIItemInput _searchInput, _nameInput, _descInput;
        private static UIItemText _pageText, _infoText, _settingsText, _showText, _essenceText, _patternLabel, _boostTitle, _desperateLabel;
        private static UIItemToggle _desperateToggle;
        /// <summary>Page 3: the icons of the bases of the kind (the icon of the book), their page, the base chosen (0: random).</summary>
        public static int DraftBaseId { get; private set; }
        public static List<int> IconBases { get; private set; } = new List<int>();
        public const int ICONS = 6;
        private static int _iconPage;
        private static readonly List<UIItemButton> _iconButtons = new List<UIItemButton>();
        private static readonly List<UIItemImage> _iconImages = new List<UIItemImage>();
        private static UIItemText _iconText;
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
        private static readonly List<UIItemButton> _listButtons = new List<UIItemButton>();
        private static readonly List<UIItemButton> _tabButtons = new List<UIItemButton>();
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
            new object[] { "Scale", "doc_skillforge_p_scale", 0.5f, 2f, null },
            new object[] { "LifeMs", "doc_skillforge_p_life", 300f, 20000f, null },
            new object[] { "Count", "doc_skillforge_p_count", 1f, 9f, new[] { ForgePatternEnum.Projectile, ForgePatternEnum.Rain, ForgePatternEnum.Summon } },
            new object[] { "SpreadDeg", "doc_skillforge_p_spread", 0f, 120f, new[] { ForgePatternEnum.Projectile } },
            new object[] { "Speed", "doc_skillforge_p_speed", 4f, 20f, new[] { ForgePatternEnum.Projectile } },
            new object[] { "Range", "doc_skillforge_p_range", 4f, 16f, new[] { ForgePatternEnum.Projectile } },
            new object[] { "Radius", "doc_skillforge_p_radius", 1f, 6f, new[] { ForgePatternEnum.Strike, ForgePatternEnum.Rain, ForgePatternEnum.Area } },
            new object[] { "Hits", "doc_skillforge_p_hits", 1f, 8f, new[] { ForgePatternEnum.Strike, ForgePatternEnum.Area } },
            new object[] { "IntervalMs", "doc_skillforge_p_interval", 50f, 1000f, new[] { ForgePatternEnum.Strike, ForgePatternEnum.Rain, ForgePatternEnum.Area } },
            new object[] { "HealPercent", "doc_skillforge_p_heal", 0f, 30f, new[] { ForgePatternEnum.Stance } },
            new object[] { "AttackPercent", "doc_skillforge_p_attack", 0f, 50f, new[] { ForgePatternEnum.Stance } },
            new object[] { "DefensePercent", "doc_skillforge_p_defense", 0f, 50f, new[] { ForgePatternEnum.Stance } },
        };

        /// <summary>Most monsters a summon stage calls.</summary>
        public const int MAX_SUMMONS = 3;

        /// <summary>Page 2: trigger of a heart art (kind, chance %, cooldown s, value), the monster of a summon.</summary>
        public static ForgeTriggerEnum DraftTrigger { get; private set; }
        public static int DraftTriggerChance { get; private set; } = 100;
        public static float DraftTriggerCooldown { get; private set; } = 5f;
        public static int DraftTriggerValue { get; private set; }
        private static UIItemSelect _triggerSelect, _summonSelect;
        private static UIItemText _triggerLabel, _summonLabel;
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
        /// <summary>Page 2: right edge of the labels, start of the controls.</summary>
        private static float FormLabelX => _left + 200f;
        private static float FormCtrlX => _left + 215f;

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
            var ui = Window = new UICustom1(GameTool.LS("doc_skillforge_title"), GameTool.LS("doc_skillforge_close"), CloseWindow);
            foreach (var p in _pages) p.Clear();
            _listButtons.Clear();
            _tabButtons.Clear();
            _rows.Clear();
            _iconButtons.Clear();
            _iconImages.Clear();
            Draft = null;
            Selected = null;
            _left = ui.Columns[ui.FirstCol];
            _right = ui.Columns[ui.LastCol];
            _top = ui.Rows[ui.FirstRow];
            _bottom = ui.Rows[ui.LastRow];

            // tabs (top left), Dao Essence (top right)
            for (var i = 0; i < 3; i++)
            {
                var tab = i + 1;
                _tabButtons.Add(ui.AddButton(_left + 85f + i * 145f, _top + 4f, () => ShowTab(tab), GameTool.LS($"doc_skillforge_tab{tab}")).Size(138f, 34f).Align(TextAnchor.MiddleCenter).Format(Color.black, 14));
            }
            _essenceText = ui.AddText(_right - 150f, _top + 4f, "");
            _essenceText.Align(TextAnchor.MiddleRight).Format(Color.black, 15);
            _essenceText.Item.Size(300f, 34f);

            Preview = new EffectPreview(ui.UI.canvas.transform, Vector2.zero, 380f);
            BuildPage1(ui);
            BuildPage2(ui);
            BuildPage3(ui);
            ui.IsAutoUpdate = true;
            Tab = 1;
            TypeFilter = 0;
            Search();
            ShowTab(1);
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
            if (Preview != null && !forgeOpen && !fusionOpen)
            {
                Preview.Dispose();
                Preview = null;
                Window = null;
                FusionWindow = null;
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
            for (var i = 0; i < 3; i++)
                foreach (var item in _pages[i]) item.Active(i + 1 == tab);
            for (var i = 0; i < 3; i++)
                _tabButtons[i].Format(i + 1 == tab ? new Color(0.6f, 0.1f, 0.1f) : Color.black, 14, i + 1 == tab ? FontStyle.Bold : FontStyle.Normal);
            _essenceText.Set(EssenceLine());
            if (tab == 1)
            {
                Preview.Place(new Vector2(_left + 560f, _top - 235f), 400f);
                if (Selected != null) Preview.Show(Selected);
                ShowPage(Page);
            }
            else
            {
                if (tab == 2) { Preview.Place(new Vector2(_right - 235f, _top - 230f), 380f); LayoutForm(); }
                else { Preview.Place(new Vector2(_left + 300f, _top - 275f), 440f); LoadIcons(); }
                Simulate();
                RefreshTexts();
            }
        }

        private static string EssenceLine()
        {
            var w = g.world.playerUnit;
            return Line("daodian", GameTool.LS("doc_skillforge_essence"), $"{Instance?.GetEssence(w):0.0}/{Cfg.MaxEssence:0}");
        }

        // ------------------------------------------------------------------ page 1: effect

        private static T P1<T>(T item) where T : UIItemBase { _pages[0].Add(item); return item; }
        private static T P2<T>(T item) where T : UIItemBase { _pages[1].Add(item); return item; }
        private static T P3<T>(T item) where T : UIItemBase { _pages[2].Add(item); return item; }

        private static void BuildPage1(UICustom1 ui)
        {
            var listX = _left + 165f;
            var filters = new[] { GameTool.LS("doc_skillforge_kind_all") }.Concat(ForgeFormula.TYPES.Select(TypeName)).ToArray();
            _filterSelect = P1(ui.AddSelect(listX, _top - 40f, filters, 0).Size(300f, 30f));
            _filterSelect.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((item, v) => { TypeFilter = (int)v; Search(); }) });
            _searchInput = P1(ui.AddInput(listX - 45f, _top - 76f, "").Size(210f, 30f));
            P1(ui.AddButton(listX + 108f, _top - 76f, Search, GameTool.LS("doc_skillforge_search")).Size(84f, 32f).Align(TextAnchor.MiddleCenter));

            // the list down to the bottom of the window
            const float rowH = 33f;
            var firstY = _top - 116f;
            var lastY = _bottom + 78f;
            PageSize = Math.Max(5, (int)((firstY - lastY) / rowH) + 1);
            for (var i = 0; i < PageSize; i++)
            {
                var index = i;
                _listButtons.Add(P1(ui.AddButton(listX, firstY - i * rowH, () => Select(index), "").Size(300f, 31f).Format(Color.black, 13)));
            }
            var navY = firstY - PageSize * rowH - 4f;
            P1(ui.AddButton(listX - 115f, navY, () => ShowPage(Page - 1), "<").Size(60f, 30f).Align(TextAnchor.MiddleCenter));
            _pageText = P1(ui.AddText(listX, navY, ""));
            _pageText.Align(TextAnchor.MiddleCenter).Format(Color.black, 14);
            _pageText.Item.Size(160f, 30f);
            P1(ui.AddButton(listX + 115f, navY, () => ShowPage(Page + 1), ">").Size(60f, 30f).Align(TextAnchor.MiddleCenter));

            _infoText = P1(ui.AddText(_right - 200f, _top - 255f, ""));
            _infoText.Align(TextAnchor.UpperLeft, VerticalWrapMode.Truncate, HorizontalWrapMode.Wrap).Format(Color.black, 14);
            _infoText.Item.Size(380f, 440f);
            // the preview plays again by itself (no replay button): an effect that ends is shown again
            _infoText.SetWork(new UIItemWork { UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => { if (Tab == 1) Preview?.Tick(); }) });
            _nextButton = P1(ui.AddButton(_right - 110f, _bottom + 40f, () => ShowTab(2), GameTool.LS("doc_skillforge_next_settings")).Size(200f, 38f).Align(TextAnchor.MiddleCenter));
            _nextButton.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => Selected != null) });
        }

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

        private static int PageCount => Math.Max(1, (Results.Count + PageSize - 1) / PageSize);

        private static void ShowPage(int page)
        {
            Page = Math.Max(0, Math.Min(PageCount - 1, page));
            for (var i = 0; i < PageSize; i++)
            {
                var k = Page * PageSize + i;
                var btn = _listButtons[i];
                if (k < Results.Count && Tab == 1)
                {
                    var e = Results[k];
                    btn.Set($"{Icon(ElementIcon(e))} {e.Name}");
                    btn.Format(e == Selected ? new Color(0.55f, 0.1f, 0.1f) : Color.black, 13, e == Selected ? FontStyle.Bold : FontStyle.Normal);
                    btn.Active(true);
                }
                else btn.Active(false);
            }
            _pageText.Set(ModTextHelper.LSF("doc_skillforge_page", Page + 1, PageCount, Results.Count));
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
            if (k < 0 || k >= Results.Count) return;
            if (Selected != Results[k]) Draft = null;
            Selected = Results[k];
            var shown = Preview?.Show(Selected) ?? false;
            _infoText.Set(Info(Selected, shown));
            ShowPage(Page);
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

        private static UIItemText FormLabel(UICustom1 ui, string text)
        {
            var t = P2(ui.AddText(FormLabelX - 95f, _top, ""));
            t.Align(TextAnchor.MiddleRight).Format(new Color(0.35f, 0.24f, 0.13f), 14);
            // the size before the text: Size resizes every child, the TextMeshPro twin of a text with icons too
            t.Item.Size(190f, 32f);
            t.Set(text);
            return t;
        }

        private static void BuildPage2(UICustom1 ui)
        {
            FormLabel(ui, $"{Icon("jineng")} {GameTool.LS("doc_skillforge_martial_type")}").Pos(FormLabelX - 95f, _top - 40f);
            _typeSelect = P2(ui.AddSelect(FormCtrlX + 100f, _top - 40f, new[] { "-" }, 0).Size(200f, 30f));
            _typeSelect.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetType((int)v)) });
            _patternLabel = FormLabel(ui, $"{Icon("shifafangshi")} {GameTool.LS("doc_skillforge_pattern")}");
            _patternLabel.Pos(FormLabelX - 95f, _top - 40f - ROW);
            _patternSelect = P2(ui.AddSelect(FormCtrlX + 100f, _top - 40f - ROW, new[] { "-" }, 0).Size(200f, 30f));
            _patternSelect.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetPattern((int)v)) });
            // heart art: its trigger
            _triggerLabel = FormLabel(ui, $"{Icon("zhandouxiaoguo")} {GameTool.LS("doc_skillforge_trigger")}");
            _triggerSelect = P2(ui.AddSelect(FormCtrlX + 100f, _top, TRIGGERS.Select(TriggerName).ToArray(), 0).Size(200f, 30f));
            _triggerSelect.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetTrigger((int)v)) });
            _chanceRow = TriggerRow(ui, "gailv", "doc_skillforge_t_chance", 5f, 100f, v => DraftTriggerChance = (int)Math.Round(v));
            _cdRow = TriggerRow(ui, "jinenglengque", "doc_skillforge_t_cooldown", 1f, 30f, v => DraftTriggerCooldown = (float)Math.Round(v));
            _valueRow = TriggerRow(ui, "diejiacengshu", "doc_skillforge_t_value", 1f, 100f, v => DraftTriggerValue = (int)Math.Round(v));
            // summon: the monster
            _summonLabel = FormLabel(ui, $"{Icon("zhaohuanwu")} {GameTool.LS("doc_skillforge_summon_monster")}");
            _summonSelect = P2(ui.AddSelect(FormCtrlX + 100f, _top, SummonCatalogHelper.All.Select(x => SummonCatalogHelper.NameOf(x.Id)).DefaultIfEmpty("-").ToArray(), 0).Size(200f, 30f));
            _summonSelect.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetSummon((int)v)) });
            foreach (var p in PARAMS)
            {
                var key = (string)p[0];
                var row = new ParamRow
                {
                    Label = FormLabel(ui, $"{Icon(ParamIcon(key))} {GameTool.LS((string)p[1])}"),
                    Slider = P2(ui.AddSlider(FormCtrlX + 95f, _top, (float)p[2], (float)p[3], (float)p[2])),
                    Value = P2(ui.AddText(FormCtrlX + 245f, _top, "")),
                };
                row.Value.Align(TextAnchor.MiddleLeft).Format(Color.black, 14, FontStyle.Bold);
                row.Value.Item.Size(90f, 30f);
                row.Slider.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetParam(key, Convert.ToSingle(v))) });
                _rows[key] = row;
            }
            _boostTitle = P2(ui.AddText(FormLabelX + 60f, _top, ""));
            _boostTitle.Align(TextAnchor.MiddleCenter).Format(Color.black, 15);
            _boostTitle.Item.Size(380f, 30f);
            _boostTitle.Set(Title("shanghaiweili", GameTool.LS("doc_skillforge_boosts")));
            foreach (var b in BOOSTS)
            {
                var key = (string)b[0];
                var row = new ParamRow
                {
                    Label = FormLabel(ui, $"{Icon(BoostIcon(key))} {GameTool.LS((string)b[1])}"),
                    Slider = P2(ui.AddSlider(FormCtrlX + 95f, _top, (float)b[2], (float)b[3], (float)b[2])),
                    Value = P2(ui.AddText(FormCtrlX + 245f, _top, "")),
                };
                row.Value.Align(TextAnchor.MiddleLeft).Format(Color.black, 14, FontStyle.Bold);
                row.Value.Item.Size(90f, 30f);
                row.Slider.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetBoost(key, Convert.ToSingle(v))) });
                _rows[key] = row;
            }
            _desperateLabel = FormLabel(ui, $"{Icon("huixin")} {GameTool.LS("doc_skillforge_b_desperate")}");
            _desperateToggle = P2(ui.AddToggle(FormCtrlX + 30f, _top, false));
            _desperateToggle.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetBoost("Desperate", (bool)v ? 1f : 0f)) });
            _settingsText = P2(ui.AddText(_right - 235f, _top - 480f, ""));
            _settingsText.Align(TextAnchor.UpperLeft, VerticalWrapMode.Truncate, HorizontalWrapMode.Wrap).Format(Color.black, 14);
            _settingsText.Item.Size(390f, 110f);
            P2(ui.AddButton(_left + 110f, _bottom + 40f, () => ShowTab(1), GameTool.LS("doc_skillforge_back_effect")).Size(200f, 38f).Align(TextAnchor.MiddleCenter));
            P2(ui.AddButton(_right - 110f, _bottom + 40f, () => ShowTab(3), GameTool.LS("doc_skillforge_next_show")).Size(200f, 38f).Align(TextAnchor.MiddleCenter));
        }

        private static ParamRow TriggerRow(UICustom1 ui, string icon, string text, float min, float max, Action<float> set)
        {
            var row = new ParamRow
            {
                Label = FormLabel(ui, $"{Icon(icon)} {GameTool.LS(text)}"),
                Slider = P2(ui.AddSlider(FormCtrlX + 95f, _top, min, max, min)),
                Value = P2(ui.AddText(FormCtrlX + 245f, _top, "")),
            };
            row.Value.Align(TextAnchor.MiddleLeft).Format(Color.black, 14, FontStyle.Bold);
            row.Value.Item.Size(90f, 30f);
            row.Slider.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) =>
            {
                if (_loading || Draft == null) return;
                set(Convert.ToSingle(v));
                RefreshTriggerTexts();
                Changed();
            }) });
            return row;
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
            Changed();
        }

        /// <summary>The trigger rows / summon row are shown (tests).</summary>
        public static bool TriggerShown => _triggerSelect != null && _triggerSelect.IsActive();
        public static bool SummonShown => _summonSelect != null && _summonSelect.IsActive();

        /// <summary>A new draft for the selected effect: its first suitable kind (the filter's when set), first pattern, default numbers, default name.</summary>
        private static void StartDraft()
        {
            DraftTypes = ForgeFormula.SuitableTypes(Selected);
            var wanted = TypeFilter > 0 ? ForgeFormula.TYPES[TypeFilter - 1] : 0;
            DraftType = DraftTypes.Contains(wanted) ? wanted : DraftTypes[0];
            DraftPatterns = ForgeFormula.PatternsFor(Selected, DraftType);
            Draft = ForgeFormula.DefaultStage(Selected, ForgeFormula.CastsStages(DraftType) ? DraftPatterns[0] : ForgePatternEnum.Area);
            DraftName = DefaultName(Selected, Draft.Pattern, DraftType);
            DraftTrigger = ForgeTriggerEnum.BattleStart;
            DraftTriggerChance = 100;
            DraftTriggerCooldown = 5f;
            DraftTriggerValue = 0;
            DraftBoosts = new ForgeBoosts();
            DraftDesc = null;
            DraftBaseId = 0;
            LoadDraft();
        }

        /// <summary>The controls of page 2 from the draft.</summary>
        private static void LoadDraft()
        {
            _loading = true;
            try
            {
                _typeSelect.SetSelections(DraftTypes.Select(TypeName).ToArray());
                _typeSelect.SelectIndex(Math.Max(0, DraftTypes.IndexOf(DraftType)), true);
                _patternSelect.SetSelections(DraftPatterns.Select(PatternText).ToArray());
                _patternSelect.SelectIndex(Math.Max(0, DraftPatterns.IndexOf(Draft.Pattern)), true);
                foreach (var p in PARAMS)
                {
                    var key = (string)p[0];
                    _rows[key].Slider.Set(GetParam(key));
                    _rows[key].Value.Set(ParamText(key));
                }
                foreach (var b in BOOSTS)
                {
                    var key = (string)b[0];
                    _rows[key].Slider.Set(GetBoost(key));
                    _rows[key].Value.Set(BoostText(key));
                }
                _desperateToggle.Set(DraftBoosts.Desperate);
                _triggerSelect.SelectIndex(Array.IndexOf(TRIGGERS, DraftTrigger), true);
                _chanceRow.Slider.Set((float)DraftTriggerChance);
                _cdRow.Slider.Set(DraftTriggerCooldown);
                var range = TriggerRange(DraftTrigger);
                if (range != null) { _valueRow.Slider.SetMin(range[0]); _valueRow.Slider.SetMax(range[1]); _valueRow.Slider.Set((float)DraftTriggerValue); }
                RefreshTriggerTexts();
                var si = SummonCatalogHelper.All.FindIndex(x => x.Id == Draft.SummonId);
                if (si >= 0) _summonSelect.SelectIndex(si, true);
                _nameInput?.Set(DraftName ?? "");
                _descInput?.Set(DraftDesc ?? "");
            }
            finally { _loading = false; }
            LayoutForm();
        }

        /// <summary>Numbers the draft shows: the pattern's (attacks), size and duration (step, passive).</summary>
        private static bool ShowsParam(string key)
        {
            if (Draft == null) return false;
            if (!ForgeFormula.CastsStages(DraftType)) return LOOK_PARAMS.Contains(key);
            var pats = (ForgePatternEnum[])PARAMS.First(p => (string)p[0] == key)[4];
            return pats == null || pats.Contains(Draft.Pattern);
        }

        /// <summary>The rows of page 2, one under the other: kind, pattern (attacks), numbers, name.</summary>
        private static void LayoutForm()
        {
            if (Draft == null || Tab != 2) return;
            var casts = ForgeFormula.CastsStages(DraftType);
            var heart = DraftType == ForgeFormula.ABILITY;
            // power options: attacks whose stage hits
            var attack = ForgeFormula.IsAttack(DraftType) && Draft.DoesHit;
            _patternLabel.Active(casts);
            _patternSelect.Active(casts);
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
            if (heart)
            {
                _triggerLabel.Pos(FormLabelX - 95f, y);
                _triggerSelect.Pos(FormCtrlX + 100f, y);
                y -= ROW;
                foreach (var r in new[] { _chanceRow, _cdRow, _valueRow })
                {
                    if (r == _valueRow && range == null) continue;
                    r.Label.Pos(FormLabelX - 95f, y);
                    r.Slider.Pos(FormCtrlX + 95f, y);
                    r.Value.Pos(FormCtrlX + 245f, y);
                    y -= ROW;
                }
            }
            // summon: the monster
            var summon = casts && Draft.Pattern == ForgePatternEnum.Summon;
            _summonLabel.Active(summon);
            _summonSelect.Active(summon);
            if (summon)
            {
                _summonLabel.Pos(FormLabelX - 95f, y);
                _summonSelect.Pos(FormCtrlX + 100f, y);
                y -= ROW;
            }
            y -= 8f;
            foreach (var p in PARAMS)
            {
                var key = (string)p[0];
                var row = _rows[key];
                var show = ShowsParam(key);
                row.Label.Active(show);
                row.Slider.Active(show);
                row.Value.Active(show);
                if (!show) continue;
                row.Label.Pos(FormLabelX - 95f, y);
                row.Slider.Pos(FormCtrlX + 95f, y);
                row.Value.Pos(FormCtrlX + 245f, y);
                y -= ROW;
            }
            // power options (attacks)
            _boostTitle.Active(attack);
            _desperateLabel.Active(attack);
            _desperateToggle.Active(attack);
            foreach (var b in BOOSTS)
            {
                var row = _rows[(string)b[0]];
                row.Label.Active(attack);
                row.Slider.Active(attack);
                row.Value.Active(attack);
            }
            if (!attack) return;
            y -= 6f;
            _boostTitle.Pos(FormLabelX + 60f, y);
            y -= ROW;
            foreach (var b in BOOSTS)
            {
                var row = _rows[(string)b[0]];
                row.Label.Pos(FormLabelX - 95f, y);
                row.Slider.Pos(FormCtrlX + 95f, y);
                row.Value.Pos(FormCtrlX + 245f, y);
                y -= ROW;
            }
            _desperateLabel.Pos(FormLabelX - 95f, y);
            _desperateToggle.Pos(FormCtrlX + 15f, y);
        }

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
                Draft.Scale = keepScale;
            }
            DraftName = DefaultName(Selected, Draft.Pattern, DraftType);
            LoadDraft();
            Changed();
        }

        private static void SetPattern(int index)
        {
            if (_loading || Draft == null || index < 0 || index >= DraftPatterns.Count) return;
            var keepDelay = Draft.DelayMs;
            var keepScale = Draft.Scale;
            Draft = ForgeFormula.DefaultStage(Selected, DraftPatterns[index]);
            Draft.DelayMs = keepDelay;
            Draft.Scale = keepScale;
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
            if (prop.PropertyType == typeof(int)) prop.SetValue(Draft, (int)Math.Round(value));
            else prop.SetValue(Draft, (float)Math.Round(value, 2));
            if (_rows.TryGetValue(key, out var row))
            {
                _loading = true;
                try { row.Slider.Set(GetParam(key)); row.Value.Set(ParamText(key)); }
                finally { _loading = false; }
            }
            Changed();
        }

        private static string ParamText(string key)
        {
            var v = GetParam(key);
            return key == "Scale" ? $"x{v:0.00}" : key.EndsWith("Ms") ? $"{v:0} ms" : key == "SpreadDeg" ? $"{v:0}°" : key.EndsWith("Percent") ? $"{v:0}%" : v.ToString("0.#");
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
            Preview.Simulate(new List<ForgeStage> { Draft }, PlayerBudget(DraftType, ExpectedLevel(), false, DraftBoosts), DraftBoosts.ExtraDelayMs);
        }

        /// <summary>Attack of the player in a battle (attack of the world unit x BattleAttackScale).</summary>
        public static long PlayerAttack() => (long)Math.Round((g.world.playerUnit?.GetDynProperty(UnitDynPropertyEnum.Attack)?.value ?? 0) * Cfg.BattleAttackScale);

        public static long PlayerBudget(int type, int level, bool fused, ForgeBoosts boosts = null) => ForgeFormula.Budget(PlayerAttack(), type, level, fused, boosts);

        /// <summary>Most likely quality of the player.</summary>
        public static int ExpectedLevel()
        {
            var odds = ForgeFormula.QualityOdds(QualityScore(g.world.playerUnit));
            return Array.IndexOf(odds, odds.Max()) + 1;
        }

        // ------------------------------------------------------------------ page 3: show

        private static int _shownRuns = -1;

        private static void BuildPage3(UICustom1 ui)
        {
            _showText = P3(ui.AddText(_right - 235f, _top - 225f, ""));
            _showText.Align(TextAnchor.UpperLeft, VerticalWrapMode.Truncate, HorizontalWrapMode.Wrap).Format(Color.black, 14);
            _showText.Item.Size(440f, 390f);
            // icon of the book = its base martial art (SpriteTool.GetMartialPropIcon)
            _iconText = P3(ui.AddText(_right - 235f, _top - 438f, ""));
            _iconText.Align(TextAnchor.MiddleLeft).Format(new Color(0.35f, 0.24f, 0.13f), 14);
            _iconText.Item.Size(440f, 26f);
            P3(ui.AddButton(_right - 430f, _top - 480f, () => ShowIcons(_iconPage - 1), "<").Size(34f, 52f).Align(TextAnchor.MiddleCenter));
            for (var i = 0; i < ICONS; i++)
            {
                var index = i;
                var x = _right - 380f + i * 60f;
                _iconButtons.Add(P3(ui.AddButton(x, _top - 480f, () => ClickIcon(index), "").Size(56f, 56f)));
                var img = P3(ui.AddImage(x, _top - 480f, null).Size(46f, 46f));
                img.Item.raycastTarget = false;
                _iconImages.Add(img);
            }
            P3(ui.AddButton(_right - 380f + ICONS * 60f - 10f, _top - 480f, () => ShowIcons(_iconPage + 1), ">").Size(34f, 52f).Align(TextAnchor.MiddleCenter));
            _showText.SetWork(new UIItemWork { UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => { if (Tab == 3 && Preview != null && Preview.SimRuns != _shownRuns) RefreshTexts(); }) });
            var nameLabel = P3(ui.AddText(_right - 360f, _top - 532f, ""));
            nameLabel.Align(TextAnchor.MiddleRight).Format(new Color(0.35f, 0.24f, 0.13f), 14);
            nameLabel.Item.Size(140f, 30f);
            nameLabel.Set($"{Icon("shengwang")} {GameTool.LS("doc_skillforge_name_label")}");
            _nameInput = P3(ui.AddInput(_right - 140f, _top - 532f, "").Size(290f, 30f));
            _nameInput.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => { if (!_loading) { DraftName = v?.ToString(); RefreshTexts(); } }) });
            var descLabel = P3(ui.AddText(_right - 360f, _top - 568f, ""));
            descLabel.Align(TextAnchor.MiddleRight).Format(new Color(0.35f, 0.24f, 0.13f), 14);
            descLabel.Item.Size(140f, 30f);
            descLabel.Set($"{Icon("citiaoqianzhui_2")} {GameTool.LS("doc_skillforge_desc_label")}");
            _descInput = P3(ui.AddInput(_right - 140f, _top - 568f, "").Size(290f, 30f));
            _descInput.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => { if (!_loading) DraftDesc = v?.ToString(); }) });
            P3(ui.AddButton(_left + 110f, _bottom + 40f, () => ShowTab(2), GameTool.LS("doc_skillforge_back_settings")).Size(200f, 38f).Align(TextAnchor.MiddleCenter));
            _createButton = P3(ui.AddButton(_right - 120f, _bottom + 40f, () => ClickCreate(), GameTool.LS("doc_skillforge_create")).Size(220f, 40f).Align(TextAnchor.MiddleCenter));
            _createButton.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => Draft != null && Instance?.CannotForge(g.world.playerUnit, DraftType, new List<ForgeStage> { Draft }, true) == null) });
        }

        private static void RefreshTexts()
        {
            if (Draft == null || Window == null) return;
            var w = g.world.playerUnit;
            var stages = new List<ForgeStage> { Draft };
            var cost = ForgeFormula.Cost(DraftType, stages);
            var essence = Instance?.GetEssence(w) ?? 0;
            var odds = ForgeFormula.QualityOdds(QualityScore(w));
            var oddsText = string.Join("  ", odds.Select((p, i) => p >= 0.005 ? $"{i + 1}:{Paint(i >= 4 ? GOLD : LABEL, $"{p * 100:0}%")}" : null).Where(x => x != null));
            var level = ExpectedLevel();
            var attack = ForgeFormula.IsAttack(DraftType);
            var hits = ForgeFormula.CastsStages(DraftType) && Draft.DoesHit;
            var budget = PlayerBudget(DraftType, level, false, attack ? DraftBoosts : null);
            var perHit = ForgeFormula.PerHit(budget, stages, Draft);
            var error = Instance?.CannotForge(w, DraftType, stages, true);
            var costLine = Line("daodian", GameTool.LS("doc_skillforge_cost"), $"{Paint(error != null && essence < cost ? BAD : GOOD, cost.ToString("0.0"))} / {essence:0.0}");
            var damageLine = Draft.Pattern == ForgePatternEnum.Summon && ForgeFormula.CastsStages(DraftType)
                ? Line("zhaohuanwu", GameTool.LS("doc_skillforge_summon_line"), ModTextHelper.LSF("doc_skillforge_summon_value", SummonCatalogHelper.NameOf(Draft.SummonId), Math.Max(1, Draft.Count), Draft.LifeMs / 1000f))
                : Draft.Pattern == ForgePatternEnum.Stance && ForgeFormula.CastsStages(DraftType)
                ? Line("hudun", GameTool.LS("doc_skillforge_stance_line"), ModTextHelper.LSF("doc_skillforge_stance_value", Draft.HealPercent, Draft.AttackPercent, Draft.DefensePercent, Draft.LifeMs / 1000f))
                : hits
                ? Line("shanghaiweili", GameTool.LS("doc_skillforge_hit_power"), ModTextHelper.LSF("doc_skillforge_hit_power_value", perHit, Draft.ExpectedHits, budget))
                : Line("huxin", GameTool.LS("doc_skillforge_effect_kind"), GameTool.LS("doc_skillforge_step_note"));
            var triggerLine = DraftType == ForgeFormula.ABILITY
                ? Line("zhandouxiaoguo", GameTool.LS("doc_skillforge_trigger"), ModTextHelper.LSF("doc_skillforge_trigger_value", TriggerName(DraftTrigger), DraftTriggerChance, DraftTriggerCooldown))
                : "";
            var boostLine = attack && hits ? Line("shanghaiweili", GameTool.LS("doc_skillforge_boost_power"), $"x{ForgeFormula.BoostMul(DraftBoosts):0.00}") : "";
            var priceLine = attack && hits ? PriceLine() : "";
            _settingsText?.Set(string.Join("\n", new[] { costLine, damageLine, triggerLine, boostLine, priceLine, error != null ? Paint(BAD, error) : "" }.Where(x => !string.IsNullOrEmpty(x))));
            _essenceText?.Set(EssenceLine());
            if (Preview != null) _shownRuns = Preview.SimRuns;
            var lines = new List<string>
            {
                $"{Icon(TypeIcon(DraftType))} <size=125%><b>{Paint(TITLE, DraftName)}</b></size>",
                $"{Paint(LABEL, TypeName(DraftType))}{(attack ? $" · {PatternName(Draft.Pattern)}" : "")} · {Icon(ElementIcon(Selected))}{Selected?.Name}",
                "",
                Line("jingli", GameTool.LS("doc_skillforge_realm"), Math.Max(MIN_GRADE, Math.Min(MAX_GRADE, w.GetGradeLvl()))),
                Line("wuxing", GameTool.LS("doc_skillforge_insight_luck"), $"{Talent(w):0} / {Icon("xingyun")}{Luck(w):0}"),
                Line("huafu", GameTool.LS("doc_skillforge_quality_odds"), ""),
                $"   {oddsText}",
                "",
            };
            if (!string.IsNullOrEmpty(triggerLine)) lines.Add(triggerLine);
            if (ForgeFormula.CastsStages(DraftType) && hits)
            {
                lines.Add(Line("gongji", GameTool.LS("doc_skillforge_attack"), $"{PlayerAttack()} ({GameTool.LS("doc_skillforge_likely_quality")} {level})"));
                lines.Add(damageLine);
                lines.Add(Line("jinenglengque", GameTool.LS("doc_skillforge_cooldown"), $"{ForgeFormula.Cooldown(DraftType, stages, DraftBoosts):0.#} s"));
                if (!string.IsNullOrEmpty(priceLine)) lines.Add(priceLine);
                if (Preview != null && Preview.SimRuns > 0)
                    lines.Add(Line("zhijieshanghai", GameTool.LS("doc_skillforge_on_target"), ModTextHelper.LSF("doc_skillforge_on_target_value", Preview.LastRunHits, Draft.ExpectedHits, Preview.LastRunDamage)));
            }
            else lines.Add(damageLine);
            lines.Add("");
            lines.Add(costLine);
            if (error != null) lines.Add(Paint(BAD, error));
            _showText?.Set(string.Join("\n", lines));
        }

        /// <summary>Price of a cast of the draft (power options): MP, HP, desperation; empty: none.</summary>
        private static string PriceLine()
        {
            var b = DraftBoosts;
            var parts = new List<string>();
            if (b.MpPercent > 0) parts.Add($"{Icon("lingli")}{b.MpPercent}% MP");
            if (b.HpPercent > 0) parts.Add($"{Icon("jiankang")}{b.HpPercent}% HP");
            if (b.Desperate) parts.Add($"{Icon("huixin")}{GameTool.LS("doc_skillforge_b_desperate_short")}");
            return parts.Count == 0 ? "" : Line("diejiacengshu", GameTool.LS("doc_skillforge_price"), string.Join("  ", parts));
        }

        /// <summary>The bases of the kind at the player's realm (page 3): the chosen one kept when it is still one of them.</summary>
        private static void LoadIcons()
        {
            var grade = Math.Max(MIN_GRADE, Math.Min(MAX_GRADE, g.world.playerUnit.GetGradeLvl()));
            IconBases = GetBaseIds((MartialType)DraftType, grade);
            if (!IconBases.Contains(DraftBaseId)) DraftBaseId = 0;
            ShowIcons(DraftBaseId > 0 ? IconBases.IndexOf(DraftBaseId) / ICONS : 0);
        }

        /// <summary>Page <paramref name="page"/> of the icons; the chosen one framed in gold.</summary>
        private static void ShowIcons(int page)
        {
            var pages = Math.Max(1, (IconBases.Count + ICONS - 1) / ICONS);
            _iconPage = Math.Max(0, Math.Min(pages - 1, page));
            var level = ExpectedLevel();
            for (var i = 0; i < ICONS; i++)
            {
                var k = _iconPage * ICONS + i;
                var show = k < IconBases.Count && Tab == 3;
                _iconButtons[i].Active(show);
                _iconImages[i].Active(show);
                if (!show) continue;
                var sprite = SkillIcon(IconBases[k], DraftType, level);
                _iconImages[i].Item.sprite = sprite;
                _iconButtons[i].Item.image.color = IconBases[k] == DraftBaseId ? new Color(1f, 0.78f, 0.25f, 1f) : Color.white;
            }
            _iconText?.Set(Line("jineng", GameTool.LS("doc_skillforge_icon"),
                DraftBaseId > 0 ? $"{IconBases.IndexOf(DraftBaseId) + 1}/{IconBases.Count}" : $"{GameTool.LS("doc_skillforge_icon_random")} ({IconBases.Count})"));
        }

        private static UnityEngine.U2D.SpriteAtlas _skillAtlas;

        /// <summary>
        /// The skill icon of a base martial art: the "icon" of its config (BattleSkillAttack, BattleStepBase) in the atlas
        /// CommonSkillIcon of the game; a heart art (no icon in its config): the icon of its book.
        /// </summary>
        public static Sprite SkillIcon(int baseId, int type, int level)
        {
            try
            {
                string name = null;
                if (type == ForgeFormula.STEP) name = g.conf.battleStepBase.GetItem(baseId)?.icon;
                else if (type != ForgeFormula.ABILITY) name = g.conf.battleSkillAttack.GetItem(baseId)?.icon;
                if (!string.IsNullOrEmpty(name) && name != "0")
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

        /// <summary>Name and description typed on page 3 (tests).</summary>
        public static void SetNameDesc(string name, string desc)
        {
            if (Window == null) return;
            _nameInput.Set(name ?? "");
            _descInput.Set(desc ?? "");
            DraftName = name;
            DraftDesc = desc;
            RefreshTexts();
        }

        /// <summary>The texts of pages 2 and 3 (tests).</summary>
        public static string SettingsText => _settingsText?.Get()?.ToString();
        public static string ShowText => _showText?.Get()?.ToString();
        public static bool CreateEnabled => _createButton?.IsEnable() ?? false;

        /// <summary>The last book made by the window.</summary>
        public static ForgedBook LastForged { get; private set; }
        public static string LastError { get; private set; }

        /// <summary>"Create" of page 3: the book made (null: see LastError).</summary>
        public static ForgedBook ClickCreate()
        {
            LastError = null;
            if (Draft == null || Instance == null) return null;
            var book = Instance.Forge(g.world.playerUnit, DraftType, new List<ForgeStage> { Draft }, DraftName, out var error, true, DraftDesc, DraftBoosts, DraftBaseId,
                DraftTrigger, DraftTriggerChance, DraftTriggerCooldown, DraftTriggerValue);
            LastForged = book;
            LastError = error;
            if (book == null)
                g.ui.MsgBox(GameTool.LS("doc_ui_warning"), error ?? GameTool.LS("doc_skillforge_failed"));
            else
                g.ui.MsgBox(GameTool.LS("doc_skillforge_title"), ModTextHelper.LSF("doc_skillforge_created", book.Name, TypeName(book.MartialType), book.Grade, book.Level));
            RefreshTexts();
            return book;
        }
    }
}
