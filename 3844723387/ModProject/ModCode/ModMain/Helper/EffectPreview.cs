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
    /// ForgeSim, from the player's figure to a target figure - portraits of the game - with the hit numbers rising over the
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

        private RawImage _casterFigure, _targetFigure;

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

        /// <summary>Moves / resizes the picture (pages of the window); the figures follow.</summary>
        public override void Place(Vector2 pos, float size)
        {
            base.Place(pos, size);
            if (Sim != null || SimStages != null) { RemoveFigures(); MakeFigures(); }
        }

        /// <summary>Plays the effect (again from the start); false when its prefab cannot be loaded.</summary>
        public bool Show(EffectCatalogItem item)
        {
            StopSim();
            Current = item;
            return item != null && Show(item.Path, Math.Max(item.Width, item.Height), item.DurationMs, item.Loop);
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
            base.Dispose();
        }

        /// <summary>Effects of a simulation shown now (tests).</summary>
        public int SimEffectsShown => _fxs.Count(x => x.Go != null);

        public override string Diagnose() => Sim != null ? $"simulation: {SimEffectsShown} effects shown, run {SimRuns}" : base.Diagnose();
    }
}
