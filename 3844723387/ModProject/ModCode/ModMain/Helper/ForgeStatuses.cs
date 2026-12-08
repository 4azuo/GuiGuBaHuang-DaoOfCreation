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
            /// <summary>The pointer of the target when put (its key in _byTarget).</summary>
            public IntPtr TargetPtr;
            /// <summary>The book of the stage that put it (its ticks are hits of that book: ForgeBattle.CurrentBook).</summary>
            public ForgedBook Book;
            /// <summary>The stage that put it: its ticks are hits of the kind of its effect.</summary>
            public ForgeStage Stage;
            public ForgeStatusEnum Status;
            public float End, NextTick;
            public long TickDamage;
            /// <summary>Time between two ticks (s).</summary>
            public float TickSec = TICK;
            public Vector2 LastPos;
            public BattleEffectHelperFx Fx;
            /// <summary>The effect of its kind (StatusCfg Effect; null: none), its height over the unit, when the game removes the
            /// one made (its life), when a failed one is tried again.</summary>
            public string FxPath;
            public float FxY, FxEndAt, FxRetry;
            /// <summary>A stacking status (ForgeStage.StatusStack) and its stacks now; a status that does not stack has 1.</summary>
            public bool Stack;
            /// <summary>Share of the status one stack gives (1: a status that does not stack): its ticks are of this share.</summary>
            public float Share = 1f;
            /// <summary>A control on a boss the game protects, slowed instead.</summary>
            public bool Slowed;
            public int Stacks = 1;
            /// <summary>A Seal: what it seals (Random: the slot drawn).</summary>
            public ForgeSealEnum Seal;
            /// <summary>Taken off (its value handler gives 0 from then on).</summary>
            public bool Removed;
            /// <summary>A status that may stack (lowered values, damage ticks): when its plain part and its stacks end (each
            /// part its own time; End = the later).</summary>
            public float PlainEnd, StackEnd;
            /// <summary>1 while it lasts, then 0 (the handler of a slowed boss).</summary>
            public int Live() => Removed || Time.time >= End ? 0 : 1;
            /// <summary>Its strength now (1 = the plain status): the plain part or its stacks, the stronger (ForgeFormula.MixedStrength).</summary>
            public float Strength()
            {
                if (Removed) return 0f;
                var now = Time.time;
                var stacks = StackEnd > now ? Stacks : 0;
                return ForgeFormula.MixedStrength(PlainEnd > now, stacks, Share);
            }
        }

        /// <summary>An effect of the game following a unit (destroyed at the end of the status).</summary>
        private class BattleEffectHelperFx
        {
            public GameObject Go;
        }

        public const float TICK = 0.5f;
        private static readonly List<Active> _all = new List<Active>();
        /// <summary>The statuses of each target (by its pointer): the searches of a unit read only its own.</summary>
        private static readonly Dictionary<IntPtr, List<Active>> _byTarget = new Dictionary<IntPtr, List<Active>>();
        private static readonly List<Active> NONE = new List<Active>();

        /// <summary>The statuses on a unit (live or not yet removed).</summary>
        private static List<Active> Of(UnitCtrlBase u) => u != null && _byTarget.TryGetValue(u.Pointer, out var l) ? l : NONE;

        private static void AddActive(Active a)
        {
            _all.Add(a);
            a.TargetPtr = a.Target.Pointer;
            if (!_byTarget.TryGetValue(a.TargetPtr, out var l)) _byTarget[a.TargetPtr] = l = new List<Active>();
            l.Add(a);
        }

        /// <summary>A status shown on a unit (icons in battle): its kind, its seal, the seconds left, its stacks (0: plain).</summary>
        public struct Shown
        {
            public ForgeStatusEnum Status;
            public ForgeSealEnum Seal;
            public float Left;
            public int Stacks;
        }

        /// <summary>The statuses on a unit now, for the icons (a resistance of a stance as Status None).</summary>
        public static void ShownOn(UnitCtrlBase u, List<Shown> into)
        {
            into.Clear();
            if (u == null) return;
            var now = Time.time;
            foreach (var a in Of(u))
            {
                if (a.Removed || now >= a.End) continue;
                into.Add(new Shown { Status = a.Status, Seal = a.Seal, Left = a.End - now, Stacks = a.Stack && a.StackEnd > now ? a.Stacks : 0 });
            }
        }

        /// <summary>The resistance of a stance on a unit now (%) and its seconds left (0: none).</summary>
        public static int WardOn(UnitCtrlBase u, out float left)
        {
            left = 0f;
            if (u == null || !_wards.TryGetValue(u.Pointer, out var w) || w.Value <= Time.time) return 0;
            left = w.Value - Time.time;
            return w.Key;
        }

        /// <summary>Statuses put by kind since the game started, damage of the ticks, the last one (tests).</summary>
        public static Dictionary<ForgeStatusEnum, int> Applied { get; } = new Dictionary<ForgeStatusEnum, int>();
        public static long TickDamage { get; private set; }
        public static int Ticks { get; private set; }
        public static ForgeStatusEnum LastStatus { get; private set; }
        public static UnitCtrlBase LastTarget { get; private set; }
        public static int Count => _all.Count;

        /// <summary>The unit has a status of the mod now.</summary>
        public static bool Has(UnitCtrlBase u)
        {
            var now = Time.time;
            foreach (var x in Of(u)) if (now < x.End) return true;
            return false;
        }
        public static bool Has(UnitCtrlBase u, ForgeStatusEnum s)
        {
            var now = Time.time;
            foreach (var x in Of(u)) if (x.Status == s && now < x.End) return true;
            return false;
        }

        /// <summary>The strength of a status on a unit now (1 = plain; tests).</summary>
        public static float StrengthOf(UnitCtrlBase u, ForgeStatusEnum s) =>
            Of(u).Where(x => x.Status == s && Time.time < x.End).Select(x => ForgeFormula.CanStack(s) ? x.Strength() : 1f).DefaultIfEmpty(0f).Max();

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

        /// <summary>The marks of <paramref name="caster"/> on a unit now (a projectile locked on the marked).</summary>
        public static int MarksOf(UnitCtrlBase caster, UnitCtrlBase target) =>
            caster == null || target == null ? 0 : _marks.FirstOrDefault(x => x.Caster == caster.Pointer && x.Target == target.Pointer && Time.time < x.Until)?.Count ?? 0;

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
                var near = ForgeBattle.Units().Where(u => u != null && !u.isDie && u.transform != null && u.Pointer != target.Pointer && caster.IsEnemy(u)
                    && ((Vector2)u.transform.position - centre).magnitude <= c.ReactionRadius).ToList();
                var spread = stage.Clone();
                spread.StatusChance = 100;
                spread.StatusStack = false;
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
        /// for <paramref name="hitDamage"/>. The same status again on a unit renews it (a stack more when its stage stacks:
        /// lowered values, damage ticks; StatusStackMax, each StatusStackValue of the status).
        /// </summary>
        public static void Apply(UnitCtrlBase caster, UnitCtrlBase target, ForgeStage stage, long hitDamage, ForgedBook book = null)
        {
            var cfg = ForgeFormula.StatusCfg(stage?.Status ?? ForgeStatusEnum.None);
            if (cfg == null || target == null || target.isDie || target.data == null) return;
            var s = stage.Status;
            // shrugged off (a stance with a resistance, a lasting resistance to this status): nothing put, no reaction
            if (Resists(target, s)) return;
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
            var stack = ForgeFormula.Stacks(stage);
            try
            {
                // hit again: a lowered value / damage status (or a boss slowed) is renewed - stacked when its stage stacks
                // (StatusStackMax) - and keeps its one value handler; a control of the game ends and is put again
                // one status of a kind on a target: a stacking one and a plain one (another book, a reaction spread) share it;
                // a slowed boss is renewed only by a control that slows it again
                var seal = s == ForgeStatusEnum.Seal ? SealOf(stage) : ForgeSealEnum.All;
                var cur = Of(target).FirstOrDefault(x => x.Status == s && x.Seal == seal && !x.Removed && Time.time < x.End
                    && (ForgeFormula.CanStack(s) || x.Slowed && slowed));
                if (cur != null)
                {
                    Renew(cur, caster, stage, hitDamage, book, end, stack);
                    React(caster, target, stage, hitDamage, book);
                    return;
                }
                // a seal of another kind is another status (both seal)
                foreach (var old in Of(target).Where(x => x.Status == s && x.Seal == seal).ToList())
                {
                    old.End = Time.time;
                    Remove(old);
                }
                var a = new Active { Caster = caster, Target = target, Stage = stage, Status = s, End = end, NextTick = Time.time + TICK, LastPos = target.transform.position, Stack = stack, Book = book,
                    Share = ForgeFormula.StackShare(stage), Slowed = slowed, Seal = seal };
                // a status that may stack: its plain part or its first stack
                if (stack) { a.Stacks = 1; a.StackEnd = end; }
                else { a.Stacks = 0; a.PlainEnd = end; }
                var d = target.data;
                if (slowed) ForgeBattle.AddWhile(d.moveSpeed, -(int)(ForgeFormula.StatusCfg(ForgeStatusEnum.Chill)?.Value ?? 40f), a.Live);
                switch (slowed ? ForgeStatusEnum.None : s)
                {
                    case ForgeStatusEnum.Burn:
                    case ForgeStatusEnum.Poison:
                    case ForgeStatusEnum.Bleed:
                        a.TickSec = ForgeFormula.DotTickMs(stage) / 1000f;
                        a.TickDamage = TickOf(stage, hitDamage, book, caster);
                        if (a.Stack) TickStacked++;
                        a.NextTick = Time.time + a.TickSec;
                        break;
                    case ForgeStatusEnum.Chill:
                        ForgeBattle.AddScaled(d.moveSpeed, -(int)Math.Round(cfg.Value), a.Strength);
                        break;
                    case ForgeStatusEnum.ArmorBreak:
                        ForgeBattle.AddScaled(d.defense, -(int)Math.Round(cfg.Value), a.Strength);
                        break;
                    case ForgeStatusEnum.Weaken:
                        ForgeBattle.AddScaled(d.attack, -(int)Math.Round(cfg.Value), a.Strength);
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
                        // the heart arts: refused by ForgeBattle.Cast (Blocks)
                        foreach (var st in SealStates(seal)) target.AddState(st, sec);
                        SealsPut[seal] = (SealsPut.TryGetValue(seal, out var sp) ? sp : 0) + 1;
                        break;
                    case ForgeStatusEnum.Root:
                        // cannot move nor step, still casts (put once for its whole time: renewing a state does not hold)
                        target.AddState(UnitStateType.NotMove, sec * (target.IsPlayer() ? Math.Max(0.05f, ForgeFormula.Cfg.ZonePlayerFactor) : 1f));
                        target.AddState(UnitStateType.NotUserStep, sec);
                        break;
                    case ForgeStatusEnum.Knockback:
                        if (!ForgeBattle.CanBeMoved(target)) break;
                        var from = caster != null ? (Vector2)caster.transform.position : (Vector2)target.transform.position - Vector2.right;
                        var dir = (Vector2)target.transform.position - from;
                        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
                        // a larger body is pushed less (ForgeBattle.PushFactor)
                        target.MoveUnit((Vector2)target.transform.position + dir.normalized * cfg.Value * ForgeBattle.PushFactor(target));
                        break;
                }
                if (!string.IsNullOrEmpty(cfg.Effect))
                {
                    a.FxPath = cfg.Effect;
                    a.FxY = cfg.EffectY;
                    ShowFx(a, Time.time);
                }
                AddActive(a);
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

        /// <summary>Seals put by kind since the game started (tests).</summary>
        public static Dictionary<ForgeSealEnum, int> SealsPut { get; } = new Dictionary<ForgeSealEnum, int>();
        private static readonly System.Random _rndSeal = new System.Random();
        private static readonly ForgeSealEnum[] SLOTS = { ForgeSealEnum.SkillLeft, ForgeSealEnum.SkillRight, ForgeSealEnum.Step, ForgeSealEnum.Ultimate };

        /// <summary>Stunned, paralyzed or frozen by a forged art now.</summary>
        public static bool OutOfControl(UnitCtrlBase u)
        {
            var now = Time.time;
            foreach (var x in Of(u))
                if ((x.Status == ForgeStatusEnum.Stun || x.Status == ForgeStatusEnum.Paralyze || x.Status == ForgeStatusEnum.Freeze) && !x.Removed && !x.Slowed && now < x.End)
                    return true;
            return false;
        }

        /// <summary>Tests (TB-12): the heart arts not stopped by the states of the game (a monster kept silent by them answers).</summary>
        public static bool HeartsIgnoreGameStates { get; set; }

        /// <summary>The effect of a status on a unit now (tests: the effect was made).</summary>
        public static bool HasFx(UnitCtrlBase u, ForgeStatusEnum s) =>
            Of(u).Any(x => x.Status == s && Time.time < x.End && x.Fx?.Go != null);

        /// <summary>The kind a seal of a stage puts (Random: one of the four slots drawn now).</summary>
        private static ForgeSealEnum SealOf(ForgeStage stage) =>
            stage.SealKind == ForgeSealEnum.Random ? SLOTS[_rndSeal.Next(SLOTS.Length)] : stage.SealKind;

        /// <summary>The states of the game a seal puts (none for the heart arts: the mod refuses their casts).</summary>
        public static UnitStateType[] SealStates(ForgeSealEnum k)
        {
            switch (k)
            {
                case ForgeSealEnum.SkillLeft: return new[] { UnitStateType.NotUserSkilllLeft };
                case ForgeSealEnum.SkillRight: return new[] { UnitStateType.NotUserSkilllRight };
                case ForgeSealEnum.Step: return new[] { UnitStateType.NotUserStep };
                case ForgeSealEnum.Ultimate: return new[] { UnitStateType.NotUserUltimate };
                case ForgeSealEnum.Heart: return new UnitStateType[0];
                case ForgeSealEnum.Treasure: return new[] { UnitStateType.NotUserMagicWeapon, UnitStateType.NotUserPill, UnitStateType.NotUserProp };
                default: return new[] { UnitStateType.NotUserAllSkill };
            }
        }

        /// <summary>
        /// A forged art of this kind (ForgeFormula.SKILL_LEFT...) cannot be cast by the unit now: a Seal of the mod on its slot
        /// (or on every art); a heart art also not while the unit cannot use any art or has lost control (a freeze, a stun, a
        /// seal of the game).
        /// </summary>
        public static bool Blocks(UnitCtrlBase u, int martialType)
        {
            if (u == null) return false;
            var slot = martialType == ForgeFormula.SKILL_LEFT ? ForgeSealEnum.SkillLeft : martialType == ForgeFormula.SKILL_RIGHT ? ForgeSealEnum.SkillRight
                : martialType == ForgeFormula.STEP ? ForgeSealEnum.Step : martialType == ForgeFormula.ULTIMATE ? ForgeSealEnum.Ultimate : ForgeSealEnum.Heart;
            var now = Time.time;
            foreach (var x in Of(u))
                if (x.Status == ForgeStatusEnum.Seal && !x.Removed && now < x.End && (x.Seal == ForgeSealEnum.All || x.Seal == slot)) return true;
            if (slot != ForgeSealEnum.Heart || HeartsIgnoreGameStates) return false;
            // the game's LoseControl is not read: the game puts it on the player for its own needs (it comes and goes within a
            // frame); out of control = stunned, paralyzed, frozen by a forged art
            if (OutOfControl(u)) return true;
            try { return u.IsState(UnitStateType.NotUserAllSkill); } catch { return false; }
        }

        /// <summary>Damage of one tick of a damage status at strength 1 (a tick is this x the strength of the status).</summary>
        private static long TickOf(ForgeStage stage, long hitDamage, ForgedBook book, UnitCtrlBase caster) =>
            Math.Max(1L, ForgeFormula.DotTickDamage(stage, hitDamage, book?.Grade ?? caster?.GetGradeLvl() ?? 1));

        /// <summary>Damage statuses put stacking (tests).</summary>
        public static int TickStacked { get; private set; }

        /// <summary>Stacks added to a status already on a target (tests).</summary>
        public static int Stacked { get; private set; }
        public static int Renewed { get; private set; }
        /// <summary>Most stacks seen on a target (tests).</summary>
        public static int MostStacks { get; private set; }

        /// <summary>
        /// A status hit again on its target. A status that may stack has two parts, each with its own end: a plain hit renews
        /// the plain part, a stacking hit adds a stack (at most StatusStackMax; the stacks start again from 1 once they ended)
        /// - the stronger part counts (Active.Strength), whatever came first; the ticks the stronger of the two. Another status
        /// (a slowed boss) lasts to the later end. Its effect is kept (Update makes it again when the game removes it before
        /// the new end: never an effect a hit). No other value handler.
        /// </summary>
        private static void Renew(Active a, UnitCtrlBase caster, ForgeStage stage, long hitDamage, ForgedBook book, float end, bool stack)
        {
            if (caster != null) a.Caster = caster;
            if (book != null) a.Book = book;
            a.Stage = stage;
            if (ForgeFormula.CanStack(a.Status) && !a.Slowed)
            {
                var now = Time.time;
                if (stack)
                {
                    if (a.StackEnd <= now) { a.Stacks = 1; Renewed++; }
                    else if (a.Stacks < ForgeFormula.StackMax(stage)) { a.Stacks++; Stacked++; }
                    else Renewed++;
                    a.StackEnd = Math.Max(a.StackEnd, end);
                    a.Share = ForgeFormula.StackShare(stage);
                    a.Stack = true;
                }
                else
                {
                    a.PlainEnd = Math.Max(a.PlainEnd, end);
                    Renewed++;
                }
                a.End = Math.Max(a.PlainEnd, a.StackEnd);
            }
            else
            {
                a.End = Math.Max(a.End, end);
                Renewed++;
            }
            MostStacks = Math.Max(MostStacks, a.Stacks);
            if (a.TickDamage > 0)
                a.TickDamage = Math.Max(a.TickDamage, TickOf(stage, hitDamage, book, caster));
            Applied[a.Status] = (Applied.TryGetValue(a.Status, out var n) ? n : 0) + 1;
            LastStatus = a.Status;
            LastTarget = a.Target;
        }

        /// <summary>Effects of statuses made in a frame at most (a crowded battle: the others the next frames, Update).</summary>
        public const int FX_PER_FRAME = 6;
        private static int _fxFrame = -1, _fxMade;
        /// <summary>Effects of statuses made since the game started (tests: one a status, not one a hit).</summary>
        public static int FxMade { get; private set; }

        /// <summary>
        /// The effect of a status made (the one before removed) for the time it has left, unless FX_PER_FRAME were made this
        /// frame: then Update makes it later. Made by the game (CreateSync, then its parts looked through): never a hit.
        /// </summary>
        private static void ShowFx(Active a, float now)
        {
            if (Time.frameCount != _fxFrame) { _fxFrame = Time.frameCount; _fxMade = 0; }
            if (_fxMade >= FX_PER_FRAME || a.Target?.transform == null) return;
            _fxMade++;
            if (a.Fx?.Go != null) BattleEffectHelper.DestroyEffect(a.Fx.Go);
            var life = Math.Max(1f, a.End - now + 0.5f);
            var go = ForgeBattle.SpawnEffect(a.FxPath, (Vector2)a.Target.transform.position + new Vector2(0f, a.FxY), life);
            a.Fx = go != null ? new BattleEffectHelperFx { Go = go } : null;
            a.FxEndAt = now + life;
            if (go == null) a.FxRetry = now + 1f;
            else FxMade++;
        }

        private static readonly List<Active> _iter = new List<Active>();

        /// <summary>Every frame: damage ticks, effects follow their units (made again when the game removed them before the
        /// status ends, or not made yet: FX_PER_FRAME), ended statuses removed.</summary>
        public static void Update()
        {
            if (_all.Count == 0) return;
            var now = Time.time;
            _iter.Clear();
            _iter.AddRange(_all);
            foreach (var a in _iter)
            {
                if (a.Target == null || a.Target.isDie || now >= a.End)
                {
                    Remove(a);
                    continue;
                }
                // a target destroyed without dying (taken out of the battle): its status ends
                if (!ForgeBattle.TryPos(a.Target, out var pos))
                {
                    Remove(a);
                    continue;
                }
                if (a.FxPath != null && now >= a.FxRetry && (a.Fx?.Go == null || now >= a.FxEndAt - 0.2f)) ShowFx(a, now);
                if (a.Fx?.Go != null) a.Fx.Go.transform.position = new Vector3(pos.x, pos.y + a.FxY, a.Fx.Go.transform.position.z);
                // a tick is never sent later (ticks are spread already: each status its own time), it counts in the frame's hits
                if (a.TickDamage > 0 && now >= a.NextTick)
                {
                    ForgeBattle.CountHit();
                    a.NextTick = now + a.TickSec;
                    var strength = a.Strength();
                    var dmg = Math.Max(1L, (long)Math.Round(a.TickDamage * (double)strength));
                    // bleeding: double while the target moves
                    if (a.Status == ForgeStatusEnum.Bleed && (pos - a.LastPos).magnitude > 0.3f) dmg *= 2;
                    a.LastPos = pos;
                    try
                    {
                        var by = a.Caster != null && !a.Caster.isDie ? a.Caster : a.Target;
                        var human = a.Target.data?.TryCast<UnitDataHuman>() != null;
                        // stacks: the cap of a tick grows with what they add up to (never below one plain status)
                        var cap = human ? ForgeFormula.TickCap(a.TickSec, by.GetGradeLvl() - a.Target.GetGradeLvl()) * Math.Max(1f, strength) : 0f;
                        ForgeBattle.HitCapped(ForgeBattle.HitDataOf(by, a.Stage, dmg), a.Target, cap <= 0f ? 0L : Math.Max(1L, (long)(a.Target.data.maxHP.value * cap)), null, ForgeBattle.HitSource.Tick, a.Book);
                        TickDamage += dmg;
                        Ticks++;
                    }
                    catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: status tick: {ex.Message}"); }
                }
            }
        }

        private static void Remove(Active a)
        {
            a.Removed = true;
            if (a.Fx?.Go != null) BattleEffectHelper.DestroyEffect(a.Fx.Go);
            _all.Remove(a);
            var key = a.TargetPtr;
            if (_byTarget.TryGetValue(key, out var l) && l.Remove(a) && l.Count == 0) _byTarget.Remove(key);
        }

        private static readonly Dictionary<IntPtr, KeyValuePair<int, float>> _wards = new Dictionary<IntPtr, KeyValuePair<int, float>>();
        private static readonly System.Random _rndWard = new System.Random();

        /// <summary>Harmful forged effects shrugged off thanks to a resistance (tests).</summary>
        public static int Resisted { get; private set; }

        /// <summary>A resistance on a unit (a stance): <paramref name="percent"/> % until <paramref name="end"/> (Time.time); a
        /// stronger or longer one keeps the best of both.</summary>
        public static void Ward(UnitCtrlBase u, int percent, float end)
        {
            if (u == null || percent <= 0) return;
            var p = Math.Min(100, percent);
            if (_wards.TryGetValue(u.Pointer, out var w) && w.Value > Time.time) { p = Math.Max(p, w.Key); end = Math.Max(end, w.Value); }
            _wards[u.Pointer] = new KeyValuePair<int, float>(p, end);
        }

        /// <summary>Tests: the resistance of a unit taken off.</summary>
        public static void Unward(UnitCtrlBase u) { if (u != null) _wards.Remove(u.Pointer); }

        /// <summary>Source of the resistances set by the former call without a source (DocApi 2).</summary>
        public const string DEFAULT_SOURCE = "default";

        /// <summary>Lasting resistances of world units set by other mods, per source (source -> unit id -> status -> %;
        /// None: every status): the races of Myriad Races, the constitutions of Taoist... Not saved: a mod sets them again
        /// at each load.</summary>
        private static readonly Dictionary<string, Dictionary<string, Dictionary<ForgeStatusEnum, int>>> _unitResists =
            new Dictionary<string, Dictionary<string, Dictionary<ForgeStatusEnum, int>>>();

        /// <summary>Providers of lasting resistances (source -> (unit id, status name) -> %), asked when a status is drawn.</summary>
        private static readonly Dictionary<string, Func<string, string, int>> _resistProviders = new Dictionary<string, Func<string, string, int>>();

        /// <summary>A lasting resistance of a world unit to a status (None: to every status), 0..100 %, from one source; 0
        /// takes it off. Another source does not replace it: the sources are drawn one after the other (UnitResistOf).</summary>
        public static void SetUnitResist(string source, string unitId, ForgeStatusEnum status, int percent)
        {
            if (string.IsNullOrEmpty(unitId)) return;
            source = string.IsNullOrEmpty(source) ? DEFAULT_SOURCE : source;
            percent = Math.Max(0, Math.Min(100, percent));
            if (!_unitResists.TryGetValue(source, out var units))
            {
                if (percent == 0) return;
                _unitResists[source] = units = new Dictionary<string, Dictionary<ForgeStatusEnum, int>>();
            }
            if (!units.TryGetValue(unitId, out var d))
            {
                if (percent == 0) return;
                units[unitId] = d = new Dictionary<ForgeStatusEnum, int>();
            }
            if (percent == 0) d.Remove(status); else d[status] = percent;
            if (d.Count == 0) units.Remove(unitId);
            if (units.Count == 0) _unitResists.Remove(source);
        }

        /// <summary>A provider of lasting resistances for a source ((unit id, status name) -> 0..100 %; one a source,
        /// registered again: replaced; null: removed). Asked for world units only, when a status is drawn: keep it cheap.</summary>
        public static void SetResistProvider(string source, Func<string, string, int> provider)
        {
            source = string.IsNullOrEmpty(source) ? DEFAULT_SOURCE : source;
            if (provider == null) _resistProviders.Remove(source); else _resistProviders[source] = provider;
        }

        /// <summary>The lasting resistance (%) of a world unit to a status from one source (its own and "every status": the
        /// best of both; with its provider: the best of the values set and of the provider).</summary>
        public static int SourceResistOf(string source, string unitId, ForgeStatusEnum status)
        {
            if (string.IsNullOrEmpty(unitId)) return 0;
            source = string.IsNullOrEmpty(source) ? DEFAULT_SOURCE : source;
            var rs = 0;
            if (_unitResists.TryGetValue(source, out var units) && units.TryGetValue(unitId, out var d))
            {
                rs = d.TryGetValue(ForgeStatusEnum.None, out var a) ? a : 0;
                if (status != ForgeStatusEnum.None && d.TryGetValue(status, out var p)) rs = Math.Max(rs, p);
            }
            if (status != ForgeStatusEnum.None && _resistProviders.TryGetValue(source, out var f))
            {
                try { rs = Math.Max(rs, f(unitId, status.ToString())); }
                catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: resistance provider {source}: {ex.Message}"); }
            }
            return Math.Max(0, Math.Min(100, rs));
        }

        /// <summary>The lasting resistance (%) of a world unit to a status from every source: 1 - Π(1 - r), at most
        /// StatusResistCap.</summary>
        public static int UnitResistOf(string unitId, ForgeStatusEnum status)
        {
            if (string.IsNullOrEmpty(unitId) || _unitResists.Count == 0 && _resistProviders.Count == 0) return 0;
            var through = 1d;
            foreach (var source in _unitResists.Keys.Union(_resistProviders.Keys).ToList())
                through *= 1d - SourceResistOf(source, unitId, status) / 100d;
            var cap = Math.Max(0f, Math.Min(1f, ForgeFormula.Cfg.StatusResistCap));
            return (int)Math.Round(Math.Min(cap, 1d - through) * 100d);
        }

        /// <summary>The resistance of a unit now (0..1) to a status (None: a forged effect of no status): its stance (Ward)
        /// and its lasting resistance, drawn one after the other.</summary>
        public static float ResistOf(UnitCtrlBase u, ForgeStatusEnum status = ForgeStatusEnum.None)
        {
            if (u == null) return 0f;
            var ward = _wards.TryGetValue(u.Pointer, out var w) && w.Value > Time.time ? w.Key / 100f : 0f;
            if (_unitResists.Count == 0 && _resistProviders.Count == 0) return ward;
            string id = null;
            try { id = u.GetWorldUnit()?.GetUnitId(); } catch { }
            var own = UnitResistOf(id, status) / 100f;
            return 1f - (1f - ward) * (1f - own);
        }
        /// <summary>A harmful forged effect drawn against the resistance of the unit: true when shrugged off.</summary>
        public static bool Resists(UnitCtrlBase u, ForgeStatusEnum status = ForgeStatusEnum.None)
        {
            var r = ResistOf(u, status);
            if (r <= 0f || _rndWard.NextDouble() >= r) return false;
            Resisted++;
            return true;
        }

        /// <summary>Battle over: every status removed.</summary>
        public static void Clear()
        {
            foreach (var a in _all.ToArray()) Remove(a);
            _all.Clear();
            _byTarget.Clear();
            _marks.Clear();
            _reactAt.Clear();
            _wards.Clear();
            BlindOverlay.Clear();
        }
    }
}
