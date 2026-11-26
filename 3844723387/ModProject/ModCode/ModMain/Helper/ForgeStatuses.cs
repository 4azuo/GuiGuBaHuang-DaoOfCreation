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

        /// <summary>Bosses whose control was taken / slowed instead (tests).</summary>
        public static int BossControlled { get; private set; }
        public static int BossSlowed { get; private set; }

        private class MarkOf { public IntPtr Caster, Target; public int Count; public float Until; }
        private static readonly List<MarkOf> _marks = new List<MarkOf>();

        /// <summary>A mark of <paramref name="caster"/> on a unit (at most MarkMax, for MarkSec); how many it has.</summary>
        public static int AddMark(UnitCtrlBase caster, UnitCtrlBase target)
        {
            if (caster == null || target == null || target.isDie) return 0;
            _marks.RemoveAll(x => Time.time >= x.Until);
            var m = _marks.FirstOrDefault(x => x.Caster == caster.Pointer && x.Target == target.Pointer);
            if (m == null) _marks.Add(m = new MarkOf { Caster = caster.Pointer, Target = target.Pointer });
            m.Count = Math.Min(ForgeFormula.Cfg.MarkMax, m.Count + 1);
            m.Until = Time.time + ForgeFormula.Cfg.MarkSec;
            MarksPut++;
            return m.Count;
        }

        /// <summary>The marks of <paramref name="caster"/> on a unit taken off: how many it had.</summary>
        public static int TakeMarks(UnitCtrlBase caster, UnitCtrlBase target)
        {
            if (caster == null || target == null) return 0;
            var m = _marks.FirstOrDefault(x => x.Caster == caster.Pointer && x.Target == target.Pointer);
            if (m == null) return 0;
            _marks.Remove(m);
            if (Time.time >= m.Until) return 0;
            MarksBurst += m.Count;
            return m.Count;
        }

        /// <summary>Marks put / burst, reactions by name since the game started (tests).</summary>
        public static int MarksPut { get; private set; }
        public static int MarksBurst { get; private set; }
        public static Dictionary<string, int> ReactionsDone { get; } = new Dictionary<string, int>();
        private static readonly Dictionary<IntPtr, float> _reactAt = new Dictionary<IntPtr, float>();
        private static bool _reacting;

        /// <summary>The reaction of a status put on a unit that has another one: conduct (frost + paralysis), wildfire (burn + poison), firestorm (burn + knockback); null: none.</summary>
        public static string ReactionOf(ForgeStatusEnum put, Func<ForgeStatusEnum, bool> has)
        {
            bool Pair(ForgeStatusEnum a, params ForgeStatusEnum[] b) => put == a && b.Any(has) || b.Contains(put) && has(a);
            if (Pair(ForgeStatusEnum.Paralyze, ForgeStatusEnum.Chill, ForgeStatusEnum.Freeze)) return "conduct";
            if (Pair(ForgeStatusEnum.Burn, ForgeStatusEnum.Poison)) return "wildfire";
            if (Pair(ForgeStatusEnum.Burn, ForgeStatusEnum.Knockback)) return "firestorm";
            return null;
        }

        /// <summary>
        /// Two statuses meet on a unit: conduct - paralysis spreads to the enemies of the caster around it; wildfire - the burn
        /// spreads; firestorm - a burst of fire around it. Once per ReactionCooldown a unit; the statuses spread do not react.
        /// </summary>
        private static void React(UnitCtrlBase caster, UnitCtrlBase target, ForgeStage stage, long hitDamage, ForgedBook book)
        {
            var c = ForgeFormula.Cfg;
            if (!c.Reactions || _reacting || caster == null) return;
            var what = ReactionOf(stage.Status, s => Has(target, s));
            if (what == null || _reactAt.TryGetValue(target.Pointer, out var at) && Time.time < at) return;
            _reactAt[target.Pointer] = Time.time + c.ReactionCooldown;
            _reacting = true;
            try
            {
                var centre = (Vector2)target.transform.position;
                var near = ModBattleEvent.BattleUnits.ToArray().Where(u => u != null && !u.isDie && u.transform != null && u.Pointer != target.Pointer && caster.IsEnemy(u)
                    && ((Vector2)u.transform.position - centre).magnitude <= c.ReactionRadius).ToList();
                var spread = stage.Clone();
                spread.StatusChance = 100;
                spread.StatusSec = c.ReactionSec;
                spread.Status = what == "conduct" ? ForgeStatusEnum.Paralyze : ForgeStatusEnum.Burn;
                if (what == "firestorm")
                {
                    var burst = Math.Max(1, (long)Math.Round(hitDamage * c.ReactionBurst));
                    foreach (var u in near)
                        ForgeBattle.HitReaction(caster, u, stage, burst, book);
                }
                foreach (var u in near)
                    Apply(caster, u, spread, Math.Max(1, (long)(hitDamage * c.ReactionBurst)), book);
                ReactionsDone[what] = (ReactionsDone.TryGetValue(what, out var n) ? n : 0) + 1;
                if (caster.IsPlayer()) UITipItem.AddTip(GameTool.LS($"doc_skillforge_react_{what}"));
            }
            catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: reaction {what}: {ex.Message}"); }
            finally { _reacting = false; }
        }

        /// <summary>
        /// Puts the status of <paramref name="stage"/> on <paramref name="target"/>, hit by <paramref name="caster"/>
        /// for <paramref name="hitDamage"/>. The same status again on a unit renews it.
        /// </summary>
        public static void Apply(UnitCtrlBase caster, UnitCtrlBase target, ForgeStage stage, long hitDamage, ForgedBook book = null)
        {
            var cfg = ForgeFormula.StatusCfg(stage?.Status ?? ForgeStatusEnum.None);
            if (cfg == null || target == null || target.isDie || target.data == null) return;
            var s = stage.Status;
            var sec = ForgeFormula.StatusSec(stage);
            // a boss: its control is taken for a shorter time, and when the game protects it (Stoic: the states of the game are
            // refused) it is slowed instead
            var slowed = false;
            if (ForgeFormula.IsControl(s) && CUnitHelper.IsBoss(target))
            {
                sec = Math.Max(0.3f, sec * Math.Max(0.05f, ForgeFormula.Cfg.BossControlFactor));
                slowed = CUnitHelper.IsControlImmune(target);
                if (slowed) BossSlowed++; else BossControlled++;
            }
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
                if (slowed) ForgeBattle.AddFor(d.moveSpeed, -(int)(ForgeFormula.StatusCfg(ForgeStatusEnum.Chill)?.Value ?? 40f), end);
                switch (slowed ? ForgeStatusEnum.None : s)
                {
                    case ForgeStatusEnum.Burn:
                    case ForgeStatusEnum.Poison:
                    case ForgeStatusEnum.Bleed:
                        a.TickSec = ForgeFormula.DotTickMs(stage) / 1000f;
                        a.TickDamage = ForgeFormula.DotTickDamage(stage, hitDamage, book?.Grade ?? caster?.GetGradeLvl() ?? 1);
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
                React(caster, target, stage, hitDamage, book);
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
                        var human = a.Target.data?.TryCast<UnitDataHuman>() != null;
                        var cap = human ? ForgeFormula.TickCap(a.TickSec, by.GetGradeLvl() - a.Target.GetGradeLvl()) : 0f;
                        ForgeBattle.HitCapped(ForgeBattle.HitDataOf(by, a.Stage, dmg), a.Target, cap <= 0f ? 0L : Math.Max(1L, (long)(a.Target.data.maxHP.value * cap)));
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
            _marks.Clear();
            _reactAt.Clear();
        }
    }
}
