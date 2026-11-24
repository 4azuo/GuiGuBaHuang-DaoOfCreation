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
        public static int LastStanceAttack { get; private set; }
        public static string LastPlayerSoleId { get; private set; }

        /// <summary>When a unit may cast a forged attack again ("unit pointer:soleID" -> time).</summary>
        private static readonly Dictionary<string, float> _readyAt = new Dictionary<string, float>();

        /// <summary>The forged attack of the unit is still cooling down.</summary>
        public static bool IsCooling(UnitCtrlBase caster, ForgedBook book) =>
            caster != null && book != null && _readyAt.TryGetValue($"{caster.Pointer}:{book.SoleId}", out var t) && Time.time < t;

        /// <summary>Tests: the aim of the next casts (the mouse of the player is not moved by a test); null: the game's.</summary>
        public static Vector2? AimOverride { get; set; }

        /// <summary>How far a target is looked for along the aim.</summary>
        public const float AIM_RANGE = 14f;

        private class BattleFx : IForgeFx
        {
            public GameObject Go;
            public void SetPos(Vector2 pos) { if (Go != null) Go.transform.position = new Vector3(pos.x, pos.y, Go.transform.position.z); }
            public void Destroy() { if (Go != null) BattleEffectHelper.DestroyEffect(Go); Go = null; }
        }

        private class World : IForgeWorld
        {
            public UnitCtrlBase Caster;
            public Vector2 CasterPos => Caster?.transform != null ? (Vector2)Caster.transform.position : Vector2.zero;

            public IForgeFx Spawn(string path, Vector2 pos, float scale, float angleDeg, float lifeSec)
            {
                var scene = ModBattleEvent.SceneBattle;
                if (scene == null || string.IsNullOrEmpty(path)) return null;
                GameObject go = null;
                try { go = scene.effect.CreateSync(path, new Vector3(pos.x, pos.y, 0f), lifeSec, true, true); }
                catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: effect {path}: {ex.Message}"); }
                if (go == null) return null;
                BattleEffectHelper.Disarm(go);
                BattleEffectHelper.RemoveCameraControls(go);
                if (Math.Abs(scale - 1f) > 0.01f) go.transform.localScale = go.transform.localScale * scale;
                if (Math.Abs(angleDeg) > 0.01f) go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
                return new BattleFx { Go = go };
            }

            public IEnumerable<KeyValuePair<object, Vector2>> Targets()
            {
                if (Caster == null) yield break;
                foreach (var u in ModBattleEvent.BattleUnits.ToArray())
                    if (u != null && !u.isDie && u.transform != null && Caster.IsEnemy(u))
                        yield return new KeyValuePair<object, Vector2>(u, u.transform.position);
            }

            /// <summary>A monster of the game fighting for the caster for a while (MartialTool.CreateGhostUnit: the game ends it).</summary>
            public void Summon(int monsterId, Vector2 pos, float lifeSec)
            {
                if (Caster == null || monsterId <= 0) return;
                try
                {
                    // the ghost color of the game (BattleEffect 6031: 00A8FF); the game removes it after its duration (ms)
                    var unit = MartialTool.CreateGhostUnit(Caster, monsterId, (int)(lifeSec * 1000), "00A8FF");
                    if (unit == null) { DebugHelper.WriteLine($"Dao Insight: summon {monsterId}: no unit"); return; }
                    // a monster of the game is weak for the realm of the caster: HP / attack raised to a share of the caster's
                    var d = unit.data;
                    var end = Time.time + lifeSec + 5f;
                    if (d != null && Caster.data != null)
                    {
                        var hpPct = (int)Math.Max(0, (Caster.data.maxHP.value * ForgeFormula.Cfg.SummonHpShare - d.maxHP.value) * 100.0 / Math.Max(1, d.maxHP.value));
                        var atkPct = (int)Math.Max(0, (Caster.data.attack.value * ForgeFormula.Cfg.SummonAttackShare - d.attack.value) * 100.0 / Math.Max(1, d.attack.value));
                        if (hpPct > 0) { AddFor(d.maxHP, hpPct, end); d.hp = d.maxHP.value; }
                        if (atkPct > 0) AddFor(d.attack, atkPct, end);
                    }
                    SummonCount++;
                    LastSummon = unit;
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

            /// <summary>
            /// +percent of a battle value until end (a DynInt add handler): the value shown is the base x its scale
            /// (attack of a battle unit: x100), so the handler adds percent of the base. Returns the value added (shown).
            /// </summary>
            public static int AddFor(DynInt v, int percent, float end)
            {
                var scale = Math.Max(1, v.scaleGetValue);
                var add = (int)Math.Round(v.value / (double)scale * percent / 100.0);
                if (add <= 0) return 0;
                v.AddValue((DynInt.DynObjectAddHandler)(() => Time.time < end ? add : 0), "DOC_Forge");
                return add * scale;
            }

            public void Hit(object target, long damage)
            {
                var u = target as UnitCtrlBase;
                if (u == null || u.isDie || Caster == null) return;
                MartialTool.HitDanagePow(new MartialTool.HitData(Caster, null, 0, 1, (int)Math.Min(int.MaxValue, damage)), u);
                HitCount++;
                DamageDone += damage;
            }
        }

        /// <summary>Casts refused because their price (MP, HP, desperation) could not be paid (tests).</summary>
        public static int Unpaid { get; private set; }

        /// <summary>
        /// The price of the power options paid by the caster: false (nothing paid) when it cannot - not enough MP, the
        /// sacrifice would kill it, or above half HP for a desperate art.
        /// </summary>
        public static bool PayPrice(UnitCtrlBase caster, ForgeBoosts b)
        {
            if (b == null || caster?.data == null) return true;
            var d = caster.data;
            var maxHp = d.maxHP.value;
            if (b.Desperate && d.hp * 2 > maxHp) return false;
            var mp = (int)Math.Ceiling(d.maxMP.value * b.MpPercent / 100.0);
            var hp = (int)Math.Ceiling(maxHp * b.HpPercent / 100.0);
            if (mp > 0 && d.mp < mp) return false;
            if (hp > 0 && d.hp - hp < 1) return false;
            if (mp > 0) d.mp -= mp;
            if (hp > 0) d.hp -= hp;
            return true;
        }

        /// <summary>A forged attack of <paramref name="caster"/> from <paramref name="posi"/> along <paramref name="dire"/>.</summary>
        public static ForgeSim Cast(UnitCtrlBase caster, ForgedBook book, Vector2 posi, Vector2 dire)
        {
            if (caster == null || book == null || book.Stages.Count == 0) return null;
            if (IsCooling(caster, book)) { Refused++; return null; }
            if (!PayPrice(caster, book.Boosts)) { Unpaid++; return null; }
            // a heart art: its trigger has its own cooldown (ForgePassives)
            _readyAt[$"{caster.Pointer}:{book.SoleId}"] = Time.time + (book.MartialType == ForgeFormula.ABILITY ? 0.3f : ForgeFormula.Cooldown(book.MartialType, book.Stages, book.Boosts));
            var world = new World { Caster = caster };
            var origin = world.CasterPos;
            if (AimOverride.HasValue && caster.IsPlayer()) dire = AimOverride.Value - origin;
            if (dire.sqrMagnitude < 0.0001f) dire = Vector2.right;
            dire.Normalize();
            var target = AimTarget(world, origin, dire);
            var budget = ForgeFormula.Budget(caster.data.attack.value, book.MartialType, book.Level, book.Fused, book.Boosts);
            var sim = new ForgeSim(world, book.Stages, origin, dire, target, budget, 0, book.Boosts?.ExtraDelayMs ?? 0);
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

        /// <summary>Every cast moved on (every frame of a battle).</summary>
        public static void Update(float dt)
        {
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
            foreach (var s in Active) s.Stop();
            Active.Clear();
            _readyAt.Clear();
        }
    }
}
