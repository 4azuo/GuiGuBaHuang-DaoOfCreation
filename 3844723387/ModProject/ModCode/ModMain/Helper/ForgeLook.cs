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
    /// The look shared by the windows of Dao of Creation (Dao Insight, Arts Fusion, art library), on the colours of ModLib's
    /// PanelKit: the picture of the window (WindowTheme), a rail of its pages, cards behind the columns, flat list rows, section titles
    /// with a line, striped rows, a progress bar. Everything drawn here lies under the controls (added before them) and
    /// never catches the clicks, but the rows (buttons) and the rail.
    /// </summary>
    public static class ForgeLook
    {
        public static Color EDGE => new Color(0.42f, 0.30f, 0.17f, 0.45f);
        /// <summary>The paper of a card: the painting of the window fades under the texts.</summary>
        public static Color PAPER => new Color(0.88f, 0.83f, 0.74f, 0.62f);
        public static Color ROW_BACK => new Color(0.55f, 0.42f, 0.25f, 0.22f);
        public static Color ROW_ON => new Color(0.90f, 0.66f, 0.18f, 0.45f);
        /// <summary>Space between the edge of a flat row and its text.</summary>
        public const float ROW_PAD = 10f;

        /// <summary>The picture of the window in place of the parchment of the game (called once the window is made).</summary>
        public static void Theme(WindowTheme theme) => WindowThemeHelper.Decorate(theme);

        /// <summary>The first line of the windows with a rail: the row of the old tabs is given to the content.</summary>
        public const float TOP_UP = 24f;
        /// <summary>The line of the title of the window, above the content of a window with a rail (Dao Essence, "?").</summary>
        public const float HEAD_Y = 11f;

        /// <summary>
        /// The pages of a window in a rail left of it (as the manuals), in place of tabs: a row a page, its title whole; a
        /// click runs <paramref name="show"/> with its index. The window chooses the row of the page it shows (Select).
        /// </summary>
        public static UISideRail Rail(UICustomBase ui, string title, IEnumerable<string> names, Action<int> show)
        {
            var rail = UISideRail.Attach(ui, title);
            rail.SetItems(names.Select(n => new UISideRail.Entry(n)).ToList(), show);
            return rail;
        }

        /// <summary>A card (background, thin edges) by its top left corner: the edges follow the item (moved, hidden).</summary>
        public static UIItemImage Card(UICustomBase ui, float left, float top, float width, float height)
        {
            var card = UIPanelHelper.Box(ui, left, top, width, height, PAPER);
            AddEdge(card, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -1.5f), Vector2.zero);
            AddEdge(card, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 1.5f));
            AddEdge(card, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(1.5f, 0f));
            AddEdge(card, new Vector2(1f, 0f), Vector2.one, new Vector2(-1.5f, 0f), Vector2.zero);
            return card;
        }

        private static void AddEdge(UIItemImage card, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
        {
            var go = new GameObject("DOC_CardEdge");
            go.transform.SetParent(card.Item.transform, false);
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            img.color = EDGE;
            var rt = img.rectTransform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offMin;
            rt.offsetMax = offMax;
        }

        /// <summary>
        /// A button made flat (no ink frame): a coloured rectangle, darker under the mouse, its text left aligned from
        /// ROW_PAD (<paramref name="textLeft"/>: more) or centred. Its size is set here (not with Size after).
        /// </summary>
        public static UIItemButton Flat(UIItemButton b, float width, float height, bool center = false, float textLeft = 0f)
        {
            b.Size(width, height);
            var back = b.Item.image;
            foreach (var img in b.Item.GetComponentsInChildren<Image>(true))
                if (back == null || img.GetInstanceID() != back.GetInstanceID()) img.enabled = false;
            if (back != null)
            {
                back.sprite = null;
                back.color = ROW_BACK;
            }
            b.Item.transition = Selectable.Transition.ColorTint;
            var c = b.Item.colors;
            c.normalColor = new Color(1f, 1f, 1f, 0.6f);
            c.highlightedColor = Color.white;
            c.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            c.selectedColor = c.normalColor;
            c.colorMultiplier = 1f;
            b.Item.colors = c;
            var label = b.ButtonLabel;
            if (label == null) return b;
            b.Align(center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
            if (center) return b;
            // the text kept inside the rectangle: its TextMeshPro twin fills the rect of the label
            var rt = label.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width - 2f * ROW_PAD - textLeft, height);
            rt.anchoredPosition = new Vector2(textLeft / 2f, 0f);
            return b;
        }

        /// <summary>The colours of a flat row: chosen (gold, dark red text) or not.</summary>
        public static void Choose(UIItemButton b, bool on, int size, Color? text = null)
        {
            if (b.Item.image != null) b.Item.image.color = on ? ROW_ON : ROW_BACK;
            b.Format(on ? PanelKit.TITLE : text ?? PanelKit.TEXT, size);
        }

        /// <summary>
        /// A block of text kept inside its rectangle: the largest font from <paramref name="size"/> down to 10 whose lines,
        /// wrapped, fit its height (or <paramref name="height"/>).
        /// </summary>
        public static void Fit(UIItemText t, int size, float height = 0f)
        {
            if (t == null) return;
            var rect = t.Item.rectTransform.rect;
            if (height <= 0f) height = rect.height;
            for (var s = size; s >= 10; s--)
            {
                t.Format(Color.black, s);
                var twin = TextIconHelper.GetTwin(t.Item);
                var needs = twin != null && twin.gameObject.activeSelf ? twin.GetPreferredValues(twin.text, rect.width, 0f).y : t.Item.preferredHeight;
                if (needs <= height) return;
            }
        }

        /// <summary>A section title that can be moved and hidden: icon and title, a line under it.</summary>
        public class Section
        {
            private readonly UIItemText _text;
            private readonly UIItemImage _line;
            private readonly float _left, _width;

            /// <summary><paramref name="add"/>: registers an item in its page.</summary>
            public Section(UICustomBase ui, float left, float width, string title, Action<UIItemBase> add)
            {
                _left = left;
                _width = width;
                _line = ui.AddRect(left + width / 2f, 0f, width, 2f, PanelKit.LINE);
                _text = ui.AddText(left + width / 2f, 0f, "");
                _text.Align(TextAnchor.MiddleLeft).Format(PanelKit.TITLE, 15);
                _text.Item.Size(width - 8f, 28f);
                _text.Set(title);
                add(_line);
                add(_text);
            }

            public void Active(bool on) { _text.Active(on); _line.Active(on); }

            /// <summary>Placed at y (the middle of its text), in a row of this height (the line at its bottom).</summary>
            public void Pos(float y, float row)
            {
                _text.Pos(_left + _width / 2f, y);
                _line.Pos(_left + _width / 2f, y - row / 2f + 1f);
            }
        }

        /// <summary>Stripes under the rows of a form: a pool of rectangles, every other row painted.</summary>
        public class Stripes
        {
            private readonly List<UIItemImage> _pool = new List<UIItemImage>();
            private readonly float _center;
            private readonly float _width;
            private int _used;

            public Stripes(UICustomBase ui, float left, float width, int count, Action<UIItemBase> add)
            {
                _center = left + width / 2f;
                _width = width;
                for (var i = 0; i < count; i++)
                {
                    var s = ui.AddRect(_center, 0f, width, 10f, PanelKit.CARD);
                    _pool.Add(s);
                    add(s);
                }
            }

            /// <summary>Every stripe hidden (before the rows are placed again).</summary>
            public void Clear()
            {
                _used = 0;
                foreach (var s in _pool) s.Active(false);
            }

            /// <summary>The rows from <paramref name="y"/> (the middle of the first) down to <paramref name="next"/> (the middle of the row after the last).</summary>
            public void Rows(float y, float next, float row)
            {
                if (row <= 0f) return;
                var n = (int)Math.Round((y - next) / row);
                for (var i = 0; i < n && _used < _pool.Count; i += 2)
                {
                    var s = _pool[_used++];
                    s.Size(_width, row);
                    s.Pos(_center, y - i * row);
                    s.Active(true);
                }
            }
        }

        /// <summary>A progress bar whose share, colour and text change.</summary>
        public class Meter
        {
            private readonly UIItemImage _fill;
            private readonly UIItemText _text;
            private readonly float _left, _y, _width, _height;

            public Meter(UICustomBase ui, float left, float top, float width, float height, Action<UIItemBase> add)
            {
                _left = left;
                _y = top - height / 2f;
                _width = width;
                _height = height;
                add(UIPanelHelper.Box(ui, left, top, width, height, PanelKit.BAR_BACK));
                _fill = UIPanelHelper.Box(ui, left, top, width, height, PanelKit.CARD_ON);
                add(_fill);
                _text = ui.AddText(left + width / 2f, _y, "");
                _text.Align(TextAnchor.MiddleCenter).Format(PanelKit.TEXT, 13);
                _text.Item.Size(width, height);
                add(_text);
            }

            /// <summary>The value on its limit (over it: red) and its text.</summary>
            public void Set(float value, float limit, string text)
            {
                var share = limit <= 0f ? 0f : Mathf.Clamp01(value / limit);
                _fill.Item.color = value > limit + 0.001f ? new Color(0.68f, 0.10f, 0.08f, 0.40f) : new Color(0.90f, 0.66f, 0.18f, 0.60f);
                _fill.Size(_width * share, _height);
                _fill.Pos(_left + _width * share / 2f, _y);
                _text.Set(text);
            }
        }
    }
}
