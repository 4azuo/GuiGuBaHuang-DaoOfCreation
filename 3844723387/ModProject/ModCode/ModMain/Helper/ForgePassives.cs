using EBattleTypeData;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Mod;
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
    /// Forged heart arts (Mind slots) in a battle: each casts its stages by itself when its trigger happens (battle start,
    /// periodic, hit, kill, low HP / MP, after a martial art / step, every N hits), with its chance and cooldown, aimed at
    /// the nearest enemy (ForgeBattle). Started a moment after the battle starts (units placed).
    /// </summary>
    public static class ForgePassives
    {
        private class Passive
        {
            public UnitCtrlBase Unit;
            public ForgedBook Book;
            public float ReadyAt;
            public float NextPeriodic;
            public int Hits;
            public bool Fired;
            /// <summary>A heart art of the player: it follows the player's unit of the battle (the unit read at the start may be
            /// another one, still locked by the opening of the battle).</summary>
            public bool OfPlayer;
            /// <summary>When the last use was seen (AfterSkill / AfterStep).</summary>
            public float UseAt = float.MinValue;
        }

        private static readonly List<Passive> _all = new List<Passive>();
        private static readonly System.Random _rnd = new System.Random();

        /// <summary>Fires since the game started by trigger (tests), the last one.</summary>
        public static Dictionary<ForgeTriggerEnum, int> Fires { get; } = new Dictionary<ForgeTriggerEnum, int>();
        public static string LastFired { get; private set; }
        /// <summary>Fires by book (soleID, tests).</summary>
        public static Dictionary<string, int> FiresByBook { get; } = new Dictionary<string, int>();
        public static int Count => _all.Count;

        /// <summary>Units whose defense is lowered by an equipped art with the flaw Exposed (tests).</summary>
        public static int ExposedUnits { get; private set; }

        /// <summary>
        /// The forged heart arts equipped by the units of the battle; battle start triggers fire. The flaw Exposed of an
        /// equipped forged art lowers the defense of its unit for the battle. False (nothing done) while the battle scene
        /// has no unit list yet (battle preparation): call it again on a later frame.
        /// </summary>
        public static bool Start()
        {
            if (!ForgeBattle.UnitsReady) return false;
            _all.Clear();
            foreach (var u in ForgeBattle.Units())
            {
                var ud = u?.GetWorldUnit()?.data?.unitData;
                var slots = ud?.abilitys;
                if (slots == null || u.isDie) continue;
                var equipped = new[] { ud.skillLeft, ud.skillRight, ud.step, ud.ultimate }.Concat(slots).Where(x => !string.IsNullOrEmpty(x)).Distinct();
                var exposed = equipped.Select(SkillForgeEvent.GetBook).Count(b => b != null && b.HasFlaw(ForgeFlawEnum.Exposed));
                if (exposed > 0)
                {
                    ForgeBattle.AddFor(u.data.defense, -(int)(ForgeFormula.FlawValue(ForgeFlawEnum.Exposed) * exposed), float.MaxValue);
                    ExposedUnits++;
                }
                foreach (var id in slots)
                {
                    var book = SkillForgeEvent.GetBook(id);
                    if (book == null || book.MartialType != ForgeFormula.ABILITY || book.Stages.Count == 0) continue;
                    _all.Add(new Passive { Unit = u, Book = book, NextPeriodic = Time.time + Math.Max(1, book.TriggerValue), OfPlayer = SafeIsPlayer(u) });
                }
            }
            _startedAt = Time.time;
            foreach (var p in _all.Where(x => x.Book.Trigger == ForgeTriggerEnum.BattleStart).ToList())
                if (Fire(p, true)) p.Fired = true;
            return true;
        }

        public static void Clear() => _all.Clear();

        /// <summary>Seconds before a heart art of the unit may fire again (0: ready; its trigger cooldown).</summary>
        public static float ReadyIn(UnitCtrlBase u, ForgedBook book)
        {
            if (u == null || book == null) return 0f;
            var p = _all.FirstOrDefault(x => x.Book?.SoleId == book.SoleId && Same(x.Unit, u));
            return p == null ? 0f : Math.Max(0f, p.ReadyAt - Time.time);
        }

        private static float _startedAt;
        /// <summary>A battle start heart art kept from firing (the opening of the battle - its story, a duel in a town - may
        /// last long: no art may be used yet) fires as soon as the arts may be used.</summary>
        /// <summary>Battle start heart arts fired late, frames they waited for the arts, tries made (tests).</summary>
        public static int StartRetried { get; private set; }
        public static int StartBlocked { get; private set; }
        public static int StartTries { get; private set; }
        public static string LastStartBlock { get; private set; }

        private static bool SafeIsPlayer(UnitCtrlBase u) { try { return u != null && u.IsPlayer(); } catch { return false; } }

        /// <summary>Heart arts of the player moved to the player's unit of the battle (tests).</summary>
        public static int Rebound { get; private set; }

        /// <summary>Every frame: battle start (fired late), periodic, low HP, low MP.</summary>
        public static void Update()
        {
            if (_all.Count == 0) return;
            UnitCtrlBase player = null;
            try { player = ModBattleEvent.PlayerUnit; } catch { }
            foreach (var p in _all.ToArray())
            {
                if (p.OfPlayer && player != null && !player.isDie && !Same(p.Unit, player)) { p.Unit = player; Rebound++; }
                var u = p.Unit;
                if (u == null || u.isDie) continue;
                switch (p.Book.Trigger)
                {
                    case ForgeTriggerEnum.BattleStart:
                        if (p.Fired) break;
                        if (ForgeStatuses.Blocks(u, ForgeFormula.ABILITY))
                        {
                            StartBlocked++;
                            try { LastStartBlock = $"all skills {u.IsState(UnitStateType.NotUserAllSkill)}, lose control {u.IsState(UnitStateType.LoseControl)}, sealed by the mod {ForgeStatuses.Has(u, ForgeStatusEnum.Seal)}, at {Time.time:0.0}"; } catch { }
                            break;
                        }
                        StartTries++;
                        if (Fire(p, true)) { p.Fired = true; StartRetried++; }
                        break;
                    case ForgeTriggerEnum.Periodic:
                        if (Time.time >= p.NextPeriodic)
                        {
                            p.NextPeriodic = Time.time + Math.Max(1, p.Book.TriggerValue);
                            Fire(p);
                        }
                        break;
                    case ForgeTriggerEnum.LowHp:
                        if (!p.Fired && u.data.hp * 100L < (long)u.data.maxHP.value * p.Book.TriggerValue && Fire(p)) p.Fired = true;
                        break;
                    case ForgeTriggerEnum.LowMp:
                        if (!p.Fired && u.data.mp * 100L < (long)u.data.maxMP.value * p.Book.TriggerValue && Fire(p)) p.Fired = true;
                        break;
                }
            }
        }

        /// <summary>A hit: the passives of the unit hit (OnHit) and of the attacker (EveryHits).</summary>
        public static void OnHit(UnitHit e)
        {
            if (_all.Count == 0 || e == null) return;
            // what a heart art does (its hits, the ticks of its statuses, their reactions) never fires a heart art: a heart art
            // that hits often would fire itself again and again (every N hits), two units hit when hit would answer each other
            if (ForgeBattle.CurrentSource != ForgeBattle.HitSource.None) ForgedHitsSeen++;
            if (ForgeBattle.CurrentBook != null && ForgeBattle.CurrentBook.MartialType == ForgeFormula.ABILITY)
            {
                HeartHitsSkipped++;
                if (!HeartHitsFire) return;
            }
            // the units of the hit read once (each read of the game makes a new wrapper); Il2Cpp objects: compared by pointer
            var hit = e.hitUnit?.Pointer ?? IntPtr.Zero;
            var attacker = e.attackUnit?.Pointer ?? IntPtr.Zero;
            if (HitLog != null && HitLog.Count < 200)
                try { HitLog.Add($"{Time.time:0.00} {ForgeBattle.CurrentSource} {ForgeBattle.CurrentBook?.SoleId ?? "-"} {Who(e.attackUnit)} -> {Who(e.hitUnit)}"); } catch { }
            foreach (var p in _all.ToArray())
            {
                var at = p.Unit?.Pointer ?? IntPtr.Zero;
                if (at == IntPtr.Zero) continue;
                if (p.Book.Trigger == ForgeTriggerEnum.OnHit && at == hit) Fire(p);
                else if (p.Book.Trigger == ForgeTriggerEnum.EveryHits && at == attacker && ++p.Hits >= Math.Max(1, p.Book.TriggerValue))
                {
                    p.Hits = 0;
                    Fire(p);
                }
            }
        }

        /// <summary>A unit died: the passives of its killer (OnKill).</summary>
        public static void OnDie(UnitDie e)
        {
            var killer = e?.hitData?.attackUnit;
            if (_all.Count == 0 || killer == null) return;
            foreach (var p in _all.Where(x => x.Book.Trigger == ForgeTriggerEnum.OnKill && Same(x.Unit, killer)).ToList())
                Fire(p);
        }

        /// <summary>A unit used a martial art / its step.</summary>
        public static void OnUse(UnitCtrlBase unit, bool step, bool fromCast = false, string soleId = null)
        {
            if (unit == null) return;
            if (UseLog != null && !step && UseLog.Count < 400) UseLog.Add(new UseSeen { At = Time.time, Frame = Time.frameCount, Unit = unit.Pointer, FromCast = fromCast, SoleId = soleId });
            if (_all.Count == 0) return;
            var trigger = step ? ForgeTriggerEnum.AfterStep : ForgeTriggerEnum.AfterSkill;
            foreach (var p in _all.Where(x => x.Book.Trigger == trigger && Same(x.Unit, unit)).ToList())
            {
                // a guard: one draw within USE_WINDOW (the game sends no UseSkill event for a forged attack - TB-11 -, only
                // ForgeBattle.Cast tells it)
                if (Time.time - p.UseAt < USE_WINDOW) continue;
                p.UseAt = Time.time;
                Fire(p);
            }
        }

        /// <summary>A use of a martial art told to the heart arts (tests): when, by whom, from ForgeBattle.Cast or the game's event.</summary>
        public class UseSeen { public float At; public int Frame; public IntPtr Unit; public bool FromCast; public string SoleId; }

        /// <summary>Tests: set to a list to note the uses told (null: not noted).</summary>
        public static List<UseSeen> UseLog { get; set; }

        /// <summary>Two uses closer than this (s) are one.</summary>
        public const float USE_WINDOW = 0.25f;

        /// <summary>Forged hits seen by the heart arts, hits of heart arts that fired none (tests).</summary>
        public static int ForgedHitsSeen { get; private set; }
        public static int HeartHitsSkipped { get; private set; }

        /// <summary>Tests (TB-12): true lets the hits of heart arts fire heart arts again (the loop guard off, to show the loop).</summary>
        public static bool HeartHitsFire { get; set; }

        /// <summary>Tests (TB-12): a heart art of <paramref name="unit"/> without equipping it (a monster's too).</summary>
        public static void Add(UnitCtrlBase unit, ForgedBook book)
        {
            if (unit == null || book == null) return;
            _all.Add(new Passive { Unit = unit, Book = book, NextPeriodic = Time.time + Math.Max(1, book.TriggerValue) });
        }

        /// <summary>Tests: the hits the heart arts see while it is not null (time, source, book, attacker -> unit hit).</summary>
        public static List<string> HitLog { get; set; }

        private static string Who(UnitCtrlBase u)
        {
            if (u == null) return "none";
            if (u.IsPlayer()) return "player";
            return (u.data?.TryCast<UnitDataHuman>() != null ? "npc" : "monster") + "#" + ((long)u.Pointer % 10000);
        }

        /// <summary>Tests: each heart art of the battle (trigger, fired, ready in).</summary>
        public static string Describe() => string.Join("; ", _all.Select(x => $"{x.Book?.SoleId} {x.Book?.Trigger} fired {x.Fired} of the player {x.OfPlayer} ready in {Math.Max(0f, x.ReadyAt - Time.time):0.0} (started {Time.time - _startedAt:0.0} s ago)"));

        /// <summary>Tests (TB-12): the heart arts of a book taken out of the battle.</summary>
        public static void Remove(ForgedBook book) => _all.RemoveAll(x => x.Book == book);

        /// <summary>Missed chances of a low HP / MP trigger (tests).</summary>
        public static int Missed { get; private set; }

        /// <summary>Heart arts taken out of the battle because their unit was destroyed without dying (tests).</summary>
        public static int Dropped { get; private set; }

        /// <summary>The same unit (Il2Cpp wrappers compared by pointer).</summary>
        private static bool Same(UnitCtrlBase a, UnitCtrlBase b) => a != null && b != null && a.Pointer == b.Pointer;

        /// <summary>The stages of the heart art cast (chance, cooldown) towards the nearest enemy; true when cast.</summary>
        private static bool Fire(Passive p, bool ignoreChance = false)
        {
            if (Time.time < p.ReadyAt) return false;
            if (!ignoreChance && _rnd.Next(100) >= p.Book.TriggerChance)
            {
                // a state (low HP / MP) is checked every frame: a missed chance waits for the cooldown, else it is drawn
                // again on the next frame and its chance means nothing
                if (p.Book.Trigger == ForgeTriggerEnum.LowHp || p.Book.Trigger == ForgeTriggerEnum.LowMp)
                {
                    p.ReadyAt = Time.time + Math.Max(0.5f, p.Book.TriggerCooldown);
                    Missed++;
                }
                return false;
            }
            var u = p.Unit;
            // a unit taken out of the battle without dying (the waves of a sect defense battle) is destroyed by the game
            // while its wrapper stays: its heart arts leave the battle (the player's wait to follow the player's new unit)
            if (!ForgeBattle.TryPos(u, out var from))
            {
                if (!p.OfPlayer)
                {
                    _all.Remove(p);
                    Dropped++;
                }
                return false;
            }
            Vector2 foePos = default;
            var best = float.MaxValue;
            UnitCtrlBase foe = null;
            foreach (var x in ForgeBattle.Units())
            {
                if (x == null || x.isDie || !u.IsEnemy(x) || !ForgeBattle.TryPos(x, out var at)) continue;
                var d = (at - from).sqrMagnitude;
                if (d < best) { best = d; foe = x; foePos = at; }
            }
            var dir = foe != null ? foePos - from : Vector2.right;
            var fizzled = ForgeBattle.Fizzled;
            if (ForgeBattle.Cast(u, p.Book, from, dir) == null)
            {
                // the flaw Unstable: paid and failed - it counts as fired (its cooldown, a low HP / MP trigger spent), else it
                // is tried again at once and pays again
                if (ForgeBattle.Fizzled == fizzled) return false;
                p.ReadyAt = Time.time + Math.Max(0.5f, p.Book.TriggerCooldown);
                return true;
            }
            p.ReadyAt = Time.time + Math.Max(0.5f, p.Book.TriggerCooldown);
            Fires.TryGetValue(p.Book.Trigger, out var n);
            Fires[p.Book.Trigger] = n + 1;
            if (p.Book.SoleId != null) FiresByBook[p.Book.SoleId] = (FiresByBook.TryGetValue(p.Book.SoleId, out var b) ? b : 0) + 1;
            LastFired = p.Book.SoleId;
            return true;
        }
    }
}
