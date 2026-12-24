using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ModLib.Helper;

namespace MOD_rLvJjS.Helper
{
    /// <summary>A shown effect of a cast (battle effect or preview object).</summary>
    public interface IForgeFx
    {
        void SetPos(Vector2 pos);
        /// <summary>Turned to <paramref name="angleDeg"/> (a homing projectile).</summary>
        void SetAngle(float angleDeg);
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
        /// <summary>Where the body of a target starts above its position (ForgeSim.BODY_HEIGHT tall): 0 in a battle (the
        /// position of a unit is its feet), below 0 where the position is the middle of the figure (preview).</summary>
        float BodyBase { get; }
        /// <summary>What tells a target from another (the same for two wrappers of one unit of the game).</summary>
        object IdOf(object target);
        /// <summary>A hit of <paramref name="damage"/> on a target by a stage (its effect gives the kind of the hit).</summary>
        void Hit(object target, long damage, ForgeStage stage);
        /// <summary>A monster (BattleUnitAttr id) called at <paramref name="pos"/> for <paramref name="lifeSec"/>; it
        /// stays there (<paramref name="stay"/>) or moves to fight.</summary>
        void Summon(int monsterId, Vector2 pos, float lifeSec, bool stay);
        /// <summary>The stance <paramref name="stage"/> (number <paramref name="index"/> of the art) on the caster: heal, attack and
        /// defense up (%) for <paramref name="lifeSec"/>; cast again it is renewed, or added when it stacks.</summary>
        void Stance(ForgeStage stage, int index, float lifeSec);
        /// <summary>The status of <paramref name="stage"/> put on a target hit by <paramref name="hitDamage"/>.</summary>
        void Status(object target, ForgeStage stage, long hitDamage);
        /// <summary>HP of a target (share of its max, 0..1); a status on it (conditions of the stages).</summary>
        float HpRatio(object target);
        bool HasStatus(object target);
        /// <summary>A mark put on a target (returns how many it has); its marks taken (how many it had).</summary>
        int AddMark(object target);
        int TakeMarks(object target);
        /// <summary>A target moved towards a point (a pulling field).</summary>
        void Pull(object target, Vector2 to, float distance);
        /// <summary>The caster and its allies within a circle helped by a field (stage number <paramref name="index"/> of the art)
        /// for <paramref name="sec"/>, renewed at each of its ticks; how many.</summary>
        int Support(ForgeFieldEnum field, int index, Vector2 centre, float radius, float sec);
        /// <summary>A special zone of <paramref name="stage"/> (slowed time, binding, gravity, gale) at a point for
        /// <paramref name="sec"/>: its id, 0 when its upkeep cannot be paid (it does not start).</summary>
        int Zone(ForgeStage stage, Vector2 centre, float radius, float sec);
        /// <summary>The zone still acts (its time not over, its upkeep paid).</summary>
        bool ZoneOn(int id);
        /// <summary>A double of the caster at <paramref name="pos"/> for <paramref name="lifeSec"/>, moving or bound there.</summary>
        void Clone(ForgeStage stage, Vector2 pos, float lifeSec, bool stay);
        /// <summary>Marks of the caster on a target (a lock on the marked).</summary>
        int MarksOn(object target);
    }

    /// <summary>
    /// One cast of a forged martial art: its stages one after the other (delay of each stage), each by its pattern.
    /// Driven by Update(dt) every frame; the same code plays in a battle and in the preview.
    /// </summary>
    public class ForgeSim
    {
        /// <summary>Radius of the body of a target on the ground (an area hits it within this + its radius).</summary>
        public const float BODY_RADIUS = 0.6f;
        /// <summary>The body of a target for a projectile: from its feet up to its head (BODY_HEIGHT), BODY_HALF_WIDTH
        /// wide each side (a unit of the game in a battle: ~1.15 x 0.6 world units).</summary>
        public const float BODY_HEIGHT = 1.15f;
        public const float BODY_HALF_WIDTH = 0.3f;

