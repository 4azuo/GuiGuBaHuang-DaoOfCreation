using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// Statuses put by forged stages on the units they hit (ForgeStatusEnum), in a battle: damage every second (burn,
    /// poison, bleed: a share of the hit, MartialTool.HitDanagePow by the caster), lower values (chill: move speed,
    /// armor break: defense, weaken: attack - DynInt add handlers), states of the game (freeze: NotMove +
    /// NotUserAllSkill, paralyze / stun: LoseControl, seal: NotUserAllSkill - UnitCtrlBase.AddState), a push
    /// (knockback). The effect of a status follows its target while it lasts. Moved on every frame (SkillForgeEvent).
    /// </summary>
    public static class ForgeStatuses
    {
        private class Active
        {
            public UnitCtrlBase Caster, Target;
            /// <summary>The stage that put it: its ticks are hits of the kind of its effect.</summary>
            public ForgeStage Stage;
            public ForgeStatusEnum Status;
            public float End, NextTick;
            public long TickDamage;
            /// <summary>Time between two ticks (s).</summary>
            public float TickSec = TICK;
            public Vector2 LastPos;
            public BattleEffectHelperFx Fx;
        }

        /// <summary>An effect of the game following a unit (destroyed at the end of the status).</summary>
        private class BattleEffectHelperFx
        {
            public GameObject Go;
        }

        public const float TICK = 0.5f;
        private static readonly List<Active> _all = new List<Active>();

        /// <summary>Statuses put by kind since the game started, damage of the ticks, the last one (tests).</summary>
        public static Dictionary<ForgeStatusEnum, int> Applied { get; } = new Dictionary<ForgeStatusEnum, int>();
        public static long TickDamage { get; private set; }
        public static int Ticks { get; private set; }
        public static ForgeStatusEnum LastStatus { get; private set; }
        public static UnitCtrlBase LastTarget { get; private set; }
        public static int Count => _all.Count;

        /// <summary>The unit has a status of the mod now.</summary>
        public static bool Has(UnitCtrlBase u) => u != null && _all.Any(x => x.Target != null && x.Target.Pointer == u.Pointer && Time.time < x.End);
        public static bool Has(UnitCtrlBase u, ForgeStatusEnum s) => u != null && _all.Any(x => x.Status == s && x.Target != null && x.Target.Pointer == u.Pointer && Time.time < x.End);

        /// <summary>
        /// Puts the status of <paramref name="stage"/> on <paramref name="target"/>, hit by <paramref name="caster"/>
        /// for <paramref name="hitDamage"/>. The same status again on a unit renews it.
        /// </summary>
        public static void Apply(UnitCtrlBase caster, UnitCtrlBase target, ForgeStage stage, long hitDamage)
        {
            var cfg = ForgeFormula.StatusCfg(stage?.Status ?? ForgeStatusEnum.None);
            if (cfg == null || target == null || target.isDie || target.data == null) return;
            var s = stage.Status;
            var sec = ForgeFormula.StatusSec(stage);
            var end = Time.time + sec;
            try
            {
                // renewed: the old one ends now (its value handlers stop at its end)
                foreach (var old in _all.Where(x => x.Status == s && x.Target != null && x.Target.Pointer == target.Pointer).ToList())
                {
                    old.End = Time.time;
                    Remove(old);
                }
                var a = new Active { Caster = caster, Target = target, Stage = stage, Status = s, End = end, NextTick = Time.time + TICK, LastPos = target.transform.position };
                var d = target.data;
                switch (s)
                {
                    case ForgeStatusEnum.Burn:
                    case ForgeStatusEnum.Poison:
                    case ForgeStatusEnum.Bleed:
                        a.TickSec = ForgeFormula.DotTickMs(stage) / 1000f;
                        a.TickDamage = ForgeFormula.DotTickDamage(stage, hitDamage, caster?.data?.attack?.value ?? 0);
                        a.NextTick = Time.time + a.TickSec;
                        break;
                    case ForgeStatusEnum.Chill:
                        ForgeBattle.AddFor(d.moveSpeed, -(int)cfg.Value, end);
                        break;
                    case ForgeStatusEnum.ArmorBreak:
                        ForgeBattle.AddFor(d.defense, -(int)cfg.Value, end);
                        break;
                    case ForgeStatusEnum.Weaken:
                        ForgeBattle.AddFor(d.attack, -(int)cfg.Value, end);
                        break;
                    case ForgeStatusEnum.Freeze:
                        target.AddState(UnitStateType.NotMove, sec);
                        target.AddState(UnitStateType.NotUserAllSkill, sec);
                        break;
                    case ForgeStatusEnum.Paralyze:
                    case ForgeStatusEnum.Stun:
                        target.AddState(UnitStateType.LoseControl, sec);
                        break;
                    case ForgeStatusEnum.Seal:
                        target.AddState(UnitStateType.NotUserAllSkill, sec);
                        break;
                    case ForgeStatusEnum.Knockback:
                        var from = caster != null ? (Vector2)caster.transform.position : (Vector2)target.transform.position - Vector2.right;
                        var dir = (Vector2)target.transform.position - from;
                        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
                        target.MoveUnit((Vector2)target.transform.position + dir.normalized * cfg.Value);
                        break;
                }
                if (!string.IsNullOrEmpty(cfg.Effect))
                {
                    var go = ForgeBattle.SpawnEffect(cfg.Effect, target.transform.position, sec + 0.5f);
                    if (go != null) a.Fx = new BattleEffectHelperFx { Go = go };
                }
                _all.Add(a);
                Applied[s] = (Applied.TryGetValue(s, out var n) ? n : 0) + 1;
                LastStatus = s;
                LastTarget = target;
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"Dao Insight: status {s}: {ex.Message}");
            }
        }

        /// <summary>Every frame: damage ticks, effects follow their units, ended statuses removed.</summary>
        public static void Update()
        {
            if (_all.Count == 0) return;
            var now = Time.time;
            foreach (var a in _all.ToArray())
            {
                if (a.Target == null || a.Target.isDie || now >= a.End)
                {
                    Remove(a);
                    continue;
                }
                Vector2 pos = a.Target.transform.position;
                if (a.Fx?.Go != null) a.Fx.Go.transform.position = new Vector3(pos.x, pos.y, a.Fx.Go.transform.position.z);
                if (a.TickDamage > 0 && now >= a.NextTick)
                {
                    a.NextTick = now + a.TickSec;
                    var dmg = a.TickDamage;
                    // bleeding: double while the target moves
                    if (a.Status == ForgeStatusEnum.Bleed && (pos - a.LastPos).magnitude > 0.3f) dmg *= 2;
                    a.LastPos = pos;
                    try
                    {
                        var by = a.Caster != null && !a.Caster.isDie ? a.Caster : a.Target;
                        MartialTool.HitDanagePow(ForgeBattle.HitDataOf(by, a.Stage, dmg), a.Target);
                        TickDamage += dmg;
                        Ticks++;
                    }
                    catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: status tick: {ex.Message}"); }
                }
            }
        }

        private static void Remove(Active a)
        {
            if (a.Fx?.Go != null) BattleEffectHelper.DestroyEffect(a.Fx.Go);
            _all.Remove(a);
        }

        /// <summary>Battle over: every status removed.</summary>
        public static void Clear()
        {
            foreach (var a in _all.ToArray()) Remove(a);
            _all.Clear();
        }
    }
}
