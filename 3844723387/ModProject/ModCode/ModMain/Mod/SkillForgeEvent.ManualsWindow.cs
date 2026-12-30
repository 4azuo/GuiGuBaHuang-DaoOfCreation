using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Enum;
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
    /// The window of the manuals (button Manuals of Dao Insight; Dao Insight closed, opened again by Back), in the look of
    /// the information windows of Taoist (ModLib PanelKit, a rail of pages on the left): a page each group of forms (basic,
    /// advanced, special) and one of the mastery books (SkillForgeEvent.Mastery), where its manuals come from, then a card each form, known first: what it opens in Dao Insight,
    /// the insight and realm its study needs (the player's own beside them), where its manual is found, whether one is in the
    /// bag. The manuals of the bag the player can study are studied when the window opens (told on top).
    /// </summary>
    public partial class SkillForgeEvent
    {
        public static UICustom1 ManualsWindow { get; private set; }
        public static UISideRail ManualsRail { get; private set; }
        /// <summary>The forms studied from the bag when the window opened.</summary>
        public static List<string> ManualsLearntNow { get; private set; } = new List<string>();
        /// <summary>The text of each card (form -> lines, tests).</summary>
        public static Dictionary<string, string> ManualCards { get; } = new Dictionary<string, string>();

        private static readonly string[][] MANUAL_GROUPS = { ForgeForms.BASIC, ForgeForms.ADVANCED, ForgeForms.SPECIAL };
        private static readonly string[] MANUAL_GROUP_KEYS = { "doc_manuals_basic", "doc_manuals_advanced", "doc_manuals_special" };

        /// <summary>Opens the window of the manuals on a page (Dao Insight closed).</summary>
        public static void OpenManuals(List<string> learnt, int page = 0, List<string> learntMastery = null)
        {
            CloseWindow();
            CloseManuals(false);
            ManualsLearntNow = learnt ?? new List<string>();
            MasteryLearntNow = learntMastery ?? new List<string>();
            UICustom1.WhenFree(() => BuildManuals(page));
        }

        /// <summary>Closes the window; <paramref name="back"/>: Dao Insight opened again.</summary>
        public static void CloseManuals(bool back)
        {
            if (ManualsWindow != null)
            {
                var w = ManualsWindow;
                ManualsWindow = null;
                ManualsRail = null;
                if (UIHelper.IsAlive(w)) w.Dispose();
            }
            if (back && Instance != null) OpenWindow();
        }

        private static void BuildManuals(int page)
        {
            ManualCards.Clear();
            MasteryCards.Clear();
            var ui = ManualsWindow = new UICustom1(GameTool.LS("doc_form_manuals"), GameTool.LS("doc_manuals_back"), () => CloseManuals(true));
            ui.IsShowNavigationButtons = true;
            for (var i = 0; i < MANUAL_GROUPS.Length; i++)
            {
                ui.AddPage();
                FillManualsPage(ui, i);
            }
            // the last page: the mastery books
            ui.AddPage();
            FillMasteryPage(ui);
            ui.Pages[Math.Max(0, Math.Min(page, ui.Pages.Count - 1))].Active();
            try
            {
                var names = MANUAL_GROUPS.Select((forms, i) => $"{GameTool.LS(MANUAL_GROUP_KEYS[i])} {forms.Count(f => Instance?.KnowsForm(f) ?? false)}/{forms.Length}").ToList();
                names.Add($"{GameTool.LS("doc_mastery_page")} {ForgeMastery.KEYS.Sum(LevelOf)}/{ForgeMastery.KEYS.Sum(ForgeMastery.Levels)}");
                ManualsRail = UISideRail.ForPages(ui, GameTool.LS("doc_manuals_rail"), names);
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"Dao Insight: manuals rail: {ex.Message}");
            }
            ForgeLook.Theme(WindowTheme.Cultivation);
        }

        /// <summary>A page: the group, where its manuals come from, the known forms then the others, a card each.</summary>
        private static void FillManualsPage(UICustom1 ui, int group)
        {
            var forms = MANUAL_GROUPS[group];
            var w = g.world.playerUnit;
            var dy = PanelKit.Dy(ui);
            var left = PanelKit.Left(ui) + 20f;
            var width = PanelKit.Right(ui) - PanelKit.Left(ui) - 40f;
            var y = PanelKit.Top(ui) - dy * 0.25f;
            var all = ForgeForms.ALL.Count(f => Instance?.KnowsForm(f) ?? false);
            PanelKit.Center(ui, left + width / 2f, y - dy * 0.3f,
                LocalTextHelper.LSF("doc_manuals_head", all, ForgeForms.ALL.Length, Talent(w).ToString("0"), w?.GetGradeLvl() ?? 1), PanelKit.NOTE, 13, FontStyle.Italic);
            y -= dy * 0.8f;
            PanelKit.Center(ui, left + width / 2f, y - dy * 0.3f, GroupSource(group), PanelKit.GOLD, 13, FontStyle.Bold);
            y -= dy * 0.8f;
            var learnt = ManualsLearntNow.Where(forms.Contains).ToList();
            if (learnt.Count > 0)
            {
                PanelKit.Center(ui, left + width / 2f, y - dy * 0.3f, LocalTextHelper.LSF("doc_manuals_learnt_now", string.Join(", ", learnt.Select(FormName))), PanelKit.GOOD, 13, FontStyle.Bold);
                y -= dy * 0.8f;
            }
            var known = forms.Where(f => Instance?.KnowsForm(f) ?? false).ToList();
            var unknown = forms.Where(f => !(Instance?.KnowsForm(f) ?? false)).ToList();
            if (known.Count > 0)
            {
                y = PanelKit.Section(ui, left, y, width, "daodian", LocalTextHelper.LSF("doc_manuals_known", known.Count));
                y = ManualCardsAt(ui, known, left, y - dy * 0.15f, width, true);
            }
            if (unknown.Count > 0)
            {
                y = PanelKit.Section(ui, left, y, width, "kongbai", LocalTextHelper.LSF("doc_manuals_unknown", unknown.Count));
                ManualCardsAt(ui, unknown, left, y - dy * 0.15f, width, false);
            }
        }

        /// <summary>The cards of the forms in 3 columns from (left, top); returns the y under them.</summary>
        private static float ManualCardsAt(UICustom1 ui, List<string> forms, float left, float top, float width, bool on)
        {
            var w = g.world.playerUnit;
            var step = PanelKit.Dy(ui) * 0.72f;
            var ch = step * (on ? 2.7f : 4.0f);
            const int cols = 3;
            const float gap = 8f;
            var pos = UIPanelHelper.Grid(forms.Count, cols, left, top, width, ch, gap, out var cw);
            for (var i = 0; i < forms.Count; i++)
            {
                var f = forms[i];
                var cx = pos[i].x;
                var cy = pos[i].y;
                var inBag = w != null && w.GetUnitPropCount(ForgeForms.ItemOf(f)) > 0;
                PanelKit.Box(ui, cx, cy, cw, ch, on ? PanelKit.CARD_ON : inBag ? PanelKit.CARD : PanelKit.CARD_OFF);
                var textW = cw - 16f;
                var ly = cy - step * 0.6f;
                var title = $"{PanelKit.I(FormIcon(f))}{FormName(f)}";
                var state = on ? GameTool.LS("doc_manuals_state_known") : inBag ? GameTool.LS("doc_manuals_state_bag") : GameTool.LS("doc_manuals_state_none");
                Fit(PanelKit.Text(ui, cx + 8f, ly, title, on ? PanelKit.TITLE : PanelKit.TEXT, 14, FontStyle.Bold), textW * 0.68f);
                PanelKit.RightText(ui, cx + cw - 8f, ly, state, on ? PanelKit.GOOD : inBag ? PanelKit.GOLD : PanelKit.GREY, 12, FontStyle.Bold);
                ly -= step;
                var opens = LocalTextHelper.LSF("doc_manuals_unlocks", string.Join(", ", FormUnlocks(f).DefaultIfEmpty(FormName(f))));
                Fit(PanelKit.Text(ui, cx + 8f, ly, opens, on ? PanelKit.TEXT : PanelKit.NOTE, 12), textW);
                var lines = new List<string> { title, state, opens };
                if (!on)
                {
                    ly -= step;
                    var needs = ManualNeeds(f, w);
                    Fit(PanelKit.Text(ui, cx + 8f, ly, needs, PanelKit.TEXT, 12), textW);
                    ly -= step;
                    var where = ManualWhere(f);
                    Fit(PanelKit.Text(ui, cx + 8f, ly, where, PanelKit.NOTE, 12, FontStyle.Italic), textW);
                    lines.Add(needs);
                    lines.Add(where);
                }
                ManualCards[f] = string.Join(" | ", lines.Select(x => System.Text.RegularExpressions.Regex.Replace(x, "<[^>]+>", "").Trim()));
            }
            return UIPanelHelper.GridBottom(forms.Count, cols, top, ch, gap);
        }

        /// <summary>A text kept inside a width: its font made smaller (down to 9), then cut.</summary>
        private static void Fit(UIItemText t, float width)
        {
            try
            {
                var it = t.Item;
                it.horizontalOverflow = HorizontalWrapMode.Overflow;
                while (it.preferredWidth > width && it.fontSize > 9) it.fontSize--;
                var rt = it.rectTransform;
                var x = rt.anchoredPosition.x - rt.sizeDelta.x / 2f;
                rt.sizeDelta = new Vector2(width, rt.sizeDelta.y);
                rt.anchoredPosition = new Vector2(x + width / 2f, rt.anchoredPosition.y);
                if (it.preferredWidth > width) it.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            catch { }
        }

        /// <summary>Where the manuals of a group come from.</summary>
        private static string GroupSource(int group)
        {
            switch (group)
            {
                case 0: return LocalTextHelper.LSF("doc_manuals_src_basic", Math.Max(1, Cfg.ManualPrice).ToString("#,##0"));
                case 1: return GameTool.LS("doc_manuals_src_advanced");
                default: return LocalTextHelper.LSF("doc_manuals_src_special", Cfg.ManualSpecialMinGrade, (Cfg.ManualSpecialChance * 100f).ToString("0"));
            }
        }

        /// <summary>The insight and realm the study of a form needs, the player's own beside them (red: short).</summary>
        public static string ManualNeeds(string f, WorldUnitBase w) => StudyNeedsText(ForgeForms.InsightFor(f), ForgeForms.RealmFor(f), w);

        private static string StudyNeedsText(int ni, int nr, WorldUnitBase w)
        {
            var insight = Talent(w);
            var realm = w?.GetGradeLvl() ?? 1;
            return $"{Paint(insight + 0.001f >= ni ? GOOD : BAD, LocalTextHelper.LSF("doc_manuals_insight", ni, insight.ToString("0")))}   {Paint(realm >= nr ? GOOD : BAD, LocalTextHelper.LSF("doc_manuals_realm", nr, realm))}";
        }

        /// <summary>Where the manual of a form is found: the cities (basic), the bosses of its realm band (ForgeForms.DropsAt).</summary>
        public static string ManualWhere(string f)
        {
            var from = ForgeForms.RealmFor(f);
            var to = from + Math.Max(0, Cfg.ManualRealmBelow);
            if (ForgeForms.IsSpecial(f)) from = Math.Max(from, Cfg.ManualSpecialMinGrade);
            return ForgeForms.IsBasic(f) ? LocalTextHelper.LSF("doc_manuals_where_city", from, to) : LocalTextHelper.LSF("doc_manuals_where_boss", from, to);
        }

        /// <summary>The icon of a form: that of the option it opens.</summary>
        public static string FormIcon(string f)
        {
            if (f == "Ability") return TypeIcon(ForgeFormula.ABILITY);
            if (f == "Ultimate") return TypeIcon(ForgeFormula.ULTIMATE);
            foreach (ForgePatternEnum p in System.Enum.GetValues(typeof(ForgePatternEnum)))
                if (ForgeForms.OfPattern(p) == f) return PatternIcon(p);
            foreach (var s in FORM_SHAPES)
                foreach (int v in System.Enum.GetValues(s.Item2))
                    if (ForgeForms.OfShape(s.Item1, v) == f) return s.Item3;
            foreach (ForgeStatusEnum st in System.Enum.GetValues(typeof(ForgeStatusEnum)))
                if (ForgeForms.OfStatus(st) == f) return StatusIcon(st);
            switch (f)
            {
                case "Homing": return ParamIcon("HomingDeg");
                case "Pierce": return ParamIcon("Pierce");
                case "Scatter": return ParamIcon("Scatter");
                case "Fuse": return ParamIcon("FuseMs");
                default: return "jineng";
            }
        }

        private static readonly (string, Type, string)[] FORM_SHAPES =
        {
            ("Path", typeof(ForgePathEnum), "dandaosudu"),
            ("Rhythm", typeof(ForgeRhythmEnum), "gongsu"),
            ("Layout", typeof(ForgeLayoutEnum), "fengshui"),
            ("Field", typeof(ForgeFieldEnum), "fanwei"),
            ("Seek", typeof(ForgeSeekEnum), "qianyin"),
            ("Mark", typeof(ForgeMarkEnum), "huixin"),
        };

        /// <summary>What a form opens in Dao Insight: a kind, patterns, paths, rhythms, layouts, fields, marks, statuses, numbers.</summary>
        public static List<string> FormUnlocks(string f)
        {
            var rs = new List<string>();
            if (f == "Ability") rs.Add(TypeName(ForgeFormula.ABILITY));
            if (f == "Ultimate") rs.Add(TypeName(ForgeFormula.ULTIMATE));
            foreach (ForgePatternEnum p in System.Enum.GetValues(typeof(ForgePatternEnum)))
                if (ForgeForms.OfPattern(p) == f) rs.Add(PatternText(p));
            foreach (var s in FORM_SHAPES)
                foreach (int v in System.Enum.GetValues(s.Item2))
                    if (ForgeForms.OfShape(s.Item1, v) == f) rs.Add(ShapeText(s.Item1, v, s.Item2));
            foreach (ForgeStatusEnum st in System.Enum.GetValues(typeof(ForgeStatusEnum)))
                if (ForgeForms.OfStatus(st) == f) rs.Add(StatusText(st));
            switch (f)
            {
                case "Homing": rs.Add(GameTool.LS("doc_skillforge_p_homing")); break;
                case "Pierce": rs.Add(GameTool.LS("doc_skillforge_p_pierce")); break;
                case "Scatter": rs.Add(GameTool.LS("doc_skillforge_p_scatter")); break;
                case "Fuse": rs.Add(GameTool.LS("doc_skillforge_p_fuse")); break;
            }
            return rs.Distinct().ToList();
        }
    }
}