        /// <summary>
        /// Radius of what a projectile shows: a quarter of the smaller side of its effect (EffectCatalogItem Width / Height:
        /// the box of its particles, trails and sparks included) x its scale; 0.4 x scale when the size is not known.
        /// </summary>
        public static float ShotRadius(ForgeStage st)
        {
            var e = string.IsNullOrEmpty(st?.EffectPath) ? null : EffectCatalogHelper.Find(st.EffectPath);
            var r = e != null && e.Width > 0f && e.Height > 0f ? Math.Max(0.15f, Math.Min(1.5f, Math.Min(e.Width, e.Height) * 0.25f)) : 0.4f;
            return r * Math.Max(0.1f, st?.Scale ?? 1f);
        }

        /// <summary>How far from the body of a target a projectile hits it (its radius + half the body).</summary>
        public static float HitRadiusOf(ForgeStage st) => ShotRadius(st) + BODY_HALF_WIDTH;

        /// <summary>Distance from a point to the body of a target standing at <paramref name="at"/>.</summary>
        private float ToBody(Vector2 q, Vector2 at)
        {
            var lo = at.y + _world.BodyBase;
            var dy = q.y < lo ? lo - q.y : q.y > lo + BODY_HEIGHT ? q.y - lo - BODY_HEIGHT : 0f;
            var dx = q.x - at.x;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>The way of a projectile this frame (from, to) passes within <paramref name="radius"/> of the body at
        /// <paramref name="at"/> (sampled every 0.2: a fast one does not jump over a body).</summary>
        private bool Touches(Vector2 from, Vector2 to, Vector2 at, float radius)
        {
            var n = Math.Max(1, (int)Math.Ceiling((to - from).magnitude / 0.2f));
            for (var k = 0; k <= n; k++)
                if (ToBody(Vector2.Lerp(from, to, k / (float)n), at) <= radius) return true;
            return false;
        }

        private class Shot
        {
            public IForgeFx Fx;
            public Vector2 Pos, Dir;
            public float Speed, Left, HitRadius;
            public long Damage;
            public bool Done;
            public ForgeStage Stage;
            public int Index;
            /// <summary>Turns to the nearest enemy (degrees a second); targets it still goes through; targets already hit.</summary>
            public float Homing;
            public int Pierce;
            /// <summary>How it chooses its target; the target it is locked on (its id; null: none yet).</summary>
            public ForgeSeekEnum Seek;
            public object Lock;
            public readonly HashSet<object> Hit = new HashSet<object>();
            public ForgePathEnum Path;
            /// <summary>Where it would be without its sway (Wave), how far it went; its side (Wave, Arc).</summary>
            public Vector2 Base;
            public float Gone, Side;
            /// <summary>Arc: the ends and the bend of its way. Boomerang: coming back. Bounce: bounces left.</summary>
            public Vector2 From, Bend, To;
            public bool Back;
            public int Bounces;
            /// <summary>Hover: still gathering (s), its place around the caster.</summary>
            public float Wait;
            public Vector2 Around, Aim;
        }

        private Shot NewShot(ForgeStage st, int idx, long perHit, Vector2 from, Vector2 d, Vector2 target, int i, int n)
        {
            var arc = st.Path == ForgePathEnum.Arc;
            var side = n == 1 ? 1f : (i % 2 == 0 ? 1f : -1f) * (1f + i / 2) / (1f + (n - 1) / 2);
            var chord = target - from;
            var perp = new Vector2(-chord.y, chord.x);
            if (perp.sqrMagnitude > 0.0001f) perp.Normalize();
            var travel = st.Range / Math.Max(0.1f, st.Speed) * (st.Path == ForgePathEnum.Boomerang ? 2.5f : st.Path == ForgePathEnum.Bounce ? 2f : arc ? 1.5f : 1f);
            var hover = st.Rhythm == ForgeRhythmEnum.Hover ? ForgeFormula.Cfg.HoverSec : 0f;
            var fx = Spawn(st, from, VectorHelper.AngleDeg(d), Math.Max(Math.Max(0.2f, st.LifeMs / 1000f), travel + hover + 0.3f));
            var s = new Shot
            {
                Fx = fx, Pos = from, Base = from, Dir = d, Speed = Math.Max(0.1f, st.Speed), Left = st.Range, HitRadius = HitRadiusOf(st), Damage = perHit, Stage = st, Index = idx,
                Homing = ForgeFormula.HomingOf(st), Pierce = ForgeFormula.PierceOf(st), Seek = ForgeFormula.SeekOf(st), Path = st.Path, Side = side,
                From = from, To = target, Bend = from + chord * 0.45f + perp * side * Math.Max(2f, chord.magnitude * 0.5f),
                Bounces = st.Path == ForgePathEnum.Bounce ? ForgeFormula.Cfg.BounceCount : 0, Wait = hover, Aim = target,
            };
            if (hover > 0f)
            {
                var a = Math.PI * (n == 1 ? 0.5 : i / (double)(n - 1));
                s.Around = new Vector2((float)Math.Cos(a) * 1.6f, 0.6f + (float)Math.Sin(a) * 1.3f);
            }
            return s;
        }

        /// <summary>Bounces, turns back, pulls, helps of the cast (tests).</summary>
        public int Bounced { get; private set; }
        public int TurnedBack { get; private set; }
        /// <summary>Frames a locked projectile turned straight at its target (inside its turning circle; tests).</summary>
        public int Steered { get; private set; }
        public int Helped { get; private set; }
        public int MarksPut { get; private set; }
        public int MarksBurst { get; private set; }

        /// <summary>A projectile moved by its path; false: it is over.</summary>
        private bool Fly(Shot s, float dt)
        {
            if (s.Wait > 0f)
            {
                s.Wait -= dt;
                s.Pos = _world.CasterPos + s.Around;
                if (s.Wait <= 0f)
                {
                    // leaves for the target, from where it waited
                    var d = s.Aim - s.Pos;
                    if (d.sqrMagnitude > 0.0001f) { d.Normalize(); s.Dir = d; }
                    s.Base = s.From = s.Pos;
                    var chord = s.To - s.From;
                    var perp = new Vector2(-chord.y, chord.x);
                    if (perp.sqrMagnitude > 0.0001f) perp.Normalize();
                    s.Bend = s.From + chord * 0.45f + perp * s.Side * Math.Max(2f, chord.magnitude * 0.5f);
                    s.Fx?.SetAngle(VectorHelper.AngleDeg(s.Dir) + s.Stage.AngleDeg);
                }
                s.Fx?.SetPos(s.Pos);
                return true;
            }
            var step = s.Speed * dt;
            var before = s.Pos;
            if (s.Path == ForgePathEnum.Arc && s.Gone >= 0f)
            {
                var len = Math.Max(1f, ((s.Bend - s.From).magnitude + (s.To - s.Bend).magnitude) * 0.9f);
                s.Gone += step;
                var t = s.Gone / len;
                if (t >= 1f)
                {
                    // past the target point: straight on
                    s.Dir = s.To - s.Bend;
                    if (s.Dir.sqrMagnitude > 0.0001f) s.Dir = s.Dir.normalized;
                    s.Pos = s.Base = s.To;
                    s.Left = Math.Max(0f, s.Left - len);
                    s.Gone = -1f;
                }
                else s.Pos = s.Base = s.From * ((1 - t) * (1 - t)) + s.Bend * (2 * t * (1 - t)) + s.To * (t * t);
            }
            else if (s.Path == ForgePathEnum.Boomerang && s.Back)
            {
                var home = _world.CasterPos - s.Pos;
                if (home.magnitude <= Math.Max(0.6f, step)) return false;
                s.Dir = home.normalized;
                s.Pos += s.Dir * step;
                s.Left -= step;
                if (s.Left <= -60f) return false;
            }
            else
            {
                if (s.Homing > 0f) Turn(s, dt);
                s.Base += s.Dir * step;
                s.Left -= step;
                s.Gone += s.Path == ForgePathEnum.Wave ? step : 0f;
                s.Pos = s.Path == ForgePathEnum.Wave ? s.Base + new Vector2(-s.Dir.y, s.Dir.x) * (float)Math.Sin(s.Gone * 1.1) * 1.4f * Math.Sign(s.Side) : s.Base;
            }
            s.Fx?.SetPos(s.Pos);
            if (s.Path != ForgePathEnum.Straight && (s.Pos - before).sqrMagnitude > 0.000001f) s.Fx?.SetAngle(VectorHelper.AngleDeg(s.Pos - before) + s.Stage.AngleDeg);
            return true;
        }

        /// <summary>A bouncing projectile goes to the nearest target not hit yet; false: none near.</summary>
        private bool Bounce(Shot s)
        {
            if (s.Bounces-- <= 0) return false;
            var next = _world.Targets().Where(t => !s.Hit.Contains(_world.IdOf(t.Key)) && (t.Value - s.Pos).magnitude <= ForgeFormula.Cfg.BounceRange)
                .OrderBy(t => (t.Value - s.Pos).sqrMagnitude).Select(t => (Vector2?)t.Value).FirstOrDefault();
            if (next == null) return false;
            s.Dir = (next.Value - s.Pos).normalized;
            s.Base = s.Pos;
            s.Left = ForgeFormula.Cfg.BounceRange + 1f;
            s.Damage = Math.Max(1, (long)Math.Round(s.Damage * ForgeFormula.Cfg.PierceDamageMul));
            s.Fx?.SetAngle(VectorHelper.AngleDeg(s.Dir) + s.Stage.AngleDeg);
            Bounced++;
            return true;
        }

        private readonly IForgeWorld _world;
        private readonly List<KeyValuePair<double, Action>> _timeline = new List<KeyValuePair<double, Action>>();
        private readonly List<Shot> _shots = new List<Shot>();
        /// <summary>Stopped (battle over) while it was moving on: what is left of the frame is not done.</summary>
        private bool _stopped;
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
        /// <summary>Where the cast starts and the point it aims at (the reach of a condition). Floats: a field of a Unity type
        /// in this class would load UnityEngine with it (the unit tests use it without the game).</summary>
        private float _ox, _oy, _tx, _ty;

        /// <summary>
        /// The enemies a condition of a stage reads: those within reach of where it acts - around the caster for an area (its
        /// radius) or a projectile (its range), around the target point for the others (their radius) - + ConditionReach.
        /// </summary>
        private IEnumerable<KeyValuePair<object, Vector2>> InReach(ForgeStage st)
        {
            var extra = Math.Max(0.5f, ForgeFormula.Cfg.ConditionReach);
            var around = st.Pattern == ForgePatternEnum.Area || st.Pattern == ForgePatternEnum.Projectile ? new Vector2(_ox, _oy) : new Vector2(_tx, _ty);
            var r = st.Pattern == ForgePatternEnum.Projectile ? Math.Max(st.Range, st.AreaRadius) + extra : Math.Max(extra, st.AreaRadius + extra);
            foreach (var t in _world.Targets())
                if ((t.Value - around).magnitude <= r) yield return t;
        }
        /// <summary>When the last action is due (s).</summary>
        public double EndTime { get; private set; }
        public bool IsDone => _time > EndTime && _shots.Count == 0 && _traps.Count == 0;

        private class Trap
        {
            public IForgeFx Fx;
            public Vector2 Pos;
            public float Radius, ArmedAt, Until;
            /// <summary>Waits this long once touched (s); when it bursts (0: not touched yet).</summary>
            public float Fuse, BurstAt;
            public long Damage;
            public ForgeStage Stage;
            public int Index;
        }

        private readonly List<Trap> _traps = new List<Trap>();
        /// <summary>Traps laid / burst (tests, page 4).</summary>
        public int TrapsLaid { get; private set; }
        public int TrapsBurst { get; private set; }
        public int TrapsTouched { get; private set; }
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
            _ox = origin.x; _oy = origin.y;
            _tx = target.x; _ty = target.y;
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
                case ForgePatternEnum.Projectile: return 0.15 + (st.Rhythm == ForgeRhythmEnum.Sequence ? Math.Max(0, st.Count - 1) * Math.Max(50, st.IntervalMs) / 1000.0 : st.Rhythm == ForgeRhythmEnum.Hover ? ForgeFormula.Cfg.HoverSec : 0.0);
                case ForgePatternEnum.Summon:
                case ForgePatternEnum.Stance:
                case ForgePatternEnum.Trap:
                case ForgePatternEnum.Clone:
                case ForgePatternEnum.Field: return 0.4;
                case ForgePatternEnum.Rain: return Math.Max(0, st.Count - 1) * st.IntervalMs / 1000.0 + 0.2;
                default: return Math.Max(0, st.Hits - 1) * st.IntervalMs / 1000.0 + 0.2;
            }
        }

