using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// The tooltip of a forged art (option SkillForge.BookTooltip): while the game shows a martial art made by Dao Insight
    /// (UIMartialInfo: an art learnt, the slots of the character; UIMartialPropInfo: a book of the bag, of a shop), a dark
    /// panel in the look of the panels beside the game's windows (ModLib UISidePanel: a title, gold sections with a rule,
    /// rows "label   value") shows what the game's window cannot: the name, kind and description, its effect played in a
    /// small arena (EffectPreview, the stages as they are cast), then the art (realm, quality, damage, MP, cooldown, the
    /// trigger and element of a heart art), its stages (numbers, statuses) and flaws. A child of the game's window (closed
    /// with it), placed where it covers neither that window nor any window or hint of the game shown over it (the hint of a
    /// status, the mastery of the art...): beside them, made smaller to fit (MIN_SCALE), kept on the screen; read every
    /// frame, placed again every PLACE_EVERY s.
    /// </summary>
    public static class BookTooltip
    {
        public const float WIDTH = 360f, PREVIEW = 220f, PAD = 12f, GAP = 6f, PLACE_EVERY = 0.2f;
        public const float TITLE_H = 30f, SECTION_H = 28f, ROW_H = 22f;
        /// <summary>The panel is made smaller to fit beside the windows, down to this scale (then it may cross one).</summary>
        public const float MIN_SCALE = 0.6f;

        /// <summary>The space between the panel and the window beside it, a share of the screen width.</summary>
        public const float NEAR = 0.004f;
        /// <summary>A graphic of a window of the game is an obstacle from this share of the screen (smaller: an icon, a word).</summary>
        public const float OBSTACLE_SHARE = 0.008f;

        // the colors of ModLib UISidePanel (the panels beside the game's windows), a panel nearly opaque as the game's hints
        private static readonly Color PANEL = new Color(0.05f, 0.05f, 0.07f, 0.95f);
        private static readonly Color BORDER = new Color(0.98f, 0.80f, 0.40f, 0.55f);
        private static Color TITLE => UISidePanel.TITLE;
        private static Color SECTION => UISidePanel.SECTION;
        private static Color RULE => UISidePanel.SECTION_RULE;
        private static Color LABEL => UISidePanel.LABEL;
        private static Color VALUE => UISidePanel.VALUE;
        private static Color NOTE => UISidePanel.NOTE;

        /// <summary>A line of the panel.</summary>
        public class Line
        {
            public enum Kind { Section, Row, Text, Note, Arena }
            public Kind Type;
            public string Label, Value;
            public static Line Section(string t) => new Line { Type = Kind.Section, Label = t };
            public static Line Row(string label, string value) => new Line { Type = Kind.Row, Label = label, Value = value };
            public static Line Text(string t) => new Line { Type = Kind.Text, Label = t };
            public static Line Note(string t) => new Line { Type = Kind.Note, Label = t };
            public static Line Arena() => new Line { Type = Kind.Arena };
        }

        private static GameObject _root;
        private static RectTransform _box;
        private static readonly List<Text> _texts = new List<Text>();
        private static EffectPreview _preview;
        /// <summary>The game's window the box is beside (its pointer) and the art shown.</summary>
        private static IntPtr _info;
        private static string _soleId;
        private static float _nextPlace;

        /// <summary>The art shown now (null: none, tests).</summary>
        public static string ShownSoleId => _root != null ? _soleId : null;
        /// <summary>Every text of the panel, a line each (tests).</summary>
        public static string ShownText => _root != null ? string.Join("\n", _texts.Where(t => t != null).Select(TextIconHelper.GetShownText)) : null;
        public static EffectPreview Preview => _preview;
        /// <summary>The panel covers no window of the game (tests; true when their bounds cannot be read).</summary>
        public static bool ClearOfWindow { get; private set; } = true;

        /// <summary>
        /// The part of the window seen: its largest graphic has a see-through margin (a shadow), the graphics inside it (the
        /// header, the body) give its sides and top; kept when they are much smaller than it.
        /// </summary>
        private static Rect Visible(Rect frame, List<Rect> rs)
        {
            var inner = rs.Where(r => r != frame && r.xMin >= frame.xMin - 0.001f && r.xMax <= frame.xMax + 0.001f
                && r.yMin >= frame.yMin - 0.001f && r.yMax <= frame.yMax + 0.001f).ToList();
            if (inner.Count == 0) return frame;
            var u = Rect.MinMaxRect(inner.Min(r => r.xMin), inner.Min(r => r.yMin), inner.Max(r => r.xMax), inner.Max(r => r.yMax));
            if (u.width < frame.width * 0.7f || u.yMax < frame.yMax - frame.height * 0.2f) return frame;
            // the sides and the top from the graphics inside; the bottom by the margin of the sides (the body may be the frame itself)
            var side = Mathf.Max(0f, Mathf.Min(u.xMin - frame.xMin, frame.xMax - u.xMax));
            return Rect.MinMaxRect(u.xMin, Mathf.Min(u.yMin, frame.yMin + side), u.xMax, u.yMax);
        }

        /// <summary>The space between the panel and the window of the art, a share of the screen width (0: against it; tests).</summary>
        public static float FrameGap { get; private set; }

        /// <summary>How far the top of the panel is from the top of the window of the art, a share of the screen height (tests).</summary>
        public static float TopOffset { get; private set; }
        /// <summary>The windows of the game the panel keeps clear of, the place found (tests).</summary>
        public static string PlaceInfo { get; private set; }
        public static int Obstacles { get; private set; }

        /// <summary>Every frame: the box shown beside the game's window of a forged art, removed when there is none.</summary>
        public static void Update(float dt)
        {
            if (!ForgeFormula.Cfg.BookTooltip) { Clear(); return; }
            var info = OpenInfo(out var unit, out var soleId);
            var book = soleId == null ? null : SkillForgeEvent.GetBook(soleId);
            if (info == null || book == null) { Clear(); return; }
            if (_root == null || _info != info.Pointer || _soleId != soleId) Make(info, unit, book);
            if (_root == null) return;
            _preview?.Update(dt);
            _preview?.Tick();
            if (Time.unscaledTime >= _nextPlace)
            {
                _nextPlace = Time.unscaledTime + PLACE_EVERY;
                Place(info);
            }
        }

        /// <summary>The window of the game showing a martial art now: its unit and the art (soleID).</summary>
        private static UIBase OpenInfo(out WorldUnitBase unit, out string soleId)
        {
            unit = null;
            soleId = null;
            try
            {
                if (g.ui == null) return null;
                if (g.ui.HasUI(UIType.MartialInfo))
                {
                    var ui = g.ui.GetUI<UIMartialInfo>(UIType.MartialInfo);
                    soleId = ui?.martialData?.data?.soleID;
                    unit = ui?.unit;
                    if (soleId != null) return ui;
                }
                if (g.ui.HasUI(UIType.MartialPropInfo))
                {
                    var ui = g.ui.GetUI<UIMartialPropInfo>(UIType.MartialPropInfo);
                    soleId = ui?.martialData?.data?.soleID;
                    unit = ui?.unit;
                    if (soleId != null) return ui;
                }
            }
            catch (Exception)
            {
                soleId = null;
            }
            return null;
        }

        /// <summary>The box removed (the game's window closed, or it shows an art of the game).</summary>
        public static void Clear()
        {
            if (_root == null && _preview == null) return;
            try { _preview?.Dispose(); } catch { }
            _preview = null;
            try { if (_root != null) UnityEngine.Object.Destroy(_root); } catch { }
            _root = null;
            _box = null;
            _texts.Clear();
            _info = IntPtr.Zero;
            _soleId = null;
        }

        // ------------------------------------------------------------------ content

        /// <summary>The lines of the panel under its title: the description, the arena, the art, its stages, its flaws.</summary>
        public static List<Line> Lines(WorldUnitBase unit, ForgedBook b)
        {
            var w = unit ?? g.world.playerUnit;
            var maxMp = w?.GetDynProperty(UnitDynPropertyEnum.MpMax)?.value ?? 0;
            var lines = new List<Line>();
            if (!string.IsNullOrEmpty(b.Desc)) lines.Add(Line.Note(b.Desc));
            lines.Add(Line.Arena());

            lines.Add(Line.Section(GameTool.LS("doc_tip_sec_art")));
            lines.Add(Line.Row(Lbl("jingli", "doc_skillforge_realm"), b.Grade.ToString()));
            lines.Add(Line.Row(Lbl("huafu", "doc_skillforge_quality"), b.Level.ToString()));
            var played = ForgeFormula.PlayedStages(b.Stages, b.Flaws);
            var budget = ForgeFormula.CastsStages(b.MartialType) ? SkillForgeEvent.PlayerBudget(b.MartialType, b.Level, b.Fused, b.Boosts, b.Grade) : 0L;
            if (budget > 0 && played.Any(s => s.DoesHit)) lines.Add(Line.Row(Lbl("shanghaiweili", "doc_bp_damage"), $"{budget:#,##0}"));
            var mp = ForgeFormula.TotalMpPercent(b.Boosts, b.Stages, b.ExtraMpPercent, b.Flaws);
            lines.Add(Line.Row(Lbl("lingli", "doc_bp_mp_cast"), $"{mp}% ({Math.Ceiling(maxMp * mp / 100.0)})"));
            lines.Add(Line.Row(Lbl("jinenglengque", "doc_bp_cooldown"), $"{(b.MartialType == ForgeFormula.ABILITY ? b.TriggerCooldown : ForgeFormula.BookCooldown(b)):0.#} s"));
            if (b.MartialType == ForgeFormula.ABILITY)
            {
                lines.Add(Line.Row(Lbl("gailv", "doc_bp_trigger"), $"{SkillForgeEvent.TriggerName(b.Trigger)} ({b.TriggerChance}%)"));
                var element = HeartElement(w, b);
                if (element != null) lines.Add(Line.Row(Lbl("wuxing", "doc_heart_el_label"), element));
            }

            if (played.Count > 0)
            {
                lines.Add(Line.Section(GameTool.LS("doc_skillforge_stages")));
                for (var i = 0; i < played.Count; i++)
                {
                    var st = played[i];
                    var numbers = st.DoesHit && budget > 0 ? LocalTextHelper.LSF("doc_skillforge_stage_numbers", ForgeFormula.PerHit(budget, played, st), st.ExpectedHits, SkillForgeEvent.AreaText(st)) : SkillForgeEvent.AreaText(st);
                    var text = $"<b>{i + 1}.</b> {SkillForgeEvent.StageText(st)}\n   <color=#d0d0d0>{numbers}</color>";
                    if (st.Status != ForgeStatusEnum.None && st.DoesHit)
                        text += $"\n   {ForgeUIHelper.Icon(ForgeUIHelper.StatusIcon(st.Status))} <color=#d0d0d0>{ForgeUIHelper.StatusText(st)} {st.StatusChance}% {ForgeFormula.StatusSec(st):0.#} s{(ForgeFormula.Stacks(st) ? " +" : "")}</color>";
                    lines.Add(Line.Text(text));
                }
            }
            if (b.Flaws != null && b.Flaws.Count > 0)
            {
                lines.Add(Line.Section(GameTool.LS("doc_skillforge_flaws")));
                foreach (var f in b.Flaws) lines.Add(Line.Text($"<color=#ff8a80>{ForgeUIHelper.FlawText(f)}</color>: <color=#d0d0d0>{SkillForgeEvent.FlawDetail(f)}</color>"));
            }
            // where the effect of the arena plays only in a battle (a part following its target...)
            var note = EffectPreview.BattleOnlyNote(b.Stages.FirstOrDefault()?.EffectPath);
            if (!string.IsNullOrEmpty(note)) lines.Add(Line.Note(note));
            return lines;
        }

        private static string Lbl(string icon, string key) => $"{ForgeUIHelper.Icon(icon)} {GameTool.LS(key)}";

        /// <summary>The element of a heart art and the basis it asks to be learnt (null: unknown).</summary>
        private static string HeartElement(WorldUnitBase w, ForgedBook b)
        {
            try
            {
                var baseId = b.SoleId == null ? 0 : (w?.data?.unitData?.GetActionMartial(b.SoleId)?.data ?? w?.GetUnitProp(b.SoleId))?.To<DataProps.MartialData>()?.baseID ?? 0;
                if (baseId <= 0) return null;
                var req = HeartBases.Requirement(baseId, b.Grade);
                var el = HeartBases.ElementName(HeartBases.ElementOf(baseId));
                return req.Key == null ? el : $"{el} ({req.Value})";
            }
            catch { return null; }
        }

        /// <summary>
        /// The description the game's window shows for a forged art (UIMartialInfoTool.GetDesc, the part "Skill Info"): its
        /// own description, then its stages as they are cast (in place of the description of its base, that it never casts).
        /// </summary>
        public static string GameDesc(ForgedBook b)
        {
            var lines = new List<string>();
            if (!string.IsNullOrEmpty(b.Desc)) lines.Add(b.Desc);
            var played = ForgeFormula.PlayedStages(b.Stages, b.Flaws);
            var budget = ForgeFormula.CastsStages(b.MartialType) ? SkillForgeEvent.PlayerBudget(b.MartialType, b.Level, b.Fused, b.Boosts, b.Grade) : 0L;
            for (var i = 0; i < played.Count; i++)
            {
                var st = played[i];
                var numbers = st.DoesHit && budget > 0 ? LocalTextHelper.LSF("doc_skillforge_stage_numbers", ForgeFormula.PerHit(budget, played, st), st.ExpectedHits, SkillForgeEvent.AreaText(st)) : SkillForgeEvent.AreaText(st);
                var line = $"{i + 1}. {SkillForgeEvent.StageText(st)}: {numbers}";
                if (st.Status != ForgeStatusEnum.None && st.DoesHit) line += $", {ForgeUIHelper.StatusText(st)} {st.StatusChance}% {ForgeFormula.StatusSec(st):0.#} s";
                lines.Add(line);
            }
            if (b.MartialType == ForgeFormula.ABILITY) lines.Add($"{GameTool.LS("doc_bp_trigger")}: {SkillForgeEvent.TriggerName(b.Trigger)} ({b.TriggerChance}%, {b.TriggerCooldown:0.#} s)");
            if (b.Flaws != null && b.Flaws.Count > 0) lines.Add($"{GameTool.LS("doc_skillforge_flaws")}: {string.Join(", ", b.Flaws.Select(ForgeUIHelper.FlawText))}");
            // no icon tag: the game's text shows no sprite of a mod
            var text = System.Text.RegularExpressions.Regex.Replace(string.Join("\n", lines), "<sprite[^>]*>", "");
            text = System.Text.RegularExpressions.Regex.Replace(text, "<size=[^>]*>\\s*</size>", "");
            return System.Text.RegularExpressions.Regex.Replace(text, " {2,}", " ");
        }

        // ------------------------------------------------------------------ the panel

        private static void Make(UIBase info, WorldUnitBase unit, ForgedBook book)
        {
            Clear();
            _info = info.Pointer;
            _soleId = book.SoleId;
            _root = new GameObject("DOC_BookTooltip");
            _root.transform.SetParent(info.transform, false);
            _box = _root.AddComponent<RectTransform>();
            _box.anchorMin = _box.anchorMax = new Vector2(0.5f, 0.5f);
            _box.pivot = new Vector2(0f, 1f);
            var bg = _root.AddComponent<Image>();
            bg.color = PANEL;
            bg.raycastTarget = false;
            var border = _root.AddComponent<Outline>();
            border.effectColor = BORDER;
            border.effectDistance = new Vector2(1.5f, -1.5f);

            var inner = WIDTH - 2f * PAD;
            var y = PAD;
            // the title: the name, the kind on the right
            AddText(book.Name, 17, FontStyle.Bold, TITLE, TextAnchor.MiddleLeft, PAD, y, inner, TITLE_H, false);
            AddText(SkillForgeEvent.TypeName(book.MartialType), 13, FontStyle.Normal, LABEL, TextAnchor.MiddleRight, PAD, y, inner, TITLE_H, false);
            y += TITLE_H;
            Rule(y - 2f, inner, BORDER);
            y += GAP;

            foreach (var l in Lines(unit, book))
            {
                switch (l.Type)
                {
                    case Line.Kind.Arena:
                        MakeArena(book, y);
                        y += PREVIEW + GAP;
                        break;
                    case Line.Kind.Section:
                        y += 4f;
                        AddText(l.Label, 15, FontStyle.Bold, SECTION, TextAnchor.MiddleLeft, PAD, y, inner, SECTION_H - 4f, false);
                        Rule(y + SECTION_H - 4f, inner, RULE);
                        y += SECTION_H;
                        break;
                    case Line.Kind.Row:
                        AddText(l.Label, 13, FontStyle.Normal, LABEL, TextAnchor.MiddleLeft, PAD, y, inner, ROW_H, false);
                        AddText(l.Value, 13, FontStyle.Bold, VALUE, TextAnchor.MiddleRight, PAD, y, inner, ROW_H, false);
                        y += ROW_H;
                        break;
                    case Line.Kind.Text:
                        y += AddText(l.Label, 13, FontStyle.Normal, VALUE, TextAnchor.UpperLeft, PAD, y + 2f, inner, 0f, true) + 4f;
                        break;
                    default:
                        y += AddText($"<i>{l.Label}</i>", 13, FontStyle.Normal, NOTE, TextAnchor.UpperLeft, PAD, y + 2f, inner, 0f, true) + 4f;
                        break;
                }
            }
            _box.sizeDelta = new Vector2(WIDTH, y + PAD);
            _root.transform.SetAsLastSibling();
            _nextPlace = 0f;
            Place(info);
        }

        private static void MakeArena(ForgedBook book, float y)
        {
            var holderGo = new GameObject("DOC_BookTooltipArena");
            holderGo.transform.SetParent(_box, false);
            var holder = holderGo.AddComponent<RectTransform>();
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 1f);
            holder.pivot = new Vector2(0.5f, 1f);
            holder.sizeDelta = new Vector2(PREVIEW, PREVIEW);
            holder.anchoredPosition = new Vector2(0f, -y);
            try
            {
                _preview = new EffectPreview(holder, Vector2.zero, PREVIEW);
                var budget = ForgeFormula.CastsStages(book.MartialType) ? SkillForgeEvent.PlayerBudget(book.MartialType, book.Level, book.Fused, book.Boosts, book.Grade) : 0L;
                _preview.Simulate(ForgeFormula.PlayedStages(book.Stages, book.Flaws), budget, book.Boosts?.ExtraDelayMs ?? 0);
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"Dao Insight: tooltip arena of {book.SoleId}: {ex.Message}");
            }
        }

        /// <summary>A text of the panel by its top left corner (y down from the top); wrap: its height grows with the text (returned).</summary>
        private static float AddText(string text, int size, FontStyle style, Color color, TextAnchor anchor, float x, float y, float w, float h, bool wrap)
        {
            var go = new GameObject("DOC_BookTooltipText");
            go.transform.SetParent(_box, false);
            var t = go.AddComponent<Text>();
            t.font = UISampleHelper.TextSample?.font ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = anchor;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(w, wrap ? 10f : h);
            rt.anchoredPosition = new Vector2(x, -y);
            TextIconHelper.SetText(t, text ?? "");
            _texts.Add(t);
            if (!wrap) return h;
            var twin = TextIconHelper.GetTwin(t);
            var th = Mathf.Max(ROW_H, twin != null && twin.gameObject.activeSelf ? twin.preferredHeight : t.preferredHeight);
            rt.sizeDelta = new Vector2(w, th);
            if (twin != null) twin.rectTransform.sizeDelta = rt.sizeDelta;
            return th;
        }

        private static void Rule(float y, float w, Color c)
        {
            var go = new GameObject("DOC_BookTooltipRule");
            go.transform.SetParent(_box, false);
            var img = go.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(w, 1f);
            rt.anchoredPosition = new Vector2(PAD, -y);
        }

        // ------------------------------------------------------------------ place

        /// <summary>
        /// Where the panel covers no window of the game: the graphics of the game's window of the art and of every window
        /// shown over it (a hint, a menu) are the obstacles; the places beside each obstacle (left, right, under) are tried
        /// at scale 1 then smaller, the one nearest the window of the art without any overlap taken; none: the one that
        /// overlaps the least, at MIN_SCALE.
        /// </summary>
        private static void Place(UIBase info)
        {
            if (_box == null) return;
            try
            {
                var screen = WorldBounds(g.ui.canvas.GetComponent<RectTransform>());
                _box.localScale = Vector3.one;
                var scale = _box.lossyScale;
                var w0 = _box.sizeDelta.x * scale.x;
                var h0 = _box.sizeDelta.y * scale.y;
                var gap = screen.width * 0.006f;
                // the space between the panel and a window beside it
                var near = screen.width * NEAR;
                _near = near;
                var obstacles = ObstaclesOf(info, screen, out var frame);
                Obstacles = obstacles.Count;
                if (obstacles.Count == 0)
                {
                    ClearOfWindow = true;
                    _box.position = new Vector3(screen.xMax - gap - w0, screen.yMax - gap, _box.position.z);
                    PlaceInfo = "no window found";
                    return;
                }
                Rect best = default;
                var bestK = 0f;
                var bestCost = float.MaxValue;
                var clear = false;
                foreach (var k in new[] { 1f, 0.9f, 0.8f, 0.7f, MIN_SCALE })
                {
                    var w = w0 * k;
                    var h = h0 * k;
                    // beside the window of the art (a small space), its top level with the window's
                    var xs = new List<float> { frame.xMax + near, frame.xMin - near - w, screen.xMin + gap, screen.xMax - gap - w };
                    var ys = new List<float> { frame.yMax, frame.yMin + h, screen.yMax - gap, screen.yMin + gap + h };
                    foreach (var o in obstacles)
                    {
                        xs.Add(o.xMax + near);
                        xs.Add(o.xMin - near - w);
                        ys.Add(o.yMin);
                        ys.Add(o.yMax);
                    }
                    foreach (var x in xs)
                    {
                        foreach (var top in ys)
                        {
                            var r = Rect.MinMaxRect(x, top - h, x + w, top);
                            if (r.xMin < screen.xMin || r.xMax > screen.xMax || r.yMin < screen.yMin || r.yMax > screen.yMax) continue;
                            var overlap = 0f;
                            foreach (var o in obstacles) overlap += Overlap(r, o);
                            // larger scales only without overlap; then against the window of the art, its top level with it
                            if (overlap > 0f && k > MIN_SCALE) continue;
                            var cost = overlap * 1000f + SideGap(r, frame) * 4f + Mathf.Abs(r.yMax - frame.yMax) * 2f + (1f - k) * 2f;
                            if (cost < bestCost)
                            {
                                bestCost = cost;
                                best = r;
                                bestK = k;
                                clear = overlap <= 0f;
                            }
                        }
                    }
                    if (clear) break;
                }
                if (bestK <= 0f)
                {
                    bestK = MIN_SCALE;
                    best = Rect.MinMaxRect(screen.xMax - gap - w0 * bestK, screen.yMax - gap - h0 * bestK, screen.xMax - gap, screen.yMax - gap);
                }
                _box.localScale = new Vector3(bestK, bestK, 1f);
                _box.position = new Vector3(best.xMin, best.yMax, _box.position.z);
                var covered = obstacles.Count(o => Overlap(best, o) > 0f);
                ClearOfWindow = covered == 0;
                FrameGap = SideGap(best, frame);
                TopOffset = Mathf.Abs(best.yMax - frame.yMax) / screen.height;
                FrameGap /= screen.width;
                PlaceInfo = $"{obstacles.Count} graphics of the windows of the game (window x {frame.xMin:0.##}..{frame.xMax:0.##} y {frame.yMin:0.##}..{frame.yMax:0.##}); box x {best.xMin:0.##}..{best.xMax:0.##} y {best.yMin:0.##}..{best.yMax:0.##} (scale {bestK:0.##}); covered {covered}; screen x {screen.xMin:0.##}..{screen.xMax:0.##}";
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"Dao Insight: tooltip place: {ex.Message}");
            }
        }

        /// <summary>The space between the panel and the window of the art, side by side (0: against it).</summary>
        private static float SideGap(Rect r, Rect frame) => Mathf.Max(0f, Mathf.Max(frame.xMin - r.xMax, r.xMin - frame.xMax) - _near);

        private static float _near;

        private static float Overlap(Rect a, Rect b)
        {
            var w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            var h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            // edges that touch are no overlap (a float off by a hair)
            return w > 0.002f && h > 0.002f ? w * h : 0f;
        }

        private static Rect WorldBounds(RectTransform rt)
        {
            var c = UIHelper.GetWorldCorners(rt);
            return Rect.MinMaxRect(Mathf.Min(c[0].x, c[2].x), Mathf.Min(c[0].y, c[2].y), Mathf.Max(c[0].x, c[2].x), Mathf.Max(c[0].y, c[2].y));
        }

        /// <summary>
        /// The visible graphics of the game's window of the art and of every window of the game over it (a sorting order
        /// above it: its hints, a menu), but the full-screen ones (a shade, a mask), the see-through ones and the tiny
        /// ones; <paramref name="frame"/>: the largest graphic of the window of the art.
        /// </summary>
        private static List<Rect> ObstaclesOf(UIBase info, Rect screen, out Rect frame)
        {
            frame = default;
            var rs = new List<Rect>();
            var uis = new List<UIBase> { info };
            try
            {
                var order = info.sortingOrder;
                foreach (var kv in g.ui.allUI)
                {
                    if (kv.Value == null) continue;
                    foreach (var ui in kv.Value)
                    {
                        if (ui == null || ui.Pointer == info.Pointer || !ui.gameObject.activeInHierarchy) continue;
                        if (ui.sortingOrder > order) uis.Add(ui);
                    }
                }
            }
            catch { }
            var min = screen.width * screen.height * OBSTACLE_SHARE;
            var best = 0f;
            foreach (var ui in uis)
            {
                foreach (var gr in ui.GetComponentsInChildren<Graphic>(false))
                {
                    if (gr == null || !gr.enabled || !gr.gameObject.activeInHierarchy || gr.color.a < 0.1f) continue;
                    if (_box != null && gr.transform.IsChildOf(_box)) continue;
                    var r = WorldBounds(gr.rectTransform);
                    // a shade / mask covers most of the screen both ways, or more than the screen; a tall window (the art learnt, its long mastery) is kept
                    if (r.width <= 0 || r.height <= 0 || (r.width > screen.width * 0.8f && r.height > screen.height * 0.8f)
                        || r.width > screen.width * 1.05f || r.height > screen.height * 1.05f) continue;
                    var area = r.width * r.height;
                    if (area < min) continue;
                    rs.Add(r);
                    if (ui.Pointer == info.Pointer && area > best)
                    {
                        best = area;
                        frame = r;
                    }
                }
            }
            if (best <= 0f && rs.Count > 0) frame = rs[0];
            else if (best > 0f)
            {
                // the window seen is the obstacle, not its see-through margin
                var seen = Visible(frame, rs);
                // and not the shells around it (its shadow, a margin): the window seen stays the obstacle there
                rs.RemoveAll(r => r.xMin <= seen.xMin + 0.001f && r.xMax >= seen.xMax - 0.001f && r.yMin <= seen.yMin + 0.001f && r.yMax >= seen.yMax - 0.001f);
                rs.Add(seen);
                frame = seen;
            }
            return rs;
        }
    }
}
