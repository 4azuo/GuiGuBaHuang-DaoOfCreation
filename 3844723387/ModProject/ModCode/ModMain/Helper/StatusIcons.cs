using MOD_rLvJjS.Enum;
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
    /// The statuses of the mod in a battle as icons drawn like the game's own (UIIconEffectItem: a round dark icon, a green
    /// ring for the time left, the layers under it), option SkillForge.StatusIcons: each status of Dao Insight on a unit
    /// (ForgeStatuses.ShownOn) and the resistance of a stance (ForgeStatuses.WardOn) is a cell - its icon on a disc of its
    /// colour, the ring emptying as it runs out, its stacks. The rows copy the game's rows (their GridLayoutGroup: cell
    /// size, spacing): the player's at the height of the game's row (UIBattleInfoBase.Info.goEffectRoot, above the HP bar)
    /// but above the MP bar; each boss bar (several bosses: each bar matched to its boss by the HP it writes) at the height
    /// of the game's row under it (BossEffectRoot, on the left) but from the right end of the bar, as large as the game's
    /// icons there (Measure); the other units: a small row under the bar over their head (UnitCtrlBase.posiTop through
    /// the battle camera, a canvas of the mod). The mouse over a cell of the player or a boss names it. Statuses read every
    /// READ_EVERY s, the rows over the heads moved every frame.
    /// </summary>
    public static class StatusIcons
    {
        /// <summary>Cell when the game's row cannot be read, cell over a head, gap between cells (px).</summary>
        private const float CELL = 30f, SMALL = 18f, GAP = 2f, READ_EVERY = 0.15f;
        /// <summary>Most units with an overhead row at once (the nearest to the player first).</summary>
        private const int MAX_OVERHEAD = 12;
        /// <summary>Room of the row of the player / a boss (cells).</summary>
        private const int MAX_CELLS = 10;
        /// <summary>Margin of the icon in its cell (of its size): the game draws its icon a little inside its cell.</summary>
        private const float MARGIN = 0.065f;
        /// <summary>Overhead row: px under the head point of the unit (below the game's bar).</summary>
        private const float OVERHEAD_BELOW = 6f;
        /// <summary>The ring of the time left: the green of the game's ring (lvsehuan).</summary>
        private static readonly Color RING = new Color(0.36f, 0.86f, 0.33f, 1f);

        private class Cell
        {
            public RectTransform Rect;
            public Image Tint, Ring;
            public Text Icon, Count;
            public string Key, Tip;
            /// <summary>The longest time left seen since it was put (the ring: left / this).</summary>
            public float Full;
        }

        private class Row
        {
            public RectTransform Rect;
            public readonly List<Cell> Cells = new List<Cell>();
            public float Size;
            /// <summary>Overhead: its unit (moved every frame), seen at the last read.</summary>
            public UnitCtrlBase Unit;
            public bool Used;
            public int Shown => Cells.Count(c => c.Rect.gameObject.activeSelf);
        }

        private static GameObject _root;
        private static Canvas _canvas;
        private static RectTransform _tip;
        private static Text _tipText;
        private static Row _player;
        /// <summary>A row a boss bar of the game shows (its item under goBossRoot), its boss.</summary>
        private static readonly Dictionary<IntPtr, Row> _bosses = new Dictionary<IntPtr, Row>();
        /// <summary>Size of the game's drawn icon / ours (the game scales its icons in a boss bar), by kind of row: the
        /// last measured on an icon of the game, kept for the rows where the game shows none.</summary>
        private static float _playerScale = 1f, _bossScale = BOSS_SCALE;
        /// <summary>The scale of a boss row before an icon of the game was measured (31 of 35 px seen).</summary>
        private const float BOSS_SCALE = 0.88f;
        private static readonly Dictionary<IntPtr, Row> _overhead = new Dictionary<IntPtr, Row>();
        private static readonly List<ForgeStatuses.Shown> _shown = new List<ForgeStatuses.Shown>();
        private static float _nextRead;
        private static Sprite _disc, _ring;

        /// <summary>Tests: cells shown by row (player / boss / overhead units), the rows of the player and the boss, the tip shown.</summary>
        public static int PlayerCells => Alive(_player) && _player.Rect.gameObject.activeInHierarchy ? _player.Shown : 0;
        public static int BossCells => Alive(FirstBoss) && FirstBoss.Rect.gameObject.activeInHierarchy ? FirstBoss.Shown : 0;
        private static Row FirstBoss => _bosses.Values.FirstOrDefault(Alive);
        /// <summary>Tests: the rows of the boss bars shown: the boss, its cells, the bar (its item of goBossRoot).</summary>
        public static List<KeyValuePair<UnitCtrlBase, KeyValuePair<int, Transform>>> BossRows =>
            _bosses.Values.Where(r => Alive(r) && r.Rect.gameObject.activeInHierarchy).Select(r => new KeyValuePair<UnitCtrlBase, KeyValuePair<int, Transform>>(r.Unit, new KeyValuePair<int, Transform>(r.Shown, r.Rect.parent))).ToList();
        /// <summary>Tests: the scale of the boss rows (the game's icon in a boss bar measured / ours).</summary>
        public static float BossScale => _bossScale;
        public static int OverheadRows => _overhead.Values.Count(r => Alive(r) && r.Rect.gameObject.activeSelf);
        /// <summary>Its own canvas drawn now (tests): off under a window of the game.</summary>
        public static bool Drawn => _root != null && _root.activeSelf && _canvas != null && _canvas.enabled;
        public static RectTransform PlayerRow => Alive(_player) ? _player.Rect : null;
        public static RectTransform BossRow => FirstBoss?.Rect;
        /// <summary>Tests: the size of the cells of the player's row (the game's cell size).</summary>
        public static float PlayerCellSize => Alive(_player) ? _player.Size : 0f;
        public static string TipShown => _tip != null && _tip.gameObject.activeSelf ? _tipText.text : null;
        /// <summary>Tests: why the last read showed no overhead row (no camera, unit off the screen...).</summary>
        public static string OverheadNote { get; private set; } = "";

        /// <summary>Every frame of a battle.</summary>
        public static void Update()
        {
            if (!ForgeFormula.Cfg.StatusIcons || ModBattleEvent.SceneBattle == null) { if (_root != null) Clear(); return; }
            if (_root == null) Make();
            // not drawn under a window of the game (an overlay canvas is drawn over every window); its work goes on (tests)
            var shown = !ForgeUIHelper.GameWindowOverBattle();
            if (_canvas != null && _canvas.enabled != shown) _canvas.enabled = shown;
            if (Time.unscaledTime >= _nextRead)
            {
                _nextRead = Time.unscaledTime + READ_EVERY;
                try { Read(); }
                catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: status icons: {ex.Message}"); }
            }
            PlaceOverhead();
            Hover();
        }

        /// <summary>Battle over: the icons removed (also the rows put in the game's panels).</summary>
        public static void Clear()
        {
            foreach (var r in _bosses.Values.Concat(new[] { _player }))
                if (Alive(r)) UnityEngine.Object.Destroy(r.Rect.gameObject);
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
            _canvas = null;
            _player = null;
            _bosses.Clear();
            _overhead.Clear();
        }

        private static void Make()
        {
            Clear();
            _root = new GameObject("DOC_StatusIcons");
            UnityEngine.Object.DontDestroyOnLoad(_root);
            var canvas = _canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // under the arts panel (55) and over the blind overlay (50)
            canvas.sortingOrder = 54;
            _tip = Box(_root.transform, "DOC_StatusIconsTip", null, new Color(0.04f, 0.04f, 0.06f, 0.92f));
            _tip.anchorMin = _tip.anchorMax = Vector2.zero;
            _tip.pivot = new Vector2(0.5f, 0f);
            _tipText = Label(_tip, "DOC_StatusIconsTipText", 12, TextAnchor.MiddleCenter);
            Fit(_tipText.rectTransform, new Vector2(6f, 3f), new Vector2(-6f, -3f));
            _tip.gameObject.SetActive(false);
            _nextRead = 0f;
        }

        /// <summary>The rows filled: the player, the boss of the bar, the other units with a status.</summary>
        private static void Read()
        {
            UnitCtrlBase p;
            try { p = ModBattleEvent.PlayerUnit; } catch { p = null; }
            var info = g.ui.GetUI<UIBattleInfo>(UIType.BattleInfo)?.uiInfo;

            // the player: the game's row (above the HP bar) moved over the MP bar
            var mp = info?.sliMP != null && info.sliMP.gameObject.activeInHierarchy ? info.sliMP.GetComponent<RectTransform>() : null;
            var hp = info?.sliHP != null ? info.sliHP.GetComponent<RectTransform>() : null;
            var gameRow = info?.goEffectRoot != null ? info.goEffectRoot.GetComponent<RectTransform>() : null;
            var shownPlayer = false;
            if (p != null && !p.isDie && mp != null)
            {
                _player = BesideGameRow(_player, gameRow, mp, "DOC_StatusIconsPlayer", false);
                _playerScale = Measure(gameRow, _player, _playerScale);
                if (gameRow != null && hp != null)
                    // the game's row is over the left end of the HP bar: ours over the left end of the MP bar, its top at
                    // the top of the game's row
                    Align(_player.Rect, 1, Corner(gameRow, 1) + new Vector3(Corner(mp, 0).x - Corner(hp, 0).x, 0f, 0f));
                shownPlayer = Fill(_player, p);
            }
            if (Alive(_player)) _player.Rect.gameObject.SetActive(shownPlayer);

            // each boss bar: the game's row under it (on the left) mirrored to the right end of the bar
            var bars = BossBars(info);
            foreach (var r in _bosses.Values) r.Used = false;
            foreach (var b in bars)
            {
                _bosses.TryGetValue(b.Item.Pointer, out var row);
                row = BesideGameRow(row, b.GameRow, b.Bar, "DOC_StatusIconsBoss", true);
                _bosses[b.Item.Pointer] = row;
                row.Unit = b.Boss;
                row.Used = true;
                _bossScale = Measure(b.GameRow, row, _bossScale);
                if (b.GameRow != null)
                    // its top right corner: the top of the game's row, the right end of the bar
                    Align(row.Rect, 2, new Vector3(Corner(b.Bar, 2).x, Corner(b.GameRow, 1).y, Corner(b.GameRow, 1).z));
                row.Rect.gameObject.SetActive(Fill(row, b.Boss));
            }
            foreach (var key in _bosses.Keys.ToList())
            {
                var r = _bosses[key];
                if (r.Used) continue;
                if (Alive(r)) UnityEngine.Object.Destroy(r.Rect.gameObject);
                _bosses.Remove(key);
            }

            // the other units with a status: the nearest to the player
            foreach (var r in _overhead.Values) r.Used = false;
            var me = p != null && ForgeBattle.TryPos(p, out var mpos) ? mpos : Vector2.zero;
            var near = new List<KeyValuePair<UnitCtrlBase, float>>();
            foreach (var u in ForgeBattle.Units())
            {
                if (u == null || u.isDie || p != null && u.Pointer == p.Pointer || bars.Any(b => b.Boss.Pointer == u.Pointer)) continue;
                if (!ForgeStatuses.Has(u) && ForgeStatuses.WardOn(u, out _) == 0) continue;
                if (!ForgeBattle.TryPos(u, out var pos)) continue;
                near.Add(new KeyValuePair<UnitCtrlBase, float>(u, (pos - me).sqrMagnitude));
            }
            foreach (var kv in near.OrderBy(x => x.Value).Take(MAX_OVERHEAD))
            {
                var u = kv.Key;
                if (!_overhead.TryGetValue(u.Pointer, out var row))
                {
                    _overhead[u.Pointer] = row = NewRow(_root.transform, "DOC_StatusIconsUnit", SMALL);
                    // pixels of the screen from its bottom left
                    row.Rect.anchorMin = row.Rect.anchorMax = row.Rect.pivot = Vector2.zero;
                    row.Rect.sizeDelta = new Vector2(SMALL, SMALL);
                }
                row.Unit = u;
                row.Used = Fill(row, u);
            }
            foreach (var key in _overhead.Keys.ToList())
            {
                var r = _overhead[key];
                if (r.Used) continue;
                // a unit gone: its row removed; one without status: hidden
                if (r.Unit == null || r.Unit.isDie || !ForgeBattle.Units().Any(u => u != null && u.Pointer == key))
                {
                    UnityEngine.Object.Destroy(r.Rect.gameObject);
                    _overhead.Remove(key);
                }
                else r.Rect.gameObject.SetActive(false);
            }
        }

        /// <summary>A corner of a rect in the world (0 bottom left, 1 top left, 2 top right, 3 bottom right).</summary>
        private static Vector3 Corner(RectTransform rt, int i)
        {
            // UIHelper: an array of the game (a managed array passed to the game gets nothing back)
            return UIHelper.GetWorldCorners(rt)[i];
        }

        /// <summary>The rect moved so that its corner <paramref name="corner"/> is on the point (world).</summary>
        private static void Align(RectTransform rt, int corner, Vector3 point)
        {
            var c = Corner(rt, corner);
            rt.position += new Vector3(point.x - c.x, point.y - c.y, 0f);
        }

        /// <summary>Every frame: the rows over the heads follow their units (the battle camera: Camera.main is another one).</summary>
        private static void PlaceOverhead()
        {
            if (_overhead.Count == 0) return;
            Camera cam = null;
            try { cam = BattleSceneHelper.CameraCtrl?.ca ?? Camera.main; } catch { }
            if (cam == null) { OverheadNote = "no battle camera"; return; }
            foreach (var r in _overhead.Values)
            {
                if (!r.Used || r.Unit == null) continue;
                Vector3 world;
                try { world = r.Unit.posiTop != null ? r.Unit.posiTop.position : r.Unit.transform.position + Vector3.up * 1.5f; }
                catch { r.Rect.gameObject.SetActive(false); continue; }
                var sp = cam.WorldToScreenPoint(world);
                var on = sp.z >= 0f && sp.x >= 0f && sp.y >= 0f && sp.x <= Screen.width && sp.y <= Screen.height;
                if (!on) OverheadNote = $"off the screen ({sp.x:0}, {sp.y:0})";
                if (r.Rect.gameObject.activeSelf != on) r.Rect.gameObject.SetActive(on);
                if (!on) continue;
                // centred under the head point
                var width = r.Shown * (SMALL + GAP) - GAP;
                r.Rect.anchoredPosition = new Vector2(sp.x - width / 2f, sp.y - OVERHEAD_BELOW - SMALL);
            }
        }

        /// <summary>A boss bar of the game: its item (under goBossRoot), its HP bar, the game's row of icons under it
        /// (BossEffectRoot), its boss.</summary>
        private class BossBar
        {
            public Transform Item;
            public RectTransform Bar, GameRow;
            public UnitCtrlBase Boss;
        }

        /// <summary>
        /// The boss bars the game shows at the top, each with its boss: the boss whose HP the bar writes (TextBOSSHP
        /// "hp/max", its digits; two of the same HP: either), else the next boss of the battle not taken.
        /// </summary>
        private static List<BossBar> BossBars(UIBattleInfoBase.Info info)
        {
            var rs = new List<BossBar>();
            var root = info?.goBossRoot;
            if (root == null || !root.activeInHierarchy) return rs;
            var bosses = ForgeBattle.Units().Where(u => u != null && !u.isDie && CUnitHelper.IsBoss(u)).ToList();
            var free = new List<BossBar>();
            for (var i = 0; i < root.transform.childCount; i++)
            {
                var item = root.transform.GetChild(i);
                if (!item.gameObject.activeInHierarchy) continue;
                var hp = item.GetComponentsInChildren<Slider>(false).FirstOrDefault();
                if (hp == null) continue;
                var b = new BossBar { Item = item, Bar = hp.GetComponent<RectTransform>(), GameRow = item.Find("BossEffectRoot")?.GetComponent<RectTransform>() };
                var hpText = Digits(TextOf(item, "TextBOSSHP"));
                b.Boss = bosses.FirstOrDefault(u => hpText.Length > 0 && hpText == Digits($"{u.data.hp}/{u.data.maxHP.value}"));
                if (b.Boss != null) bosses.Remove(b.Boss);
                else free.Add(b);
                rs.Add(b);
            }
            foreach (var b in free) { b.Boss = bosses.FirstOrDefault(); if (b.Boss != null) bosses.Remove(b.Boss); }
            rs.RemoveAll(b => b.Boss == null);
            return rs;
        }

        private static string TextOf(Transform item, string name)
        {
            foreach (var t in item.GetComponentsInChildren<Text>(false))
                if (t.name == name) return t.text ?? "";
            return "";
        }

        private static string Digits(string s) => new string((s ?? "").Where(char.IsDigit).ToArray());

        /// <summary>
        /// The scale of a row so its icons are drawn as large as the game's in the same place (the game scales its icons in
        /// a boss bar): the ring of one of its icons (UIIconEffectItem, goUI/imgCD) measured against ours; none shown:
        /// the last measured.
        /// </summary>
        private static float Measure(RectTransform gameRow, Row row, float last)
        {
            var scale = last;
            try
            {
                var cd = gameRow == null ? null : gameRow.GetComponentsInChildren<Image>(false).FirstOrDefault(x => x.name == "G:imgCD");
                if (cd != null)
                {
                    var game = Corner(cd.rectTransform, 2).x - Corner(cd.rectTransform, 0).x;
                    // ours at scale 1: the ring of a cell (its margins off), in the parent's units
                    var ours = row.Size * (1f - 2f * MARGIN) * row.Rect.parent.lossyScale.x;
                    if (game > 0f && ours > 0f) scale = Mathf.Clamp(game / ours, 0.5f, 1.5f);
                }
            }
            catch { }
            if (Math.Abs(row.Rect.localScale.x - scale) > 0.005f) row.Rect.localScale = new Vector3(scale, scale, 1f);
            return scale;
        }

        /// <summary>
        /// A row of the player / a boss beside a row of the game (made again when that row changed or is gone): in the same
        /// parent, one line of the game's cell size and spacing, filled from the right for a boss (placed by Read: Align). No
        /// row of the game: a child of the bar, cells of CELL px.
        /// </summary>
        private static Row BesideGameRow(Row row, RectTransform gameRow, RectTransform bar, string name, bool fromRight)
        {
            var parent = gameRow != null ? gameRow.parent : bar;
            if (Alive(row) && row.Rect.parent == parent) return row;
            if (Alive(row)) UnityEngine.Object.Destroy(row.Rect.gameObject);
            var grid0 = gameRow?.GetComponent<GridLayoutGroup>();
            var size = grid0 != null && grid0.cellSize.x > 4f ? grid0.cellSize.x : CELL;
            row = NewRow(parent, name, size);
            var rt = row.Rect;
            var cellH = grid0 != null && grid0.cellSize.y > 4f ? grid0.cellSize.y : size;
            var spacing = grid0 != null ? grid0.spacing : new Vector2(GAP, GAP);
            // one line (the game's row may be a column one cell wide), room for MAX_CELLS; placed by a corner (Align)
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = fromRight ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(MAX_CELLS * (size + spacing.x), cellH);
            // over the game's row and its parent's other parts
            if (gameRow != null) rt.SetSiblingIndex(gameRow.GetSiblingIndex() + 1);
            else
            {
                rt.anchorMin = rt.anchorMax = fromRight ? new Vector2(1f, 0f) : new Vector2(0f, 1f);
                rt.anchoredPosition = fromRight ? new Vector2(0f, -GAP) : new Vector2(0f, cellH + 28f);
            }
            var grid = rt.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(size, cellH);
            grid.spacing = spacing;
            grid.startCorner = fromRight ? GridLayoutGroup.Corner.UpperRight : GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = fromRight ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
            grid.constraintCount = 1;
            return row;
        }

        private static bool Alive(Row r)
        {
            try { return r != null && r.Rect != null && r.Rect.gameObject != null; }
            catch { return false; }
        }

        /// <summary>A row filled with the statuses of a unit (false: none).</summary>
        private static bool Fill(Row row, UnitCtrlBase u)
        {
            ForgeStatuses.ShownOn(u, _shown);
            var n = 0;
            foreach (var s in _shown.OrderBy(x => (int)x.Status).ThenBy(x => (int)x.Seal))
                Put(row, n++, $"{s.Status}/{s.Seal}", ForgeUIHelper.StatusIcon(s.Status), ColorOf(s.Status), s.Left, s.Stacks,
                    s.Status == ForgeStatusEnum.Seal && s.Seal != ForgeSealEnum.All ? $"{ForgeUIHelper.StatusText(s.Status)} ({ForgeUIHelper.SealText(s.Seal)})" : ForgeUIHelper.StatusText(s.Status));
            var ward = ForgeStatuses.WardOn(u, out var wardLeft);
            if (ward > 0)
                Put(row, n++, "ward", "huxin", new Color(0.85f, 0.7f, 0.2f), wardLeft, 0, LocalTextHelper.LSF("doc_si_resist", ward));
            for (var i = n; i < row.Cells.Count; i++)
                if (row.Cells[i].Rect.gameObject.activeSelf) row.Cells[i].Rect.gameObject.SetActive(false);
            if (n > 0 && !row.Rect.gameObject.activeSelf) row.Rect.gameObject.SetActive(true);
            return n > 0;
        }

        private static void Put(Row row, int i, string key, string icon, Color color, float left, int stacks, string name)
        {
            while (row.Cells.Count <= i) row.Cells.Add(NewCell(row));
            var c = row.Cells[i];
            // over a head: placed here (the player's and a boss's rows: their grid)
            if (row.Rect.GetComponent<GridLayoutGroup>() == null) c.Rect.anchoredPosition = new Vector2((row.Size + GAP) * i, 0f);
            if (!c.Rect.gameObject.activeSelf) c.Rect.gameObject.SetActive(true);
            if (c.Key != key)
            {
                c.Key = key;
                c.Full = 0f;
                c.Tint.color = new Color(color.r, color.g, color.b, 0.6f);
                TextIconHelper.SetText(c.Icon, ForgeUIHelper.Icon(icon));
            }
            // the ring: the time left of the longest seen (renewed: full again)
            if (left > c.Full + 0.05f) c.Full = left;
            c.Ring.fillAmount = c.Full > 0f ? Mathf.Clamp01(left / c.Full) : 0f;
            // the layers under it, as the game's
            var count = stacks > 1 ? stacks.ToString() : "";
            if (c.Count.text != count) c.Count.text = count;
            c.Tip = stacks > 1 ? $"{name} ×{stacks} · {left:0.0} s" : $"{name} · {left:0.0} s";
        }

        /// <summary>The name of the cell under the mouse (player and boss rows: in the game's canvas), over the mouse.</summary>
        private static void Hover()
        {
            var mouse = (Vector2)Input.mousePosition;
            Cell over = null;
            foreach (var r in new[] { _player }.Concat(_bosses.Values))
            {
                if (!Alive(r) || !r.Rect.gameObject.activeInHierarchy) continue;
                var cam = CameraOf(r.Rect);
                over = r.Cells.FirstOrDefault(c => c.Rect.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(c.Rect, mouse, cam));
                if (over != null) break;
            }
            _tip.gameObject.SetActive(over != null);
            if (over == null) return;
            if (_tipText.text != over.Tip) _tipText.text = over.Tip;
            var w = _tipText.preferredWidth + 14f;
            _tip.sizeDelta = new Vector2(w, 22f);
            _tip.anchoredPosition = new Vector2(Mathf.Clamp(mouse.x, w / 2f + 4f, Screen.width - w / 2f - 4f), Math.Min(mouse.y + 18f, Screen.height - 26f));
        }

        /// <summary>The camera a canvas of the game draws with (null: an overlay).</summary>
        private static Camera CameraOf(Transform t)
        {
            var canvas = t.GetComponentInParent<Canvas>();
            return canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }

        /// <summary>The colour of a status (the disc under its icon): told apart when two share an icon.</summary>
        public static Color ColorOf(ForgeStatusEnum s)
        {
            switch (s)
            {
                case ForgeStatusEnum.Burn: return new Color(0.9f, 0.35f, 0.1f);
                case ForgeStatusEnum.Poison: return new Color(0.35f, 0.7f, 0.2f);
                case ForgeStatusEnum.Bleed: return new Color(0.75f, 0.1f, 0.15f);
                case ForgeStatusEnum.Chill: return new Color(0.4f, 0.7f, 0.95f);
                case ForgeStatusEnum.Freeze: return new Color(0.75f, 0.95f, 1f);
                case ForgeStatusEnum.Paralyze: return new Color(0.65f, 0.45f, 0.95f);
                case ForgeStatusEnum.Stun: return new Color(0.85f, 0.75f, 0.3f);
                case ForgeStatusEnum.ArmorBreak: return new Color(0.6f, 0.45f, 0.3f);
                case ForgeStatusEnum.Weaken: return new Color(0.5f, 0.5f, 0.55f);
                case ForgeStatusEnum.Knockback: return new Color(0.5f, 0.85f, 0.75f);
                case ForgeStatusEnum.Seal: return new Color(0.3f, 0.35f, 0.8f);
                case ForgeStatusEnum.Root: return new Color(0.45f, 0.35f, 0.15f);
                case ForgeStatusEnum.Blind: return new Color(0.15f, 0.15f, 0.2f);
                default: return new Color(0.4f, 0.4f, 0.4f);
            }
        }

        private static Row NewRow(Transform parent, string name, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            go.SetActive(false);
            return new Row { Rect = rt, Size = size };
        }

        /// <summary>A cell as the game's (UIIconEffectItem): a dark disc, a disc of the status's colour with its icon, the
        /// green ring of the time left around it, the layers at its bottom.</summary>
        private static Cell NewCell(Row row)
        {
            Sprites();
            var s = row.Size;
            // the game draws its icon a little inside its cell (37 of 50 px measured: rows of the player / a boss)
            var m = s * (s >= CELL ? MARGIN : 0.04f);
            var c = new Cell { Rect = Box(row.Rect, "DOC_StatusIcon", null, new Color(0f, 0f, 0f, 0f)) };
            c.Rect.anchorMin = c.Rect.anchorMax = c.Rect.pivot = Vector2.zero;
            c.Rect.sizeDelta = new Vector2(s, s);
            var back = Box(c.Rect, "DOC_StatusIconBack", _disc, new Color(0.05f, 0.05f, 0.07f, 0.9f));
            Fit(back, new Vector2(m, m), new Vector2(-m, -m));
            // the icon fills the ring, as the game's
            var tint = Box(c.Rect, "DOC_StatusIconTint", _disc, Color.white);
            var t = m + (s - 2f * m) * 0.07f;
            Fit(tint, new Vector2(t, t), new Vector2(-t, -t));
            c.Tint = tint.GetComponent<Image>();
            var ring = Box(c.Rect, "DOC_StatusIconRing", _ring, RING);
            Fit(ring, new Vector2(m, m), new Vector2(-m, -m));
            c.Ring = ring.GetComponent<Image>();
            c.Ring.type = Image.Type.Filled;
            c.Ring.fillMethod = Image.FillMethod.Radial360;
            c.Ring.fillOrigin = (int)Image.Origin360.Top;
            c.Ring.fillClockwise = false;
            c.Icon = Label(c.Rect, "DOC_StatusIconIcon", Mathf.RoundToInt((s - 2f * m) * 0.55f), TextAnchor.MiddleCenter);
            Fit(c.Icon.rectTransform, Vector2.zero, Vector2.zero);
            // the layers at the bottom inside the icon, as the game's
            c.Count = Label(c.Rect, "DOC_StatusIconCount", Mathf.Max(8, Mathf.RoundToInt((s - 2f * m) * 0.4f)), TextAnchor.LowerCenter);
            Fit(c.Count.rectTransform, new Vector2(0f, m - s * 0.02f), Vector2.zero);
            return c;
        }

        /// <summary>The round pictures of the cells (drawn once, kept for every battle).</summary>
        private static void Sprites()
        {
            if (_disc == null) _disc = Round(64, 0f);
            if (_ring == null) _ring = Round(64, 0.84f);
        }

        /// <summary>A white disc (inner 0) or ring (inner: its hole, of the radius), smooth edges.</summary>
        private static Sprite Round(int px, float inner)
        {
            var tex = new Texture2D(px, px, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var r = px / 2f;
            var pixels = new Color32[px * px];
            for (var y = 0; y < px; y++)
                for (var x = 0; x < px; x++)
                {
                    var d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r)) / r;
                    var a = Mathf.Clamp01((1f - d) * r);
                    if (inner > 0f) a = Mathf.Min(a, Mathf.Clamp01((d - inner) * r));
                    pixels[y * px + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            var sp = Sprite.Create(tex, new Rect(0, 0, px, px), new Vector2(0.5f, 0.5f), 100f);
            sp.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return sp;
        }

        private static void Fit(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = min;
            rt.offsetMax = max;
        }

        private static RectTransform Box(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            if (sprite != null) img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img.rectTransform;
        }

        private static Text Label(Transform parent, string name, int fontSize, TextAnchor anchor)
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
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var o = go.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.9f);
            o.effectDistance = new Vector2(1f, -1f);
            return t;
        }
    }
}
