using MOD_rLvJjS.Enum;
using ModLib.Helper;
using ModLib.Mod;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// The status Blind on the player: the screen darkened but a circle around the player (a full-screen canvas, one
    /// square texture - clear in its middle, dark towards its edges - twice the screen, centred on the player each frame).
    /// It fades in / out. On another unit Blind turns the aim of its forged casts (ForgeBattle.Cast).
    /// </summary>
    public static class BlindOverlay
    {
        /// <summary>Side of the texture (px); the clear circle and the dark ring (shares of half its side).</summary>
        private const int TEX = 512;
        /// <summary>The image is 2.2 x the larger side of the screen: CLEAR 0.05 = a clear circle of ~0.055 of that side around the
        /// player (~105 px on a 1920 screen), dark beyond a narrow ring.</summary>
        private const float CLEAR = 0.05f, RING = 0.06f, DARK = 0.97f;
        /// <summary>Fade in / out (s).</summary>
        private const float FADE = 0.25f;

        private static GameObject _root;
        private static Canvas _canvas;
        private static RawImage _image;
        private static Texture2D _tex;
        private static float _alpha;

        /// <summary>Shown now (tests): the overlay up and not faded out.</summary>
        public static bool Shown => _root != null && _root.activeSelf && _alpha > 0.5f;
        /// <summary>Its state (tests).</summary>
        public static string State => $"made {_root != null}, active {_root != null && _root.activeSelf}, alpha {_alpha:0.00}, shown {ShownCount}";
        /// <summary>Times it was shown (tests).</summary>
        public static int ShownCount { get; private set; }

        /// <summary>Every frame of a battle: shown while the player is blind, centred on the player.</summary>
        public static void Update()
        {
            // nothing to do before a blindness (also out of a battle: no player unit there)
            if (_root == null && ForgeStatuses.Count == 0) return;
            UnitCtrlBase p = null;
            try { p = ModBattleEvent.SceneBattle != null ? ModBattleEvent.PlayerUnit : null; } catch { p = null; }
            var blind = p != null && !p.isDie && ForgeStatuses.Has(p, ForgeStatusEnum.Blind);
            if (!blind && _root == null) return;
            try
            {
                var target = blind ? 1f : 0f;
                var was = _alpha;
                _alpha = Mathf.MoveTowards(_alpha, target, Time.unscaledDeltaTime / FADE);
                if (_alpha <= 0f) { if (_root != null) _root.SetActive(false); return; }
                if (_root == null) Make();
                if (!_root.activeSelf) _root.SetActive(true);
                // not drawn under a window of the game (an overlay canvas is drawn over every window); its work goes on (tests)
                var shown = !ForgeUIHelper.GameWindowOverBattle();
                if (_canvas != null && _canvas.enabled != shown) _canvas.enabled = shown;
                if (was <= 0f && blind) ShownCount++;
                _image.color = new Color(1f, 1f, 1f, _alpha);
                // the battle camera (its controller's: Camera.main is another one in a battle)
                var cam = BattleSceneHelper.CameraCtrl?.ca ?? Camera.main;
                var at = p != null && cam != null ? (Vector2)cam.WorldToScreenPoint(p.transform.position + new Vector3(0f, 0.5f, 0f)) : new Vector2(Screen.width / 2f, Screen.height / 2f);
                var side = 2.2f * Math.Max(Screen.width, Screen.height);
                var rt = _image.rectTransform;
                rt.sizeDelta = new Vector2(side, side);
                rt.anchoredPosition = at;
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"Dao Insight: blind overlay: {ex.Message}");
                Clear();
            }
        }

        /// <summary>Battle over: the overlay removed.</summary>
        public static void Clear()
        {
            _alpha = 0f;
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
            _canvas = null;
            _image = null;
        }

        private static void Make()
        {
            _root = new GameObject("DOC_BlindOverlay");
            var canvas = _canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // over the battle and its numbers, under the windows of the game (pause menu...)
            canvas.sortingOrder = 50;
            var go = new GameObject("DOC_BlindImage");
            go.transform.SetParent(_root.transform, false);
            _image = go.AddComponent<RawImage>();
            _image.raycastTarget = false;
            _image.texture = Texture();
            var rt = _image.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        /// <summary>The texture: clear within CLEAR of its middle, dark (DARK) beyond CLEAR + RING, smooth between.</summary>
        private static Texture2D Texture()
        {
            if (_tex != null) return _tex;
            _tex = new Texture2D(TEX, TEX, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var half = TEX / 2f;
            for (var y = 0; y < TEX; y++)
                for (var x = 0; x < TEX; x++)
                {
                    var d = Mathf.Sqrt((x + 0.5f - half) * (x + 0.5f - half) + (y + 0.5f - half) * (y + 0.5f - half)) / half;
                    var t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - CLEAR) / RING));
                    _tex.SetPixel(x, y, new Color(0.02f, 0.02f, 0.04f, t * DARK));
                }
            _tex.Apply();
            UnityEngine.Object.DontDestroyOnLoad(_tex);
            return _tex;
        }
    }
}
