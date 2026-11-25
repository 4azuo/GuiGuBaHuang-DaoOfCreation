using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_rLvJjS.Helper
{
    /// <summary>A shown effect of a cast (battle effect or preview object).</summary>
    public interface IForgeFx
    {
        void SetPos(Vector2 pos);
        void Destroy();
    }

    /// <summary>Where a cast plays: a battle (ForgeBattleWorld) or the preview of the Dao Insight window.</summary>
    public interface IForgeWorld
    {
        /// <summary>An effect at <paramref name="pos"/>, turned to <paramref name="angleDeg"/>, removed after <paramref name="lifeSec"/>.</summary>
        IForgeFx Spawn(string path, Vector2 pos, float scale, float angleDeg, float lifeSec);
        /// <summary>Where the caster is now (an Area stage follows it).</summary>
        Vector2 CasterPos { get; }
        /// <summary>Targets alive: key and position.</summary>
        IEnumerable<KeyValuePair<object, Vector2>> Targets();
        /// <summary>A hit of <paramref name="damage"/> on a target by a stage (its effect gives the kind of the hit).</summary>
        void Hit(object target, long damage, ForgeStage stage);
        /// <summary>A monster (BattleUnitAttr id) called at <paramref name="pos"/> for <paramref name="lifeSec"/>; it
        /// stays there (<paramref name="stay"/>) or moves to fight.</summary>
        void Summon(int monsterId, Vector2 pos, float lifeSec, bool stay);
        /// <summary>A stance on the caster: heal, attack and defense up (%) for <paramref name="lifeSec"/>.</summary>
        void Stance(int healPercent, int attackPercent, int defensePercent, float lifeSec);
        /// <summary>The status of <paramref name="stage"/> put on a target hit by <paramref name="hitDamage"/>.</summary>
        void Status(object target, ForgeStage stage, long hitDamage);
        /// <summary>HP of a target (share of its max, 0..1); a status on it (conditions of the stages).</summary>
        float HpRatio(object target);
        bool HasStatus(object target);
    }

    /// <summary>
    /// One cast of a forged martial art: its stages one after the other (delay of each stage), each by its pattern.
    /// Driven by Update(dt) every frame; the same code plays in a battle and in the preview.
    /// </summary>
    public class ForgeSim
    {
        /// <summary>Radius of the body of a target (a projectile hits it within this + its size).</summary>
        public const float BODY_RADIUS = 0.6f;

        private class Shot
        {
            public IForgeFx Fx;
            public Vector2 Pos, Dir;
            public float Speed, Left, HitRadius;
            public long Damage;
            public bool Done;
            public ForgeStage Stage;
            public int Index;
        }

        private readonly IForgeWorld _world;
        private readonly List<KeyValuePair<double, Action>> _timeline = new List<KeyValuePair<double, Action>>();
        private readonly List<Shot> _shots = new List<Shot>();
        private readonly List<KeyValuePair<double, IForgeFx>> _follow = new List<KeyValuePair<double, IForgeFx>>();
        private readonly System.Random _rnd;
        private double _time;

        /// <summary>Hits given and their damage (tests, page 3).</summary>
        public int HitCount { get; private set; }
        public long DamageDone { get; private set; }
        /// <summary>Effects shown; monsters called; stances taken.</summary>
        public int SpawnCount { get; private set; }
        public int SummonCount { get; private set; }
        /// <summary>Where the monsters were called, from the caster (tests).</summary>
        public List<Vector2> SummonSpots { get; } = new List<Vector2>();
        public int StanceCount { get; private set; }
        /// <summary>Statuses put on targets; stages skipped by their condition.</summary>
        public int StatusCount { get; private set; }
        public int SkippedStages { get; private set; }
        /// <summary>Hits of each stage; the decision of each stage (null: not yet).</summary>
        private readonly Dictionary<int, int> _stageHits = new Dictionary<int, int>();
        private readonly Dictionary<int, bool> _stageOn = new Dictionary<int, bool>();
        /// <summary>When the last action is due (s).</summary>
        public double EndTime { get; private set; }
        public bool IsDone => _time > EndTime && _shots.Count == 0 && _traps.Count == 0;

        private class Trap
        {
            public IForgeFx Fx;
            public Vector2 Pos;
            public float Radius, ArmedAt, Until;
            public long Damage;
            public ForgeStage Stage;
            public int Index;
        }

        private readonly List<Trap> _traps = new List<Trap>();
        /// <summary>Traps laid / burst (tests, page 4).</summary>
        public int TrapsLaid { get; private set; }
        public int TrapsBurst { get; private set; }
        /// <summary>Seconds before a trap can burst (it is seen first).</summary>
        public const float TRAP_ARMING = 0.5f;

        /// <summary>
        /// A cast from <paramref name="origin"/> aimed along <paramref name="dir"/>, at <paramref name="target"/> (strikes
        /// and rains); <paramref name="budget"/> = damage of the whole cast on one target.
        /// </summary>
        public ForgeSim(IForgeWorld world, IList<ForgeStage> stages, Vector2 origin, Vector2 dir, Vector2 target, long budget, int seed = 0, int extraDelayMs = 0)
        {
            _world = world;
            _rnd = seed == 0 ? new System.Random() : new System.Random(seed);
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
            dir.Normalize();
            // a longer casting (power option) before the first stage
            double t = Math.Max(0, extraDelayMs) / 1000.0;
            for (var idx = 0; idx < stages.Count; idx++)
            {
                var st = stages[idx];
                t += Math.Max(0, st.DelayMs) / 1000.0;
                var perHit = ForgeFormula.PerHit(budget, stages, st);
                Schedule(st, idx, t, origin, dir, target, perHit);
                // the next stage after this one has shown
                t += StageLength(st);
            }
        }

        /// <summary>A random point in a circle of <paramref name="radius"/> (evenly spread over its area).</summary>
        private Vector2 RandomInCircle(float radius)
        {
            var a = _rnd.NextDouble() * Math.PI * 2;
            var r = Math.Max(0f, radius) * Math.Sqrt(_rnd.NextDouble());
            return new Vector2((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r));
        }

        /// <summary>Time a stage takes (s) before the next one starts.</summary>
        public static double StageLength(ForgeStage st)
        {
            switch (st.Pattern)
            {
                case ForgePatternEnum.Projectile: return 0.15;
                case ForgePatternEnum.Summon:
                case ForgePatternEnum.Stance:
                case ForgePatternEnum.Trap:
                case ForgePatternEnum.Field: return 0.4;
                case ForgePatternEnum.Rain: return Math.Max(0, st.Count - 1) * st.IntervalMs / 1000.0 + 0.2;
                default: return Math.Max(0, st.Hits - 1) * st.IntervalMs / 1000.0 + 0.2;
            }
        }

        /// <summary>How long a stage acts (s): a trap waits, a field stays; the others as StageLength.</summary>
        public static double StageLasting(ForgeStage st) =>
            st.Pattern == ForgePatternEnum.Trap || st.Pattern == ForgePatternEnum.Field ? Math.Max(StageLength(st), st.LifeMs / 1000.0) : StageLength(st);

        private void At(double t, Action a)
        {
            _timeline.Add(new KeyValuePair<double, Action>(t, a));
            EndTime = Math.Max(EndTime, t);
        }

        /// <summary>
        /// A stage plays (decided at its first action, then kept): the first always; the others by their condition -
        /// the previous stage hit, a target low on HP, a target with a status.
        /// </summary>
        private bool StageOn(int idx, ForgeStage st)
        {
            if (_stageOn.TryGetValue(idx, out var on)) return on;
            switch (idx == 0 ? ForgeConditionEnum.Always : st.Condition)
            {
                case ForgeConditionEnum.PrevHit:
                    on = _stageHits.TryGetValue(idx - 1, out var h) && h > 0;
                    break;
                case ForgeConditionEnum.TargetLowHp:
                    on = _world.Targets().Any(x => _world.HpRatio(x.Key) * 100f <= st.ConditionValue);
                    break;
                case ForgeConditionEnum.TargetHasStatus:
                    on = _world.Targets().Any(x => _world.HasStatus(x.Key));
                    break;
                default:
                    on = true;
                    break;
            }
            _stageOn[idx] = on;
            if (!on) SkippedStages++;
            return on;
        }

        private void Schedule(ForgeStage st, int idx, double t0, Vector2 origin, Vector2 dir, Vector2 target, long perHit)
        {
            // an action of a stage whose condition fails does nothing
            void At(double t, Action a) => this.At(t, () => { if (StageOn(idx, st)) a(); });
            var life = Math.Max(0.2f, st.LifeMs / 1000f);
            switch (st.Pattern)
            {
                case ForgePatternEnum.Projectile:
                    At(t0, () =>
                    {
                        var n = Math.Max(1, st.Count);
                        var from = _world.CasterPos;
                        for (var i = 0; i < n; i++)
                        {
                            var off = n == 1 ? 0f : st.SpreadDeg * ((float)i / (n - 1) - 0.5f);
                            var d = Rotate(dir, off);
                            var travel = st.Range / Math.Max(0.1f, st.Speed);
                            var fx = Spawn(st, from, Angle(d), Math.Max(life, travel + 0.2f));
                            _shots.Add(new Shot { Fx = fx, Pos = from, Dir = d, Speed = Math.Max(0.1f, st.Speed), Left = st.Range, HitRadius = BODY_RADIUS + 0.4f * st.Scale, Damage = perHit, Stage = st, Index = idx });
                        }
                    });
                    break;
                case ForgePatternEnum.Strike:
                    for (var h = 0; h < Math.Max(1, st.Hits); h++)
                    {
                        var first = h == 0;
                        At(t0 + h * st.IntervalMs / 1000.0, () =>
                        {
                            if (first) Spawn(st, target, 0, Math.Max(life, (float)StageLength(st)));
                            HitAround(target, st.AreaRadius, perHit, st, idx);
                        });
                    }
                    break;
                case ForgePatternEnum.Rain:
                    for (var i = 0; i < Math.Max(1, st.Count); i++)
                    {
                        At(t0 + i * st.IntervalMs / 1000.0, () =>
                        {
                            var a = _rnd.NextDouble() * Math.PI * 2;
                            var r = st.Radius * Math.Sqrt(_rnd.NextDouble());
                            var p = target + new Vector2((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r));
                            Spawn(st, p, 0, life);
                            HitAround(p, BODY_RADIUS + 0.8f * st.Scale, perHit, st, idx);
                        });
                    }
                    break;
                case ForgePatternEnum.Summon:
                    At(t0, () =>
                    {
                        var n = Math.Max(1, st.Count);
                        var from = _world.CasterPos;
                        for (var i = 0; i < n; i++)
                        {
                            // staying: a random spot within the radius around the caster; moving: in front of it, side by side
                            var stay = ForgeFormula.SummonStays(st);
                            var p = stay ? from + RandomInCircle(st.Radius) : from + dir * 2f + new Vector2(0f, (i - (n - 1) / 2f) * 1.6f);
                            Spawn(st, p, 0, Math.Min(life, 2f));
                            SummonCount++;
                            SummonSpots.Add(p - from);
                            _world.Summon(st.SummonId, p, life, stay);
                        }
                    });
                    break;
                case ForgePatternEnum.Stance:
                    At(t0, () =>
                    {
                        var fx = Spawn(st, _world.CasterPos, 0, life);
                        _follow.Add(new KeyValuePair<double, IForgeFx>(_time + life, fx));
                        StanceCount++;
                        _world.Stance(st.HealPercent, st.AttackPercent, st.DefensePercent, life);
                    });
                    break;
                case ForgePatternEnum.Trap:
                    At(t0, () =>
                    {
                        // laid in a ring around the target point, each waits LifeMs
                        var n = Math.Max(1, st.Count);
                        for (var i = 0; i < n; i++)
                        {
                            var a = n == 1 ? 0.0 : Math.PI * 2 * i / n;
                            var r = n == 1 ? 0f : 1.2f + 0.3f * st.Radius;
                            var p = target + new Vector2((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r));
                            // the trap shows small while it waits
                            var fx = _world.Spawn(st.EffectPath, p, st.Scale * 0.45f, 0, life);
                            SpawnCount++;
                            _traps.Add(new Trap { Fx = fx, Pos = p, Radius = st.AreaRadius, ArmedAt = (float)_time + TRAP_ARMING, Until = (float)_time + life, Damage = perHit, Stage = st, Index = idx });
                            TrapsLaid++;
                        }
                    });
                    break;
                case ForgePatternEnum.Field:
                    {
                        // the effect again at every interval (a field that lasts), its hits on what stands in it
                        var ticks = st.FieldTicks;
                        for (var h = 0; h < ticks; h++)
                            At(t0 + h * Math.Max(100, st.IntervalMs) / 1000.0, () =>
                            {
                                Spawn(st, target, 0, Math.Max(0.6f, Math.Max(100, st.IntervalMs) / 1000f + 0.3f));
                                HitAround(target, st.AreaRadius, perHit, st, idx);
                            });
                    }
                    break;
                case ForgePatternEnum.Area:
                    var len = (float)StageLength(st);
                    At(t0, () =>
                    {
                        var fx = Spawn(st, _world.CasterPos, 0, Math.Max(life, len));
                        _follow.Add(new KeyValuePair<double, IForgeFx>(_time + Math.Max(life, len), fx));
                    });
                    for (var h = 0; h < Math.Max(1, st.Hits); h++)
                        At(t0 + h * st.IntervalMs / 1000.0, () => HitAround(_world.CasterPos, st.AreaRadius, perHit, st, idx));
                    break;
            }
        }

        private IForgeFx Spawn(ForgeStage st, Vector2 pos, float angle, float life)
        {
            SpawnCount++;
            return _world.Spawn(st.EffectPath, pos, st.Scale, angle, life);
        }

        private void HitAround(Vector2 centre, float radius, long damage, ForgeStage st, int idx)
        {
            foreach (var t in _world.Targets().ToList())
                if ((t.Value - centre).magnitude <= radius + BODY_RADIUS)
                    DoHit(t.Key, damage, st, idx);
        }

        /// <summary>A hit: its damage, the status of the stage by its chance.</summary>
        private void DoHit(object target, long damage, ForgeStage st, int idx)
        {
            HitCount++;
            DamageDone += damage;
            _stageHits[idx] = (_stageHits.TryGetValue(idx, out var n) ? n : 0) + 1;
            _world.Hit(target, damage, st);
            if (st != null && st.Status != ForgeStatusEnum.None && _rnd.Next(100) < st.StatusChance)
            {
                StatusCount++;
                _world.Status(target, st, damage);
            }
        }

        /// <summary>Moves the cast on by <paramref name="dt"/> seconds; false when it is over.</summary>
        public bool Update(float dt)
        {
            _time += dt;
            // due actions (an action may add others: copied first)
            var due = _timeline.Where(x => x.Key <= _time).ToList();
            _timeline.RemoveAll(x => x.Key <= _time);
            foreach (var a in due.OrderBy(x => x.Key))
                a.Value();
            // projectiles
            foreach (var s in _shots)
            {
                var step = s.Speed * dt;
                s.Pos += s.Dir * step;
                s.Left -= step;
                s.Fx?.SetPos(s.Pos);
                foreach (var t in _world.Targets())
                {
                    if ((t.Value - s.Pos).magnitude <= s.HitRadius)
                    {
                        DoHit(t.Key, s.Damage, s.Stage, s.Index);
                        s.Done = true;
                        break;
                    }
                }
                if (s.Left <= 0) s.Done = true;
                if (s.Done) s.Fx?.Destroy();
            }
            _shots.RemoveAll(x => x.Done);
            // traps: burst when an enemy comes within their radius, gone after their time
            foreach (var tr in _traps.ToList())
            {
                if (_time >= tr.Until) { tr.Fx?.Destroy(); _traps.Remove(tr); continue; }
                if (_time < tr.ArmedAt || !StageOn(tr.Index, tr.Stage)) continue;
                if (!_world.Targets().Any(x => (x.Value - tr.Pos).magnitude <= tr.Radius + BODY_RADIUS)) continue;
                tr.Fx?.Destroy();
                _traps.Remove(tr);
                TrapsBurst++;
                Spawn(tr.Stage, tr.Pos, 0, Math.Max(0.6f, tr.Stage.LifeMs / 1000f > 2f ? 1.5f : tr.Stage.LifeMs / 1000f));
                HitAround(tr.Pos, tr.Radius, tr.Damage, tr.Stage, tr.Index);
            }
            // area effects follow the caster
            _follow.RemoveAll(x => x.Key < _time);
            foreach (var f in _follow) f.Value?.SetPos(_world.CasterPos);
            return !IsDone;
        }

        /// <summary>Everything of the cast removed (battle over, window closed).</summary>
        public void Stop()
        {
            foreach (var s in _shots) s.Fx?.Destroy();
            _shots.Clear();
            foreach (var t in _traps) t.Fx?.Destroy();
            _traps.Clear();
            _timeline.Clear();
            _follow.Clear();
            EndTime = 0;
        }

        public static Vector2 Rotate(Vector2 v, float deg)
        {
            var r = deg * (float)(Math.PI / 180.0);
            var c = Mathf.Cos(r);
            var s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        public static float Angle(Vector2 v) => Mathf.Atan2(v.y, v.x) * (float)(180.0 / Math.PI);
    }
}
