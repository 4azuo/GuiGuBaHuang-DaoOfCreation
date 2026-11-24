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
        /// <summary>A hit of <paramref name="damage"/> on a target.</summary>
        void Hit(object target, long damage);
        /// <summary>A monster (BattleUnitAttr id) called at <paramref name="pos"/> for <paramref name="lifeSec"/>.</summary>
        void Summon(int monsterId, Vector2 pos, float lifeSec);
        /// <summary>A stance on the caster: heal, attack and defense up (%) for <paramref name="lifeSec"/>.</summary>
        void Stance(int healPercent, int attackPercent, int defensePercent, float lifeSec);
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
        public int StanceCount { get; private set; }
        /// <summary>When the last action is due (s).</summary>
        public double EndTime { get; private set; }
        public bool IsDone => _time > EndTime && _shots.Count == 0;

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
            foreach (var st in stages)
            {
                t += Math.Max(0, st.DelayMs) / 1000.0;
                var perHit = ForgeFormula.PerHit(budget, stages, st);
                Schedule(st, t, origin, dir, target, perHit);
                // the next stage after this one has shown
                t += StageLength(st);
            }
        }

        /// <summary>Time a stage takes (s) before the next one starts.</summary>
        public static double StageLength(ForgeStage st)
        {
            switch (st.Pattern)
            {
                case ForgePatternEnum.Projectile: return 0.15;
                case ForgePatternEnum.Summon:
                case ForgePatternEnum.Stance: return 0.4;
                case ForgePatternEnum.Rain: return Math.Max(0, st.Count - 1) * st.IntervalMs / 1000.0 + 0.2;
                default: return Math.Max(0, st.Hits - 1) * st.IntervalMs / 1000.0 + 0.2;
            }
        }

        private void At(double t, Action a)
        {
            _timeline.Add(new KeyValuePair<double, Action>(t, a));
            EndTime = Math.Max(EndTime, t);
        }

        private void Schedule(ForgeStage st, double t0, Vector2 origin, Vector2 dir, Vector2 target, long perHit)
        {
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
                            _shots.Add(new Shot { Fx = fx, Pos = from, Dir = d, Speed = Math.Max(0.1f, st.Speed), Left = st.Range, HitRadius = BODY_RADIUS + 0.4f * st.Scale, Damage = perHit });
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
                            HitAround(target, st.Radius, perHit);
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
                            HitAround(p, BODY_RADIUS + 0.8f * st.Scale, perHit);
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
                            // in front of the caster, side by side
                            var p = from + dir * 2f + new Vector2(0f, (i - (n - 1) / 2f) * 1.6f);
                            Spawn(st, p, 0, Math.Min(life, 2f));
                            SummonCount++;
                            _world.Summon(st.SummonId, p, life);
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
                case ForgePatternEnum.Area:
                    var len = (float)StageLength(st);
                    At(t0, () =>
                    {
                        var fx = Spawn(st, _world.CasterPos, 0, Math.Max(life, len));
                        _follow.Add(new KeyValuePair<double, IForgeFx>(_time + Math.Max(life, len), fx));
                    });
                    for (var h = 0; h < Math.Max(1, st.Hits); h++)
                        At(t0 + h * st.IntervalMs / 1000.0, () => HitAround(_world.CasterPos, st.Radius, perHit));
                    break;
            }
        }

        private IForgeFx Spawn(ForgeStage st, Vector2 pos, float angle, float life)
        {
            SpawnCount++;
            return _world.Spawn(st.EffectPath, pos, st.Scale, angle, life);
        }

        private void HitAround(Vector2 centre, float radius, long damage)
        {
            foreach (var t in _world.Targets().ToList())
                if ((t.Value - centre).magnitude <= radius + BODY_RADIUS)
                    DoHit(t.Key, damage);
        }

        private void DoHit(object target, long damage)
        {
            HitCount++;
            DamageDone += damage;
            _world.Hit(target, damage);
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
                        DoHit(t.Key, s.Damage);
                        s.Done = true;
                        break;
                    }
                }
                if (s.Left <= 0) s.Done = true;
                if (s.Done) s.Fx?.Destroy();
            }
            _shots.RemoveAll(x => x.Done);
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
