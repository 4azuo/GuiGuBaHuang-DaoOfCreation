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
        /// first time): taken out of Dao Insight for the session (BattleEffectHelper.UnitEffects: EffectCatalogHelper.IsBanned) and reported once (BugSplat with the log: to be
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
            var go = BattleEffectHelper.CreateEffectSafe(path, pos, lifeSec, out var parts, out var first, x =>
            {
                if (!SpawnedComponents.ContainsKey(path)) SpawnedComponents[path] = BattleEffectHelper.GetComponentSummary(x);
            });
            UnitPartsRemoved += parts;
            if (first) ReportUnitEffect(path);
            return go;
        }

        /// <summary>+percent (or -) of a battle value until end (ModLib CUnitHelper.AddPercentUntil). Returns the value added (shown).</summary>
        public static int AddFor(DynInt v, int percent, float end) => CUnitHelper.AddPercentUntil(v, percent, end, "DOC_Forge");

        private class World : IForgeWorld
        {
            public UnitCtrlBase Caster;
            public ForgedBook Book;
            /// <summary>The martial art of the game whose shot the cast replaces (null: a heart art): its hits count as its own.</summary>
            public SkillAttack Skill;
            public Vector2 CasterPos => Caster?.transform != null ? (Vector2)Caster.transform.position : Vector2.zero;
            /// <summary>The position of a unit is its feet: its body above.</summary>
            public float BodyBase => 0f;
            /// <summary>HP already taken from each target by this cast (pointer of the unit): the cap is for the whole cast.</summary>
            private readonly Dictionary<IntPtr, long> _taken = new Dictionary<IntPtr, long>();
            public object IdOf(object target) => target is UnitCtrlBase u ? (object)u.Pointer : target;

            public IForgeFx Spawn(string path, Vector2 pos, float scale, float angleDeg, float lifeSec)
            {
                var go = SpawnEffect(path, pos, lifeSec);
                if (go == null) return null;
                if (Math.Abs(scale - 1f) > 0.01f) go.transform.localScale = go.transform.localScale * scale;
                if (Math.Abs(angleDeg) > 0.01f) go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
                return new BattleFx { Go = go };
            }

            public IEnumerable<KeyValuePair<object, Vector2>> Targets()
            {
                if (Caster == null) yield break;
                foreach (var u in Units())
                    if (u != null && !u.isDie && u.transform != null && Caster.IsEnemy(u))
                        yield return new KeyValuePair<object, Vector2>(u, u.transform.position);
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
                    var unit = ModBattleEvent.SceneBattle?.unit?.CreateUnitMonst(monsterId, pos, side, level);
                    if (unit == null) { DebugHelper.WriteLine($"Dao Insight: summon {monsterId}: no unit"); return; }
                    _toEnd.Add(new Called { End = Time.time + lifeSec, Unit = unit, Caster = Caster, Stay = stay });
                    // a monster of the game is weak for the realm of the caster: HP / attack raised to a share of the caster's
                    var d = unit.data;
                    var end = Time.time + lifeSec + 5f;
                    if (d != null && Caster.data != null)
                    {
                        var hpPct = (int)Math.Max(0, (Caster.data.maxHP.value * ForgeFormula.Cfg.SummonHpShare - d.maxHP.value) * 100.0 / Math.Max(1, d.maxHP.value));
                        var atkPct = (int)Math.Max(0, (Caster.data.attack.value * ForgeFormula.Cfg.SummonAttackShare - d.attack.value) * 100.0 / Math.Max(1, d.attack.value));
                        if (hpPct > 0) { AddFor(d.maxHP, hpPct, end); d.hp = d.maxHP.value; }
                        if (atkPct > 0) AddFor(d.attack, atkPct, end);
                        var defPct = (int)Math.Max(0, (Caster.data.defense.value * ForgeFormula.Cfg.SummonDefenseShare - d.defense.value) * 100.0 / Math.Max(1, d.defense.value));
                        if (defPct > 0) AddFor(d.defense, defPct, end);
                    }
                    // staying: it cannot move (speed 0)
                    if (stay && d?.moveSpeed != null) d.moveSpeed.baseValue = 0;
                    SummonCount++;
                    LastSummon = unit;
                    LastSummonPos = pos;
                    LastSummonStay = stay;
                    DebugHelper.WriteLine($"Dao Insight: summon {monsterId} for {lifeSec:0.#} s: hp {unit.data?.hp}/{unit.data?.maxHP?.value}, dead {unit.isDie}, type {unit.data?.unitType}");
                }
                catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: summon {monsterId}: {ex.Message}"); }
            }

            /// <summary>A stance on the caster: HP healed now, attack / defense up while it lasts (DynInt add handlers).</summary>
            public void Stance(int healPercent, int attackPercent, int defensePercent, float lifeSec)
            {
                var d = Caster?.data;
                if (d == null) return;
                var end = Time.time + lifeSec;
                if (healPercent > 0) d.hp = Math.Min(d.maxHP.value, d.hp + (int)(d.maxHP.value * healPercent / 100L));
                if (attackPercent > 0) LastStanceAttack = AddFor(d.attack, attackPercent, end);
                if (defensePercent > 0) AddFor(d.defense, defensePercent, end);
                StanceCount++;
            }

            public void Hit(object target, long damage, ForgeStage stage)
            {
                var u = target as UnitCtrlBase;
                if (u == null || u.isDie || Caster == null) return;
                var hp = u.data?.hp ?? 0;
                var cap = Book == null || !(u.data is UnitDataBase ud) || ud.TryCast<UnitDataHuman>() == null ? 0f
                    : ForgeFormula.HitCap(Book.MartialType, Book.Level, Book.Fused, Book.Boosts, Caster.GetGradeLvl() - u.GetGradeLvl());
                _taken.TryGetValue(u.Pointer, out var taken);
                var max = cap <= 0f ? 0L : Math.Max(1L, (long)(u.data.maxHP.value * cap) - taken);
                HitCapped(HitDataOf(Caster, stage, damage, Skill), u, max, Book);
                if (u.data != null && hp > u.data.hp) _taken[u.Pointer] = taken + hp - u.data.hp;
                if (u.data != null)
                    DocStats.Hit(Book, Caster.IsPlayer(), u.IsPlayer(), CUnitHelper.IsBoss(u) ? "boss" : u.data.TryCast<UnitDataHuman>() != null ? "cultivator" : "monster",
                        u.GetGradeLvl() - Caster.GetGradeLvl(), hp - u.data.hp, u.data.maxHP.value);
                // what the target lost (the estimate on a target): the player's hits that did not kill (an overkill tells nothing)
                if (Caster.IsPlayer() && damage > 0 && !u.isDie && u.data != null && u.data.hp > 0)
                {
                    var lost = hp - u.data.hp;
                    // of power x attack (what the game would deal without defense)
                    var bare = damage * (double)Caster.data.attack.value / 10000.0;
                    if (lost > 0 && bare >= 1) SkillForgeEvent.Instance?.NoteLanded(u.GetGradeLvl() - Caster.GetGradeLvl(), lost / bare);
                }
                HitCount++;
                DamageDone += damage;
                // flaw: the caster is hurt by a share of the damage it deals (never below 1 HP)
                if (Book != null && Book.HasFlaw(ForgeFlawEnum.SelfHurt) && Caster.data != null)
                {
                    var self = (int)Math.Round(damage * ForgeFormula.FlawValue(ForgeFlawEnum.SelfHurt) / 100.0);
                    if (self > 0) { Caster.data.hp = Math.Max(1, Caster.data.hp - self); SelfHurt += self; }
                }
                // the player hit by an NPC's forged art may note its structure (a draft)
                if (Book != null && u.IsPlayer() && !Caster.IsPlayer()) SkillForgeEvent.Instance?.SeeTechnique(Book, Caster);
            }

            public void Status(object target, ForgeStage stage, long hitDamage)
            {
                if (target is UnitCtrlBase u) ForgeStatuses.Apply(Caster, u, stage, hitDamage, Book);
            }

            public float HpRatio(object target)
            {
                var d = (target as UnitCtrlBase)?.data;
                return d == null ? 1f : d.hp / (float)Math.Max(1, d.maxHP.value);
            }

            public bool HasStatus(object target) => ForgeStatuses.Has(target as UnitCtrlBase);
            public int AddMark(object target) => ForgeStatuses.AddMark(Caster, target as UnitCtrlBase);
            public int TakeMarks(object target) => ForgeStatuses.TakeMarks(Caster, target as UnitCtrlBase);

            public void Pull(object target, Vector2 to, float distance)
            {
                if (!(target is UnitCtrlBase u) || u.isDie || CUnitHelper.IsBoss(u) || CUnitHelper.IsControlImmune(u)) return;
                var at = (Vector2)u.transform.position;
                var d = to - at;
                if (d.magnitude < 0.3f) return;
                u.MoveUnit(at + d.normalized * Math.Min(distance, d.magnitude));
                Pulled++;
            }

            public int Support(ForgeFieldEnum field, Vector2 centre, float radius, float sec)
            {
                var n = 0;
                if (Caster?.data == null) return 0;
                foreach (var u in Units())
                {
                    if (u == null || u.isDie || u.data == null || u.transform == null) continue;
                    // the caster, the units of its side
                    if (u.Pointer != Caster.Pointer && (Caster.IsEnemy(u) || u.data.unitType != Caster.data.unitType)) continue;
                    if (((Vector2)u.transform.position - centre).magnitude > radius + ForgeSim.BODY_RADIUS) continue;
                    var d = u.data;
                    var c = ForgeFormula.Cfg;
                    if (field == ForgeFieldEnum.Heal) d.hp = Math.Min(d.maxHP.value, d.hp + Math.Max(1, (int)(d.maxHP.value * (long)c.FieldHealPercent / 100)));
                    else if (field == ForgeFieldEnum.Might) AddFor(d.attack, c.FieldBuffPercent, Time.time + sec);
                    else if (field == ForgeFieldEnum.Guard) AddFor(d.defense, c.FieldBuffPercent, Time.time + sec);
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
        {
            _hitMax = max;
            _hitTarget = target.Pointer;
            _hitBook = book;
            try { MartialTool.HitDanagePow(hit, target); }
            finally { _hitMax = 0; _hitTarget = IntPtr.Zero; _hitBook = null; }
        }

        /// <summary>The last handler of the damage of a hit (ForgeHitEvent): the hit of a forged art is cut to its cap.</summary>
        public static void CapNow(EBattleTypeData.UnitHitDynIntHandler e)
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
        public static bool PayPrice(UnitCtrlBase caster, ForgeBoosts b, ForgedBook book)
        {
            if (caster?.data == null) return true;
            b = b ?? new ForgeBoosts();
            var d = caster.data;
            var maxHp = d.maxHP.value;
            if (b.Desperate && d.hp * 2 > maxHp) return false;
            if (book != null && book.HasFlaw(ForgeFlawEnum.Bound) && d.hp * 2 < maxHp) return false;
            // flaw: not in the first seconds of the battle
            if (book != null && book.HasFlaw(ForgeFlawEnum.SlowStart) && Time.time - BattleStartTime < (ForgeFormula.FlawCfg(ForgeFlawEnum.SlowStart)?.Sec ?? 0f)) return false;
            var mpPercent = b.MpPercent + (book == null ? 0 : ForgeFormula.StageMpPercent(book.Stages) + book.ExtraMpPercent)
                + (book != null && book.HasFlaw(ForgeFlawEnum.ManaBurn) ? (int)ForgeFormula.FlawValue(ForgeFlawEnum.ManaBurn) : 0);
            var mp = (int)Math.Ceiling(d.maxMP.value * mpPercent / 100.0);
            var hp = (int)Math.Ceiling(maxHp * b.HpPercent / 100.0);
            if (mp > 0 && d.mp < mp) return false;
            if (hp > 0 && d.hp - hp < 1) return false;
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
            if (!PayPrice(caster, book.Boosts, book)) { Unpaid++; return null; }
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
            // flaws: a wild aim, rooted while casting, drained after it
            if (book.HasFlaw(ForgeFlawEnum.Wild))
            {
                var w = ForgeFormula.FlawValue(ForgeFlawEnum.Wild);
                dire = VectorHelper.Rotate(dire, (float)(_rnd.NextDouble() * 2 - 1) * w);
            }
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
            var target = AimTarget(world, origin, dire);
            var budget = ForgeFormula.Budget(book.Grade, book.MartialType, book.Level, book.Fused, book.Boosts);
            var sim = new ForgeSim(world, ForgeFormula.PlayedStages(book.Stages, book.Flaws), origin, dire, target, budget, 0, book.Boosts?.ExtraDelayMs ?? 0);
            Active.Add(sim);
            CastCount++;
            LastSoleId = book.SoleId;
            LastCaster = caster.IsPlayer() ? "player" : "npc";
            if (caster.IsPlayer()) { PlayerCasts++; if (ForgeFormula.IsAttack(book.MartialType)) LastPlayerSoleId = book.SoleId; }
            else NpcCasts++;
            // heart arts that fire after a martial art (not after another heart art)
            if (ForgeFormula.IsAttack(book.MartialType)) ForgePassives.OnUse(caster, false);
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
            new World { Caster = caster, Book = book }.Hit(target, damage, stage);

        /// <summary>A hit of a reaction (ForgeStatuses) on a unit: under the cap of a tick x 4.</summary>
        public static void HitReaction(UnitCtrlBase caster, UnitCtrlBase target, ForgeStage stage, long damage, ForgedBook book)
        {
            var cap = target.data?.TryCast<UnitDataHuman>() != null ? 4f * ForgeFormula.TickCap(0.5f, caster.GetGradeLvl() - target.GetGradeLvl()) : 0f;
            HitCapped(HitDataOf(caster, stage, damage), target, cap <= 0f ? 0L : Math.Max(1L, (long)(target.data.maxHP.value * cap)));
        }

        /// <summary>Monsters called and when their time ends.</summary>
        private class Called { public float End, NextCheck; public UnitCtrlBase Unit, Caster; public bool Stay; }
        private static readonly List<Called> _toEnd = new List<Called>();
        /// <summary>Monsters called that are still in the battle (tests).</summary>
        public static int SummonsAlive => _toEnd.Count(x => x.Unit != null && !x.Unit.isDie);
        public static int SummonsEnded { get; private set; }
        /// <summary>Something to do every frame (casts, monsters called).</summary>
        public static bool Busy => Active.Count > 0 || _toEnd.Count > 0;

        /// <summary>
        /// The units of the battle; empty while the battle scene has no unit list (battle preparation, scene loading or
        /// closing: ModBattleEvent.BattleUnits throws there).
        /// </summary>
        public static UnitCtrlBase[] Units()
        {
            var list = ModBattleEvent.SceneBattle?.unit?.allUnit;
            return list == null ? new UnitCtrlBase[0] : list.ToArray();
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

        /// <summary>Battle over: every cast stopped.</summary>
        public static void Clear()
        {
            _toEnd.Clear();
            foreach (var s in Active) s.Stop();
            Active.Clear();
            _readyAt.Clear();
        }
    }
}
