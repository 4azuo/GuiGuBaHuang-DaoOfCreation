using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// The arts of the player in a battle, at the right edge of the screen below the arrows of the game (option
    /// SkillForge.BattlePanel): one compact row per slot - martial art, spirit art, movement, ultimate, then the heart arts -
    /// its game icon at the edge, its name and state on its left (ready, its cooldown, sealed, out of control, MP short...:
    /// the reason a cast would be refused, ForgeBattle.Check). Only the mouse over a row shows the dark tip: what the art is
    /// (kind, realm, quality, damage of a cast, its stages with their numbers, statuses, flaws, MP, cooldown,
    /// trigger) with the icons of the game, its state and why. Its title folds / unfolds it. A canvas of its own, read every
    /// frame (the states every STATE_EVERY s).
    /// </summary>
    public static class BattlePanel
    {
        private const float ROW = 34f, ICON = 28f, WIDTH = 216f, TIP_WIDTH = 340f, STATE_EVERY = 0.2f;
        /// <summary>Top of the panel (share of the screen height from its bottom): below the arrows of the game at the edge.</summary>
        private const float TOP = 0.43f;
        /// <summary>Scale of UIIconTool.CreateMartialSkillIcon for ICON px (0.45 = 42 px).</summary>
        private const float ICON_SCALE = 0.3f;
        private const int NAME_CHARS = 22;

        private class Row
        {
            public string SoleId;
            public int Type;
            public RectTransform Rect;
            public Text Name, State;
            public string Tip = "";
        }

        private static GameObject _root;
        private static Canvas _canvas;
        private static RectTransform _panel, _tip;
        private static Text _title, _tipText;
        private static string _tipShown;
        private static readonly List<Row> _rows = new List<Row>();
        private static float _nextState;
        private static string _slotsKey;

        /// <summary>Tests: the row taken as under the mouse (its tip shown; null: the mouse).</summary>
        public static string HoverOverride { get; set; }
        /// <summary>Folded by its title (kept while the game runs).</summary>
        public static bool Folded { get; private set; }
        /// <summary>Shown now; rows; the row under the mouse (tests).</summary>
        public static bool Shown => _root != null && _root.activeSelf;
        public static int RowCount => _rows.Count;
        /// <summary>Drawn now (tests): shown and its canvas on (off under a window of the game).</summary>
        public static bool Drawn => Shown && _canvas != null && _canvas.enabled;
        public static string Hovered { get; private set; }
        /// <summary>The state text of each row (soleID -> text, tests).</summary>
        public static Dictionary<string, string> States => _rows.ToDictionary(x => x.SoleId, x => x.State?.text ?? "");
        public static string TipOf(string soleId) => _rows.FirstOrDefault(x => x.SoleId == soleId)?.Tip;

        /// <summary>Every frame: made in a battle (option on), its rows kept with the slots of the player, its states, the tip.</summary>
        public static void Update()
        {
            if (!ForgeFormula.Cfg.BattlePanel || ModBattleEvent.SceneBattle == null) { if (_root != null) Clear(); return; }
            UnitCtrlBase p;
            try { p = ModBattleEvent.PlayerUnit; } catch { p = null; }
            var w = g.world?.playerUnit;
            if (p == null || w == null || p.isDie) { if (_root != null) _root.SetActive(false); return; }
            var slots = Slots(w);
            var key = string.Join("|", slots.Select(x => x.Key));
            if (_root == null || key != _slotsKey) Make(w, slots, key);
            if (!_root.activeSelf) _root.SetActive(true);
            // not drawn under a window of the game (an overlay canvas is drawn over every window); its work goes on (tests)
            var shown = !ForgeUIHelper.GameWindowOverBattle();
            if (_canvas != null && _canvas.enabled != shown) _canvas.enabled = shown;
            // the title folds / unfolds
            var mouse = (Vector2)Input.mousePosition;
            if (Input.GetMouseButtonDown(0) && Over(_title.rectTransform, mouse)) SetFolded(!Folded);
            if (Time.unscaledTime >= _nextState)
            {
                _nextState = Time.unscaledTime + STATE_EVERY;
                foreach (var r in _rows) Refresh(p, w, r);
            }
            // the tip of the row under the mouse (only then the dark box)
            var over = Folded ? null : _rows.FirstOrDefault(r => HoverOverride != null ? r.SoleId == HoverOverride : Over(r.Rect, mouse));
            Hovered = over?.SoleId;
            _tip.gameObject.SetActive(over != null);
            if (over == null) { _tipShown = null; return; }
            if (_tipShown != over.Tip)
            {
                _tipShown = over.Tip;
                // a text with icons is shown by its TextMeshPro twin
                TextIconHelper.SetText(_tipText, over.Tip);
            }
            var twin = TextIconHelper.GetTwin(_tipText);
            var h = Math.Max(ROW, (twin != null && twin.gameObject.activeSelf ? twin.preferredHeight : _tipText.preferredHeight) + 14f);
            _tip.sizeDelta = new Vector2(TIP_WIDTH, h);
            // left of the panel, level with the row, kept on the screen
            var y = Mathf.Clamp(over.Rect.position.y, h / 2f + 4f, Screen.height - h / 2f - 4f);
            _tip.position = new Vector3(_panel.position.x - WIDTH - 6f - TIP_WIDTH / 2f, y, 0f);
        }

        /// <summary>Battle over: the panel removed.</summary>
        public static void Clear()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
            _canvas = null;
            _rows.Clear();
            _slotsKey = null;
            _tipShown = null;
            Hovered = null;
        }

        /// <summary>Folds / unfolds the panel (its title; tests).</summary>
        public static void SetFolded(bool folded)
        {
            Folded = folded;
            if (_root == null) return;
            foreach (var r in _rows) r.Rect.gameObject.SetActive(!folded);
            _panel.sizeDelta = new Vector2(WIDTH, 22f + (folded ? 0f : ROW * _rows.Count));
            _title.text = $"{GameTool.LS("doc_bp_title")} {(Folded ? "◂" : "▾")}";
        }

        /// <summary>The slots of the player: martial art, spirit art, movement, ultimate, then the heart arts (soleID -> kind).</summary>
        private static List<KeyValuePair<string, int>> Slots(WorldUnitBase w)
        {
            var rs = new List<KeyValuePair<string, int>>();
            var ud = w.data?.unitData;
            if (ud == null) return rs;
            void Add(string id, int type) { if (!string.IsNullOrEmpty(id) && rs.All(x => x.Key != id)) rs.Add(new KeyValuePair<string, int>(id, type)); }
            Add(ud.skillLeft, ForgeFormula.SKILL_LEFT);
            Add(ud.skillRight, ForgeFormula.SKILL_RIGHT);
            Add(ud.step, ForgeFormula.STEP);
            Add(ud.ultimate, ForgeFormula.ULTIMATE);
            if (ud.abilitys != null) foreach (var id in ud.abilitys) Add(id, ForgeFormula.ABILITY);
            return rs;
        }

        private static bool Over(RectTransform rt, Vector2 mouse) =>
            rt != null && rt.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rt, mouse, null);

        private static void Make(WorldUnitBase w, List<KeyValuePair<string, int>> slots, string key)
        {
            Clear();
            _slotsKey = key;
            _root = new GameObject("DOC_BattlePanel");
            UnityEngine.Object.DontDestroyOnLoad(_root);
            var canvas = _canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // over the blind overlay (50): the player still reads its arts
            canvas.sortingOrder = 55;
            // the panel: right edge, below the arrows of the game; a light shade only (the rows read on the battle)
            _panel = Box(_root.transform, "DOC_BattlePanelBox", new Color(0f, 0f, 0f, 0.25f));
            _panel.anchorMin = _panel.anchorMax = new Vector2(1f, TOP);
            _panel.pivot = new Vector2(1f, 1f);
            _panel.anchoredPosition = new Vector2(-4f, 0f);
            _title = Label(_panel, "DOC_BattlePanelTitle", new Vector2(0f, 0f), new Vector2(WIDTH - 6f, 22f), 12, TextAnchor.MiddleRight);
            for (var i = 0; i < slots.Count; i++)
            {
                var r = new Row { SoleId = slots[i].Key, Type = slots[i].Value };
                var go = new GameObject("DOC_BattlePanelRow");
                go.transform.SetParent(_panel, false);
                r.Rect = go.AddComponent<RectTransform>();
                r.Rect.anchorMin = r.Rect.anchorMax = new Vector2(0f, 1f);
                r.Rect.pivot = new Vector2(0f, 1f);
                r.Rect.sizeDelta = new Vector2(WIDTH, ROW);
                r.Rect.anchoredPosition = new Vector2(0f, -22f - ROW * i);
                // the game icon of the art, at the edge
                try
                {
                    var am = w.data.unitData.GetActionMartial(r.SoleId);
                    if (am != null)
                    {
                        var holder = new GameObject("DOC_BattlePanelIcon");
                        holder.transform.SetParent(r.Rect, false);
                        var hr = holder.AddComponent<RectTransform>();
                        hr.anchorMin = hr.anchorMax = new Vector2(1f, 0.5f);
                        hr.sizeDelta = new Vector2(ICON, ICON);
                        hr.anchoredPosition = new Vector2(-3f - ICON / 2f, 0f);
                        UIIconTool.CreateMartialSkillIcon(w, am, holder.transform, ICON_SCALE, true, false);
                    }
                }
                catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: battle panel icon {r.SoleId}: {ex.Message}"); }
                // its name and state on its left
                var textWidth = WIDTH - ICON - 12f;
                r.Name = Label(r.Rect, "DOC_BattlePanelName", new Vector2(2f, -1f), new Vector2(textWidth, 17f), 12, TextAnchor.MiddleRight);
                r.Name.fontStyle = FontStyle.Bold;
                r.Name.text = Short(Name(SkillForgeEvent.GetBook(r.SoleId), w, r.SoleId));
                r.State = Label(r.Rect, "DOC_BattlePanelState", new Vector2(2f, -17f), new Vector2(textWidth, 16f), 11, TextAnchor.MiddleRight);
                _rows.Add(r);
            }
            // the tip (only while the mouse is over a row)
            _tip = Box(_root.transform, "DOC_BattlePanelTip", new Color(0.04f, 0.04f, 0.06f, 0.92f));
            _tip.anchorMin = _tip.anchorMax = new Vector2(0f, 0f);
            _tip.pivot = new Vector2(0.5f, 0.5f);
            _tipText = Label(_tip, "DOC_BattlePanelTipText", Vector2.zero, new Vector2(TIP_WIDTH - 14f, 10f), 12, TextAnchor.UpperLeft);
            var tr = _tipText.rectTransform;
            tr.anchorMin = new Vector2(0f, 0f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.offsetMin = new Vector2(7f, 7f);
            tr.offsetMax = new Vector2(-7f, -7f);
            _tipText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _tipText.verticalOverflow = VerticalWrapMode.Overflow;
            _tip.gameObject.SetActive(false);
            _nextState = 0f;
            SetFolded(Folded);
        }

        private static string Short(string s) => string.IsNullOrEmpty(s) || s.Length <= NAME_CHARS ? s : s.Substring(0, NAME_CHARS - 1) + "…";

        private static RectTransform Box(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img.rectTransform;
        }

        private static Text Label(Transform parent, string name, Vector2 at, Vector2 size, int fontSize, TextAnchor anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = UISampleHelper.TextSample?.font ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            t.fontSize = fontSize;
            t.alignment = anchor;
            t.color = Color.white;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            // readable on any ground of the battle
            var o = go.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.85f);
            o.effectDistance = new Vector2(1f, -1f);
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = size;
            rt.anchoredPosition = at;
            return t;
        }

        // ------------------------------------------------------------------ states

        private const string GOOD = "#8fe08f", WAIT = "#d0d0d0", BAD = "#ff8a80", HEAD = "#f0c070", LABEL = "#d9c49a";

        /// <summary>The state of a row and its tip.</summary>
        private static void Refresh(UnitCtrlBase p, WorldUnitBase w, Row r)
        {
            try
            {
                var book = SkillForgeEvent.GetBook(r.SoleId);
                var forged = book != null && book.Stages.Count > 0 && book.MartialType != ForgeFormula.STEP;
                var game = forged ? null : GameSkill(p, r.SoleId);
                string state, reason = null;
                var why = forged ? ForgeBattle.Check(p, book, out var left) : GameCheck(p, r, game, out left);
                if (why != null)
                {
                    state = ForgeUIHelper.Paint(BAD, LocalTextHelper.LSF(why.Key.Replace("doc_skillforge_nocast_", "doc_bp_"), why.Args ?? new object[0]));
                    reason = LocalTextHelper.LSF(why.Key, new object[] { Name(book, w, r.SoleId) }.Concat(why.Args ?? new object[0]).ToArray());
                }
                else if (left > 0.05f) state = ForgeUIHelper.Paint(WAIT, LocalTextHelper.LSF("doc_bp_cd", left.ToString("0.0")));
                else if (r.Type == ForgeFormula.ABILITY && forged) state = ForgeUIHelper.Paint(GOOD, LocalTextHelper.LSF("doc_bp_waiting", SkillForgeEvent.TriggerName(book.Trigger)));
                else state = ForgeUIHelper.Paint(GOOD, GameTool.LS("doc_bp_ready"));
                if (r.State.text != state) r.State.text = state;
                r.Tip = forged ? ForgedTip(p, w, book, state, reason) : GameTip(p, w, r, game, state, reason);
            }
            catch (Exception ex)
            {
                r.State.text = "-";
                DebugHelper.WriteLine($"Dao Insight: battle panel {r.SoleId}: {ex.Message}");
            }
        }

        /// <summary>
        /// Why an art of the game (not forged) cannot be used now (null: it can): sealed (its slot, every art), out of control,
        /// MP short; <paramref name="left"/>: its cooldown left (s).
        /// </summary>
        private static ForgeBattle.Refusal GameCheck(UnitCtrlBase p, Row r, SkillDataAttack data, out float left)
        {
            left = 0f;
            if (ForgeBattle.SealedByGame(p, r.Type)) return new ForgeBattle.Refusal("doc_skillforge_nocast_sealed");
            if (ForgeStatuses.OutOfControl(p)) return new ForgeBattle.Refusal("doc_skillforge_nocast_noctrl");
            if (data == null) return null;
            left = Math.Max(0f, data.lastShotTime + data.cdTime - Time.time);
            var mp = data.mpCost?.value ?? 0;
            if (mp > 0 && p.data.mp < mp) return new ForgeBattle.Refusal("doc_skillforge_nocast_mp", mp, p.data.mp);
            return null;
        }

        /// <summary>Tests: the cooldown left of an art of the game of the unit (s), its last shot (Time.time) and its cooldown.</summary>
        public static float GameCooldown(UnitCtrlBase p, string soleId, out float lastShot, out float cooldown)
        {
            var d = GameSkill(p, soleId);
            lastShot = d?.lastShotTime ?? 0f;
            cooldown = d?.cdTime ?? 0f;
            return d == null ? 0f : Math.Max(0f, d.lastShotTime + d.cdTime - Time.time);
        }

        /// <summary>The attack of the game of a martial art of the unit (its cooldown, MP).</summary>
        private static SkillDataAttack GameSkill(UnitCtrlBase p, string soleId)
        {
            if (p?.skills == null) return null;
            foreach (var s in p.skills)
            {
                var d = s?.TryCast<SkillAttack>()?.data;
                if (d?.skillData?.data?.soleID == soleId) return d;
            }
            return null;
        }

        private static DataProps.MartialData Martial(WorldUnitBase w, string soleId)
        {
            try { return w.data.unitData.GetActionMartial(soleId)?.data?.To<DataProps.MartialData>(); } catch { return null; }
        }

        private static string Name(ForgedBook book, WorldUnitBase w, string soleId) =>
            book != null && !string.IsNullOrEmpty(book.Name) ? book.Name : Martial(w, soleId)?.martialInfo?.name ?? soleId;

        private static string Line(string icon, string label, object value) => $"{ForgeUIHelper.Icon(icon)} {ForgeUIHelper.Paint(LABEL, label)} <b>{value}</b>";

        /// <summary>A forged art: kind, realm, quality, damage of a cast, its stages with their numbers and statuses,
        /// flaws, MP, cooldown, trigger; its state and why.</summary>
        private static string ForgedTip(UnitCtrlBase p, WorldUnitBase w, ForgedBook b, string state, string reason) =>
            Finish(ForgedLines(w, b, p.data.maxMP.value), state, reason);

        /// <summary>
        /// What a forged art is, for a dark box (the tip of the panel, the tooltip of a book: BookTooltip): kind, realm,
        /// quality, damage of a cast, its stages with their numbers, statuses, flaws, MP (of <paramref name="maxMp"/>),
        /// cooldown, trigger of a heart art.
        /// </summary>
        public static List<string> ForgedLines(WorldUnitBase w, ForgedBook b, float maxMp)
        {
            var lines = new List<string>
            {
                $"{ForgeUIHelper.Icon(ForgeUIHelper.TypeIcon(b.MartialType))} <b>{ForgeUIHelper.Paint(HEAD, Name(b, w, b.SoleId))}</b>",
            };
            if (!string.IsNullOrEmpty(b.Desc)) lines.Add($"<i>{b.Desc}</i>");
            lines.Add(Line(ForgeUIHelper.TypeIcon(b.MartialType), GameTool.LS("doc_skillforge_martial_type"), SkillForgeEvent.TypeName(b.MartialType)));
            lines.Add($"{Line("jingli", GameTool.LS("doc_skillforge_realm"), b.Grade)}   {Line("huafu", GameTool.LS("doc_skillforge_quality"), b.Level)}");
            var budget = ForgeFormula.CastsStages(b.MartialType) ? SkillForgeEvent.PlayerBudget(b.MartialType, b.Level, b.Fused, b.Boosts, b.Grade) : 0L;
            if (budget > 0) lines.Add(Line("shanghaiweili", GameTool.LS("doc_bp_damage"), budget));
            // the stages: what they do, their hits, where
            var played = ForgeFormula.PlayedStages(b.Stages, b.Flaws);
            for (var i = 0; i < played.Count; i++)
            {
                var st = played[i];
                var numbers = st.DoesHit && budget > 0 ? LocalTextHelper.LSF("doc_skillforge_stage_numbers", ForgeFormula.PerHit(budget, played, st), st.ExpectedHits, SkillForgeEvent.AreaText(st)) : SkillForgeEvent.AreaText(st);
                lines.Add($"  {i + 1}. {SkillForgeEvent.StageText(st)}");
                lines.Add($"      {ForgeUIHelper.Paint(WAIT, numbers)}");
                if (st.Status != ForgeStatusEnum.None && st.DoesHit)
                    lines.Add($"      {ForgeUIHelper.Icon(ForgeUIHelper.StatusIcon(st.Status))} {ForgeUIHelper.Paint(WAIT, $"{ForgeUIHelper.StatusText(st)} {st.StatusChance}% {ForgeFormula.StatusSec(st):0.#} s{(ForgeFormula.Stacks(st) ? " +" : "")}")}");
            }
            if (b.Flaws != null && b.Flaws.Count > 0)
                foreach (var f in b.Flaws) lines.Add($"{ForgeUIHelper.Icon("huixin")} {ForgeUIHelper.Paint(BAD, ForgeUIHelper.FlawText(f))}: {ForgeUIHelper.Paint(WAIT, SkillForgeEvent.FlawDetail(f))}");
            var mp = ForgeFormula.TotalMpPercent(b.Boosts, b.Stages, b.ExtraMpPercent, b.Flaws);
            lines.Add($"{Line("lingli", GameTool.LS("doc_bp_mp_cast"), $"{mp}% ({Math.Ceiling(maxMp * mp / 100.0)})")}   {Line("jinenglengque", GameTool.LS("doc_bp_cooldown"), $"{(b.MartialType == ForgeFormula.ABILITY ? b.TriggerCooldown : ForgeFormula.BookCooldown(b)):0.#} s")}");
            if (b.MartialType == ForgeFormula.ABILITY)
                lines.Add(Line("gailv", GameTool.LS("doc_bp_trigger"), $"{SkillForgeEvent.TriggerName(b.Trigger)} ({b.TriggerChance}%)"));
            return lines;
        }

        /// <summary>An art of the game: kind, realm, quality, MP, cooldown; its state and why.</summary>
        private static string GameTip(UnitCtrlBase p, WorldUnitBase w, Row r, SkillDataAttack data, string state, string reason)
        {
            var md = Martial(w, r.SoleId);
            var lines = new List<string>
            {
                $"{ForgeUIHelper.Icon(ForgeUIHelper.TypeIcon(r.Type))} <b>{ForgeUIHelper.Paint(HEAD, Name(null, w, r.SoleId))}</b>",
                Line(ForgeUIHelper.TypeIcon(r.Type), GameTool.LS("doc_skillforge_martial_type"), SkillForgeEvent.TypeName(r.Type)),
            };
            if (md != null) lines.Add($"{Line("jingli", GameTool.LS("doc_skillforge_realm"), md.grade)}   {Line("huafu", GameTool.LS("doc_skillforge_quality"), md.martialInfo?.level ?? 0)}");
            if (data != null) lines.Add($"{Line("lingli", GameTool.LS("doc_bp_mp_cast"), data.mpCost?.value ?? 0)}   {Line("jinenglengque", GameTool.LS("doc_bp_cooldown"), $"{data.cdTime:0.#} s")}");
            return Finish(lines, state, reason);
        }

        /// <summary>The colors of the forge window (a light paper) made light for a dark box.</summary>
        public static string Darken(string text) =>
            text.Replace(ForgeUIHelper.TITLE, HEAD).Replace(ForgeUIHelper.LABEL, LABEL).Replace(ForgeUIHelper.GOOD, GOOD).Replace(ForgeUIHelper.BAD, BAD);

        /// <summary>A label and a value in the colors of the dark box.</summary>
        public static string DarkLine(string icon, string label, object value) => Line(icon, label, value);

        private static string Finish(List<string> lines, string state, string reason)
        {
            lines.Add("");
            lines.Add($"{ForgeUIHelper.Paint(LABEL, GameTool.LS("doc_bp_state"))} {state}");
            if (!string.IsNullOrEmpty(reason)) lines.Add(ForgeUIHelper.Paint(BAD, reason));
            return Darken(string.Join("\n", lines));
        }
    }
}
