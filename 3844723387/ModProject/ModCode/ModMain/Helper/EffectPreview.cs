using MOD_rLvJjS.Object;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// Plays visual effects of the battle outside a battle (world map): prefabs loaded with g.res.Load, placed far away
    /// on their own layer and filmed by a camera of their own into a RenderTexture, shown by a framed RawImage of a
    /// window, on an arena background (ModImg/skillforge_arena.jpg, a drama background of the game).
    /// The scripts of an effect are removed before they wake up (they need a battle: units, battle camera, sort order),
    /// so only what the particle systems, animators and renderers show plays; the parts the scripts show one after the
    /// other (EffectCmdCtrl) are all shown at once.
    /// Two modes: Show (one effect, played again when it ends) and Simulate (a whole cast, ForgeSim, from the player's
    /// figure to a target figure - portraits of the game - with the hit numbers rising over the target).
    /// </summary>
    public class EffectPreview : IDisposable
    {
        /// <summary>Layers of the filmed effects and of the background (not used by the game's cameras).</summary>
        public const int LAYER = 31;
        public const int BG_LAYER = 30;
        public const int TEXTURE_SIZE = 512;
        public const string ARENA_IMAGE = "skillforge_arena.jpg";
        /// <summary>Far from the map and the UI.</summary>
        public static readonly Vector3 ORIGIN = new Vector3(-30000f, -30000f, 0f);
        /// <summary>An effect that ends by itself is played again this long (ms) after its duration.</summary>
        public const int REPLAY_GAP_MS = 700;
        /// <summary>Caster and target of a simulation (local position).</summary>
        public static readonly Vector2 SIM_CASTER = new Vector2(-4.5f, -1f);
        public static readonly Vector2 SIM_TARGET = new Vector2(4f, 0f);
        /// <summary>Camera of a simulation.</summary>
        public const float SIM_CAMERA = 7f;
        /// <summary>Pause between two runs of a simulation (s).</summary>
        public const float SIM_GAP = 0.8f;
        /// <summary>Frame around the picture (px).</summary>
        public const float FRAME = 7f;

        private GameObject _root;
        /// <summary>Inactive parent: effects are made there, so their scripts do not wake up before they are removed.</summary>
        private GameObject _holder;
        private Camera _camera;
        private RenderTexture _texture;
        private GameObject _effect;
        private GameObject _background;
        private GameObject _frame;
        private RawImage _casterFigure, _targetFigure;
        private readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();
        private readonly List<KeyValuePair<Text, float>> _numbers = new List<KeyValuePair<Text, float>>();
        private float _size;

        /// <summary>The picture in the window.</summary>
        public RawImage Image { get; private set; }
        /// <summary>The effect shown (Show mode; null: none).</summary>
        public EffectCatalogItem Current { get; private set; }
        public bool IsDisposed { get; private set; }
        /// <summary>When the current effect started.</summary>
        public DateTime StartedAt { get; private set; }

        /// <summary>Simulation mode: the stages, the budget of a cast, the cast playing, results of the last full run.</summary>
        public IList<ForgeStage> SimStages { get; private set; }
        public long SimBudget { get; private set; }
        /// <summary>Longer casting of the power options (ms) before the first stage.</summary>
        public int SimExtraDelayMs { get; private set; }
        public ForgeSim Sim { get; private set; }
        public int SimRuns { get; private set; }
        public int LastRunHits { get; private set; }
        public long LastRunDamage { get; private set; }
        public int LastRunSpawns { get; private set; }
        /// <summary>Hit numbers shown since the preview was made (tests).</summary>
        public int NumbersShown { get; private set; }
        /// <summary>The figures of the caster and the target are shown (tests).</summary>
        public bool HasFigures => _casterFigure != null && _targetFigure != null;
        public bool HasBackground => _background != null;
        private float _simWait;
        private readonly List<PreviewFx> _fxs = new List<PreviewFx>();

        /// <summary>A preview of <paramref name="size"/> pixels at <paramref name="pos"/> (anchored position) in <paramref name="parent"/>.</summary>
        public EffectPreview(Transform parent, Vector2 pos, float size)
        {
            _texture = new RenderTexture(TEXTURE_SIZE, TEXTURE_SIZE, 16);
            _texture.Create();

            _root = new GameObject("DOC_EffectPreview");
            _root.transform.position = ORIGIN;
            _holder = new GameObject("DOC_EffectPreviewHolder");
            _holder.transform.SetParent(_root.transform, false);
            _holder.SetActive(false);

            var camObj = new GameObject("DOC_EffectPreviewCamera");
            camObj.transform.SetParent(_root.transform, false);
            camObj.transform.localPosition = new Vector3(0f, 0f, -50f);
            _camera = camObj.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = 3f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.06f, 0.06f, 0.09f, 1f);
            _camera.cullingMask = (1 << LAYER) | (1 << BG_LAYER);
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 200f;
            _camera.depth = -100f;
            _camera.targetTexture = _texture;

            MakeBackground();

            // the frame, then the picture on it
            _frame = new GameObject("DOC_EffectPreviewFrame");
            _frame.transform.SetParent(parent, false);
            var fimg = _frame.AddComponent<UnityEngine.UI.Image>();
            fimg.color = new Color(0.27f, 0.18f, 0.10f, 1f);
            fimg.raycastTarget = false;
            var inner = new GameObject("DOC_EffectPreviewFrameInner");
            inner.transform.SetParent(_frame.transform, false);
            var iimg = inner.AddComponent<UnityEngine.UI.Image>();
            iimg.color = new Color(0.78f, 0.66f, 0.42f, 1f);
            iimg.raycastTarget = false;

            var imgObj = new GameObject("DOC_EffectPreviewImage");
            imgObj.transform.SetParent(parent, false);
            Image = imgObj.AddComponent<RawImage>();
            Image.texture = _texture;
            Image.raycastTarget = false;
            Place(pos, size);
        }

        /// <summary>The arena picture behind the effects (fits the camera, see FitBackground).</summary>
        private void MakeBackground()
        {
            try
            {
                var sprite = SpriteHelper.GetImage(ModMain.ModObj.ModId, ARENA_IMAGE);
                if (sprite == null) return;
                _background = new GameObject("DOC_PreviewArena");
                _background.transform.SetParent(_root.transform, false);
                _background.transform.localPosition = new Vector3(0f, 0f, 20f);
                var sr = _background.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = new Color(0.62f, 0.6f, 0.56f, 1f);
                sr.sortingOrder = -1000;
                _background.layer = BG_LAYER;
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"Dao Insight: no arena picture: {ex.Message}");
            }
        }

        /// <summary>The background covers the view of the camera.</summary>
        private void FitBackground()
        {
            var sr = _background?.GetComponent<SpriteRenderer>();
            if (sr?.sprite == null) return;
            var h = sr.sprite.bounds.size.y;
            if (h <= 0) return;
            var s = 2f * _camera.orthographicSize / h * 1.02f;
            _background.transform.localScale = new Vector3(s, s, 1f);
        }

        /// <summary>Moves / resizes the picture (pages of the window); the figures follow.</summary>
        public void Place(Vector2 pos, float size)
        {
            if (Image == null) return;
            _size = size;
            var rect = Image.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = pos;
            var frt = _frame.GetComponent<RectTransform>();
            frt.sizeDelta = new Vector2(size + FRAME * 2, size + FRAME * 2);
            frt.anchoredPosition = pos;
            var inner = _frame.transform.GetChild(0).GetComponent<RectTransform>();
            inner.sizeDelta = new Vector2(size + 3f, size + 3f);
            if (Sim != null || SimStages != null) { RemoveFigures(); MakeFigures(); }
        }

        /// <summary>Local position of the scene -> point of the picture (from its bottom-left corner).</summary>
        private Vector2 ToPicture(Vector2 local)
        {
            var view = 2f * _camera.orthographicSize;
            return new Vector2((local.x / view + 0.5f) * _size, (local.y / view + 0.5f) * _size);
        }

        // ------------------------------------------------------------------ show one effect

        /// <summary>Plays the effect (again from the start); false when its prefab cannot be loaded.</summary>
        public bool Show(EffectCatalogItem item)
        {
            StopSim();
            Clear();
            if (IsDisposed || item == null) return false;
            Current = item;
            StartedAt = DateTime.Now;
            // the measured size of the effect fills ~80% of the picture
            var extent = Math.Max(item.Width, item.Height);
            _camera.orthographicSize = extent > 0f ? Mathf.Clamp(extent * 0.65f, 1f, 12f) : 3f;
            FitBackground();
            _effect = Make(item.Path, Vector2.zero, 1f, 0f);
            return _effect != null;
        }

        /// <summary>Plays the current effect / cast again.</summary>
        public bool Replay() => Sim != null || SimStages != null ? RestartSim() : Show(Current);

        /// <summary>The effect of Show removed.</summary>
        public void Clear()
        {
            if (_effect != null)
                UnityEngine.Object.Destroy(_effect);
            _effect = null;
        }

        // ------------------------------------------------------------------ simulation

        private class PreviewFx : IForgeFx
        {
            public GameObject Go;
            public float Left;
            public void SetPos(Vector2 pos) { if (Go != null) Go.transform.localPosition = new Vector3(pos.x, pos.y, 0f); }
            public void Destroy() { if (Go != null) UnityEngine.Object.Destroy(Go); Go = null; }
        }

        private class PreviewWorld : IForgeWorld
        {
            public EffectPreview P;
            public Vector2 CasterPos => SIM_CASTER;
            public IForgeFx Spawn(string path, Vector2 pos, float scale, float angleDeg, float lifeSec)
            {
                var go = P.Make(path, pos, scale, angleDeg);
                if (go == null) return null;
                var fx = new PreviewFx { Go = go, Left = lifeSec };
                P._fxs.Add(fx);
                return fx;
            }
            public IEnumerable<KeyValuePair<object, Vector2>> Targets() { yield return new KeyValuePair<object, Vector2>("target", SIM_TARGET); }
            public void Hit(object target, long damage, ForgeStage stage) => P.ShowNumber(damage);
            public void Summon(int monsterId, Vector2 pos, float lifeSec, bool stay) => P.ShowLabel(SummonCatalogHelper.NameOf(monsterId), pos, new Color(0.55f, 0.85f, 1f, 1f));
            public void Stance(int healPercent, int attackPercent, int defensePercent, float lifeSec) =>
                P.ShowLabel(string.Join(" ", new[] { healPercent > 0 ? $"+{healPercent}% HP" : null, attackPercent > 0 ? $"+{attackPercent}% ATK" : null, defensePercent > 0 ? $"+{defensePercent}% DEF" : null }.Where(x => x != null)), SIM_CASTER, new Color(0.5f, 1f, 0.5f, 1f));
            /// <summary>The name of the status rises over the target; later stages see it (condition "has a status").</summary>
            public void Status(object target, ForgeStage stage, long hitDamage)
            {
                P._statusThisRun = true;
                P.StatusesShown++;
                P.ShowLabel(ForgeUIHelper.StatusText(stage.Status), SIM_TARGET + new Vector2(0f, 0.6f), new Color(0.85f, 0.55f, 1f, 1f));
            }
            /// <summary>The target of the preview is at 40 % HP (a condition "low HP" of 50 % plays).</summary>
            public float HpRatio(object target) => 0.4f;
            public bool HasStatus(object target) => P._statusThisRun;
        }

        /// <summary>Statuses shown since the preview was made (tests).</summary>
        public int StatusesShown { get; private set; }
        private bool _statusThisRun;

        /// <summary>Plays a whole cast (stages, budget of one cast) from the player to the target, again and again.</summary>
        public void Simulate(IList<ForgeStage> stages, long budget, int extraDelayMs = 0)
        {
            Clear();
            Current = null;
            SimStages = stages;
            SimBudget = budget;
            SimExtraDelayMs = extraDelayMs;
            SimRuns = 0;
            LastRunHits = 0;
            LastRunDamage = 0;
            _camera.orthographicSize = SIM_CAMERA;
            FitBackground();
            if (!HasFigures) MakeFigures();
            RestartSim();
        }

        private bool RestartSim()
        {
            _statusThisRun = false;
            ClearFx();
            if (SimStages == null || SimStages.Count == 0) return false;
            Sim = new ForgeSim(new PreviewWorld { P = this }, SimStages, SIM_CASTER, SIM_TARGET - SIM_CASTER, SIM_TARGET, SimBudget, 0, SimExtraDelayMs);
            _simWait = 0f;
            return true;
        }

        /// <summary>Simulation off (back to Show mode).</summary>
        public void StopSim()
        {
            Sim?.Stop();
            Sim = null;
            SimStages = null;
            ClearFx();
            RemoveFigures();
        }

        private void ClearFx()
        {
            foreach (var f in _fxs) f.Destroy();
            _fxs.Clear();
        }

        /// <summary>The player's figure (caster) and a figure of the game (target), standing at their places.</summary>
        private void MakeFigures()
        {
            if (Image == null || _size <= 0) return;
            try
            {
                var h = _size * 0.42f;
                var w = h * PortraitHelper.DEFAULT_RATIO;
                var player = g.world.playerUnit;
                var c = ToPicture(SIM_CASTER);
                _casterFigure = PortraitHelper.Draw(Image.transform, player, new Vector2(w, h), new Vector2(c.x - w / 2f, c.y - h * 0.45f));
                var t = ToPicture(SIM_TARGET);
                var looks = PortraitHelper.RandomModelData(player?.data?.unitData?.propertyData?.sex == UnitSexType.Man ? UnitSexType.Woman : UnitSexType.Man, Math.Max(1, player?.GetGradeLvl() ?? 1));
                _targetFigure = PortraitHelper.Draw(Image.transform, looks, new Vector2(w, h), new Vector2(t.x - w / 2f, t.y - h * 0.45f), PortraitHelper.DEFAULT_MODEL_SCALE, null, "DOC_PreviewTarget");
                if (_targetFigure != null)
                {
                    // facing the caster
                    var rt = _targetFigure.rectTransform;
                    rt.localScale = new Vector3(-1f, 1f, 1f);
                    rt.anchoredPosition += new Vector2(w, 0f);
                }
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"Dao Insight: figures: {ex.Message}");
            }
        }

        private void RemoveFigures()
        {
            if (_casterFigure != null) UnityEngine.Object.Destroy(_casterFigure.gameObject);
            if (_targetFigure != null) UnityEngine.Object.Destroy(_targetFigure.gameObject);
            _casterFigure = null;
            _targetFigure = null;
            foreach (var n in _numbers) if (n.Key != null) UnityEngine.Object.Destroy(n.Key.gameObject);
            _numbers.Clear();
        }

        /// <summary>Labels shown (monster called, stance) since the preview was made (tests).</summary>
        public int LabelsShown { get; private set; }

        /// <summary>A label rising over a point (monster called, stance).</summary>
        private void ShowLabel(string text, Vector2 at, Color color)
        {
            if (Image == null || string.IsNullOrEmpty(text)) return;
            LabelsShown++;
            Rise(text, at, color, 20);
        }

        /// <summary>A hit number rising over the target.</summary>
        private void ShowNumber(long damage)
        {
            // a step / passive hits nothing
            if (Image == null || damage <= 0) return;
            Rise($"-{damage}", SIM_TARGET, new Color(1f, 0.82f, 0.25f, 1f), 24);
            NumbersShown++;
        }

        private void Rise(string text, Vector2 at, Color color, int size)
        {
            try
            {
                var go = new GameObject("DOC_PreviewHit");
                go.transform.SetParent(Image.transform, false);
                var txt = go.AddComponent<Text>();
                txt.font = UISampleHelper.TextSample?.font;
                txt.fontSize = size;
                txt.fontStyle = FontStyle.Bold;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = color;
                txt.text = text;
                txt.raycastTarget = false;
                var outline = go.AddComponent<Outline>();
                outline.effectColor = new Color(0.35f, 0.05f, 0.02f, 1f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f);
                rt.sizeDelta = new Vector2(220f, 32f);
                var t = ToPicture(at);
                rt.anchoredPosition = new Vector2(t.x - 110f + UnityEngine.Random.Range(-18f, 18f), t.y + _size * 0.2f + UnityEngine.Random.Range(-6f, 6f));
                _numbers.Add(new KeyValuePair<Text, float>(txt, 0f));
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"Dao Insight: hit number: {ex.Message}");
            }
        }

        /// <summary>Every frame (SkillForgeEvent.OnMonoUpdate): the simulation moves on, ended effects are removed.</summary>
        public void Update(float dt)
        {
            if (IsDisposed) return;
            foreach (var f in _fxs)
            {
                f.Left -= dt;
                if (f.Left <= 0) f.Destroy();
            }
            _fxs.RemoveAll(x => x.Go == null);
            // hit numbers: rise 45 px and fade in 1 s
            for (var i = _numbers.Count - 1; i >= 0; i--)
            {
                var n = _numbers[i];
                var age = n.Value + dt;
                if (n.Key == null || age >= 1f)
                {
                    if (n.Key != null) UnityEngine.Object.Destroy(n.Key.gameObject);
                    _numbers.RemoveAt(i);
                    continue;
                }
                n.Key.rectTransform.anchoredPosition += new Vector2(0f, 45f * dt);
                var col = n.Key.color;
                n.Key.color = new Color(col.r, col.g, col.b, age < 0.6f ? 1f : 1f - (age - 0.6f) / 0.4f);
                _numbers[i] = new KeyValuePair<Text, float>(n.Key, age);
            }
            if (Sim == null) return;
            if (!Sim.IsDone)
            {
                Sim.Update(dt);
                if (Sim.IsDone)
                {
                    SimRuns++;
                    LastRunHits = Sim.HitCount;
                    LastRunDamage = Sim.DamageDone;
                    LastRunSpawns = Sim.SpawnCount;
                }
                return;
            }
            _simWait += dt;
            if (_simWait >= SIM_GAP + (_fxs.Count > 0 ? 0.6f : 0f)) RestartSim();
        }

        /// <summary>Plays again an effect of Show that ends by itself once it is over (called by the window every 100 ms).</summary>
        public void Tick()
        {
            if (IsDisposed || Sim != null || Current == null || Current.Loop) return;
            var length = Math.Max(1200, (Current.DurationMs > 0 ? Current.DurationMs : 2000) + REPLAY_GAP_MS);
            if ((DateTime.Now - StartedAt).TotalMilliseconds > length)
                Show(Current);
        }

        // ------------------------------------------------------------------ effects

        /// <summary>An effect made under the root at a local position: scripts removed, every part shown, on the layer.</summary>
        private GameObject Make(string path, Vector2 pos, float scale, float angleDeg)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (!_prefabs.TryGetValue(path, out var prefab))
                _prefabs[path] = prefab = Load(path);
            if (prefab == null)
            {
                DebugHelper.WriteLine($"Dao Insight: no prefab {path}");
                return null;
            }
            var go = UnityEngine.Object.Instantiate(prefab, _holder.transform, false);
            RemoveScripts(go);
            // the parts the scripts would have shown later (EffectCmdCtrl: timed SetActive) are all shown at once
            ActivateAll(go);
            SetLayer(go, LAYER);
            go.transform.SetParent(_root.transform, false);
            go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            if (Math.Abs(scale - 1f) > 0.01f) go.transform.localScale = go.transform.localScale * scale;
            if (Math.Abs(angleDeg) > 0.01f) go.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            go.SetActive(true);
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
                ps.Play(false);
            return go;
        }

        public void Dispose()
        {
            if (IsDisposed) return;
            StopSim();
            IsDisposed = true;
            Clear();
            if (Image != null) UnityEngine.Object.Destroy(Image.gameObject);
            if (_frame != null) UnityEngine.Object.Destroy(_frame);
            if (_root != null) UnityEngine.Object.Destroy(_root);
            if (_texture != null)
            {
                _texture.Release();
                UnityEngine.Object.Destroy(_texture);
            }
            Image = null;
            _frame = null;
            _root = null;
            _texture = null;
        }

        /// <summary>
        /// Pixels of the effects (tests: something is drawn): the effects alone (no background) filmed on black and read
        /// from the RenderTexture, 1 of 16 pixels.
        /// </summary>
        public int CountLitPixels()
        {
            if (IsDisposed || _texture == null) return 0;
            var prev = RenderTexture.active;
            var mask = _camera.cullingMask;
            var bg = _camera.backgroundColor;
            var tex = new Texture2D(TEXTURE_SIZE, TEXTURE_SIZE, TextureFormat.RGBA32, false);
            try
            {
                _camera.cullingMask = 1 << LAYER;
                _camera.backgroundColor = Color.black;
                _camera.Render();
                RenderTexture.active = _texture;
                tex.ReadPixels(new Rect(0, 0, TEXTURE_SIZE, TEXTURE_SIZE), 0, 0);
                tex.Apply();
                var count = 0;
                for (var y = 0; y < TEXTURE_SIZE; y += 4)
                    for (var x = 0; x < TEXTURE_SIZE; x += 4)
                    {
                        var p = tex.GetPixel(x, y);
                        if (p.r + p.g + p.b > 0.08f) count++;
                    }
                return count;
            }
            finally
            {
                _camera.cullingMask = mask;
                _camera.backgroundColor = bg;
                _camera.Render();
                RenderTexture.active = prev;
                UnityEngine.Object.Destroy(tex);
            }
        }

        /// <summary>Effects of a simulation shown now (tests).</summary>
        public int SimEffectsShown => _fxs.Count(x => x.Go != null);

        /// <summary>What the effect of Show is made of now (tests): particle systems, renderers, animators.</summary>
        public string Diagnose()
        {
            if (_effect == null) return Sim != null ? $"simulation: {SimEffectsShown} effects shown, run {SimRuns}" : "no effect";
            var ps = _effect.GetComponentsInChildren<ParticleSystem>(true);
            var rs = _effect.GetComponentsInChildren<Renderer>(true);
            return $"systems {ps.Length} (playing {ps.Count(x => x.isPlaying)}, particles {ps.Sum(x => x.particleCount)}), renderers {rs.Length}, camera {_camera.orthographicSize:0.#}";
        }

        /// <summary>The prefab of an effect ("Effect\Battle\Skill\x", also tried with '/').</summary>
        public static GameObject Load(string path)
        {
            GameObject go = null;
            try { go = g.res.Load<GameObject>(path); } catch { }
            if (go == null)
                try { go = g.res.Load<GameObject>(path.Replace('\\', '/')); } catch { }
            return go;
        }

        /// <summary>Every script (MonoBehaviour) of the effect removed: they work only in a battle.</summary>
        public static void RemoveScripts(GameObject go)
        {
            foreach (var comp in go.GetComponentsInChildren<MonoBehaviour>(true))
                if (comp != null)
                    UnityEngine.Object.DestroyImmediate(comp);
        }

        private static void ActivateAll(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
        }

        private static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = layer;
        }
    }
}
