using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// The special effects that last in a battle (docs/DaoOfCreation/06-Special-Effects-Survey.md): the zones of the fields
    /// (slowed time, binding, gravity, gale) acting on the enemies of their caster standing in them, and the doubles of the
    /// casters (clones). Each one has its time and its upkeep: every second a share of the caster's max MP (SP for the weapon
    /// arts) is paid; when it cannot be, it ends at once. Moved on every frame (SkillForgeEvent.OnMonoUpdate).
    /// Measured by TB-08 / TB-09: a state of the game must be put once for its whole time (renewing it does not hold), a
    /// pull / push must move every frame, a projectile already flying cannot be slowed (the units in the zone cast slower ones:
    /// MissileDataBase.speed), the cooldowns run by the skill rates (100 = normal, 50 = twice as long).
    /// </summary>
    public static class ForgeZones
    {
        private class Zone
        {
            public int Id;
            public UnitCtrlBase Caster;
            /// <summary>A zone (TimeSlow..Gale) or null: the upkeep of a clone.</summary>
            public ForgeFieldEnum? Kind;
            public ModStts._Special Cfg;
            public Vector2 Centre;
            public float Radius, End, NextPay, Upkeep;
            public bool Sp;
            /// <summary>Binding: when a unit may be bound again; until when it is bound.</summary>
            public readonly Dictionary<IntPtr, float> Again = new Dictionary<IntPtr, float>();
            public readonly Dictionary<IntPtr, float> BoundUntil = new Dictionary<IntPtr, float>();
            public UnitCtrlBase Clone;
            /// <summary>Clone: share of the caster's values (%), its values cut (done once its data is filled by the game).</summary>
            public float Share;
            public bool Cut;
            /// <summary>The enemies in it at its last look (every SCAN s) with what does not change between two looks; when it
            /// looks next.</summary>
            public readonly List<Inside> In = new List<Inside>();
            public float NextScan;
        }

        /// <summary>An enemy in a zone at its last look: how much the zone moves it (boss / player, resistance, body).</summary>
        private class Inside
        {
            public UnitCtrlBase U;
            public bool Movable;
            /// <summary>Gravity: x speed; gale: x push (its resistance aside: Resist).</summary>
            public float K, Resist, Push;
        }

        /// <summary>A zone looks for the enemies in it (and slows / binds them) every SCAN s; it pulls / pushes those every frame.</summary>
        public const float SCAN = 0.1f;

        /// <summary>A unit slowed by the zones: its handlers are added once a battle, on while Until is to come.</summary>
        private class Slow { public float Until; }

        private static readonly List<Zone> _zones = new List<Zone>();
        private static readonly Dictionary<IntPtr, Slow> _slow = new Dictionary<IntPtr, Slow>();
        private static int _nextId;

        public static int Count => _zones.Count;

        /// <summary>Since the game started (tests): zones made / refused (upkeep), ended for their upkeep, units bound, frames
        /// of pull / push, units slowed (handlers added), clones made / ended, MP and SP paid.</summary>
        public static int Made { get; private set; }
        public static int Refused { get; private set; }
        public static int Unpaid { get; private set; }
        public static int Bound { get; private set; }
        public static int PullFrames { get; private set; }
        public static int PushFrames { get; private set; }
        public static int SlowedUnits { get; private set; }
        public static int SlowFrames { get; private set; }
        public static int ClonesMade { get; private set; }
        public static int ClonesEnded { get; private set; }
        public static int ClonesBroken { get; private set; }
        public static long MpPaid { get; private set; }
        public static long SpPaid { get; private set; }
        /// <summary>Where the last zone was made, the last unit bound / pulled (tests).</summary>
        public static Vector2 LastCentre { get; private set; }
        public static UnitCtrlBase LastBound { get; private set; }
        /// <summary>When the last unit was bound, for how long; why the last zone ended (tests).</summary>
        public static float LastBoundAt { get; private set; }
        public static float LastBoundSec { get; private set; }
        public static string LastEnd { get; private set; }
        public static int KeepBoundChecks { get; private set; }
        public static UnitCtrlBase LastPulled { get; private set; }
        /// <summary>The last clone made (tests).</summary>
        public static UnitCtrlBase LastClone { get; private set; }

        /// <summary>The zone still acts.</summary>
        public static bool On(int id) => _zones.Any(z => z.Id == id);

        /// <summary>The clone of a caster now (null: none).</summary>
        public static UnitCtrlBase CloneOf(UnitCtrlBase caster) =>
            caster == null ? null : _zones.FirstOrDefault(z => z.Clone != null && z.Caster != null && z.Caster.Pointer == caster.Pointer && !z.Clone.isDie)?.Clone;

        private static Zone NewZone(UnitCtrlBase caster, ForgeStage st, float sec)
        {
            var cfg = ForgeFormula.SpecialCfg(ForgeFormula.SpecialOf(st));
            if (caster?.data == null || cfg == null) return null;
            var z = new Zone
            {
                Id = ++_nextId, Caster = caster, Cfg = cfg, End = Time.time + Math.Max(0.5f, sec), NextPay = Time.time,
                Upkeep = ForgeFormula.UpkeepPercent(st), Sp = ForgeFormula.UpkeepUsesSp(EffectCatalogHelper.Find(st.EffectPath)),
            };
            // the first second is paid now: a caster who cannot does not make it; the next one in a second
            if (!Pay(z)) { Refused++; return null; }
            z.NextPay = Time.time + 1f;
            return z;
        }

        /// <summary>A zone of a field stage at <paramref name="centre"/>: its id, 0 when its upkeep cannot be paid.</summary>
        public static int Add(UnitCtrlBase caster, ForgeStage st, Vector2 centre, float radius, float sec)
        {
            if (st == null || !st.IsZone) return 0;
            var z = NewZone(caster, st, sec);
            if (z == null) return 0;
            z.Kind = st.Field;
            z.Centre = centre;
            LastCentre = centre;
            z.Radius = radius;
            _zones.Add(z);
            Made++;
            return z.Id;
        }

        /// <summary>
        /// A double of the caster (a human unit of the game made from its own data: its look and martial arts) at
        /// <paramref name="pos"/> for <paramref name="sec"/>: its HP / attack / defense a share (Value %) of the caster's, bound
        /// there when it stays. One a caster: the one before ends. Null: not made (no data, upkeep not paid).
        /// </summary>
        public static UnitCtrlBase AddClone(UnitCtrlBase caster, ForgeStage st, Vector2 pos, float sec, bool stay)
        {
            var wd = caster?.data?.TryCast<UnitDataHuman>()?.worldUnitData;
            var mgr = ModBattleEvent.SceneBattle?.unit;
            if (wd == null || mgr == null) { DebugHelper.WriteLine("Dao Insight: clone: the caster has no data of a cultivator"); return null; }
            var z = NewZone(caster, st, sec);
            if (z == null) return null;
            // one a caster
            foreach (var old in _zones.Where(x => x.Clone != null && x.Caster.Pointer == caster.Pointer).ToList()) End(old);
            UnitCtrlBase clone = null;
            // the battle's records of the player: a unit made from the player's data must not take its place
            var bd = ModBattleEvent.SceneBattle?.battleData;
            var keepUnit = bd?.playerUnit;
            var keepData = bd?.playerUnitData;
            try
            {
                var side = caster.IsPlayer() ? UnitType.PlayerNPC : caster.data.unitType;
                clone = mgr.CreateUnitHuman<UnitCtrlHumanNPC>(wd, side, null, null);
                if (bd != null && keepUnit != null && (bd.playerUnit == null || bd.playerUnit.Pointer != keepUnit.Pointer)) { bd.playerUnit = keepUnit; PlayerRecordsKept++; }
                if (bd != null && keepData != null && (bd.playerUnitData == null || bd.playerUnitData.Pointer != keepData.Pointer)) { bd.playerUnitData = keepData; PlayerRecordsKept++; }
                if (clone == null) return null;
                ForgeBattle.UnitsChanged();
                // it never dies (its death would be its caster's: a lost battle for the player): NotDie for good, taken out of
                // the battle at its end or when its HP is spent (Update); its data is filled by the game a frame later (HP 0 until then)
                clone.AddState(UnitStateType.NotDie, float.MaxValue);
                clone.MoveUnit(pos);
                z.Share = Math.Max(5f, Math.Min(100f, z.Cfg.Value));
                TryCut(z, clone);
                if (stay) clone.AddState(UnitStateType.NotMove, Math.Max(0.5f, sec));
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"Dao Insight: clone: {ex.Message}");
                if (clone != null && !clone.isDie) try { clone.Die(false, new MartialTool.HitData(clone, null, 0, 0, 0)); } catch { }
                return null;
            }
            z.Clone = clone;
            _zones.Add(z);
            ClonesMade++;
            LastClone = clone;
            DebugHelper.WriteLine($"Dao Insight: clone of {(caster.IsPlayer() ? "the player" : "an NPC")} for {sec:0.#} s ({(stay ? "bound" : "moving")}): hp {clone.data?.hp}/{clone.data?.maxHP?.value}");
            return clone;
        }

        /// <summary>Times the battle's records of the player were put back after a clone was made (tests).</summary>
        public static int PlayerRecordsKept { get; private set; }

        /// <summary>
        /// The clone's HP / attack / defense cut to its share of them (handlers on while it lives), once the game has filled its
        /// data (made a frame later: its values are 0 before); its HP set to its max.
        /// </summary>
        private static void TryCut(Zone z, UnitCtrlBase clone)
        {
            var d = clone?.data;
            if (z.Cut || d == null || d.attack == null || d.attack.value <= 0 || d.maxHP.value <= 0) return;
            z.Cut = true;
            var cut = -(int)Math.Round(100f - z.Share);
            if (cut < 0)
            {
                Func<int> alive = () => clone.isDie ? 0 : 1;
                ForgeBattle.AddWhile(d.maxHP, cut, alive);
                ForgeBattle.AddWhile(d.attack, cut, alive);
                ForgeBattle.AddWhile(d.defense, cut, alive);
            }
            d.hp = d.maxHP.value;
        }

        /// <summary>One second of upkeep paid by the caster (false: it cannot).</summary>
        private static bool Pay(Zone z)
        {
            var d = z.Caster?.data;
            if (d == null || z.Caster.isDie) return false;
            if (z.Upkeep <= 0f) return true;
            var useSp = z.Sp && d.maxSP != null && d.maxSP.value > 0;
            var max = useSp ? d.maxSP.value : d.maxMP.value;
            var cost = Math.Max(1, (int)Math.Ceiling(max * z.Upkeep / 100.0));
            if (useSp)
            {
                if (d.sp < cost) return false;
                d.sp -= cost;
                SpPaid += cost;
            }
            else
            {
                if (d.mp < cost) return false;
                d.mp -= cost;
                MpPaid += cost;
            }
            return true;
        }

        private static void End(Zone z)
        {
            _zones.Remove(z);
            if (z.Clone != null && !IsGone(z.Clone)) { RemoveClone(z.Clone); ClonesEnded++; }
        }

        /// <summary>A clone left the battle (removed, destroyed or dead).</summary>
        public static bool IsGone(UnitCtrlBase u)
        {
            try { return u == null || u.isDie || u.isDestroy || !ForgeBattle.Units().Any(x => x != null && x.Pointer == u.Pointer); }
            catch { return true; }
        }

        /// <summary>
        /// A clone taken out of the battle without dying: it is made from its caster's world data, and its death would be its
        /// caster's (the player's clone dying = a lost battle: TB-10). Removed from the units of the battle, then destroyed.
        /// </summary>
        private static void RemoveClone(UnitCtrlBase u)
        {
            try { ModBattleEvent.SceneBattle?.unit?.RemoveUnit(u); } catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: clone remove: {ex.Message}"); }
            try { u.Destroy(true); } catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: clone destroy: {ex.Message}"); }
        }

        /// <summary>
        /// A unit slowed for a moment: its moves, its cooldowns (the rates of its skills, steps, ultimate) and the projectiles of
        /// its martial arts (MissileDataBase.speed) lower by <paramref name="percent"/>. The handlers are added once a battle
        /// (the first zone sets their strength); each zone renews Until on every frame the unit stands in it.
        /// </summary>
        private static void SlowUnit(UnitCtrlBase u, int percent, float until)
        {
            if (u?.data == null || percent <= 0) return;
            if (!_slow.TryGetValue(u.Pointer, out var s))
            {
                s = new Slow();
                _slow[u.Pointer] = s;
                var st = s;
                Func<int> on = () => Time.time < st.Until ? 1 : 0;
                var d = u.data;
                ForgeBattle.AddWhile(d.moveSpeed, -percent, on);
                ForgeBattle.AddWhile(d.skillCDRate, -percent, on);
                ForgeBattle.AddWhile(d.stepCDRate, -percent, on);
                ForgeBattle.AddWhile(d.ultimateCDRate, -percent, on);
                try
                {
                    foreach (var sk in u.skills?.ToArray() ?? new SkillBase[0])
                    {
                        var v = sk?.missile?.data?.speed;
                        if (v != null && v.value > 0) ForgeBattle.AddWhile(v, -percent, on);
                    }
                    var ult = u.ultimate?.missile?.data?.speed;
                    if (ult != null && ult.value > 0) ForgeBattle.AddWhile(ult, -percent, on);
                }
                catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: slowed time, projectiles: {ex.Message}"); }
                SlowedUnits++;
            }
            s.Until = Math.Max(s.Until, until);
        }

        /// <summary>The unit is slowed by a zone now (tests).</summary>
        public static bool IsSlowed(UnitCtrlBase u) => u != null && _slow.TryGetValue(u.Pointer, out var s) && Time.time < s.Until;

        /// <summary>Every frame: time and upkeep of the zones and clones, the zones act on the enemies in them.</summary>
        public static void Update()
        {
            if (_zones.Count == 0) return;
            var now = Time.time;
            var dt = Time.deltaTime;
            UnitCtrlBase[] units = null;
            foreach (var z in _zones.ToArray())
            {
                try
                {
                    if (now >= z.End || z.Caster == null || z.Caster.isDie || (z.Clone != null && IsGone(z.Clone)))
                    {
                        LastEnd = now >= z.End ? "time" : z.Caster == null || z.Caster.isDie ? "caster" : "clone gone";
                        End(z);
                        continue;
                    }
                    // a clone whose HP is spent breaks (it cannot die)
                    if (z.Clone != null && z.Cut && z.Clone.data != null && z.Clone.data.hp <= Math.Max(1, z.Clone.data.maxHP.value / 100)) { ClonesBroken++; End(z); continue; }
                    if (now >= z.NextPay)
                    {
                        if (!Pay(z)) { Unpaid++; LastEnd = "upkeep"; End(z); continue; }
                        z.NextPay += 1f;
                    }
                    if (z.Clone != null && !z.Cut) TryCut(z, z.Clone);
                    if (z.Kind == null) continue;
                    // a look for the enemies in it: slowed, bound now; what moves them noted
                    if (now >= z.NextScan)
                    {
                        z.NextScan = now + SCAN;
                        units = units ?? ForgeBattle.Units();
                        if (z.Kind == ForgeFieldEnum.Bind) KeepBound(z, units, now);
                        z.In.Clear();
                        foreach (var u in units)
                        {
                            if (u == null || u.isDie || u.transform == null || u.data == null || !z.Caster.IsEnemy(u)) continue;
                            Vector2 at = u.transform.position;
                            var d = at - z.Centre;
                            if (d.magnitude > z.Radius + ForgeSim.BODY_RADIUS) continue;
                            Act(z, u, at, d, now, SCAN);
                            Scans++;
                        }
                    }
                    // every frame: pulled / pushed
                    if (z.Kind == ForgeFieldEnum.Gravity || z.Kind == ForgeFieldEnum.Gale)
                        foreach (var x in z.In)
                        {
                            if (!x.Movable || x.U == null || x.U.isDie) continue;
                            Vector2 at = x.U.transform.position;
                            var d = at - z.Centre;
                            if (d.magnitude > z.Radius + ForgeSim.BODY_RADIUS) continue;
                            Move(z, x, at, d, dt);
                        }
                }
                catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: zone {z.Kind}: {ex.Message}"); LastEnd = "error: " + ex.Message; End(z); }
            }
        }

        /// <summary>The units a binding zone bound stay bound until their time (the state put again when something took it off).</summary>
        private static void KeepBound(Zone z, UnitCtrlBase[] units, float now)
        {
            foreach (var kv in z.BoundUntil)
            {
                if (now >= kv.Value) continue;
                var u = units.FirstOrDefault(x => x != null && x.Pointer == kv.Key);
                if (u == null || u.isDie || CUnitHelper.IsBoss(u)) continue;
                KeepBoundChecks++;
                if (!u.IsState(UnitStateType.NotMove)) { u.AddState(UnitStateType.NotMove, kv.Value - now); Rebound++; }
            }
        }

        /// <summary>Enemies seen in a zone by its looks (tests).</summary>
        public static int Scans { get; private set; }

        /// <summary>A frame of a gravity / gale zone on an enemy in it.</summary>
        private static void Move(Zone z, Inside x, Vector2 at, Vector2 fromCentre, float dt)
        {
            var v = z.Cfg.Value;
            var u = x.U;
            if (z.Kind == ForgeFieldEnum.Gravity)
            {
                if (fromCentre.magnitude < 0.2f) return;
                u.MoveUnit(at - fromCentre.normalized * Math.Min(fromCentre.magnitude, v * x.K * x.Push * dt));
                PullFrames++;
                LastPulled = u;
                return;
            }
            var dir = fromCentre.sqrMagnitude < 1e-4f ? Vector2.right : fromCentre.normalized;
            var dist = fromCentre.magnitude;
            // out to the edge: a step a frame, more the deeper it stands
            var to = Math.Min(z.Radius + ForgeSim.BODY_RADIUS + 0.05f, dist + (v * x.K * dt + 0.25f * (z.Radius - dist)) * x.Resist * x.Push);
            u.MoveUnit(z.Centre + dir * to);
            PushFrames++;
        }

        /// <summary>Bound units whose state was put again (tests).</summary>
        public static int Rebound { get; private set; }

        /// <summary>What a zone does to an enemy standing in it this frame.</summary>
        private static void Act(Zone z, UnitCtrlBase u, Vector2 at, Vector2 fromCentre, float now, float dt)
        {
            var boss = CUnitHelper.IsBoss(u);
            // as ForgeStatuses: only a boss refuses the states while the game protects it (Stoic...); a cultivator casting
            // is often Stoic for a moment, which must not stop a zone
            var immune = boss && CUnitHelper.IsControlImmune(u);
            // weaker on a boss and on the player (an NPC's forged art)
            var k = (boss ? Math.Max(0.05f, ForgeFormula.Cfg.BossControlFactor) : 1f) * (u.IsPlayer() ? Math.Max(0.05f, ForgeFormula.Cfg.ZonePlayerFactor) : 1f);
            // a resistance (stance) weakens what a zone does all the time (slowed, pulled, pushed)
            var kr = k * (1f - ForgeStatuses.ResistOf(u, z.Kind == ForgeFieldEnum.TimeSlow ? ForgeStatusEnum.Chill : ForgeStatusEnum.Knockback));
            var v = z.Cfg.Value;
            switch (z.Kind)
            {
                case ForgeFieldEnum.TimeSlow:
                    SlowUnit(u, (int)Math.Round(Math.Min(90f, v) * kr), now + 0.25f);
                    SlowFrames++;
                    break;
                case ForgeFieldEnum.Bind:
                    // bound: put again when something took the state off (a hit may), only while it is off (renewing does not hold)
                    if (z.BoundUntil.TryGetValue(u.Pointer, out var until) && now < until)
                    {
                        if (!immune && !u.IsState(UnitStateType.NotMove)) u.AddState(UnitStateType.NotMove, until - now);
                        break;
                    }
                    if (z.Again.TryGetValue(u.Pointer, out var again) && now < again) break;
                    var sec = Math.Max(0.3f, v * k);
                    // shrugged off: not tried again before the zone would let it go
                    if (ForgeStatuses.Resists(u, ForgeStatusEnum.Root)) { z.Again[u.Pointer] = now + sec + Math.Max(0f, z.Cfg.Sec); break; }
                    // a unit the game protects (Stoic) is slowed instead
                    if (immune) SlowUnit(u, (int)Math.Round(50f * k), now + sec);
                    else u.AddState(UnitStateType.NotMove, sec);
                    z.BoundUntil[u.Pointer] = now + sec;
                    LastBound = u;
                    LastBoundAt = now;
                    LastBoundSec = sec;
                    z.Again[u.Pointer] = now + sec + Math.Max(0f, z.Cfg.Sec);
                    Bound++;
                    break;
                case ForgeFieldEnum.Gravity:
                case ForgeFieldEnum.Gale:
                    // moved every frame by Move (what moves it noted now: it does not change between two looks)
                    z.In.Add(new Inside { U = u, Movable = ForgeBattle.CanBeMoved(u, false), K = z.Kind == ForgeFieldEnum.Gravity ? kr : k,
                        Resist = 1f - ForgeStatuses.ResistOf(u, ForgeStatusEnum.Knockback), Push = ForgeBattle.PushFactor(u) });
                    break;
            }
        }

        /// <summary>Battle over: every zone and clone ended, the slowed units forgotten.</summary>
        public static void Clear()
        {
            foreach (var z in _zones.ToArray()) End(z);
            _zones.Clear();
            _slow.Clear();
        }
    }
}
