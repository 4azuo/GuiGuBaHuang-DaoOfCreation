using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Enum;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// The tooltip of a forged art (option SkillForge.BookTooltip): while the game shows a martial art made by Dao Insight
    /// (UIMartialInfo: an art learnt, the slots of the character; UIMartialPropInfo: a book of the bag, of a shop), a dark box
    /// beside it shows what the game's window cannot: its effect played in a small arena (EffectPreview, the stages as they
    /// are cast), then its description, kind, realm, quality, damage, stages with their numbers and statuses, flaws, MP,
    /// cooldown, the trigger of a heart art and the basis it asks to be learnt (BattlePanel.ForgedLines). The box is a child
    /// of the game's window (closed with it), on its right - else on its left, made smaller to fit there - kept on the screen; read every frame
    /// (placed again every PLACE_EVERY s).
    /// </summary>
    public static class BookTooltip
    {
        public const float WIDTH = 380f, PREVIEW = 240f, PAD = 10f, GAP = 8f, PLACE_EVERY = 0.2f;
        /// <summary>The box is made smaller to fit beside the window, down to this scale (then it may cross it).</summary>
        public const float MIN_SCALE = 0.6f;

        private static GameObject _root;
        private static RectTransform _box;
        private static Text _text;
        private static EffectPreview _preview;
        /// <summary>The game's window the box is beside (its pointer) and the art shown.</summary>
        private static IntPtr _info;
        private static string _soleId;
        private static float _nextPlace;

        /// <summary>The art shown now (null: none, tests).</summary>
        public static string ShownSoleId => _root != null ? _soleId : null;
        public static string ShownText => _root != null ? TextIconHelper.GetShownText(_text) : null;
        public static EffectPreview Preview => _preview;
        /// <summary>The box does not cross the game's window (tests; true when its bounds cannot be read).</summary>
        public static bool ClearOfWindow { get; private set; } = true;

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
            _text = null;
            _info = IntPtr.Zero;
            _soleId = null;
        }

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
            bg.color = new Color(0.04f, 0.04f, 0.06f, 0.98f);
            bg.raycastTarget = false;

            // the arena at the top: the stages as they are cast
            var holderGo = new GameObject("DOC_BookTooltipArena");
            holderGo.transform.SetParent(_box, false);
            var holder = holderGo.AddComponent<RectTransform>();
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 1f);
            holder.pivot = new Vector2(0.5f, 1f);
            holder.sizeDelta = new Vector2(PREVIEW, PREVIEW);
            holder.anchoredPosition = new Vector2(0f, -PAD);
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

            // the text under it
            var textGo = new GameObject("DOC_BookTooltipText");
            textGo.transform.SetParent(_box, false);
            _text = textGo.AddComponent<Text>();
            _text.font = UISampleHelper.TextSample?.font ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            _text.fontSize = 14;
            _text.color = Color.white;
            _text.alignment = TextAnchor.UpperLeft;
            _text.supportRichText = true;
            _text.raycastTarget = false;
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            _text.verticalOverflow = VerticalWrapMode.Overflow;
            var tr = _text.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0f, 1f);
            tr.pivot = new Vector2(0f, 1f);
            tr.sizeDelta = new Vector2(WIDTH - 2f * PAD, 10f);
            tr.anchoredPosition = new Vector2(PAD, -(PAD + PREVIEW + GAP));
            TextIconHelper.SetText(_text, Text(unit, book));

            var twin = TextIconHelper.GetTwin(_text);
            var textH = twin != null && twin.gameObject.activeSelf ? twin.preferredHeight : _text.preferredHeight;
            tr.sizeDelta = new Vector2(WIDTH - 2f * PAD, textH);
            if (twin != null) twin.rectTransform.sizeDelta = tr.sizeDelta;
            _box.sizeDelta = new Vector2(WIDTH, PAD + PREVIEW + GAP + textH + PAD);
            _root.transform.SetAsLastSibling();
            _nextPlace = 0f;
            Place(info);
        }

        /// <summary>The text of the box: what the art is (the lines of the battle panel), the basis a heart art asks.</summary>
        public static string Text(WorldUnitBase unit, ForgedBook book)
        {
            var w = unit ?? g.world.playerUnit;
            var maxMp = w?.GetDynProperty(UnitDynPropertyEnum.MpMax)?.value ?? 0;
            var lines = BattlePanel.ForgedLines(w, book, maxMp);
            if (book.MartialType == ForgeFormula.ABILITY)
            {
                try
                {
                    var baseId = book.SoleId == null ? 0 : (w?.data?.unitData?.GetActionMartial(book.SoleId)?.data ?? w?.GetUnitProp(book.SoleId))?.To<DataProps.MartialData>()?.baseID ?? 0;
                    if (baseId > 0)
                    {
                        var req = HeartBases.Requirement(baseId, book.Grade);
                        var el = HeartBases.ElementName(HeartBases.ElementOf(baseId));
                        var value = req.Key == null ? el : $"{el} ({req.Value})";
                        lines.Add(BattlePanel.DarkLine("wuxing", GameTool.LS("doc_heart_el_label"), value));
                    }
                }
                catch { }
            }
            // where the effect of the arena plays only in a battle (a part following its target...)
            var note = EffectPreview.BattleOnlyNote(book.Stages.FirstOrDefault()?.EffectPath);
            if (!string.IsNullOrEmpty(note)) lines.Add($"<size=85%><i>{note}</i></size>");
            return BattlePanel.Darken(string.Join("\n", lines));
        }

        /// <summary>Beside the game's window: on its right, else on its left; its top level with the window's, on the screen.</summary>
        private static void Place(UIBase info)
        {
            if (_box == null) return;
            try
            {
                var screen = WorldBounds(g.ui.canvas.GetComponent<RectTransform>());
                // the size at scale 1, then made smaller (MIN_SCALE at least) to fit the wider side of the window
                _box.localScale = Vector3.one;
                var scale = _box.lossyScale;
                var w0 = _box.sizeDelta.x * scale.x;
                var h0 = _box.sizeDelta.y * scale.y;
                var gap = screen.width * 0.008f;
                if (!VisibleBounds(info, screen, out var d))
                {
                    ClearOfWindow = true;
                    _box.position = new Vector3(screen.xMax - gap - w0, screen.yMax - gap, _box.position.z);
                    return;
                }
                var right = screen.xMax - gap - (d.xMax + gap);
                var left = d.xMin - gap - (screen.xMin + gap);
                var onRight = right >= w0 || right >= left;
                var k = Mathf.Clamp((onRight ? right : left) / w0, MIN_SCALE, 1f);
                _box.localScale = new Vector3(k, k, 1f);
                var w = w0 * k;
                var h = h0 * k;
                var x = onRight ? d.xMax + gap : d.xMin - gap - w;
                var y = Mathf.Clamp(d.yMax, screen.yMin + h + gap, screen.yMax - gap);
                _box.position = new Vector3(x, y, _box.position.z);
                ClearOfWindow = !Rect.MinMaxRect(x, y - h, x + w, y).Overlaps(d);
                PlaceInfo = $"frame '{_frameName}' x {d.xMin:0.##}..{d.xMax:0.##} y {d.yMin:0.##}..{d.yMax:0.##}; box x {x:0.##}..{x + w:0.##} (scale {k:0.##}); screen x {screen.xMin:0.##}..{screen.xMax:0.##}";
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"Dao Insight: tooltip place: {ex.Message}");
            }
        }

        private static Rect WorldBounds(RectTransform rt)
        {
            var c = UIHelper.GetWorldCorners(rt);
            return Rect.MinMaxRect(Mathf.Min(c[0].x, c[2].x), Mathf.Min(c[0].y, c[2].y), Mathf.Max(c[0].x, c[2].x), Mathf.Max(c[0].y, c[2].y));
        }

        /// <summary>
        /// The frame of the game's window: its largest visible graphic, the full-screen ones (shade, mask) and the box left
        /// out (the union of every graphic took in the buttons of the windows under it: nearly the whole screen).
        /// </summary>
        private static bool VisibleBounds(Component root, Rect screen, out Rect bounds)
        {
            bounds = default;
            var best = 0f;
            foreach (var gr in root.GetComponentsInChildren<Graphic>(false))
            {
                if (gr == null || !gr.enabled || !gr.gameObject.activeInHierarchy) continue;
                if (_box != null && gr.transform.IsChildOf(_box)) continue;
                var r = WorldBounds(gr.rectTransform);
                if (r.width <= 0 || r.height <= 0 || r.width > screen.width * 0.8f || r.height > screen.height * 0.8f) continue;
                var area = r.width * r.height;
                if (area <= best) continue;
                best = area;
                bounds = r;
                _frameName = gr.gameObject.name;
            }
            return best > 0f;
        }

        private static string _frameName;

        /// <summary>The frame of the game's window found by Place, the box and the screen (tests).</summary>
        public static string PlaceInfo { get; private set; }
    }
}
