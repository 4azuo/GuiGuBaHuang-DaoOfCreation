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
    /// Forged attacks in a battle: SkillForgePatches replaces the shot of the game (SkillAttack.Create) by a ForgeSim of
    /// the book, played here every frame (SkillForgeEvent.OnMonoUpdate). Damage: MartialTool.HitDanagePow by the caster.
    /// </summary>
    public static class ForgeBattle
    {
        /// <summary>Casts playing.</summary>
        public static List<ForgeSim> Active { get; } = new List<ForgeSim>();

        /// <summary>Since the game started (tests): casts, hits, damage, the last book cast.</summary>
        public static int CastCount { get; private set; }
        public static int HitCount { get; private set; }
        public static long DamageDone { get; private set; }
        public static string LastSoleId { get; private set; }
        public static string LastCaster { get; private set; }
        /// <summary>Casts of the player / of NPCs, refused by the cooldown (tests).</summary>
        public static int PlayerCasts { get; private set; }
        public static int NpcCasts { get; private set; }
        public static int Refused { get; private set; }
        /// <summary>LastPlayerSoleId: the last martial art (not heart art) the player cast. Monsters called, stances taken, the last ones (tests).</summary>
        public static int SummonCount { get; private set; }
        public static int StanceCount { get; private set; }
        public static UnitCtrlBase LastSummon { get; private set; }
        /// <summary>Where the last monster was called and whether it stays there (tests).</summary>
        public static Vector2 LastSummonPos { get; private set; }
        public static bool LastSummonStay { get; private set; }
        public static int LastStanceAttack { get; private set; }
        public static string LastPlayerSoleId { get; private set; }

        private static readonly System.Random _rnd = new System.Random();

        /// <summary>When a unit may cast a forged attack again ("unit pointer:soleID" -> time).</summary>
        private static readonly Dictionary<string, float> _readyAt = new Dictionary<string, float>();

        /// <summary>The forged attack of the unit is still cooling down.</summary>
        public static bool IsCooling(UnitCtrlBase caster, ForgedBook book) =>
            caster != null && book != null && _readyAt.TryGetValue($"{caster.Pointer}:{book.SoleId}", out var t) && Time.time < t;

        /// <summary>Tests and promotion runs: the forged attack of the unit ready again (its cooldown over).</summary>
        /// <summary>Seconds before the forged attack of the unit is ready again (0: ready).</summary>
        public static float CooldownLeft(UnitCtrlBase caster, ForgedBook book) =>
            caster != null && book != null && _readyAt.TryGetValue($"{caster.Pointer}:{book.SoleId}", out var t) ? Math.Max(0f, t - Time.time) : 0f;

        /// <summary>A slot of the unit sealed by a state of the game (every art, or that slot: NotUserSkilllLeft...).</summary>
        public static bool SealedByGame(UnitCtrlBase u, int martialType)
        {
            if (u == null) return false;
            try
            {
                if (u.IsState(UnitStateType.NotUserAllSkill)) return true;
                var st = martialType == ForgeFormula.SKILL_LEFT ? UnitStateType.NotUserSkilllLeft : martialType == ForgeFormula.SKILL_RIGHT ? UnitStateType.NotUserSkilllRight
                    : martialType == ForgeFormula.STEP ? UnitStateType.NotUserStep : martialType == ForgeFormula.ULTIMATE ? UnitStateType.NotUserUltimate : (UnitStateType?)null;
                return st.HasValue && u.IsState(st.Value);
            }
            catch { return false; }
        }

        /// <summary>
        /// Why a forged art of the unit cannot be cast now (null: it can, once its cooldown is over), nothing paid: sealed
        /// (a seal of the mod, a state of the game), out of control, its price (MP, HP, Bound, Desperation, SlowStart, more
        /// than all the MP); <paramref name="cooldownLeft"/>: its cooldown left (s; a heart art: its trigger's).
        /// </summary>
        public static Refusal Check(UnitCtrlBase caster, ForgedBook book, out float cooldownLeft)
        {
            cooldownLeft = 0f;
            if (caster == null || book == null) return null;
            if (ForgeStatuses.Blocks(caster, book.MartialType) || SealedByGame(caster, book.MartialType)) return new Refusal("doc_skillforge_nocast_sealed");
            if (ForgeStatuses.OutOfControl(caster)) return new Refusal("doc_skillforge_nocast_noctrl");
            cooldownLeft = book.MartialType == ForgeFormula.ABILITY ? ForgePassives.ReadyIn(caster, book) : CooldownLeft(caster, book);
            PayPrice(caster, book.Boosts, book, out var why, false);
            return why;
        }

        public static void Ready(UnitCtrlBase caster, ForgedBook book)
        {
            if (caster != null && book != null) _readyAt.Remove($"{caster.Pointer}:{book.SoleId}");
        }

        /// <summary>Tests: the aim of the next casts (the mouse of the player is not moved by a test); null: the game's.</summary>
        public static Vector2? AimOverride { get; set; }

        /// <summary>How far a target is looked for along the aim.</summary>
        public const float AIM_RANGE = 14f;

        private class BattleFx : IForgeFx
        {
            public GameObject Go;
            public void SetPos(Vector2 pos) { if (Go != null) Go.transform.position = new Vector3(pos.x, pos.y, Go.transform.position.z); }
            public void SetAngle(float angleDeg) { if (Go != null) Go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg); }
            public void Destroy() { if (Go != null) BattleEffectHelper.DestroyEffect(Go); Go = null; }
        }

        /// <summary>
        /// An effect found to be a unit of a skill (a UnitCtrlBaseMono in it; noted by BattleEffectHelper.CreateEffectSafe the
        /// first time): taken out of Dao Insight for the session (BattleEffectHelper.UnitEffects: EffectCatalogHelper.IsBanned) and reported once (crash reports with the log: to be
        /// added to BannedEffects; made here so that the report goes to Dao of Creation).
        /// </summary>
        public static void ReportUnitEffect(string path)
        {
            var ex = new InvalidOperationException($"Dao Insight: the effect {path} is a unit of a skill (UnitCtrlBaseMono): shown alone it breaks the battle; taken out of Dao Insight, add it to SkillForge.BannedEffects");
            DebugHelper.WriteLine(ex.Message);
            try { CrashReportHelper.Report(ex, "ForgeBattle.SpawnEffect"); } catch { }
            UnitEffectsReported++;
        }

        /// <summary>Effects reported as a unit of a skill (tests).</summary>
        public static int UnitEffectsReported { get; private set; }

        /// <summary>Unit parts removed from the effects spawned (tests).</summary>
        public static int UnitPartsRemoved { get; private set; }

        /// <summary>The components of each effect spawned (as created, before they are disarmed): tests, logs.</summary>
        public static Dictionary<string, string> SpawnedComponents { get; } = new Dictionary<string, string>();

        /// <summary>An effect of the battle (no damage of its own, no camera control), removed after <paramref name="lifeSec"/>.</summary>
        public static GameObject SpawnEffect(string path, Vector2 pos, float lifeSec)
        {
            var t = ProfileHelper.Now();
            GameObject go;
            int parts;
            bool first;
            try
            {
                go = BattleEffectHelper.CreateEffectSafe(path, pos, lifeSec, out parts, out first, x =>
                {
                    if (!SpawnedComponents.ContainsKey(path)) SpawnedComponents[path] = BattleEffectHelper.GetComponentSummary(x);
                });
            }
            finally { ProfileHelper.Add("effect made", t, true); }
            UnitPartsRemoved += parts;
            if (first) ReportUnitEffect(path);
            Shape(go, path);
            return go;
        }

        /// <summary>Scale and rotation of each effect as first made (path): the game gives back an effect already used.</summary>
        private static readonly Dictionary<string, KeyValuePair<Vector3, Quaternion>> _baseShape = new Dictionary<string, KeyValuePair<Vector3, Quaternion>>();

        /// <summary>
        /// The size (x <paramref name="scale"/>) and angle of an effect set from its first shape, never from its shape now: an
        /// effect used again by the game keeps the scale of its previous cast (an art grew at every cast).
        /// </summary>
        public static void Shape(GameObject go, string path, float scale = 1f, float angleDeg = 0f)
        {
            if (go == null || string.IsNullOrEmpty(path)) return;
            var tr = go.transform;
            if (!_baseShape.TryGetValue(path, out var b))
                _baseShape[path] = b = new KeyValuePair<Vector3, Quaternion>(tr.localScale, tr.rotation);
            tr.localScale = b.Key * scale;
            tr.rotation = Math.Abs(angleDeg) > 0.01f ? Quaternion.Euler(0f, 0f, angleDeg) : b.Value;
        }

        /// <summary>The scale of an effect now / as first made (tests: it must not grow cast after cast).</summary>
        public static float ScaleRatio(GameObject go, string path)
            => go != null && _baseShape.TryGetValue(path, out var b) && Math.Abs(b.Key.x) > 1e-6f ? go.transform.localScale.x / b.Key.x : 0f;

        /// <summary>
        /// A unit a forged art may push / pull (knockback, a pulling field): not a boss, not protected from control by the game
        /// (Stoic...), its body (UnitCtrlBase.size: width x height) not larger than PushMaxBodySize (0: any size; a cultivator
        /// 0.4 x 1.1 = 0.44, a bear 0.6, a guardian shield 0.8 x 2.5 = 2 - TB-11). A bound unit (NotMove) still can be.
        /// </summary>
        public static bool CanBeMoved(UnitCtrlBase u, bool count = true)
        {
            var max = ForgeFormula.Cfg.PushMaxBodySize;
            var ok = u != null && !u.isDie && !CUnitHelper.IsBoss(u) && !CUnitHelper.IsControlImmune(u) && !(max > 0f && BodySize(u) > max);
            if (!ok && count) NotMoved++;
            return ok;
        }

        /// <summary>Share of a push / pull a unit takes: 1 up to PushRefBodySize, then PushRefBodySize / its body (a larger
        /// unit is moved less; unknown size: 1).</summary>
        public static float PushFactor(UnitCtrlBase u)
        {
            var r = ForgeFormula.Cfg.PushRefBodySize;
            var b = u == null ? 0f : BodySize(u);
            return r <= 0f || b <= r ? 1f : r / b;
        }

        /// <summary>The body of a unit: width x height of UnitCtrlBase.size (0: unknown).</summary>
        public static float BodySize(UnitCtrlBase u)
        {
            try { var v = u.size; return Math.Abs(v.x * v.y); } catch { return 0f; }
        }

        /// <summary>The last turn of an aim (degrees: blind, wild; tests).</summary>
        public static float LastTurn { get; private set; }

        /// <summary>Casts aimed wide by a blinded caster (tests).</summary>
        public static int BlindCasts { get; private set; }

        /// <summary>True only while a forged art's summon is made (CreateUnitMonst in Summon): DocApi.IsSummoning.</summary>
        public static bool Summoning { get; private set; }

        /// <summary>Pushes / pulls refused (boss, protected, too large: tests).</summary>
        public static int NotMoved { get; private set; }

        /// <summary>
        /// +percent (or -) of a battle value until end. A buff (+) is a percent of the value without the timed buffs of the mod
        /// (a buff never grows on a buff: a stance cast again and again would double the value every other cast), a loss (-) of
        /// the value now. <paramref name="key"/>: the part of this key is renewed, null: one more part. Returns the value added
        /// (shown). One handler a value (its slot): each call adds a part with its own end, the ended parts are dropped (a
        /// handler a call would stay on the value for the whole battle, read by the game at every use of the value).
        /// </summary>
        public static int AddFor(DynInt v, int percent, float end, string key = null)
        {
            if (v == null || percent == 0) return 0;
            var scale = Math.Max(1, v.scaleGetValue);
            return AddPart(v, (int)Math.Round((percent > 0 ? WithoutBuffs(v) : v.value) / (double)scale * percent / 100.0), end, key, percent > 0);
        }

        /// <summary>A battle value as it is without the timed buffs of the mod (AddFor).</summary>
        public static int WithoutBuffs(DynInt v)
        {
            if (v == null) return 0;
            if (!_timed.TryGetValue(v.Pointer, out var slot)) return v.value;
            slot.Parts.BuffsOff = true;
            try { return v.value; }
            finally { slot.Parts.BuffsOff = false; }
        }

        /// <summary>A battle value brought to <paramref name="target"/> (raised or lowered, at least 1) until end, as AddFor.
        /// Returns the value added (negative: taken off).</summary>
        public static int AddForTo(DynInt v, long target, float end)
        {
            if (v == null) return 0;
            target = Math.Max(1L, target);
            var scale = Math.Max(1, v.scaleGetValue);
            return AddPart(v, (int)Math.Round((target - (double)v.value) / scale), end);
        }

        /// <summary>What may hold a battle value (tests / log): its base, scale, floor, ceiling, lock.</summary>
        public static string Describe(DynInt v) => v == null ? "-" :
            $"{v.value} (base {v.baseValue}, scale {v.scaleGetValue}, min {v.mMinValue}{(v.onClampMinGetCall != null ? "+call" : "")}, max {v.mMaxValue}{(v.onClampMaxGetCall != null ? "+call" : "")}, lock {v.lockValue}, rate {v.changeRate})";

        /// <summary>A part of a value (in its unscaled units) until end, on the one handler of the value.</summary>
        private static int AddPart(DynInt v, int add, float end, string key = null, bool buff = false)
        {
            var scale = Math.Max(1, v.scaleGetValue);
            if (add == 0) return 0;
            if (!_timed.TryGetValue(v.Pointer, out var slot))
            {
                // the slot holds the value (its Il2Cpp object stays alive): the address of a value freed in the battle (a unit
                // gone) is never given to a new value that would find this slot and get no handler
                _timed[v.Pointer] = slot = new TimedSlot { Owner = v };
                var s = slot;
                v.AddValue((DynInt.DynObjectAddHandler)(() => s.Parts.Sum(Time.time, int.MaxValue / 2 / scale)), "DOC_Forge");
            }
            slot.Parts.Add(add, end, Time.time, key, buff);
            TimedParts++;
            return add * scale;
        }

        /// <summary>The timed parts of one value (AddFor): their sum while each lasts.</summary>
        private class TimedSlot
        {
            /// <summary>The value of the slot, kept alive while the slot is (Clear at the end of the battle).</summary>
            public DynInt Owner;
            public readonly TimedParts Parts = new TimedParts();
        }

        private static readonly Dictionary<IntPtr, TimedSlot> _timed = new Dictionary<IntPtr, TimedSlot>();

        /// <summary>Timed parts added since the game started / values with a slot now (tests: one handler a value).</summary>
        public static int TimedParts { get; private set; }
        public static int TimedSlots => _timed.Count;

        /// <summary>
        /// +percent (or -) of a battle value (of its value now) x <paramref name="times"/>() - 0 when over: one handler that
        /// its owner renews / stacks by itself (a status hit again adds no other handler). Returns one percent's value.
        /// </summary>
        /// <summary>As AddWhile, x a strength (a status of two parts: ForgeStatuses).</summary>
        public static int AddScaled(DynInt v, int percent, Func<float> strength)
        {
            if (v == null || percent == 0 || strength == null) return 0;
            var scale = Math.Max(1, v.scaleGetValue);
            var add = v.value / (double)scale * percent / 100.0;
            if (Math.Abs(add) < 0.5) return 0;
            v.AddValue((DynInt.DynObjectAddHandler)(() => (int)Math.Round(add * strength())), "DOC_Forge");
            return (int)Math.Round(add * scale);
        }

        public static int AddWhile(DynInt v, int percent, Func<int> times)
        {
            if (v == null || percent == 0 || times == null) return 0;
            var scale = Math.Max(1, v.scaleGetValue);
            var add = (int)Math.Round(v.value / (double)scale * percent / 100.0);
            if (add == 0) return 0;
            v.AddValue((DynInt.DynObjectAddHandler)(() => add * times()), "DOC_Forge");
            return add * scale;
        }

        private class World : IForgeWorld
        {
            public UnitCtrlBase Caster;
            public ForgedBook Book;
            /// <summary>The martial art of the game whose shot the cast replaces (null: a heart art): its hits count as its own.</summary>
            public SkillAttack Skill;
            /// <summary>Where the caster stands; a caster taken out of the battle (destroyed): where it was last seen.</summary>
            public Vector2 CasterPos => TryPos(Caster, out var at) ? _casterLastPos = at : _casterLastPos;
            private Vector2 _casterLastPos;
            /// <summary>The position of a unit is its feet: its body above.</summary>
            public float BodyBase => 0f;
            /// <summary>HP already taken from each target by this cast (pointer of the unit): the cap is for the whole cast.</summary>
            private readonly Dictionary<IntPtr, long> _taken = new Dictionary<IntPtr, long>();
            public object IdOf(object target) => target is UnitCtrlBase u ? (object)u.Pointer : target;

            public IForgeFx Spawn(string path, Vector2 pos, float scale, float angleDeg, float lifeSec)
            {
                var go = SpawnEffect(path, pos, lifeSec);
                if (go == null) return null;
                Shape(go, path, scale, angleDeg);
                return new BattleFx { Go = go };
            }

            public IEnumerable<KeyValuePair<object, Vector2>> Targets()
            {
                if (Caster == null) yield break;
                foreach (var u in Units())
                    if (u != null && !u.isDie && Caster.IsEnemy(u) && TryPos(u, out var at))
                        yield return new KeyValuePair<object, Vector2>(u, at);
            }

            /// <summary>
            /// A monster of the game fighting for the caster for a while: a monster of the caster's side (BattleUnitMgr.
            /// CreateUnitMonst, level = realm x SummonLevelPerGrade) at <paramref name="pos"/>, ended by EndSummons. Not a
            /// ghost of the game (MartialTool.CreateGhostUnit): the effect that ends a ghost throws in the TimerMgr of the
            /// game when it dies, and every timer of the game stops for good.
            /// </summary>
            public void Summon(int monsterId, Vector2 pos, float lifeSec, bool stay)
            {
                if (Caster == null || monsterId <= 0) return;
                try
                {
                    var side = Caster.IsPlayer() ? UnitType.PlayerNPC : Caster.data.unitType;
                    var level = Math.Max(1, (Caster.data?.grade?.value ?? 1) * ForgeFormula.Cfg.SummonLevelPerGrade);
                    // DocApi.IsSummoning: other mods (Taoist) leave this monster to the shares below (no growth, no trait)
                    UnitCtrlBase unit;
                    Summoning = true;
                    try { unit = ModBattleEvent.SceneBattle?.unit?.CreateUnitMonst(monsterId, pos, side, level); }
                    finally { Summoning = false; }
                    if (unit == null) { DebugHelper.WriteLine($"Dao Insight: summon {monsterId}: no unit"); return; }
                    UnitsChanged();
                    // at most SummonMaxAlive monsters of one caster: the oldest leaves the battle
                    var maxAlive = ForgeFormula.Cfg.SummonMaxAlive;
                    if (maxAlive > 0)
                    {
                        var mine = _toEnd.Where(x => x.Caster != null && x.Caster.Pointer == Caster.Pointer && x.Unit != null && !x.Unit.isDie && x.End > 0f).OrderBy(x => x.Born).ToList();
                        foreach (var old in mine.Take(Math.Max(0, mine.Count - maxAlive + 1))) { old.End = 0f; SummonsDismissed++; }
                    }
                    _toEnd.Add(new Called { Born = Time.time, End = Time.time + lifeSec, Unit = unit, Caster = Caster, Stay = stay });
                    // a summon = its caster x a share (one rule, as Taoist 6.6.0 for every source): HP / attack / defense
                    // brought to exactly SummonHpShare / SummonAttackShare / SummonDefenseShare of the caster's, raised or lowered
                    var d = unit.data;
                    var end = Time.time + lifeSec + 5f;
                    if (d != null && Caster.data != null)
                    {
                        DebugHelper.WriteLine($"Dao Insight: summon {monsterId} made: attack {Describe(d.attack)}, defense {Describe(d.defense)}");
                        AddForTo(d.maxHP, (long)(Caster.data.maxHP.value * (double)ForgeFormula.Cfg.SummonHpShare), end);
                        d.hp = d.maxHP.value;
                        AddForTo(d.attack, (long)(Caster.data.attack.value * (double)ForgeFormula.Cfg.SummonAttackShare), end);
                        AddForTo(d.defense, (long)(Caster.data.defense.value * (double)ForgeFormula.Cfg.SummonDefenseShare), end);
                    }
                    // staying: it cannot move (speed 0)
                    if (stay && d?.moveSpeed != null) d.moveSpeed.baseValue = 0;
                    SummonCount++;
                    LastSummon = unit;
                    LastSummonPos = pos;
                    LastSummonStay = stay;
                    DebugHelper.WriteLine($"Dao Insight: summon {monsterId} for {lifeSec:0.#} s: hp {unit.data?.hp}/{unit.data?.maxHP?.value}, attack {Describe(unit.data?.attack)}, defense {Describe(unit.data?.defense)}, dead {unit.isDie}, type {unit.data?.unitType}");
                }
                catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: summon {monsterId}: {ex.Message}"); }
            }

            /// <summary>A stance on the caster: HP healed now, attack / defense up and a resistance while it lasts (AddFor,
            /// ForgeStatuses.Ward). Cast again: renewed (one part an art and stage), or one more part when it stacks.</summary>
            public void Stance(ForgeStage stage, int index, float lifeSec)
            {
                var d = Caster?.data;
                if (d == null) return;
                var end = Time.time + lifeSec;
                var key = ForgeFormula.StanceStacks(stage) ? null : $"stance:{Book?.SoleId}:{index}";
                if (stage.HealPercent > 0) d.hp = Math.Min(d.maxHP.value, d.hp + (int)(d.maxHP.value * (long)stage.HealPercent / 100L));
                if (stage.AttackPercent > 0) LastStanceAttack = AddFor(d.attack, stage.AttackPercent, end, key);
                if (stage.DefensePercent > 0) AddFor(d.defense, stage.DefensePercent, end, key);
                if (stage.ResistPercent > 0) ForgeStatuses.Ward(Caster, stage.ResistPercent, end);
                StanceCount++;
            }

            /// <summary>Its hits made at once (a hit of a test), never sent to a later frame.</summary>
            public bool Immediate;

            public void Hit(object target, long damage, ForgeStage stage)
            {
                if (Immediate) DoHit(target, damage, stage);
                else HitOrLater(() => DoHit(target, damage, stage), true);
            }

            private void DoHit(object target, long damage, ForgeStage stage)
            {
                var u = target as UnitCtrlBase;
                if (u == null || u.isDie || Caster == null) return;
                var hp = u.data?.hp ?? 0;
                // what does not change in a battle read once a unit (Il2Cpp calls: realm, boss, cultivator, player)
                var ci = InfoOf(Caster);
                var ti = InfoOf(u);
                var cap = Book == null || u.data == null || !ti.Human ? 0f
                    : ForgeFormula.HitCap(Book.MartialType, Book.Level, Book.Fused, Book.Boosts, ci.Grade - ti.Grade);
                _taken.TryGetValue(u.Pointer, out var taken);
                var max = cap <= 0f ? 0L : Math.Max(1L, (long)(u.data.maxHP.value * cap) - taken);
                var capped = CappedHits;
                HitCapped(HitDataOf(Caster, stage, damage, Skill), u, max, Book);
                // cut by the cap: what follows from the hit (its status ticks, a reaction burst) is cut by the same share
                _lastShare = CappedHits != capped && LastCapFrom > 0 ? Math.Max(0.0, Math.Min(1.0, LastCapTo / (double)LastCapFrom)) : 1.0;
                if (u.data != null && hp > u.data.hp) _taken[u.Pointer] = taken + hp - u.data.hp;
                var tn = ProfileHelper.Now();
                // the numbers of the player's hits only (an NPC's hit on an NPC tells nothing): read once (Il2Cpp calls)
                var byPlayer = ci.Player;
                var onPlayer = !byPlayer && ti.Player;
                if ((byPlayer || onPlayer) && u.data != null)
                {
                    var hpNow = u.data.hp;
                    var gap = ti.Grade - ci.Grade;
                    if (ForgeFormula.Cfg.BalanceStats)
                        DocStats.Hit(Book, byPlayer, onPlayer, ti.Boss ? "boss" : ti.Human ? "cultivator" : "monster", gap, hp - hpNow, u.data.maxHP.value);
                    // what the target lost (the estimate on a target): the player's hits that did not kill (an overkill tells nothing)
                    if (byPlayer && damage > 0 && !u.isDie && hpNow > 0)
                    {
                        var lost = hp - hpNow;
                        // of power x attack (what the game would deal without defense)
                        var bare = damage * (double)Caster.data.attack.value / 10000.0;
                        if (lost > 0 && bare >= 1) SkillForgeEvent.Instance?.NoteLanded(gap, lost / bare);
                    }
                }
                ProfileHelper.Add("numbers noted", tn);
                HitCount++;
                DamageDone += damage;
                // flaw: the caster is hurt by a share of the HP the hit really took (never below 1 HP)
                if (Book != null && Book.HasFlaw(ForgeFlawEnum.SelfHurt) && Caster.data != null && u.data != null)
                {
                    var self = (int)Math.Round(Math.Max(0, hp - u.data.hp) * ForgeFormula.FlawValue(ForgeFlawEnum.SelfHurt) / 100.0);
                    if (self > 0) { Caster.data.hp = Math.Max(1, Caster.data.hp - self); SelfHurt += self; }
                }
                // the player hit by an NPC's forged art may note its structure (a draft)
                if (Book != null && onPlayer) SkillForgeEvent.Instance?.SeeTechnique(Book, Caster);
            }

            public void Status(object target, ForgeStage stage, long hitDamage)
            {
                // after its hit (which may wait for a later frame: the share it kept is known then)
                if (!(target is UnitCtrlBase u)) return;
                if (Immediate) ForgeStatuses.Apply(Caster, u, stage, Math.Max(1L, (long)Math.Round(hitDamage * _lastShare)), Book);
                else HitOrLater(() => ForgeStatuses.Apply(Caster, u, stage, Math.Max(1L, (long)Math.Round(hitDamage * _lastShare)), Book), false);
            }

            /// <summary>Share of the last hit the cap kept (1: not cut).</summary>
            private double _lastShare = 1.0;

            public float HpRatio(object target)
            {
                var d = (target as UnitCtrlBase)?.data;
                return d == null ? 1f : d.hp / (float)Math.Max(1, d.maxHP.value);
            }

            public bool HasStatus(object target) => ForgeStatuses.Has(target as UnitCtrlBase);
            public int Zone(ForgeStage stage, Vector2 centre, float radius, float sec) => ForgeZones.Add(Caster, stage, centre, radius, sec);
            public bool ZoneOn(int id) => ForgeZones.On(id);
            public void Clone(ForgeStage stage, Vector2 pos, float lifeSec, bool stay) => ForgeZones.AddClone(Caster, stage, pos, lifeSec, stay);
            public int MarksOn(object target) => ForgeStatuses.MarksOf(Caster, target as UnitCtrlBase);
            public int AddMark(object target) => ForgeStatuses.AddMark(Caster, target as UnitCtrlBase);
            public int TakeMarks(object target) => ForgeStatuses.TakeMarks(Caster, target as UnitCtrlBase);

            public void Pull(object target, Vector2 to, float distance)
            {
                if (!(target is UnitCtrlBase u) || !CanBeMoved(u) || ForgeStatuses.Resists(u, ForgeStatusEnum.Knockback)) return;
                var at = (Vector2)u.transform.position;
                var d = to - at;
                if (d.magnitude < 0.3f) return;
                u.MoveUnit(at + d.normalized * Math.Min(distance * PushFactor(u), d.magnitude));
                Pulled++;
            }

            public int Support(ForgeFieldEnum field, int index, Vector2 centre, float radius, float sec)
            {
                var n = 0;
                // each tick renews the buff of the field (the ticks overlap a little)
                var key = $"field:{Book?.SoleId}:{index}";
                if (Caster?.data == null) return 0;
                foreach (var u in Units())
                {
                    if (u == null || u.isDie || u.data == null || u.transform == null) continue;
                    // the caster, the units of its side
                    if (u.Pointer != Caster.Pointer && Caster.IsEnemy(u)) continue;
                    if (((Vector2)u.transform.position - centre).magnitude > radius + ForgeSim.BODY_RADIUS) continue;
                    var d = u.data;
                    var c = ForgeFormula.Cfg;
                    if (field == ForgeFieldEnum.Heal) d.hp = Math.Min(d.maxHP.value, d.hp + Math.Max(1, (int)(d.maxHP.value * (long)c.FieldHealPercent / 100)));
                    else if (field == ForgeFieldEnum.Might) AddFor(d.attack, c.FieldBuffPercent, Time.time + sec, key);
                    else if (field == ForgeFieldEnum.Guard) AddFor(d.defense, c.FieldBuffPercent, Time.time + sec, key);
                    n++;
                }
                FieldHelps += n;
                return n;
            }
        }

        /// <summary>The most the hit being made now may take (0: no cap), its target; read by ForgeHitEvent at the end of the pipeline.</summary>
        private static long _hitMax;
        private static IntPtr _hitTarget;
        private static ForgedBook _hitBook;
        /// <summary>Hits cut by the cap, the last cut: before -> after (tests).</summary>
        public static int CappedHits { get; private set; }
        public static long LastCapFrom { get; private set; }
        public static long LastCapTo { get; private set; }

        /// <summary>A hit of the game whose damage, after every mod, is at most <paramref name="max"/> (0: no cap).</summary>
        public static void HitCapped(MartialTool.HitData hit, UnitCtrlBase target, long max, ForgedBook book = null)
            => HitCapped(hit, target, max, book, HitSource.Cast, book);

        /// <summary>What a forged hit comes from: a cast, a tick of a status, a reaction of two statuses.</summary>
        public enum HitSource { None, Cast, Tick, Reaction }

        /// <summary>The forged hit being made now (None: a hit of the game): its source and the book behind it (a tick, a
        /// reaction: the book of the stage that put the status). Read by the heart arts (ForgePassives.OnHit).</summary>
        public static HitSource CurrentSource { get; private set; }
        public static ForgedBook CurrentBook { get; private set; }

        /// <summary>
        /// A hit of the game whose damage, after every mod, is at most <paramref name="max"/> (0: no cap); its source and book
        /// told to the handlers of the hit (<see cref="CurrentSource"/>, <see cref="CurrentBook"/>).
        /// </summary>
        public static void HitCapped(MartialTool.HitData hit, UnitCtrlBase target, long max, ForgedBook capBook, HitSource source, ForgedBook from)
        {
            var book = capBook;
            var (oldSource, oldFrom) = (CurrentSource, CurrentBook);
            CurrentSource = source;
            CurrentBook = from;
            // a hit made inside another (another mod's handler): the outer one's cap comes back after it
            var (oldMax, oldTarget, oldBook) = (_hitMax, _hitTarget, _hitBook);
            _hitMax = max;
            _hitTarget = target.Pointer;
            _hitBook = book;
            var t = ProfileHelper.Now();
            try { MartialTool.HitDanagePow(hit, target); }
            finally { ProfileHelper.Add("game hit", t, true); _hitMax = oldMax; _hitTarget = oldTarget; _hitBook = oldBook; CurrentSource = oldSource; CurrentBook = oldFrom; }
        }

        /// <summary>The last handler of the damage of a hit (ForgeHitEvent): the hit of a forged art is cut to its cap.</summary>
        public static void CapNow(UnitHitDynIntHandler e)
        {
            if (_hitMax <= 0 || e?.dynV == null || e.hitUnit == null || e.hitUnit.Pointer != _hitTarget) return;
            long v = e.dynV.baseValue;
            if (v <= _hitMax) return;
            CappedHits++;
            LastCapFrom = v;
            LastCapTo = _hitMax;
            e.dynV.baseValue = (int)_hitMax;
            DocStats.Capped(_hitBook, v, _hitMax);
        }

        /// <summary>Casts refused because their price (MP, HP, desperation) could not be paid (tests).</summary>
        public static int Unpaid { get; private set; }

        /// <summary>
        /// The price of the power options paid by the caster: false (nothing paid) when it cannot - not enough MP, the
        /// sacrifice would kill it, or above half HP for a desperate art.
        /// </summary>
        public static bool PayPrice(UnitCtrlBase caster, ForgeBoosts b) => PayPrice(caster, b, null);

        /// <summary>
        /// The price of a cast of <paramref name="book"/>: its power options, the MP of its statuses, its flaws (Bound:
        /// only above half HP; Backlash: HP lost, never below 1).
        /// </summary>
        public static bool PayPrice(UnitCtrlBase caster, ForgeBoosts b, ForgedBook book) => PayPrice(caster, b, book, out _);

        /// <summary>The price of a cast (as above); <paramref name="why"/>: why it was not paid (a localText key, its numbers).</summary>
        public static bool PayPrice(UnitCtrlBase caster, ForgeBoosts b, ForgedBook book, out Refusal why) => PayPrice(caster, b, book, out why, true);

        /// <summary>The price of a cast checked (<paramref name="pay"/> false: nothing taken - the battle panel).</summary>
        public static bool PayPrice(UnitCtrlBase caster, ForgeBoosts b, ForgedBook book, out Refusal why, bool pay)
        {
            why = null;
            if (caster?.data == null) return true;
            b = b ?? new ForgeBoosts();
            var d = caster.data;
            var maxHp = d.maxHP.value;
            if (b.Desperate && d.hp * 2 > maxHp) { why = new Refusal("doc_skillforge_nocast_desperate"); return false; }
            if (book != null && book.HasFlaw(ForgeFlawEnum.Bound) && d.hp * 2 < maxHp) { why = new Refusal("doc_skillforge_nocast_bound"); return false; }
            // flaw: not in the first seconds of the battle
            var slow = ForgeFormula.FlawCfg(ForgeFlawEnum.SlowStart)?.Sec ?? 0f;
            if (book != null && book.HasFlaw(ForgeFlawEnum.SlowStart) && Time.time - BattleStartTime < slow)
            { why = new Refusal("doc_skillforge_nocast_slowstart", Math.Ceiling(slow - (Time.time - BattleStartTime))); return false; }
            var mpPercent = ForgeFormula.TotalMpPercent(b, book?.Stages, book?.ExtraMpPercent ?? 0, book?.Flaws);
            var mp = (int)Math.Ceiling(d.maxMP.value * mpPercent / 100.0);
            var hp = (int)Math.Ceiling(maxHp * b.HpPercent / 100.0);
            // more than all the MP (a book forged before a price went up): never castable
            if (mpPercent > 100) { why = new Refusal("doc_skillforge_nocast_overmp", mpPercent); return false; }
            if (mp > 0 && d.mp < mp) { why = new Refusal("doc_skillforge_nocast_mp", mp, d.mp); return false; }
            if (hp > 0 && d.hp - hp < 1) { why = new Refusal("doc_skillforge_nocast_hp", hp, d.hp); return false; }
            if (!pay) return true;
            if (mp > 0) d.mp -= mp;
            if (hp > 0) d.hp -= hp;
            if (book != null && book.HasFlaw(ForgeFlawEnum.Backlash))
            {
                var back = (int)Math.Ceiling(maxHp * ForgeFormula.FlawValue(ForgeFlawEnum.Backlash) / 100.0);
                d.hp = Math.Max(1, d.hp - back);
                Backlash += back;
            }
            return true;
        }

        /// <summary>Why a cast was refused: a localText key (its {0} the name of the art) and its numbers ({1}...).</summary>
        public class Refusal
        {
            public string Key;
            public object[] Args;
            public Refusal(string key, params object[] args) { Key = key; Args = args; }
        }

        /// <summary>Casts refused by a seal; refusals told to the player, the last one (tests).</summary>
        public static int SealRefused { get; private set; }
        public static int Told { get; private set; }
        public static string LastTold { get; private set; }
        private static readonly Dictionary<string, float> _toldAt = new Dictionary<string, float>();
        /// <summary>A refusal of the same art for the same reason is told again after this (s).</summary>
        public const float TELL_EVERY = 3f;

        /// <summary>A cast of the player refused: told by a tip (once in TELL_EVERY for an art and a reason).</summary>
        private static void Tell(UnitCtrlBase caster, ForgedBook book, Refusal why)
        {
            if (why == null || caster == null || book == null || !caster.IsPlayer()) return;
            var key = $"{book.SoleId}:{why.Key}";
            if (_toldAt.TryGetValue(key, out var at) && Time.time < at) return;
            _toldAt[key] = Time.time + TELL_EVERY;
            try
            {
                var name = string.IsNullOrEmpty(book.Name) ? ((MartialType)book.MartialType).GetMartialTypeName() : book.Name;
                var text = LocalTextHelper.LSF(why.Key, new object[] { name }.Concat(why.Args ?? new object[0]).ToArray());
                LastTold = text;
                Told++;
                UITipItem.AddTip(text);
            }
            catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: tell {why.Key}: {ex.Message}"); }
        }

        /// <summary>Flaws met since the game started (tests): HP lost by backlash / self hurt, failed casts, drained, rooted.</summary>
        public static long Backlash { get; private set; }
        public static long SelfHurt { get; private set; }
        public static int Fizzled { get; private set; }
        public static int Drained { get; private set; }
        public static int Rooted { get; private set; }
        /// <summary>When the battle started (flaw SlowStart).</summary>
        public static float BattleStartTime { get; set; }
        public static int Slowed { get; private set; }

        /// <summary>Tests: the next casts fail (Unstable) when true / never when false; null: by chance.</summary>
        public static bool? FizzleOverride { get; set; }

        /// <summary>A forged attack of <paramref name="caster"/> from <paramref name="posi"/> along <paramref name="dire"/>.</summary>
        /// <summary>Weapon type / element of the hits of a stage (by the elements of its effect), cached by effect.</summary>
        private static readonly Dictionary<string, KeyValuePair<int, int>> _hitTypes = new Dictionary<string, KeyValuePair<int, int>>();

        /// <summary>The element of a hit of no kind without a martial art of the game behind it (fire: HitHelper.DEFAULT_MAGIC).</summary>
        public const int NO_KIND_MAGIC = HitHelper.DEFAULT_MAGIC;

        public static KeyValuePair<int, int> HitTypes(ForgeStage stage)
        {
            var path = stage?.EffectPath ?? "";
            if (!_hitTypes.TryGetValue(path, out var t))
                _hitTypes[path] = t = ForgeFormula.HitTypes(EffectCatalogHelper.Find(path)?.Element);
            return t;
        }

        /// <summary>
        /// The hit of a forged art: its weapon type / element (the game and the mods count it as such: Taoist adds the
        /// basis of that kind, a light / dark one has none) and the martial art of the game it replaces (the mods count
        /// it as a hit of that martial art: Taoist adds its mastery).
        /// </summary>
        public static MartialTool.HitData HitDataOf(UnitCtrlBase by, ForgeStage stage, long damage, SkillAttack skill = null)
        {
            var t = HitTypes(stage);
            // ModLib HitHelper: no weapon and no element (the game cannot take a hit of no kind: MartialTool.HitDanagePow
            // throws IndexOutOfRange) -> the kind of the martial art of the game it replaces, else fire; skillBase set
            var hd = HitHelper.NewHit(by, t.Key, t.Value, damage, skill);
            // the player's hits only: an NPC may cast forged arts of its own meanwhile
            if (by != null && by.IsPlayer())
            {
                LastHitWeapon = hd.weaponType;
                LastHitMagic = hd.magicType;
                if (skill != null) SkillHits++;
            }
            return hd;
        }

        /// <summary>The last hit of the player (tests): its weapon type, element, and whether it counts as a martial art of the game.</summary>
        public static int LastHitWeapon { get; private set; }
        public static int LastHitMagic { get; private set; }
        /// <summary>Hits of the player counted as a martial art of the game (skillBase set): the shot of the game replaced.</summary>
        public static int SkillHits { get; private set; }

        public static ForgeSim Cast(UnitCtrlBase caster, ForgedBook book, Vector2 posi, Vector2 dire, SkillAttack skill = null)
        {
            if (caster == null || book == null || book.Stages.Count == 0) return null;
            if (IsCooling(caster, book)) { Refused++; return null; }
            // sealed (status Seal on its slot; a heart art also while frozen / stunned)
            if (ForgeStatuses.Blocks(caster, book.MartialType)) { SealRefused++; Tell(caster, book, new Refusal("doc_skillforge_nocast_sealed")); return null; }
            if (!PayPrice(caster, book.Boosts, book, out var why)) { Unpaid++; Tell(caster, book, why); return null; }
            // a heart art: its trigger has its own cooldown (ForgePassives)
            var length = ForgeFormula.BookCooldown(book);
            _readyAt[$"{caster.Pointer}:{book.SoleId}"] = Time.time + (book.MartialType == ForgeFormula.ABILITY ? 0.3f : length);
            // flaw: the cast may fail (its price paid)
            if (book.HasFlaw(ForgeFlawEnum.Unstable) && (FizzleOverride ?? _rnd.Next(100) < ForgeFormula.FlawValue(ForgeFlawEnum.Unstable)))
            {
                Fizzled++;
                return null;
            }
            var world = new World { Caster = caster, Book = book, Skill = skill };
            var origin = world.CasterPos;
            if (AimOverride.HasValue && caster.IsPlayer()) dire = AimOverride.Value - origin;
            else if (!caster.IsPlayer())
            {
                // an NPC: the shot of its base martial art may not be aimed at anybody (around itself, at a fixed angle): the
                // forged one goes to the nearest enemy in reach
                var foe = NearestEnemy(world, origin);
                if (foe.HasValue) { dire = foe.Value - origin; NpcAimed++; }
            }
            if (dire.sqrMagnitude < 0.0001f) dire = Vector2.right;
            dire.Normalize();
            // the target point where the caster aims (the enemy nearest the aim), before the aim is turned
            var target = AimTarget(world, origin, dire);
            // blinded (status Blind), a wild aim (flaw): the aim turned at most their Value (degrees) either way - the target
            // point too (a strike, a rain, a field land beside the enemy, not on it)
            var turn = 0f;
            if (ForgeStatuses.Has(caster, ForgeStatusEnum.Blind))
            {
                turn += (float)(_rnd.NextDouble() * 2 - 1) * (ForgeFormula.StatusCfg(ForgeStatusEnum.Blind)?.Value ?? 0f);
                BlindCasts++;
            }
            if (book.HasFlaw(ForgeFlawEnum.Wild)) turn += (float)(_rnd.NextDouble() * 2 - 1) * ForgeFormula.FlawValue(ForgeFlawEnum.Wild);
            if (Math.Abs(turn) > 0.01f)
            {
                dire = VectorHelper.Rotate(dire, turn);
                target = origin + (Vector2)VectorHelper.Rotate(target - origin, turn);
                LastTurn = turn;
            }
            // flaws: rooted while casting, drained after it
            var castSec = (float)book.Stages.Sum(s => Math.Max(0, s.DelayMs) / 1000.0 + ForgeSim.StageLength(s)) + (book.Boosts?.ExtraDelayMs ?? 0) / 1000f;
            try
            {
                if (book.HasFlaw(ForgeFlawEnum.Rooted)) { caster.AddState(UnitStateType.NotMove, Math.Max(0.3f, castSec)); Rooted++; }
                if (book.HasFlaw(ForgeFlawEnum.Sluggish))
                {
                    var cfg = ForgeFormula.FlawCfg(ForgeFlawEnum.Sluggish);
                    AddFor(caster.data.moveSpeed, -(int)cfg.Value, Time.time + castSec + Math.Max(1f, cfg.Sec));
                    Slowed++;
                }
                if (book.HasFlaw(ForgeFlawEnum.Drained))
                {
                    var cfg = ForgeFormula.FlawCfg(ForgeFlawEnum.Drained);
                    AddFor(caster.data.defense, -(int)cfg.Value, Time.time + castSec + Math.Max(1f, cfg.Sec));
                    Drained++;
                }
            }
            catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: flaws of {book.SoleId}: {ex.Message}"); }
            var budget = ForgeFormula.Budget(book.Grade, book.MartialType, book.Level, book.Fused, book.Boosts);
            var sim = new ForgeSim(world, ForgeFormula.PlayedStages(book.Stages, book.Flaws), origin, dire, target, budget, 0, book.Boosts?.ExtraDelayMs ?? 0);
            Active.Add(sim);
            CastCount++;
            LastSoleId = book.SoleId;
            LastCaster = caster.IsPlayer() ? "player" : "npc";
            if (caster.IsPlayer()) { PlayerCasts++; if (ForgeFormula.IsAttack(book.MartialType)) LastPlayerSoleId = book.SoleId; }
            else NpcCasts++;
            // heart arts that fire after a martial art (not after another heart art)
            if (ForgeFormula.IsAttack(book.MartialType)) ForgePassives.OnUse(caster, false, true, book.SoleId);
            return sim;
        }

        /// <summary>Targets pulled by a field, units helped by one (tests).</summary>
        public static int Pulled { get; private set; }
        public static int FieldHelps { get; private set; }
        /// <summary>Casts of NPCs aimed at their nearest enemy (tests).</summary>
        public static int NpcAimed { get; private set; }

        private static Vector2? NearestEnemy(World world, Vector2 from) =>
            world.Targets().Where(t => (t.Value - from).magnitude <= AIM_RANGE).OrderBy(t => (t.Value - from).sqrMagnitude).Select(t => (Vector2?)t.Value).FirstOrDefault();

        /// <summary>The enemy nearest the aim (in front, within AIM_RANGE), else a point 6 ahead.</summary>
        private static Vector2 AimTarget(World world, Vector2 origin, Vector2 dir)
        {
            var aim = origin + dir * 6f;
            var best = world.Targets()
                .Where(t => (t.Value - origin).magnitude <= AIM_RANGE && Vector2.Dot(t.Value - origin, dir) > 0)
                .OrderBy(t => (t.Value - aim).sqrMagnitude)
                .Select(t => (Vector2?)t.Value).FirstOrDefault();
            return best ?? aim;
        }

        /// <summary>One forged hit of a stage on a target, at once (tests: measures).</summary>
        public static void Hit(UnitCtrlBase caster, UnitCtrlBase target, ForgeStage stage, long damage, ForgedBook book = null) =>
            new World { Caster = caster, Book = book, Immediate = true }.Hit(target, damage, stage);

        /// <summary>A hit of a reaction (ForgeStatuses) on a unit: under the cap of a tick x 4.</summary>
        public static void HitReaction(UnitCtrlBase caster, UnitCtrlBase target, ForgeStage stage, long damage, ForgedBook book)
        {
            var cap = target.data?.TryCast<UnitDataHuman>() != null ? 4f * ForgeFormula.TickCap(0.5f, caster.GetGradeLvl() - target.GetGradeLvl()) : 0f;
            HitCapped(HitDataOf(caster, stage, damage), target, cap <= 0f ? 0L : Math.Max(1L, (long)(target.data.maxHP.value * cap)), null, HitSource.Reaction, book);
        }

        /// <summary>Monsters called and when their time ends.</summary>
        private class Called { public float Born, End, NextCheck; public UnitCtrlBase Unit, Caster; public bool Stay; }
        private static readonly List<Called> _toEnd = new List<Called>();
        /// <summary>Monsters called that are still in the battle (tests).</summary>
        public static int SummonsAlive => _toEnd.Count(x => x.Unit != null && !x.Unit.isDie);
        public static int SummonsEnded { get; private set; }
        /// <summary>Monsters sent away because their caster called more than SummonMaxAlive (tests).</summary>
        public static int SummonsDismissed { get; private set; }
        /// <summary>Something to do every frame (casts, monsters called).</summary>
        public static bool Busy => Active.Count > 0 || _toEnd.Count > 0 || _pending.Count > 0;

        /// <summary>
        /// The units of the battle; empty while the battle scene has no unit list (battle preparation, scene loading or
        /// closing: ModBattleEvent.BattleUnits throws there).
        /// </summary>
        /// <summary>Reads of the unit list of the game (tests: once a frame at most).</summary>
        public static int UnitReads => BattleHelper.UnitReads;

        /// <summary>A unit made or removed by the mod this frame: the units read again.</summary>
        public static void UnitsChanged() => BattleHelper.UnitsChanged();

        /// <summary>The units of the battle, read once a frame (ModLib BattleHelper.UnitsThisFrame).</summary>
        public static UnitCtrlBase[] Units()
        {
            var t = ProfileHelper.Now();
            try { return BattleHelper.UnitsThisFrame(); }
            finally { ProfileHelper.Add("units read", t); }
        }

        /// <summary>The position of a unit; false when the game destroyed it (a unit taken out of the battle without dying,
        /// as the waves of a sect defense battle: its wrapper stays, reading it throws).</summary>
        public static bool TryPos(UnitCtrlBase u, out Vector2 pos)
        {
            pos = default;
            if (u == null) return false;
            try { pos = u.transform.position; return true; }
            catch { return false; }
        }

        /// <summary>The battle scene has its unit list (the units can be read).</summary>
        public static bool UnitsReady => ModBattleEvent.SceneBattle?.unit?.allUnit != null;

        /// <summary>The monsters called whose time is over leave the battle (they die, no reward).</summary>
        private static void EndSummons()
        {
            if (_toEnd.Count == 0) return;
            foreach (var x in _toEnd.Where(x => x.Unit == null || x.Unit.isDie || Time.time >= x.End).ToArray())
            {
                _toEnd.Remove(x);
                var u = x.Unit;
                if (u == null || u.isDie) continue;
                try { u.Die(false, new MartialTool.HitData(u, null, 0, 0, 0)); SummonsEnded++; }
                catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: summon end: {ex.Message}"); }
            }
        }

        /// <summary>Tests and promotion runs: every cast stopped (its effects gone) and the monsters called sent away; the
        /// battle goes on.</summary>
        /// <summary>Tests: every cooldown of a forged art over.</summary>
        public static void ResetCooldowns() => _readyAt.Clear();

        public static void StopAll()
        {
            foreach (var s in Active) s.Stop();
            Active.Clear();
            foreach (var x in _toEnd) x.End = 0f;
            EndSummons();
        }

        /// <summary>Monsters called back beside their caster (tests).</summary>
        public static int SummonsRecalled { get; private set; }

        /// <summary>
        /// Moving monsters stay with their caster: one farther than SummonLeash with no enemy near it (half of that) comes
        /// back beside the caster (the AI of the game has no order to follow), checked twice a second.
        /// </summary>
        private static void LeashSummons()
        {
            var leash = ForgeFormula.Cfg.SummonLeash;
            if (leash <= 0f) return;
            foreach (var x in _toEnd)
            {
                if (x.Stay || Time.time < x.NextCheck || x.Unit == null || x.Unit.isDie || x.Caster == null || x.Caster.isDie) continue;
                x.NextCheck = Time.time + 0.5f;
                try
                {
                    var at = (Vector2)x.Unit.transform.position;
                    var home = (Vector2)x.Caster.transform.position;
                    if ((at - home).magnitude <= leash) continue;
                    if (Units().Any(u => u != null && !u.isDie && x.Unit.IsEnemy(u) && ((Vector2)u.transform.position - at).magnitude <= leash / 2f)) continue;
                    x.Unit.MoveUnit(home + (at - home).normalized * 2f);
                    SummonsRecalled++;
                }
                catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: summon leash: {ex.Message}"); }
            }
        }

        /// <summary>Every cast moved on (every frame of a battle).</summary>
        public static void Update(float dt)
        {
            PumpHits();
            EndSummons();
            LeashSummons();
            if (Active.Count == 0) return;
            foreach (var s in Active.ToArray())
            {
                try
                {
                    if (!s.Update(dt)) Active.Remove(s);
                }
                catch (Exception ex)
                {
                    DebugHelper.WriteLine(ex);
                    s.Stop();
                    Active.Remove(s);
                }
            }
        }

        // ------------------------------------------------------------------ units of a battle

        /// <summary>What a hit reads of a unit and does not change in a battle.</summary>
        public struct UnitInfo
        {
            public int Grade;
            public bool Boss, Human, Player;
        }

        private static readonly Dictionary<IntPtr, UnitInfo> _info = new Dictionary<IntPtr, UnitInfo>();

        /// <summary>The realm, boss, cultivator and player of a unit, read once a battle (each read is an Il2Cpp call).</summary>
        public static UnitInfo InfoOf(UnitCtrlBase u)
        {
            if (u == null) return default(UnitInfo);
            if (_info.TryGetValue(u.Pointer, out var i)) return i;
            i = new UnitInfo { Grade = u.GetGradeLvl(), Boss = CUnitHelper.IsBoss(u), Human = u.data?.TryCast<UnitDataHuman>() != null, Player = u.IsPlayer() };
            _info[u.Pointer] = i;
            return i;
        }

        // ------------------------------------------------------------------ game hits a frame

        /// <summary>A hit (true) or what follows it (its status: false) waiting for a later frame.</summary>
        private static readonly Queue<KeyValuePair<Action, bool>> _pending = new Queue<KeyValuePair<Action, bool>>();
        private static int _hitFrame = -1, _hitsThisFrame, _hitsAllowed;
        /// <summary>Hits sent to a later frame, most game hits made in one frame, waiting now (tests).</summary>
        public static int Deferred { get; private set; }
        public static int MostHitsInFrame { get; private set; }
        public static int Pending => _pending.Count;

        /// <summary>
        /// A hit of the game may be made this frame (counted): at most MaxHitsPerFrame (0: no limit) - a field / rain hitting
        /// 20 enemies at once is spread over a few frames instead of stopping one (the game takes some ms a hit) -, more when
        /// hits wait: those waiting at the start of the frame / HitCatchUpFrames (none waits more than a few frames).
        /// </summary>
        public static bool TakeHitBudget()
        {
            var f = Time.frameCount;
            if (f != _hitFrame)
            {
                _hitFrame = f;
                _hitsThisFrame = 0;
                var cfg = ForgeFormula.Cfg;
                _hitsAllowed = cfg.MaxHitsPerFrame <= 0 ? int.MaxValue : Math.Max(cfg.MaxHitsPerFrame, (int)Math.Ceiling(_pending.Count(x => x.Value) / (double)Math.Max(1, cfg.HitCatchUpFrames)));
            }
            if (_hitsThisFrame >= _hitsAllowed) return false;
            _hitsThisFrame++;
            if (_hitsThisFrame > MostHitsInFrame) MostHitsInFrame = _hitsThisFrame;
            return true;
        }

        /// <summary>A hit of the game made now whatever the frame has left (a status tick): counted in the frame's hits.</summary>
        public static void CountHit()
        {
            if (TakeHitBudget()) return;
            _hitsThisFrame++;
            if (_hitsThisFrame > MostHitsInFrame) MostHitsInFrame = _hitsThisFrame;
        }

        /// <summary>A hit (or what follows a hit) made now, or later in its turn when hits wait / the frame has its hits.</summary>
        private static void HitOrLater(Action a, bool hit)
        {
            if (_pending.Count == 0 && (!hit || TakeHitBudget())) { a(); return; }
            _pending.Enqueue(new KeyValuePair<Action, bool>(a, hit));
            if (hit) Deferred++;
        }

        /// <summary>The hits waiting, in their order, while the frame has hits left.</summary>
        private static void PumpHits()
        {
            while (_pending.Count > 0)
            {
                var next = _pending.Peek();
                if (next.Value && !TakeHitBudget()) return;
                _pending.Dequeue();
                try { next.Key(); } catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: hit later: {ex.Message}"); }
            }
        }

        /// <summary>Battle over: every cast stopped.</summary>
        public static void Clear()
        {
            _pending.Clear();
            _info.Clear();
            BattleHelper.UnitsChanged();
            _toEnd.Clear();
            foreach (var s in Active) s.Stop();
            Active.Clear();
            _readyAt.Clear();
            // a handler left on a value kept after the battle gives 0 from then on
            foreach (var t in _timed.Values) t.Parts.Clear();
            _timed.Clear();
        }
    }
}
