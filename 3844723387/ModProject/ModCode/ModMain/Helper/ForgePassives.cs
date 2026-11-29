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
        }

        private static readonly List<Passive> _all = new List<Passive>();
        private static readonly System.Random _rnd = new System.Random();

        /// <summary>Fires since the game started by trigger (tests), the last one.</summary>
        public static Dictionary<ForgeTriggerEnum, int> Fires { get; } = new Dictionary<ForgeTriggerEnum, int>();
        public static string LastFired { get; private set; }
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
                    _all.Add(new Passive { Unit = u, Book = book, NextPeriodic = Time.time + Math.Max(1, book.TriggerValue) });
                }
            }
            foreach (var p in _all.Where(x => x.Book.Trigger == ForgeTriggerEnum.BattleStart).ToList())
                Fire(p, true);
            return true;
        }

        public static void Clear() => _all.Clear();

        /// <summary>Every frame: periodic, low HP, low MP.</summary>
        public static void Update()
        {
            if (_all.Count == 0) return;
            foreach (var p in _all.ToArray())
            {
                var u = p.Unit;
                if (u == null || u.isDie) continue;
                switch (p.Book.Trigger)
                {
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
            foreach (var p in _all.ToArray())
            {
                // Il2Cpp objects: the same unit may come in another wrapper - compared by pointer
                if (p.Book.Trigger == ForgeTriggerEnum.OnHit && Same(p.Unit, e.hitUnit)) Fire(p);
                else if (p.Book.Trigger == ForgeTriggerEnum.EveryHits && Same(p.Unit, e.attackUnit) && ++p.Hits >= Math.Max(1, p.Book.TriggerValue))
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
        public static void OnUse(UnitCtrlBase unit, bool step)
        {
            if (_all.Count == 0 || unit == null) return;
            var trigger = step ? ForgeTriggerEnum.AfterStep : ForgeTriggerEnum.AfterSkill;
            foreach (var p in _all.Where(x => x.Book.Trigger == trigger && Same(x.Unit, unit)).ToList())
                Fire(p);
        }

        /// <summary>The same unit (Il2Cpp wrappers compared by pointer).</summary>
        private static bool Same(UnitCtrlBase a, UnitCtrlBase b) => a != null && b != null && a.Pointer == b.Pointer;

        /// <summary>The stages of the heart art cast (chance, cooldown) towards the nearest enemy; true when cast.</summary>
        private static bool Fire(Passive p, bool ignoreChance = false)
        {
            if (Time.time < p.ReadyAt) return false;
            if (!ignoreChance && _rnd.Next(100) >= p.Book.TriggerChance) return false;
            var u = p.Unit;
            var from = (Vector2)u.transform.position;
            var foe = ForgeBattle.Units().Where(x => x != null && !x.isDie && u.IsEnemy(x))
                .OrderBy(x => ((Vector2)x.transform.position - from).sqrMagnitude).FirstOrDefault();
            var dir = foe != null ? (Vector2)foe.transform.position - from : Vector2.right;
            if (ForgeBattle.Cast(u, p.Book, from, dir) == null) return false;
            p.ReadyAt = Time.time + Math.Max(0.5f, p.Book.TriggerCooldown);
            Fires.TryGetValue(p.Book.Trigger, out var n);
            Fires[p.Book.Trigger] = n + 1;
            LastFired = p.Book.SoleId;
            return true;
        }
    }
}