        /// <summary>How long a stage acts (s): a trap waits, a field stays; the others as StageLength.</summary>
        public static double StageLasting(ForgeStage st) =>
            st.Pattern == ForgePatternEnum.Trap || st.Pattern == ForgePatternEnum.Field ? Math.Max(StageLength(st), (ForgeFormula.PlayedLifeMs(st) + ForgeFormula.FuseOf(st)) / 1000.0) : StageLength(st);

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
                    on = InReach(st).Any(x => _world.HpRatio(x.Key) * 100f <= st.ConditionValue);
                    break;
                case ForgeConditionEnum.TargetHasStatus:
                    on = InReach(st).Any(x => _world.HasStatus(x.Key));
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
                    {
                        var n = Math.Max(1, st.Count);
                        for (var k = 0; k < n; k++)
                        {
                            var i = k;
                            var when = st.Rhythm == ForgeRhythmEnum.Sequence ? i * Math.Max(50, st.IntervalMs) / 1000.0 : 0.0;
                            At(t0 + when, () =>
                            {
                                var off = n == 1 ? 0f : st.SpreadDeg * ((float)i / (n - 1) - 0.5f);
                                _shots.Add(NewShot(st, idx, perHit, _world.CasterPos, VectorHelper.Rotate(dir, off), target, i, n));
                            });
                        }
                    }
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
                        _world.Stance(st, idx, life);
                    });
                    break;
                case ForgePatternEnum.Clone:
                    At(t0, () =>
                    {
                        // beside the caster, on the side of the aim
                        var p = _world.CasterPos + dir * 1.5f + new Vector2(-dir.y, dir.x) * 1.2f;
                        Spawn(st, p, 0, Math.Min(life, 2f));
                        CloneCount++;
                        _world.Clone(st, p, life, st.SummonStay);
                    });
                    break;
                case ForgePatternEnum.Trap:
                    At(t0, () =>
                    {
                        // laid by the layout, each waits LifeMs
                        var n = Math.Max(1, st.Count);
                        for (var i = 0; i < n; i++)
                        {
                            var p = TrapSpot(st, i, n, _world.CasterPos, dir, target);
                            // the trap shows small while it waits
                            var fx = _world.Spawn(st.EffectPath, p, st.Scale * 0.45f, st.AngleDeg, life);
                            SpawnCount++;
                            _traps.Add(new Trap { Fx = fx, Pos = p, Radius = st.AreaRadius, ArmedAt = (float)_time + TRAP_ARMING, Until = (float)_time + life, Damage = perHit, Fuse = ForgeFormula.FuseOf(st) / 1000f, Stage = st, Index = idx });
                            TrapsLaid++;
                        }
                    });
                    break;
                case ForgePatternEnum.Field:
                    {
                        // the effect again at every interval (a field that lasts), its hits on what stands in it
                        var ticks = st.FieldTicks;
                        var fuse = ForgeFormula.FuseOf(st) / 1000.0;
                        // a special zone: made at the first tick (0: its upkeep could not be paid), it stops the field when it ends
                        var zone = -1;
                        if (fuse > 0) At(t0, () => { _world.Spawn(st.EffectPath, target, st.Scale * 0.45f, st.AngleDeg, (float)fuse); SpawnCount++; });
                        for (var h = 0; h < ticks; h++)
                        {
                            var k = h;
                            At(t0 + fuse + h * Math.Max(100, st.IntervalMs) / 1000.0, () =>
                            {
                                var every = Math.Max(100, st.IntervalMs) / 1000f;
                                if (st.IsZone)
                                {
                                    if (zone < 0) { zone = _world.Zone(st, target, st.AreaRadius, ticks * every + 0.1f); if (zone > 0) ZonesMade++; }
                                    if (zone <= 0 || !_world.ZoneOn(zone)) return;
                                }
                                var f = ticks <= 1 ? 1f : FieldFactor(st.Field, k / (float)(ticks - 1));
                                // a field that helps stays around its caster
                                var centre = st.IsSupport ? _world.CasterPos : target;
                                SpawnCount++;
                                _world.Spawn(st.EffectPath, centre, st.Scale * f, st.AngleDeg, Math.Max(0.6f, every + 0.3f));
                                if (st.IsSupport) { Helped += _world.Support(st.Field, idx, centre, st.AreaRadius, every + 0.3f); return; }
                                if (st.Field == ForgeFieldEnum.Pull)
                                    foreach (var x in _world.Targets().ToList())
                                        if ((x.Value - centre).magnitude <= st.AreaRadius + BODY_RADIUS) _world.Pull(x.Key, centre, ForgeFormula.Cfg.FieldPull);
                                HitAround(centre, st.AreaRadius * f, perHit, st, idx);
                            });
                        }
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

        /// <summary>Targets a projectile went through; degrees the homing projectiles turned (tests).</summary>
        public int Pierced { get; private set; }
        public float Turned { get; private set; }
        /// <summary>Doubles made, special zones made, targets locked on by projectiles (tests).</summary>
        public int CloneCount { get; private set; }
        public int ZonesMade { get; private set; }
        public int Locks { get; private set; }

        /// <summary>
        /// The target a homing projectile turns to: in front, the nearest not hit yet (Front); locked (any direction), kept
        /// until it dies, then the next by the same rule: the nearest, the lowest on HP, one with marks of the caster.
        /// </summary>
        private Vector2? SeekTarget(Shot s)
        {
            var all = _world.Targets().Where(t => !s.Hit.Contains(_world.IdOf(t.Key))).ToList();
            if (s.Seek == ForgeSeekEnum.Front)
                return all.Where(t => Vector2.Dot(t.Value - s.Pos, s.Dir) > 0f).OrderBy(t => (t.Value - s.Pos).sqrMagnitude).Select(t => (Vector2?)t.Value).FirstOrDefault();
            if (s.Lock != null)
                foreach (var t in all)
                    if (Equals(_world.IdOf(t.Key), s.Lock)) return t.Value;
            if (all.Count == 0) return null;
            IEnumerable<KeyValuePair<object, Vector2>> order = all.OrderBy(t => (t.Value - s.Pos).sqrMagnitude);
            if (s.Seek == ForgeSeekEnum.LockWeakest) order = all.OrderBy(t => _world.HpRatio(t.Key)).ThenBy(t => (t.Value - s.Pos).sqrMagnitude);
            else if (s.Seek == ForgeSeekEnum.LockMarked) order = all.OrderByDescending(t => _world.MarksOn(t.Key) > 0).ThenBy(t => (t.Value - s.Pos).sqrMagnitude);
            var pick = order.First();
            s.Lock = _world.IdOf(pick.Key);
            Locks++;
            return pick.Value;
        }

        /// <summary>A homing projectile turns to its target (SeekTarget) by at most Homing degrees a second.</summary>
        private void Turn(Shot s, float dt)
        {
            var best = SeekTarget(s);
            if (best == null) return;
            var want = VectorHelper.AngleDeg(best.Value - s.Pos);
            var diff = want - VectorHelper.AngleDeg(s.Dir);
            while (diff > 180f) diff -= 360f;
            while (diff < -180f) diff += 360f;
            var max = s.Homing * dt;
            // a projectile locked on its target (Soul Chase) inside its turning circle (speed / turn rate) would circle it for
            // ever: it turns straight at it there
            if (s.Lock != null && s.Homing > 0f)
            {
                var radius = s.Speed / (s.Homing * (float)Math.PI / 180f);
                if ((best.Value - s.Pos).magnitude <= radius * 1.5f) { max = 180f; Steered++; }
            }
            var turn = Math.Max(-max, Math.Min(max, diff));
            if (Math.Abs(turn) < 0.01f) return;
            s.Dir = VectorHelper.Rotate(s.Dir, turn);
            Turned += Math.Abs(turn);
            s.Fx?.SetAngle(VectorHelper.AngleDeg(s.Dir) + s.Stage.AngleDeg);
        }

        private IForgeFx Spawn(ForgeStage st, Vector2 pos, float angle, float life)
        {
            SpawnCount++;
            return _world.Spawn(st.EffectPath, pos, st.Scale, angle + st.AngleDeg, life);
        }

        /// <summary>Size of a growing / shrinking field at a share of its time.</summary>
        public static float FieldFactor(ForgeFieldEnum field, float t)
        {
            var c = ForgeFormula.Cfg;
            return field == ForgeFieldEnum.Grow ? c.FieldSmall + (c.FieldLarge - c.FieldSmall) * t : field == ForgeFieldEnum.Shrink ? c.FieldLarge + (c.FieldSmall - c.FieldLarge) * t : 1f;
        }

        /// <summary>Where a trap of a stage is laid.</summary>
        public static Vector2 TrapSpot(ForgeStage st, int i, int n, Vector2 caster, Vector2 dir, Vector2 target)
        {
            if (n == 1 && st.Layout != ForgeLayoutEnum.Caster) return target;
            switch (st.Layout)
            {
                case ForgeLayoutEnum.Line: return target + new Vector2(-dir.y, dir.x) * ((i - (n - 1) / 2f) * Math.Max(1.2f, st.Radius));
                case ForgeLayoutEnum.Path: return caster + (target - caster) * ((i + 1f) / n);
                default:
                    var a = Math.PI * 2 * i / n;
                    var r = 1.2f + 0.3f * st.Radius;
                    return (st.Layout == ForgeLayoutEnum.Caster ? caster : target) + new Vector2((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r));
            }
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
            if (st != null && st.Mark == ForgeMarkEnum.Detonate)
            {
                var marks = _world.TakeMarks(target);
                MarksBurst += marks;
                damage = (long)Math.Round(damage * ForgeFormula.MarkBurst(marks));
            }
            HitCount++;
            DamageDone += damage;
            _stageHits[idx] = (_stageHits.TryGetValue(idx, out var n) ? n : 0) + 1;
            _world.Hit(target, damage, st);
            if (st != null && st.Mark == ForgeMarkEnum.Apply) { _world.AddMark(target); MarksPut++; }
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
            {
                if (_stopped) return false;
                a.Value();
            }
            // projectiles (a hit may stop the cast: the last enemy killed ends the battle, ForgeBattle.Clear)
            foreach (var s in _shots.ToArray())
            {
                if (_stopped) return false;
                var was = s.Pos;
                if (!Fly(s, dt)) { s.Done = true; s.Fx?.Destroy(); continue; }
                if (s.Wait > 0f) continue;
                // the way it went this frame against the bodies (just leaving a hover: from where it is)
                if ((s.Pos - was).sqrMagnitude > 4f) was = s.Pos;
                foreach (var t in _world.Targets())
                {
                    if (!Touches(was, s.Pos, t.Value, s.HitRadius) || !s.Hit.Add(_world.IdOf(t.Key))) continue;
                    DoHit(t.Key, s.Damage, s.Stage, s.Index);
                    // a boomerang flies through; a bouncing one goes to the next target
                    if (s.Path == ForgePathEnum.Boomerang) continue;
                    if (s.Bounces > 0 && s.Path == ForgePathEnum.Bounce) { if (!Bounce(s)) s.Done = true; break; }
                    if (s.Pierce-- <= 0) { s.Done = true; break; }
                    // a piercing projectile goes on, weaker
                    s.Damage = Math.Max(1, (long)Math.Round(s.Damage * ForgeFormula.Cfg.PierceDamageMul));
                    Pierced++;
                }
                if (s.Path == ForgePathEnum.Boomerang && !s.Back && s.Left <= 0) { s.Back = true; s.Hit.Clear(); TurnedBack++; }
                else if (s.Left <= 0 && !s.Back && !(s.Path == ForgePathEnum.Arc && s.Gone >= 0f)) s.Done = true;
                if (s.Done) s.Fx?.Destroy();
            }
            _shots.RemoveAll(x => x.Done);
            // traps: burst when an enemy comes within their radius, gone after their time
            foreach (var tr in _traps.ToList())
            {
                if (_stopped) return false;
                if (tr.BurstAt <= 0f)
                {
                    if (_time >= tr.Until) { tr.Fx?.Destroy(); _traps.Remove(tr); continue; }
                    if (_time < tr.ArmedAt || !StageOn(tr.Index, tr.Stage)) continue;
                    if (!_world.Targets().Any(x => (x.Value - tr.Pos).magnitude <= tr.Radius + BODY_RADIUS)) continue;
                    if (tr.Fuse > 0f)
                    {
                        // touched: seen larger while its fuse burns
                        tr.BurstAt = (float)_time + tr.Fuse;
                        tr.Fx?.Destroy();
                        tr.Fx = _world.Spawn(tr.Stage.EffectPath, tr.Pos, tr.Stage.Scale * 0.75f, tr.Stage.AngleDeg, tr.Fuse + 0.1f);
                        SpawnCount++;
                        TrapsTouched++;
                        continue;
                    }
                }
                else if (_time < tr.BurstAt) continue;
                tr.Fx?.Destroy();
                _traps.Remove(tr);
                TrapsBurst++;
                Spawn(tr.Stage, tr.Pos, 0, Math.Max(0.6f, tr.Stage.LifeMs / 1000f > 2f ? 1.5f : tr.Stage.LifeMs / 1000f));
                HitAround(tr.Pos, tr.Radius, tr.Damage, tr.Stage, tr.Index);
            }
            // area effects follow the caster
            if (_stopped) return false;
            _follow.RemoveAll(x => x.Key < _time);
            foreach (var f in _follow) f.Value?.SetPos(_world.CasterPos);
            return !IsDone;
        }

        /// <summary>Everything of the cast removed (battle over, window closed).</summary>
        public void Stop()
        {
            _stopped = true;
            foreach (var s in _shots) s.Fx?.Destroy();
            _shots.Clear();
            foreach (var t in _traps) t.Fx?.Destroy();
            _traps.Clear();
            _timeline.Clear();
            _follow.Clear();
            EndTime = 0;
        }
    }
}
