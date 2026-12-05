using MOD_rLvJjS.Object;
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
    /// The preview of Dao Insight / Arts Fusion (ModLib EffectStage: effects of the battle in a window, on an arena background,
    /// ModImg/skillforge_arena.jpg). Two modes: Show (one effect, played again when it ends) and Simulate (a whole cast,
    /// ForgeSim, from the player to a target NPC - their battle models, as in a battle - with the hit numbers rising over the
    /// target).
    /// </summary>
    public class EffectPreview : EffectStage
    {
        public const string ARENA_IMAGE = "skillforge_arena.jpg";
        /// <summary>Caster and target of a simulation (local position).</summary>
        public static readonly Vector2 SIM_CASTER = new Vector2(-4.5f, -1f);
        public static readonly Vector2 SIM_TARGET = new Vector2(4f, 0f);
        /// <summary>Camera of a simulation.</summary>
        public const float SIM_CAMERA = 7f;
        /// <summary>Pause between two runs of a simulation (s).</summary>
        public const float SIM_GAP = 0.8f;

        private GameObject _casterFigure, _targetFigure;

        /// <summary>The effect shown (Show mode; null: none).</summary>
        public EffectCatalogItem Current { get; private set; }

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
        private float _simWait;
        private readonly List<PreviewFx> _fxs = new List<PreviewFx>();

        /// <summary>A preview of <paramref name="size"/> pixels at <paramref name="pos"/> (anchored position) in <paramref name="parent"/>.</summary>
        public EffectPreview(Transform parent, Vector2 pos, float size) : base(parent, pos, size, SpriteHelper.GetImage(ModMain.ModObj.ModId, ARENA_IMAGE)) { }

        /// <summary>Moves / resizes the picture (pages of the window); the figures and the note follow.</summary>
        public override void Place(Vector2 pos, float size)
        {
            base.Place(pos, size);
            _pos = pos;
            PlaceNote();
            if (Sim != null || SimStages != null) { RemoveFigures(); MakeFigures(); }
        }

        /// <summary>Plays the effect (again from the start), with the note of what it does only in a battle; false when its
        /// prefab cannot be loaded.</summary>
        public bool Show(EffectCatalogItem item)
        {
            StopSim();
            Current = item;
            SetNote(item == null ? null : BattleOnlyNote(item.Path));
            return item != null && Show(item.Path, Math.Max(item.Width, item.Height), item.DurationMs, item.Loop);
        }

        // ------------------------------------------------------------------ note: parts played only in a battle

        /// <summary>Scripts of the game's effects the preview cannot replay (EffectStage removes them) and the text that
        /// tells what their parts do in a battle.</summary>
        private static readonly KeyValuePair<string, string>[] BATTLE_ONLY =
        {
            new KeyValuePair<string, string>("EffectTraceTargetCtrl", "doc_preview_trace"),
            new KeyValuePair<string, string>("EffectActivedCallCtrl", "doc_preview_call"),
        };
        /// <summary>Note of an effect by its path (its prefab read once).</summary>
        private static readonly Dictionary<string, string> _notes = new Dictionary<string, string>();
        private Text _note;
        private Vector2 _pos;

        /// <summary>The note shown under the picture (tests; null: none).</summary>
        public string Note => _note != null && _note.gameObject.activeSelf ? _note.text : null;

        /// <summary>What an effect does only in a battle (its scripts the preview removes), one line each; null: nothing.</summary>
        public static string BattleOnlyNote(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (_notes.TryGetValue(path, out var note)) return note;
            var names = new HashSet<string>();
            try
            {
                var prefab = Load(path);
                if (prefab != null)
                    foreach (var comp in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                        if (comp != null) try { names.Add(comp.GetIl2CppType()?.Name ?? ""); } catch { }
            }
            catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: preview note {path}: {ex.Message}"); }
            var lines = BATTLE_ONLY.Where(x => names.Contains(x.Key)).Select(x => GameTool.LS(x.Value)).ToList();
            return _notes[path] = lines.Count > 0 ? string.Join("\n", lines) : null;
        }

        private void SetNote(string text)
        {
            if (Image == null) return;
            if (_note == null)
            {
                if (string.IsNullOrEmpty(text)) return;
                var go = new GameObject("DOC_PreviewNote");
                go.transform.SetParent(Image.transform.parent, false);
                _note = go.AddComponent<Text>();
                _note.font = UISampleHelper.TextSample?.font;
                _note.fontSize = 13;
                _note.fontStyle = FontStyle.Italic;
                _note.alignment = TextAnchor.UpperCenter;
                _note.color = new Color(0.45f, 0.25f, 0.1f, 1f);
                _note.horizontalOverflow = HorizontalWrapMode.Wrap;
                _note.verticalOverflow = VerticalWrapMode.Overflow;
                _note.raycastTarget = false;
                PlaceNote();
            }
            _note.text = text ?? "";
            _note.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        /// <summary>The note right under the frame of the picture, as wide as it.</summary>
        private void PlaceNote()
        {
            if (_note == null || Image == null) return;
            var rt = _note.rectTransform;
            var img = Image.rectTransform;
            rt.anchorMin = img.anchorMin;
            rt.anchorMax = img.anchorMax;
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(_size, 40f);
            // the picture is placed by its centre (EffectStage.Place)
            rt.anchoredPosition = _pos + new Vector2(0f, -(_size / 2f + FRAME + 6f));
        }

        /// <summary>Plays the current effect / cast again.</summary>
        public override bool Replay() => Sim != null || SimStages != null ? RestartSim() : Show(Current);

        public override void Tick()
        {
            if (Sim == null) base.Tick();
        }

        // ------------------------------------------------------------------ simulation

        private class PreviewFx : IForgeFx
        {
            public GameObject Go;
            public float Left;
            public void SetPos(Vector2 pos) { if (Go != null) Go.transform.localPosition = new Vector3(pos.x, pos.y, 0f); }
            public void SetAngle(float angleDeg) { if (Go != null) Go.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg); }
            public EffectPreview P;
            public void Destroy() { if (Go != null) P.Remove(Go); Go = null; }
        }

        private class PreviewWorld : IForgeWorld
        {
            public EffectPreview P;
            public Vector2 CasterPos => SIM_CASTER;
            /// <summary>The figures stand around their point (MakeFigures): a body of the battle's size, centered on it.</summary>
            public float BodyBase => -ForgeSim.BODY_HEIGHT / 2f;
            public IForgeFx Spawn(string path, Vector2 pos, float scale, float angleDeg, float lifeSec)
            {
                var go = P.Spawn(path, pos, scale, angleDeg);
                if (go == null) return null;
                var fx = new PreviewFx { P = P, Go = go, Left = lifeSec };
                P._fxs.Add(fx);
                return fx;
            }
            public IEnumerable<KeyValuePair<object, Vector2>> Targets() { yield return new KeyValuePair<object, Vector2>("target", SIM_TARGET); }
            public object IdOf(object target) => target;
            public void Hit(object target, long damage, ForgeStage stage) => P.ShowNumber(damage <= 0 ? 0 : Mod.SkillForgeEvent.EstimateOfHit(damage));
            public void Summon(int monsterId, Vector2 pos, float lifeSec, bool stay) => P.ShowLabel(SummonCatalogHelper.NameOf(monsterId), pos, new Color(0.55f, 0.85f, 1f, 1f));
            public void Stance(int healPercent, int attackPercent, int defensePercent, int resistPercent, float lifeSec) =>
                P.ShowLabel(string.Join(" ", new[] { healPercent > 0 ? $"+{healPercent}% HP" : null, attackPercent > 0 ? $"+{attackPercent}% ATK" : null, defensePercent > 0 ? $"+{defensePercent}% DEF" : null, resistPercent > 0 ? $"{resistPercent}% RES" : null }.Where(x => x != null)), SIM_CASTER, new Color(0.5f, 1f, 0.5f, 1f));
            /// <summary>The name of the status rises over the target; later stages see it (condition "has a status").</summary>
            public void Status(object target, ForgeStage stage, long hitDamage)
            {
                P._statusThisRun = true;
                P.StatusesShown++;
                P.ShowLabel(ForgeUIHelper.StatusText(stage), SIM_TARGET + new Vector2(0f, 0.6f), new Color(0.85f, 0.55f, 1f, 1f));
            }
            /// <summary>The target of the preview is at 40 % HP (a condition "low HP" of 50 % plays).</summary>
            public float HpRatio(object target) => 0.4f;
            public bool HasStatus(object target) => P._statusThisRun;
            public int AddMark(object target) { P._marks = Math.Min(ForgeFormula.Cfg.MarkMax, P._marks + 1); return P._marks; }
            public int TakeMarks(object target) { var n = P._marks; P._marks = 0; return n; }
            public void Pull(object target, Vector2 to, float distance) { }
            /// <summary>A special zone: its name rises over its centre (the preview has no units to act on).</summary>
            public int Zone(ForgeStage stage, Vector2 centre, float radius, float sec)
            {
                P.ShowLabel(Mod.SkillForgeEvent.FormName(ForgeFormula.SpecialOf(stage) ?? "Field"), centre + new Vector2(0f, 0.8f), new Color(0.6f, 0.8f, 1f, 1f));
                return 1;
            }
            public bool ZoneOn(int id) => true;
            public void Clone(ForgeStage stage, Vector2 pos, float lifeSec, bool stay) =>
                P.ShowLabel(Mod.SkillForgeEvent.FormName("Clone"), pos, new Color(0.8f, 0.8f, 1f, 1f));
            public int MarksOn(object target) => P._marks;
            public int Support(Enum.ForgeFieldEnum field, Vector2 centre, float radius, float sec)
            {
                P.ShowLabel(field == Enum.ForgeFieldEnum.Heal ? $"+{ForgeFormula.Cfg.FieldHealPercent}% HP" : $"+{ForgeFormula.Cfg.FieldBuffPercent}% {(field == Enum.ForgeFieldEnum.Might ? "ATK" : "DEF")}", SIM_CASTER, new Color(0.5f, 1f, 0.5f, 1f));
                return 1;
            }
        }

        /// <summary>Statuses shown since the preview was made (tests).</summary>
        public int StatusesShown { get; private set; }
        private bool _statusThisRun;
        private int _marks;

        /// <summary>Plays a whole cast (stages, budget of one cast) from the player to the target, again and again.</summary>
        public void Simulate(IList<ForgeStage> stages, long budget, int extraDelayMs = 0)
        {
            Clear();
            Current = null;
            SetNote(null);
            SimStages = stages;
            SimBudget = budget;
            SimExtraDelayMs = extraDelayMs;
            SimRuns = 0;
            LastRunHits = 0;
            LastRunDamage = 0;
            SetView(SIM_CAMERA);
            if (!HasFigures) MakeFigures();
            RestartSim();
        }

        private bool RestartSim()
        {
            _statusThisRun = false;
            _marks = 0;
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

        /// <summary>Height of a figure on the stage (world units, its shadow included): a little taller than in a battle
        /// (ForgeSim.BODY_HEIGHT), to be seen in the small picture.</summary>
        public const float FIGURE_HEIGHT = ForgeSim.BODY_HEIGHT * 2.1f;

        /// <summary>The target of the preview: an NPC of the world (the other sex, the nearest grade), chosen once a preview.</summary>
        private WorldUnitData _targetLooks;

        /// <summary>The battle models of the game (as in a battle): the player (caster) and an NPC (target), standing at
        /// their places, facing each other.</summary>
        private void MakeFigures()
        {
            if (Image == null || _size <= 0) return;
            try
            {
                var player = g.world.playerUnit;
                _casterFigure = Figure(player?.data, SIM_CASTER, false, "DOC_PreviewCaster");
                if (_targetLooks == null)
                {
                    var sex = player?.data?.unitData?.propertyData?.sex;
                    var grade = player?.GetGradeLvl() ?? 1;
                    var npcs = (ModMain.Store?.WUnits ?? new WorldUnitBase[0]).Where(x => x != null && !x.isDie && !x.IsPlayer() && x.data?.unitData != null).ToList();
                    var pick = npcs.Where(x => x.data.unitData.propertyData?.sex != sex).OrderBy(x => Math.Abs(x.GetGradeLvl() - grade)).Take(8).ToList();
                    if (pick.Count == 0) pick = npcs.Take(8).ToList();
                    _targetLooks = pick.Count > 0 ? pick[UnityEngine.Random.Range(0, pick.Count)].data : player?.data;
                }
                _targetFigure = Figure(_targetLooks, SIM_TARGET, true, "DOC_PreviewTarget");
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"Dao Insight: figures: {ex.Message}");
            }
        }

        /// <summary>The battle model of a unit (BattleModelTool) on the stage, centred on its point, of a battle's size.</summary>
        private static GameObject Figure(WorldUnitData data, Vector2 at, bool faceLeft, string name)
        {
            if (data == null) return null;
            var go = BattleModelTool.CreateHuman(data);
            if (go == null) return null;
            go.name = name;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = LAYER;
            go.transform.position = ORIGIN;
            go.SetActive(true);
            var b = BoundsOf(go);
            var scale = b.size.y > 0.01f ? FIGURE_HEIGHT / b.size.y : 1f;
            var ls = go.transform.localScale * scale;
            go.transform.localScale = new Vector3(faceLeft ? -Math.Abs(ls.x) : Math.Abs(ls.x), Math.Abs(ls.y), 1f);
            b = BoundsOf(go);
            // its middle on the point of the scene (the body of ForgeSim stands around it)
            var target = ORIGIN + new Vector3(at.x, at.y, 0f);
            go.transform.position += new Vector3(target.x - b.center.x, target.y - b.center.y, 0f);
            return go;
        }

        private static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(false);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Tests: how the figures are drawn (renderers, size).</summary>
        public string FiguresInfo => HasFigures ? $"caster {BoundsOf(_casterFigure).size.y:0.00} high, {_casterFigure.GetComponentsInChildren<Renderer>(false).Length} renderers; target {BoundsOf(_targetFigure).size.y:0.00}" : "none";

        private void RemoveFigures()
        {
            if (_casterFigure != null) UnityEngine.Object.Destroy(_casterFigure);
            if (_targetFigure != null) UnityEngine.Object.Destroy(_targetFigure);
            _casterFigure = null;
            _targetFigure = null;
            ClearNumbers();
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

        /// <summary>Every frame (SkillForgeEvent.OnMonoUpdate): the simulation moves on, ended effects are removed.</summary>
        public override void Update(float dt)
        {
            if (IsDisposed) return;
            base.Update(dt);
            foreach (var f in _fxs)
            {
                f.Left -= dt;
                if (f.Left <= 0) f.Destroy();
            }
            _fxs.RemoveAll(x => x.Go == null);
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

        public override void Dispose()
        {
            if (IsDisposed) return;
            StopSim();
            if (_note != null) UnityEngine.Object.Destroy(_note.gameObject);
            _note = null;
            base.Dispose();
        }

        /// <summary>Effects of a simulation shown now (tests).</summary>
        public int SimEffectsShown => _fxs.Count(x => x.Go != null);

        public override string Diagnose() => Sim != null ? $"simulation: {SimEffectsShown} effects shown, run {SimRuns}" : base.Diagnose();
    }
}
