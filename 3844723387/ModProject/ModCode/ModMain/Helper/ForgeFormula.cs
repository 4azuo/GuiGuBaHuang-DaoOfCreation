using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using ModLib.Object;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// Numbers of Dao Insight (no game objects: unit-tested): patterns an effect allows, default stage, Dao Essence
    /// cost, damage of a cast, quality roll from insight/luck/realm, default name.
    /// </summary>
    public static class ForgeFormula
    {
        /// <summary>The settings (mod_configs.json, SkillForge).</summary>
        public static ModStts._SkillForge Cfg => ModMain.ModObj?.ModSettings?.SkillForge ?? _default;
        private static readonly ModStts._SkillForge _default = new ModStts._SkillForge();

        /// <summary>Kinds of martial art (MartialType values): attack, spell, step, passive (ability), ultimate.</summary>
        public const int SKILL_LEFT = 1, SKILL_RIGHT = 2, STEP = 3, ABILITY = 4, ULTIMATE = 5;
        public static readonly int[] TYPES = { SKILL_LEFT, SKILL_RIGHT, STEP, ULTIMATE, ABILITY };

        /// <summary>An attack (its shot is replaced in battle by the stages): attack, spell, ultimate.</summary>
        public static bool IsAttack(int type) => type == SKILL_LEFT || type == SKILL_RIGHT || type == ULTIMATE;

        /// <summary>A kind whose stages are cast (attacks by the player, heart arts by their trigger); a step only shows its effect.</summary>
        public static bool CastsStages(int type) => type != STEP;

        /// <summary>
        /// Patterns of an effect for a kind: the attack patterns of the effect, + summon and stance for a spell, an
        /// ultimate or a heart art (an attack is a plain hit).
        /// </summary>
        public static List<ForgePatternEnum> PatternsFor(EffectCatalogItem e, int type)
        {
            var rs = AllowedPatterns(e);
            if (type == SKILL_RIGHT || type == ULTIMATE || type == ABILITY)
            {
                // effects that stay on the ground: traps, fields
                rs.Add(ForgePatternEnum.Trap);
                rs.Add(ForgePatternEnum.Field);
                var usage = e?.Usage ?? new List<string>();
                var stance = usage.Any(AREA_USAGES.Contains) || e?.Kind == "Unit";
                if (stance) rs.Insert(0, ForgePatternEnum.Stance); else rs.Add(ForgePatternEnum.Stance);
                if (usage.Contains("summon")) rs.Insert(0, ForgePatternEnum.Summon); else rs.Add(ForgePatternEnum.Summon);
                // a double of the caster: only an effect that looks like one appearing (special effect)
                if (SpecialFits(e, "Clone")) rs.Add(ForgePatternEnum.Clone);
            }
            return rs.Distinct().ToList();
        }

        private static readonly string[] LEFT_USAGES = { "projectile", "slash", "thrust", "hit", "beam", "chain" };
        private static readonly string[] RIGHT_USAGES = { "explosion", "aoe", "rain", "field", "beam", "summon", "chain", "debuff", "projectile" };
        private static readonly string[] ULTIMATE_USAGES = { "explosion", "aoe", "field", "rain", "beam", "summon" };
        private static readonly string[] STEP_USAGES = { "teleport", "trail", "charge" };
        private static readonly string[] STEP_TAGS = { "dash", "speed", "afterimage", "wind", "teleport", "blink", "trail" };
        private static readonly string[] ABILITY_USAGES = { "aura", "buff", "shield", "heal", "status-icon", "decoration", "cast" };

        /// <summary>
        /// Kinds of martial art an effect suits (the best first):
        /// attack = a small/medium thing that flies or hits; spell = explosions, areas, rains, beams, summons;
        /// ultimate = a large/medium burst or area; step = dashes, trails, teleports (and effects on units);
        /// passive = auras, buffs, shields, marks on a unit (and effects on units). At least one (spell).
        /// </summary>
        public static List<int> SuitableTypes(EffectCatalogItem e)
        {
            var rs = new List<int>();
            if (e == null) return rs;
            var usage = e.Usage ?? new List<string>();
            var tags = e.Tags ?? new List<string>();
            var big = e.Size == "large" || e.Coverage >= 0.08f;
            var small = e.Size == "small" || e.Size == "medium" || string.IsNullOrEmpty(e.Size);
            if (e.Kind == "Unit")
            {
                rs.Add(ABILITY);
                rs.Add(STEP);
                return rs;
            }
            if (small && usage.Any(LEFT_USAGES.Contains)) rs.Add(SKILL_LEFT);
            if (usage.Any(RIGHT_USAGES.Contains)) rs.Add(SKILL_RIGHT);
            if ((big || e.Size == "medium") && usage.Any(ULTIMATE_USAGES.Contains)) rs.Add(ULTIMATE);
            if (usage.Any(STEP_USAGES.Contains) || tags.Any(t => STEP_TAGS.Any(t.Contains))) rs.Add(STEP);
            if (usage.Any(ABILITY_USAGES.Contains)) rs.Add(ABILITY);
            if (rs.Count == 0) rs.Add(SKILL_RIGHT);
            return rs;
        }

        private static readonly string[] PROJECTILE_USAGES = { "projectile", "beam", "slash", "thrust", "chain", "trail", "charge" };
        private static readonly string[] AREA_USAGES = { "aura", "field", "buff", "shield", "heal", "status-icon", "summon", "debuff" };

        /// <summary>
        /// Patterns the effect allows, the most fitting first: flying effects -> Projectile, lasting/around effects ->
        /// Area, impacts -> Strike / Rain.
        /// </summary>
        public static List<ForgePatternEnum> AllowedPatterns(EffectCatalogItem e)
        {
            var usage = e?.Usage ?? new List<string>();
            var rs = new List<ForgePatternEnum>();
            if (usage.Any(PROJECTILE_USAGES.Contains)) rs.Add(ForgePatternEnum.Projectile);
            if (usage.Any(AREA_USAGES.Contains) || (e?.Loop ?? false)) rs.Add(ForgePatternEnum.Area);
            rs.Add(ForgePatternEnum.Strike);
            if (usage.Contains("rain") || usage.Contains("explosion") || usage.Contains("hit") || usage.Contains("aoe")) rs.Insert(usage.Contains("rain") ? 0 : rs.Count, ForgePatternEnum.Rain);
            if (!rs.Contains(ForgePatternEnum.Projectile)) rs.Add(ForgePatternEnum.Projectile);
            if (!rs.Contains(ForgePatternEnum.Area)) rs.Add(ForgePatternEnum.Area);
            if (!rs.Contains(ForgePatternEnum.Rain)) rs.Add(ForgePatternEnum.Rain);
            return rs.Distinct().ToList();
        }

        /// <summary>The stage of an effect with the default numbers of a pattern.</summary>
        public static ForgeStage DefaultStage(EffectCatalogItem e, ForgePatternEnum pattern)
        {
            var life = e == null || e.Loop || e.DurationMs <= 0 ? 1500 : Math.Min(4000, Math.Max(500, e.DurationMs));
            var s = new ForgeStage { EffectPath = e?.Path, Pattern = pattern, LifeMs = life, Scale = 1f, DelayMs = 0 };
            switch (pattern)
            {
                case ForgePatternEnum.Projectile: s.Count = 3; s.SpreadDeg = 30; s.Speed = 10; s.Range = 10; s.LifeMs = 1000; break;
                case ForgePatternEnum.Strike: s.Radius = 2.5f; s.Hits = 1; s.IntervalMs = 300; break;
                case ForgePatternEnum.Rain: s.Count = 5; s.Radius = 4f; s.IntervalMs = 150; break;
                case ForgePatternEnum.Area: s.Radius = 3f; s.Hits = 3; s.IntervalMs = 400; s.LifeMs = Math.Max(life, 1200); break;
                case ForgePatternEnum.Summon: s.Count = 1; s.LifeMs = 8000; s.Radius = 3f; s.SummonId = (SummonCatalogHelper.All.FirstOrDefault(x => !x.StandsStill) ?? SummonCatalogHelper.All.FirstOrDefault())?.Id ?? 0; break;
                case ForgePatternEnum.Stance: s.LifeMs = 6000; s.HealPercent = 10; s.AttackPercent = 15; s.DefensePercent = 0; break;
                case ForgePatternEnum.Trap: s.Count = 3; s.Radius = 1.5f; s.LifeMs = 10000; break;
                case ForgePatternEnum.Field: s.Radius = 3f; s.LifeMs = 6000; s.IntervalMs = 1000; break;
                case ForgePatternEnum.Clone: s.Count = 1; s.LifeMs = 8000; s.Radius = 2f; break;
            }
            return s;
        }

        /// <summary>
        /// Dao Essence of a book: by kind, + CostPerExtra per projectile/hit/strike beyond the first of every stage, +
        /// monsters, stance, statuses; less for its flaws (at least FlawMinEssence of the price).
        /// </summary>
        public static float Cost(int type, IEnumerable<ForgeStage> stages, IEnumerable<ForgeFlawEnum> flaws = null, ForgeTriggerEnum? trigger = null, int triggerValue = 0)
        {
            var full = RawCost(type, stages);
            var cut = Math.Min(1f - Cfg.FlawMinEssence, FlawEssenceCut(flaws, type, stages?.ToList(), trigger, triggerValue));
            return (float)Math.Round(full * (1f - cut), 1);
        }

        private static float RawCost(int type, IEnumerable<ForgeStage> stages)
        {
            var c = Cfg;
            stages = stages.ToList();
            float baseCost = type == SKILL_RIGHT ? c.CostSkillRight : type == STEP ? c.CostStep : type == ULTIMATE ? c.CostUltimate : type == ABILITY ? c.CostAbility : c.CostSkillLeft;
            // the numbers of a step are only looks
            var extra = CastsStages(type) ? stages.Sum(ExtraCost) : 0f;
            var summons = SummonWeight(stages);
            var stance = stages.Sum(StanceEssencePercent);
            var statuses = CastsStages(type) ? stages.Sum(s => (StatusShare(s) * (StatusCfg(s.Status)?.Essence ?? 0f) + DotEssence(s)) * StackEssenceMul(s)) : 0f;
            var flight = CastsStages(type) ? stages.Sum(FlightEssence) : 0f;
            var special = CastsStages(type) ? stages.Sum(SpecialEssence) : 0f;
            return (float)Math.Round(Math.Max(0f, baseCost + extra + c.CostPerSummon * summons + c.CostPerStance10 * stance / 10f + statuses + flight + special), 1);
        }

        // ------------------------------------------------------------------ extra hits (Taoist)

        /// <summary>Tests: Taoist taken as loaded (true) / not (false); null: whether it is.</summary>
        public static bool? TaoistOverride { get; set; }

        /// <summary>Taoist is loaded (its damage pipeline adds to every hit: basis, MP, SP, DP, mastery...).</summary>
        public static bool TaoistLoaded
        {
            get
            {
                if (TaoistOverride.HasValue) return TaoistOverride.Value;
                try { return IsTaoistEventLoaded(); } catch { return false; }
            }
        }

        // apart: outside the game (unit tests) ModLib's events cannot load, the exception is caught above
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static bool IsTaoistEventLoaded() => ModLib.Helper.EventHelper.IsLoaded(TAOIST_EVENT);

        /// <summary>Cache id of the damage pipeline of Taoist (its BattleModifyEvent).</summary>
        public const string TAOIST_EVENT = "BattleModifyEvent";

        /// <summary>Extra hits / projectiles / faster ticks cost this many times more with Taoist (1 without).</summary>
        public static float ExtraHitMul => TaoistLoaded ? Math.Max(1f, Cfg.TaoistExtraHitMul) : 1f;

        /// <summary>Creation points of the hits of a stage beyond the first (an extra projectile costs more).</summary>
        public static float ExtraPoints(ForgeStage s) =>
            s == null ? 0f : s.Extras * (s.Pattern == ForgePatternEnum.Projectile ? Cfg.PointsPerExtraProjectile : Cfg.PointsPerExtra) * ExtraHitMul * ScatterPrice(s);

        /// <summary>Dao Essence of the hits of a stage beyond the first.</summary>
        public static float ExtraCost(ForgeStage s) =>
            s == null ? 0f : s.Extras * (s.Pattern == ForgePatternEnum.Projectile ? Cfg.CostPerExtraProjectile : Cfg.CostPerExtra) * ExtraHitMul * ScatterPrice(s);

        // ------------------------------------------------------------------ scatter, paths, rhythm, fuse, fields, marks

        /// <summary>Most projectiles / strikes without giving up damage.</summary>
        public const int MAX_COUNT = 9;

        /// <summary>Patterns whose number can be raised by giving up damage.</summary>
        public static bool CanScatter(ForgePatternEnum p) => p == ForgePatternEnum.Projectile || p == ForgePatternEnum.Rain || p == ForgePatternEnum.Trap;

        /// <summary>Damage given up by a stage (%), within its bounds.</summary>
        public static int ScatterOf(ForgeStage s) => s == null || !CanScatter(s.Pattern) ? 0 : Math.Max(0, Math.Min(Cfg.ScatterMax, s.Scatter));

        /// <summary>Price factor of the extra hits for the damage given up.</summary>
        public static float ScatterPrice(ForgeStage s) =>
            Math.Max(TaoistLoaded ? Cfg.ScatterMinPriceTaoist : Cfg.ScatterMinPrice, 1f - Cfg.ScatterDiscount * ScatterOf(s));

        /// <summary>Most projectiles / strikes / traps of a stage (more when it gives up damage).</summary>
        public static int MaxCount(ForgeStage s, int max) => max + (ScatterOf(s) > 0 ? ScatterOf(s) / Math.Max(1, Cfg.ScatterPerExtra) : 0);

        public static float PathPoints(ForgeStage s)
        {
            if (s == null || s.Pattern != ForgePatternEnum.Projectile) return 0f;
            var c = Cfg;
            var p = s.Path == ForgePathEnum.Wave ? c.PointsPathWave : s.Path == ForgePathEnum.Arc ? c.PointsPathArc
                : s.Path == ForgePathEnum.Boomerang ? c.PointsPathBoomerang : s.Path == ForgePathEnum.Bounce ? c.PointsPathBounce : 0f;
            return p + RhythmPoints(s);
        }

        public static float RhythmPoints(ForgeStage s) => s == null || s.Pattern != ForgePatternEnum.Projectile || s.Rhythm == ForgeRhythmEnum.Together ? 0f : Cfg.PointsRhythm;

        /// <summary>The fuse of a stage (ms): traps and fields that hit.</summary>
        public static int FuseOf(ForgeStage s) =>
            s == null || (s.Pattern != ForgePatternEnum.Trap && s.Pattern != ForgePatternEnum.Field) ? 0 : Math.Max(0, Math.Min(Cfg.FuseMaxMs, s.FuseMs));
        public static float FusePoints(ForgeStage s) => s == null || !s.DoesHit ? 0f : Cfg.PointsPerFuseSec * FuseOf(s) / 1000f;

        public static float FieldPoints(ForgeStage s) =>
            s == null || s.Pattern != ForgePatternEnum.Field ? 0f : s.IsSupport ? Cfg.PointsFieldSupport + Cfg.PointsPerExtra * Math.Max(0, s.FieldTicks - 1)
            : s.Field == ForgeFieldEnum.Pull ? Cfg.PointsFieldPull : s.Field == ForgeFieldEnum.Steady || s.IsZone ? 0f : Cfg.PointsFieldShape;

        public static float MarkPoints(ForgeStage s) => s == null || !s.DoesHit || s.Mark == ForgeMarkEnum.None ? 0f : Cfg.PointsMark;

        /// <summary>Points / Dao Essence of the shape of a stage: path, rhythm, fuse, field, marks.</summary>
        public static float ShapePoints(ForgeStage s) => PathPoints(s) + FusePoints(s) + FieldPoints(s) + MarkPoints(s);
        public static float ShapeEssence(ForgeStage s) => ShapePoints(s) * Cfg.EssenceShapeFactor;

        /// <summary>Damage factor of the shape: scatter, fuse, marks.</summary>
        public static float ShapeMul(ForgeStage s) =>
            s == null ? 1f : (1f - ScatterOf(s) / 100f) * (1f + Cfg.FuseDamagePerSec * FuseOf(s) / 1000f)
            * (s.Mark == ForgeMarkEnum.Apply ? Cfg.MarkApplyMul : s.Mark == ForgeMarkEnum.Detonate ? Cfg.MarkDetonateMul : 1f);

        /// <summary>Damage factor of a hit that bursts marks.</summary>
        public static float MarkBurst(int marks) => 1f + Cfg.MarkDamage * Math.Max(0, Math.Min(Cfg.MarkMax, marks));

        // ------------------------------------------------------------------ homing, piercing projectiles

        /// <summary>Most degrees a second a projectile turns, most targets it goes through.</summary>
        public const float MAX_HOMING = 180f;
        public const int MAX_PIERCE = 5;

        /// <summary>Degrees a second / targets gone through of the projectiles of a stage, within their bounds (0: other patterns).</summary>
        public static float HomingOf(ForgeStage s) => s == null || s.Pattern != ForgePatternEnum.Projectile ? 0f : Math.Max(0f, Math.Min(MAX_HOMING, s.HomingDeg));
        public static int PierceOf(ForgeStage s) => s == null || s.Pattern != ForgePatternEnum.Projectile ? 0 : Math.Max(0, Math.Min(MAX_PIERCE, s.Pierce));

        /// <summary>How a homing projectile chooses its target (Front when it does not home).</summary>
        public static ForgeSeekEnum SeekOf(ForgeStage s) => HomingOf(s) > 0f ? s.Seek : ForgeSeekEnum.Front;

        // ------------------------------------------------------------------ special effects (zones, lock-on, clone)

        /// <summary>Settings of a special effect (ForgeForms.SPECIAL name; null: none / not set).</summary>
        public static ModStts._Special SpecialCfg(string name) =>
            name != null && Cfg.Specials != null && Cfg.Specials.TryGetValue(name, out var v) ? v : null;

        /// <summary>
        /// The effect suits the special effect (its look matches what it does): one of its Usages and (NeedBoth) one of its
        /// Elements / Tags, or (not NeedBoth) one of any of them. Unknown special or effect: false.
        /// </summary>
        public static bool SpecialFits(EffectCatalogItem e, string special)
        {
            var c = SpecialCfg(special);
            if (c == null || e == null) return false;
            var usage = (e.Usage ?? new List<string>()).Any(u => c.Usages?.Contains(u) ?? false);
            var look = (e.Element ?? new List<string>()).Any(x => c.Elements?.Contains(x) ?? false) || (e.Tags ?? new List<string>()).Any(x => c.Tags?.Contains(x) ?? false);
            var noLook = (c.Elements?.Count ?? 0) == 0 && (c.Tags?.Count ?? 0) == 0;
            return c.NeedBoth ? usage && (noLook || look) : usage || look;
        }

        /// <summary>The special effect of a stage (a ForgeForms.SPECIAL name but Root, a status; null: none).</summary>
        public static string SpecialOf(ForgeStage s)
        {
            if (s == null) return null;
            if (s.Pattern == ForgePatternEnum.Clone) return "Clone";
            if (s.IsZone) return ForgeForms.OfField(s.Field);
            if (SeekOf(s) != ForgeSeekEnum.Front) return "Seek";
            return null;
        }

        /// <summary>How long the special effect of a stage lasts (s): its duration, at most the MaxSec of the effect (0: none / a lock).</summary>
        public static float SpecialSec(ForgeStage s)
        {
            var c = SpecialCfg(SpecialOf(s));
            if (c == null || SpecialOf(s) == "Seek") return 0f;
            return Math.Max(0.5f, Math.Min(c.MaxSec, Math.Max(0, s.LifeMs) / 1000f));
        }

        /// <summary>The duration a stage plays (ms): a special effect at most its MaxSec.</summary>
        public static int PlayedLifeMs(ForgeStage s) => SpecialSec(s) > 0f ? Math.Min(s.LifeMs, (int)Math.Round(SpecialSec(s) * 1000f)) : s.LifeMs;

        /// <summary>Creation points / Dao Essence of the special effect of a stage: its price + its price a second.</summary>
        public static float SpecialPoints(ForgeStage s)
        {
            var c = SpecialCfg(SpecialOf(s));
            return c == null ? 0f : c.Points + c.PointsPerSec * SpecialSec(s);
        }

        public static float SpecialEssence(ForgeStage s)
        {
            var c = SpecialCfg(SpecialOf(s));
            return c == null ? 0f : c.Essence + c.EssencePerSec * SpecialSec(s);
        }

        /// <summary>Upkeep of the special effect of a stage: % of the max MP (or SP) every second while it lasts.</summary>
        public static float UpkeepPercent(ForgeStage s) => SpecialSec(s) > 0f ? Math.Max(0f, SpecialCfg(SpecialOf(s))?.UpkeepPercent ?? 0f) : 0f;

        /// <summary>The weapons: their upkeep is paid with SP (the six roots, and effects of no element: MP).</summary>
        public static readonly string[] SP_ELEMENTS = { "blade", "spear", "sword", "fist", "palm", "finger" };

        /// <summary>The upkeep of a stage is paid with SP: the first element of its effect that has a basis is a weapon.</summary>
        public static bool UpkeepUsesSp(EffectCatalogItem e) => SP_ELEMENTS.Contains(e?.Element?.FirstOrDefault(x => BASIS_OF.ContainsKey(x)) ?? "");

        /// <summary>The special effects of the stages that do not suit the look of their effect (a fire burst cannot slow time):
        /// their names; none: every stage fits.</summary>
        public static List<string> Misfits(IEnumerable<ForgeStage> stages) => Misfits(stages, EffectCatalogHelper.Find);

        /// <summary>As Misfits, the effects found by <paramref name="find"/> (unit tests: a catalog read from its file).</summary>
        public static List<string> Misfits(IEnumerable<ForgeStage> stages, Func<string, EffectCatalogItem> find)
        {
            var rs = new List<string>();
            foreach (var s in stages ?? new ForgeStage[0])
            {
                var sp = SpecialOf(s);
                if (sp == null) continue;
                var e = string.IsNullOrEmpty(s.EffectPath) ? null : find(s.EffectPath);
                if (!SpecialFits(e, sp)) rs.Add(sp);
            }
            return rs.Distinct().ToList();
        }

        public static float HomingPoints(ForgeStage s) => Cfg.PointsPerHoming30 * HomingOf(s) / 30f;
        public static float PiercePoints(ForgeStage s) => Cfg.PointsPerPierce * PierceOf(s);
        /// <summary>Creation points / Dao Essence of the flight of the projectiles of a stage (homing, piercing).</summary>
        public static float FlightPoints(ForgeStage s) => HomingPoints(s) + PiercePoints(s) + ShapePoints(s);
        public static float FlightEssence(ForgeStage s) => Cfg.EssencePerHoming30 * HomingOf(s) / 30f + Cfg.EssencePerPierce * PierceOf(s) + ShapeEssence(s);

        // ------------------------------------------------------------------ most damage of a cast

        /// <summary>The cap of the HP a cast takes from a cultivator, as a share of its max HP (0: no cap).</summary>
        public static float HitCap(int type, int level, bool fused, ForgeBoosts boosts, int gradeGap)
        {
            var c = Cfg;
            if (c.HitCapMul <= 0f) return 0f;
            var share = type == SKILL_RIGHT ? c.HitCapSkillRight : type == ULTIMATE ? c.HitCapUltimate : type == ABILITY ? c.HitCapAbility : c.HitCapSkillLeft;
            var power = (1 + c.DamagePerLevel * (Math.Max(1, level) - 1)) * (fused ? c.FusionDamageBonus : 1f) * BoostMul(boosts);
            return c.HitCapMul * share * (float)Math.Sqrt(Math.Max(0.1f, power)) * HitCapGap(gradeGap);
        }

        /// <summary>The most of one tick of a damage status (share of the max HP; 0: no cap).</summary>
        public static float TickCap(float tickSec, int gradeGap) => Math.Max(0f, Cfg.HitCapMul) * Cfg.HitCapTick * tickSec / 0.5f * HitCapGap(gradeGap);

        /// <summary>Factor of the cap for the realm of the caster minus the target's.</summary>
        public static float HitCapGap(int gradeGap) => Math.Max(Cfg.HitCapMinGap, 1f + Cfg.HitCapPerGrade * gradeGap);

        // ------------------------------------------------------------------ damage statuses (ticks)

        /// <summary>Time between two ticks of a damage status (ms), within its bounds.</summary>
        public static int DotTickMs(ForgeStage s) =>
            Math.Max(Cfg.DotTickMinMs, Math.Min(Cfg.DotTickMaxMs, s == null || s.StatusTickMs <= 0 ? Cfg.DotTickMs : s.StatusTickMs));
        public static int DotFlat(ForgeStage s) => s == null ? 0 : Math.Max(Cfg.DotFlatMin, Math.Min(Cfg.DotFlatMax, s.StatusFlat));
        public static float DotAtkPercent(ForgeStage s) => s == null ? 0f : Math.Max(Cfg.DotAtkPercentMin, Math.Min(Cfg.DotAtkPercentMax, s.StatusAtkPercent));

        /// <summary>Ticks a second of a damage status.</summary>
        public static float DotTicksPerSec(ForgeStage s) => 1000f / Math.Max(1, DotTickMs(s));

        /// <summary>Ticks of the status above the default rate (x1 = twice as often; less than 0: slower).</summary>
        public static float DotRateUp(ForgeStage s) => Cfg.DotTickMs / (float)Math.Max(1, DotTickMs(s)) - 1f;

        /// <summary>
        /// Damage of one tick: the share of the hit for the tick (the damage per second of the status stays the same at any
        /// rate) + flat + % of the caster's attack; at least 1.
        /// </summary>
        public static long DotTickDamage(ForgeStage s, long hitDamage, int grade)
        {
            var cfg = StatusCfg(s?.Status ?? ForgeStatusEnum.None);
            if (cfg == null || !IsDot(s.Status)) return 0;
            // flat: 1/10000 of the power of the realm; % of attack: a power of 1 is 1 % of the attack
            var v = hitDamage * cfg.Value * DotTickMs(s) / 1000.0 + RealmPower(grade) * DotFlat(s) / 10000.0 + DotAtkPercent(s);
            return Math.Max(1, (long)Math.Round(v));
        }

        /// <summary>Creation points of the ticks of a damage status: a faster rate (x Taoist), flat, % of attack (by its chance).</summary>
        public static float DotPoints(ForgeStage s)
        {
            if (s == null || !s.DoesHit || !IsDot(s.Status)) return 0f;
            var c = Cfg;
            var rate = DotRateUp(s);
            var share = StatusShare(s);
            return share * StackPointsMul(s) * (c.PointsDotTickRate * rate * (rate > 0 ? ExtraHitMul : 1f) + c.PointsPerDotFlat100 * DotFlat(s) / 100f + c.PointsPerDotAtkPercent * DotAtkPercent(s)
                + (TaoistLoaded ? c.TaoistPointsPerTickSec * DotTicksPerSec(s) : 0f));
        }

        /// <summary>Dao Essence of the ticks of a damage status (as DotPoints).</summary>
        public static float DotEssence(ForgeStage s)
        {
            if (s == null || !s.DoesHit || !IsDot(s.Status)) return 0f;
            var c = Cfg;
            var rate = DotRateUp(s);
            var share = StatusShare(s);
            return share * (c.EssenceDotTickRate * rate * (rate > 0 ? ExtraHitMul : 1f) + c.EssencePerDotFlat100 * DotFlat(s) / 100f + c.EssencePerDotAtkPercent * DotAtkPercent(s)
                + (TaoistLoaded ? c.TaoistEssencePerTickSec * DotTicksPerSec(s) : 0f));
        }

        // ------------------------------------------------------------------ creation points (insight)

        /// <summary>
        /// Creation points a martial art needs (it may use at most the creator's insight: PointsLimit): by kind, + hits
        /// beyond the first, monsters, stance, statuses, power options, a frequent heart art trigger; flaws give some back.
        /// </summary>
        public static float Points(int type, IEnumerable<ForgeStage> stages, ForgeBoosts boosts = null, IEnumerable<ForgeFlawEnum> flaws = null,
            int triggerChance = 100, float triggerCooldown = 5f, ForgeTriggerEnum? trigger = null, int triggerValue = 0)
        {
            var c = Cfg;
            var list = stages?.ToList() ?? new List<ForgeStage>();
            float p = type == SKILL_RIGHT ? c.PointsSkillRight : type == STEP ? c.PointsStep : type == ULTIMATE ? c.PointsUltimate : type == ABILITY ? c.PointsAbility : c.PointsSkillLeft;
            if (CastsStages(type))
            {
                p += list.Sum(ExtraPoints);
                p += c.PointsPerSummon * SummonWeight(list);
                p += c.PointsPerStance10 * list.Sum(StancePointsPercent) / 10f;
                p += list.Sum(StatusPoints) + list.Sum(DotPoints);
                p += list.Sum(ScalePoints) + list.Sum(FlightPoints) + list.Sum(SpecialPoints);
            }
            if (IsAttack(type) && boosts != null) p += c.PointsPerBoost * (BoostMul(boosts) - 1f);
            if (type == ABILITY)
                p += c.PointsPerTriggerChance10 * Math.Max(0, Math.Min(100, triggerChance)) / 10f + c.PointsPerFastTrigger * Math.Max(0f, 10f - triggerCooldown);
            p -= FlawPoints(flaws, type, list, trigger, triggerValue);
            return (float)Math.Round(Math.Max(1f, p), 1);
        }

        /// <summary>Quality score of the insight left unused by a martial art (points under the limit).</summary>
        /// <summary>Price of a copy of an NPC's martial art in a city (NpcArtPricePerGrade x realm x quality).</summary>
        public static int NpcArtPrice(int grade, int level) =>
            Math.Max(1, (int)Math.Round(Cfg.NpcArtPricePerGrade * Math.Max(1, grade) * (1f + Cfg.NpcArtPriceQuality * Math.Max(0, level - 1))));

        /// <summary>The NPC arts a city sells in a year: <paramref name="count"/> of the candidates, the same all the year.</summary>
        public static List<ForgedBook> NpcArtStock(IEnumerable<ForgedBook> candidates, string townId, int year, int count)
        {
            var seed = 23;
            foreach (var ch in townId ?? "") seed = unchecked(seed * 31 + ch);
            var rnd = new Random(unchecked(seed * 31 + year));
            return (candidates ?? Enumerable.Empty<ForgedBook>()).OrderBy(b => b.SoleId, StringComparer.Ordinal).Select(b => new { b, k = rnd.Next() })
                .OrderBy(x => x.k).Take(Math.Max(0, count)).Select(x => x.b).ToList();
        }

        public static float LeftoverQuality(float points, float limit) => Math.Max(0f, limit - points) * Cfg.QualityPerLeftoverPoint;

        /// <summary>
        /// The stages as they play for these flaws: ShortReach makes the range / radius shorter (a copy; the book keeps
        /// its numbers).
        /// </summary>
        public static List<ForgeStage> PlayedStages(IList<ForgeStage> stages, IEnumerable<ForgeFlawEnum> flaws)
        {
            var rs = stages.Select(x => x.Clone()).ToList();
            foreach (var s in rs) s.LifeMs = PlayedLifeMs(s);
            if (flaws != null && flaws.Contains(ForgeFlawEnum.ShortReach))
            {
                var k = Math.Max(0.1f, 1f - FlawValue(ForgeFlawEnum.ShortReach) / 100f);
                foreach (var s in rs) { s.Range *= k; s.Radius *= k; }
            }
            return rs;
        }

        /// <summary>Creation points a creator of this insight may put in one martial art.</summary>
        public static float PointsLimit(float talent) => (float)Math.Round(Math.Max(0f, talent) * Cfg.PointsInsightFactor, 1);

        // ------------------------------------------------------------------ statuses

        /// <summary>Settings of a status (null: none / not set).</summary>
        public static ModStts._Status StatusCfg(ForgeStatusEnum s) =>
            s == ForgeStatusEnum.None ? null : Cfg.Statuses != null && Cfg.Statuses.TryGetValue(s.ToString(), out var v) ? v : null;

        /// <summary>
        /// Statuses each attribute of the game allows (the effects have only the 12 attributes of the game: weapons blade,
        /// spear, sword, fist, palm, finger; roots fire, frost, thunder, wind, earth, wood).
        /// </summary>
        public static readonly Dictionary<string, ForgeStatusEnum[]> STATUS_OF = new Dictionary<string, ForgeStatusEnum[]>
        {
            ["fire"] = new[] { ForgeStatusEnum.Burn },
            ["wood"] = new[] { ForgeStatusEnum.Poison, ForgeStatusEnum.Weaken, ForgeStatusEnum.Root },
            ["frost"] = new[] { ForgeStatusEnum.Chill, ForgeStatusEnum.Freeze },
            ["thunder"] = new[] { ForgeStatusEnum.Paralyze, ForgeStatusEnum.Seal, ForgeStatusEnum.Blind },
            ["earth"] = new[] { ForgeStatusEnum.ArmorBreak, ForgeStatusEnum.Stun, ForgeStatusEnum.Root },
            ["wind"] = new[] { ForgeStatusEnum.Knockback, ForgeStatusEnum.Chill, ForgeStatusEnum.Blind },
            ["sword"] = new[] { ForgeStatusEnum.Bleed },
            ["blade"] = new[] { ForgeStatusEnum.Bleed },
            ["spear"] = new[] { ForgeStatusEnum.Bleed, ForgeStatusEnum.ArmorBreak },
            ["fist"] = new[] { ForgeStatusEnum.Stun, ForgeStatusEnum.Knockback },
            ["palm"] = new[] { ForgeStatusEnum.Stun, ForgeStatusEnum.Weaken },
            ["finger"] = new[] { ForgeStatusEnum.Seal, ForgeStatusEnum.Bleed },
        };

        /// <summary>Statuses the effect allows (by its elements; Weaken when none), set in the settings.</summary>
        public static List<ForgeStatusEnum> StatusesFor(EffectCatalogItem e)
        {
            var rs = (e?.Element ?? new List<string>()).Where(STATUS_OF.ContainsKey).SelectMany(x => STATUS_OF[x]).Distinct().ToList();
            if (rs.Count == 0) rs.Add(ForgeStatusEnum.Weaken);
            return rs.Where(x => StatusCfg(x) != null).ToList();
        }

        /// <summary>A status that takes the control of the target (short).</summary>
        public static bool IsControl(ForgeStatusEnum s) => s == ForgeStatusEnum.Freeze || s == ForgeStatusEnum.Paralyze || s == ForgeStatusEnum.Stun || s == ForgeStatusEnum.Seal || s == ForgeStatusEnum.Root;

        /// <summary>A status that deals damage every second.</summary>
        public static bool IsDot(ForgeStatusEnum s) => s == ForgeStatusEnum.Burn || s == ForgeStatusEnum.Poison || s == ForgeStatusEnum.Bleed;

        /// <summary>Duration of a status (s), within its longest.</summary>
        public static float StatusSec(ForgeStage s)
        {
            var cfg = StatusCfg(s?.Status ?? ForgeStatusEnum.None);
            return cfg == null ? 0f : Math.Max(0.5f, Math.Min(StatusMaxSec(s), s.StatusSec));
        }

        /// <summary>The kind of seal of a stage (null: not a Seal / an unknown kind).</summary>
        public static ModStts._SealKind SealCfg(ForgeStage s) =>
            s == null || s.Status != ForgeStatusEnum.Seal || Cfg.SealKinds == null ? null : Cfg.SealKinds.TryGetValue(s.SealKind.ToString(), out var v) ? v : null;

        /// <summary>Share of the price of Seal for a kind of seal.</summary>
        public static float SealPrice(ForgeSealEnum k) => Cfg.SealKinds != null && Cfg.SealKinds.TryGetValue(k.ToString(), out var v) ? v.Price : 1f;

        /// <summary>Share of the price of the status of a stage (a narrower seal is cheaper; 1 for the others).</summary>
        public static float StatusPriceMul(ForgeStage s) => Math.Max(0.05f, SealCfg(s)?.Price ?? 1f);

        /// <summary>Longest / default duration of the status of a stage (s): a narrower seal lasts longer.</summary>
        public static float StatusMaxSec(ForgeStage s) => (StatusCfg(s?.Status ?? ForgeStatusEnum.None)?.MaxSec ?? 0f) * Math.Max(0.1f, SealCfg(s)?.SecMul ?? 1f);
        public static float StatusDefaultSec(ForgeStage s) => (StatusCfg(s?.Status ?? ForgeStatusEnum.None)?.DefaultSec ?? 0f) * Math.Max(0.1f, SealCfg(s)?.SecMul ?? 1f);

        /// <summary>Share of the price of a status for its chance and duration (1: 100 % for the default duration).</summary>
        public static float StatusShare(ForgeStage s)
        {
            var cfg = StatusCfg(s?.Status ?? ForgeStatusEnum.None);
            if (cfg == null || !s.DoesHit) return 0f;
            var chance = Math.Max(0, Math.Min(100, s.StatusChance)) / 100f;
            return (0.4f + 0.6f * chance) * (0.5f + 0.5f * StatusSec(s) / Math.Max(0.5f, StatusDefaultSec(s))) * StatusPriceMul(s);
        }

        public static float StatusPoints(ForgeStage s) => StatusShare(s) * (StatusCfg(s?.Status ?? ForgeStatusEnum.None)?.Points ?? 0f) * StackPointsMul(s);

        /// <summary>A status that may stack on a target hit again (lowered values, damage ticks); the controls and the push only renew.</summary>
        public static bool CanStack(ForgeStatusEnum s) =>
            IsDot(s) || s == ForgeStatusEnum.Chill || s == ForgeStatusEnum.ArmorBreak || s == ForgeStatusEnum.Weaken;

        /// <summary>The status of the stage stacks (its option, a status that can, stacks allowed by the settings).</summary>
        public static bool Stacks(ForgeStage s) => s != null && s.StatusStack && CanStack(s.Status) && Cfg.StatusStackMax > 1;

        /// <summary>Most stacks of a stacking status on one target (1: it only renews).</summary>
        public static int StackMax(ForgeStage s) => Stacks(s) ? Cfg.StatusStackMax : 1;

        /// <summary>Share of the status one stack gives (1: a status that does not stack).</summary>
        public static float StackShare(ForgeStage s) => Stacks(s) ? Math.Max(0.05f, Math.Min(1f, Cfg.StatusStackValue)) : 1f;

        /// <summary>
        /// Strength of a status of a kind on a target (1 = the plain status) from its two parts: a plain status on it now, and
        /// its stacks (each <paramref name="share"/>) - the stronger part counts, whatever came first.
        /// </summary>
        public static float MixedStrength(bool plainOn, int stacks, float share) => Math.Max(plainOn ? 1f : 0f, Math.Max(0, stacks) * Math.Max(0f, share));

        /// <summary>Creation points / Dao Essence of the status (and its ticks) x these when it stacks.</summary>
        public static float StackPointsMul(ForgeStage s) => Stacks(s) ? Math.Max(1f, Cfg.StatusStackPoints) : 1f;
        public static float StackEssenceMul(ForgeStage s) => Stacks(s) ? Math.Max(1f, Cfg.StatusStackEssence) : 1f;

        // ------------------------------------------------------------------ size of the effect

        /// <summary>Smallest / largest size of an effect (Scale).</summary>
        public const float MIN_SCALE = 0.5f, MAX_SCALE = 2.5f;

        /// <summary>
        /// Damage factor of the size of a stage that hits: the power is spread over the area - size ^ -ScaleDamagePow
        /// (x2: about x0.71, x0.5: about x1.41 with 0.5); a small area hits harder, a large one softer.
        /// </summary>
        public static float ScaleMul(ForgeStage s) =>
            s == null || !s.DoesHit ? 1f : (float)Math.Pow(Math.Max(MIN_SCALE, Math.Min(MAX_SCALE, s.Scale)), -Math.Max(0f, Cfg.ScaleDamagePow));

        /// <summary>
        /// Creation points of the size of a stage that hits: PointsPerScale10 per 0.1 away from 1, both ways (larger: more
        /// targets; smaller: harder hits).
        /// </summary>
        public static float ScalePoints(ForgeStage s) => s == null || !s.DoesHit ? 0f : Cfg.PointsPerScale10 * Math.Abs(s.Scale - 1f) * 10f;

        /// <summary>MP of the size of a stage that hits (% of max MP): ScaleMpPercent per size above 1.</summary>
        public static int ScaleMpPercent(ForgeStage s) =>
            s == null || !s.DoesHit ? 0 : (int)Math.Round(Math.Max(0f, s.Scale - 1f) * Cfg.ScaleMpPercent);

        /// <summary>MP spent per cast for the stages (% of max MP): their statuses, sizes and the monsters they call
        /// (SummonMpPercent each: a heart art that calls monsters again and again pays for them).</summary>
        public static int StageMpPercent(IEnumerable<ForgeStage> stages) =>
            stages == null ? 0 : StatusMpPercent(stages) + stages.Sum(ScaleMpPercent) + SummonMpPercent(stages);

        /// <summary>MP spent per cast for the monsters the stages call (% of max MP).</summary>
        public static int SummonMpPercent(IEnumerable<ForgeStage> stages) =>
            (int)Math.Round(SummonWeight(stages) * Math.Max(0, Cfg.SummonMpPercent));

        /// <summary>
        /// Weight of one monster in the price of a summon (insight, Dao Essence, MP): 1 + SummonTierCost x log2 of its HP rank in
        /// the catalog (skillforge_summons.json Hp: 1 the weakest .. 100), so a stronger monster costs more (a rank 8 monster: 1.75).
        /// Unknown monster: 1.
        /// </summary>
        public static float SummonTier(int monsterId)
        {
            int hp;
            try { hp = SummonCatalogHelper.All.FirstOrDefault(x => x.Id == monsterId)?.Hp ?? 1; }
            catch { hp = 1; }
            return (float)Math.Round(1.0 + Math.Max(0f, Cfg.SummonTierCost) * Math.Log(Math.Max(1, hp), 2), 2);
        }

        /// <summary>A stance cast again adds its attack / defense once more (its option, something to add).</summary>
        public static bool StanceStacks(ForgeStage s) =>
            s != null && s.Pattern == ForgePatternEnum.Stance && s.StanceStack && (s.AttackPercent > 0 || s.DefensePercent > 0);

        /// <summary>Price factor of the duration of a stance: 1 up to StanceFreeSec, + StancePricePerSec a second above (a shorter
        /// one is not cheaper: cast again as it ends, it would last for less).</summary>
        public static float StanceTimeMul(ForgeStage s) =>
            s == null || s.Pattern != ForgePatternEnum.Stance ? 1f : 1f + Math.Max(0f, Cfg.StancePricePerSec) * Math.Max(0f, s.LifeMs / 1000f - Cfg.StanceFreeSec);

        /// <summary>Percents a stance gives, as priced: heal + (attack + defense (x <paramref name="stackMul"/> when it stacks) +
        /// resistance x StanceResistWeight) x its duration (StanceTimeMul).</summary>
        private static float StancePriced(ForgeStage s, float stackMul) =>
            s == null || s.Pattern != ForgePatternEnum.Stance ? 0f
            : s.HealPercent + ((s.AttackPercent + s.DefensePercent) * (StanceStacks(s) ? Math.Max(1f, stackMul) : 1f) + s.ResistPercent * Math.Max(0f, Cfg.StanceResistWeight)) * StanceTimeMul(s);

        /// <summary>The priced percents of a stance for its creation points / its Dao Essence.</summary>
        public static float StancePointsPercent(ForgeStage s) => StancePriced(s, Cfg.StanceStackPoints);
        public static float StanceEssencePercent(ForgeStage s) => StancePriced(s, Cfg.StanceStackEssence);

        /// <summary>Monsters the stages call, each weighted by its tier (SummonTier).</summary>
        public static float SummonWeight(IEnumerable<ForgeStage> stages) =>
            stages?.Where(s => s.Pattern == ForgePatternEnum.Summon).Sum(s => Math.Max(1, s.Count) * SummonTier(s.SummonId)) ?? 0f;

        /// <summary>
        /// MP a cast of a book spends (% of max MP): power option, stages, the MP beyond them (a fusion: ForgedBook.ExtraMpPercent),
        /// the flaw ManaBurn.
        /// </summary>
        public static int TotalMpPercent(ForgeBoosts boosts, IEnumerable<ForgeStage> stages, int extraMpPercent, IEnumerable<ForgeFlawEnum> flaws) =>
            (boosts?.MpPercent ?? 0) + StageMpPercent(stages) + extraMpPercent
            + (flaws != null && flaws.Contains(ForgeFlawEnum.ManaBurn) ? (int)FlawValue(ForgeFlawEnum.ManaBurn) : 0);

        /// <summary>
        /// Why these choices cannot work together (a localText key; null: they can): Bound (above half HP) with Desperation
        /// (below half); a cast that needs more than all the MP; a heart art whose trigger never comes while its flaw allows a cast -
        /// SlowStart with the battle start trigger, Bound with a low HP trigger at half HP or below. Martial arts and fusions alike.
        /// </summary>
        public static string Conflict(int type, IEnumerable<ForgeStage> stages, ForgeBoosts boosts, IEnumerable<ForgeFlawEnum> flaws,
            ForgeTriggerEnum? trigger, int triggerValue, int extraMpPercent = 0)
        {
            var f = flaws?.ToList() ?? new List<ForgeFlawEnum>();
            if (f.Contains(ForgeFlawEnum.Bound) && (boosts?.Desperate ?? false)) return "doc_skillforge_err_bound_desperate";
            if (CastsStages(type) && TotalMpPercent(boosts, stages, extraMpPercent, f) > 100) return "doc_skillforge_err_mp";
            if (type == ABILITY && trigger.HasValue)
            {
                if (f.Contains(ForgeFlawEnum.SlowStart) && trigger.Value == ForgeTriggerEnum.BattleStart) return "doc_skillforge_err_slowstart_start";
                if (f.Contains(ForgeFlawEnum.Bound) && trigger.Value == ForgeTriggerEnum.LowHp && triggerValue <= 50) return "doc_skillforge_err_bound_lowhp";
            }
            return null;
        }

        /// <summary>MP spent per cast for the statuses of the stages (% of max MP).</summary>
        public static int StatusMpPercent(IEnumerable<ForgeStage> stages) =>
            stages?.Where(s => s.DoesHit).Sum(s => StatusCfg(s.Status) == null ? 0 : (int)Math.Ceiling(StatusCfg(s.Status).MpPercent * StatusPriceMul(s))) ?? 0;

        // ------------------------------------------------------------------ flaws

        public static ModStts._Flaw FlawCfg(ForgeFlawEnum f) => Cfg.Flaws != null && Cfg.Flaws.TryGetValue(f.ToString(), out var v) ? v : null;

        public static readonly ForgeFlawEnum[] FLAWS = (ForgeFlawEnum[])System.Enum.GetValues(typeof(ForgeFlawEnum));

        /// <summary>Flaws a kind may take: those of a cast (a step casts nothing).</summary>
        public static List<ForgeFlawEnum> FlawsFor(int type) => CastsStages(type) ? FLAWS.Where(f => FlawCfg(f) != null).ToList() : new List<ForgeFlawEnum>();

        /// <summary>
        /// How much a flaw hurts this art (0: not at all .. 1): Wild - the stages it turns (an area around the caster never, a
        /// homing projectile FlawHomingShare); ShortReach - the stages with a reach (not a stance, a summon, a clone); Rooted -
        /// by the casting time (full at FlawRootedFullSec, at least FlawRootedMin); SlowStart - a heart art that cannot fire
        /// early anyway (low HP: FlawLateShare, a kill: half, periodic: what its first period leaves); Backlash / SelfHurt -
        /// less the heal of its own stance. The others: 1. No art known (stages null): 1.
        /// </summary>
        public static float FlawRelevance(ForgeFlawEnum f, int type, IList<ForgeStage> stages, ForgeTriggerEnum? trigger = null, int triggerValue = 0)
        {
            if (stages == null) return 1f;
            var c = Cfg;
            var hitting = stages.Where(s => s.DoesHit).ToList();
            var heal = stages.Where(s => s.Pattern == ForgePatternEnum.Stance).Sum(s => Math.Max(0, s.HealPercent));
            switch (f)
            {
                case ForgeFlawEnum.Wild:
                    return hitting.Count == 0 ? 0f : hitting.Average(s => s.Pattern == ForgePatternEnum.Area ? 0f : HomingOf(s) > 0f ? c.FlawHomingShare : 1f);
                case ForgeFlawEnum.ShortReach:
                    return stages.Count == 0 ? 0f : stages.Count(s => s.Pattern != ForgePatternEnum.Stance && s.Pattern != ForgePatternEnum.Summon && s.Pattern != ForgePatternEnum.Clone) / (float)stages.Count;
                case ForgeFlawEnum.Rooted:
                    {
                        var sec = stages.Sum(s => Math.Max(0, s.DelayMs) / 1000.0 + ForgeSim.StageLength(s));
                        return Clamp01(Math.Max(c.FlawRootedMin, (float)sec / Math.Max(0.1f, c.FlawRootedFullSec)));
                    }
                case ForgeFlawEnum.SlowStart:
                    {
                        if (type != ABILITY || !trigger.HasValue) return 1f;
                        var sec = FlawCfg(ForgeFlawEnum.SlowStart)?.Sec ?? 0f;
                        switch (trigger.Value)
                        {
                            case ForgeTriggerEnum.LowHp: return c.FlawLateShare;
                            case ForgeTriggerEnum.OnKill: return 0.5f;
                            case ForgeTriggerEnum.LowMp: return Cfg.FlawLateShare;
                            case ForgeTriggerEnum.Periodic: return sec <= 0f ? 0f : Clamp01(1f - Math.Max(1, triggerValue) / sec);
                            default: return 1f;
                        }
                    }
                case ForgeFlawEnum.Backlash:
                case ForgeFlawEnum.SelfHurt:
                    return heal <= 0 ? 1f : Clamp01(1f - heal / Math.Max(1f, 2f * FlawValue(f)));
                default:
                    return 1f;
            }
        }

        private static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));

        /// <summary>
        /// The weight of each flaw of an art in what it gives back: its relevance (FlawRelevance), and beyond the
        /// FlawFullCount first (the dearest that bite) x FlawExtraShare.
        /// </summary>
        public static Dictionary<ForgeFlawEnum, float> FlawWeights(IEnumerable<ForgeFlawEnum> flaws, int type = -1, IList<ForgeStage> stages = null, ForgeTriggerEnum? trigger = null, int triggerValue = 0)
        {
            var rs = new Dictionary<ForgeFlawEnum, float>();
            if (flaws == null) return rs;
            var rated = flaws.Distinct().Where(f => FlawCfg(f) != null).Select(f => new { f, r = FlawRelevance(f, type, stages, trigger, triggerValue) })
                .OrderByDescending(x => (FlawCfg(x.f).Points) * x.r).ThenBy(x => (int)x.f).ToList();
            for (var i = 0; i < rated.Count; i++)
                rs[rated[i].f] = rated[i].r * (i < Cfg.FlawFullCount ? 1f : Clamp01(Cfg.FlawExtraShare));
            return rs;
        }

        public static float FlawPoints(IEnumerable<ForgeFlawEnum> flaws, int type = -1, IList<ForgeStage> stages = null, ForgeTriggerEnum? trigger = null, int triggerValue = 0) =>
            FlawWeights(flaws, type, stages, trigger, triggerValue).Sum(x => FlawCfg(x.Key).Points * x.Value);
        public static float FlawEssenceCut(IEnumerable<ForgeFlawEnum> flaws, int type = -1, IList<ForgeStage> stages = null, ForgeTriggerEnum? trigger = null, int triggerValue = 0) =>
            FlawWeights(flaws, type, stages, trigger, triggerValue).Sum(x => FlawCfg(x.Key).EssenceCut * x.Value);
        /// <summary>Quality score added by the flaws.</summary>
        public static float FlawQuality(IEnumerable<ForgeFlawEnum> flaws, int type = -1, IList<ForgeStage> stages = null, ForgeTriggerEnum? trigger = null, int triggerValue = 0) =>
            FlawWeights(flaws, type, stages, trigger, triggerValue).Sum(x => FlawCfg(x.Key).Quality * x.Value);
        /// <summary>Strength of a flaw (its Value).</summary>
        public static float FlawValue(ForgeFlawEnum f) => FlawCfg(f)?.Value ?? 0f;

        // ------------------------------------------------------------------ conditions (Arts Fusion)

        /// <summary>Damage factor of a stage played under its condition.</summary>
        public static float ConditionMul(ForgeConditionEnum c)
        {
            switch (c)
            {
                case ForgeConditionEnum.PrevHit: return Cfg.ConditionPrevHit;
                case ForgeConditionEnum.TargetLowHp: return Cfg.ConditionTargetLowHp;
                case ForgeConditionEnum.TargetHasStatus: return Cfg.ConditionTargetHasStatus;
                default: return 1f;
            }
        }

        /// <summary>
        /// Damage factor of the condition of a stage in its art: a TargetHasStatus that an earlier stage of the same art makes
        /// sure of (a status of ConditionSelfChance % or more) gives only ConditionSelfShare of its bonus.
        /// </summary>
        public static float ConditionBonus(IList<ForgeStage> stages, ForgeStage s)
        {
            if (s == null) return 1f;
            var m = ConditionMul(s.Condition);
            if (s.Condition != ForgeConditionEnum.TargetHasStatus || stages == null) return m;
            var i = stages.IndexOf(s);
            var fed = stages.Take(i < 0 ? 0 : i).Any(x => x.DoesHit && StatusCfg(x.Status) != null && x.StatusChance >= Cfg.ConditionSelfChance);
            return fed ? 1f + (m - 1f) * Math.Max(0f, Math.Min(1f, Cfg.ConditionSelfShare)) : m;
        }

        /// <summary>A stage may take the condition PrevHit: the stage before it hits (a stance, a summon, a clone, a support
        /// field never does: the stage would always be skipped).</summary>
        public static bool PrevHitAllowed(IList<ForgeStage> stages, int index) => stages != null && index > 0 && index < stages.Count && stages[index - 1].DoesHit;

        /// <summary>Damage factor of a stage: its condition and size, less the cut of its status.</summary>
        public static float StageMul(ForgeStage s) =>
            s == null ? 1f : ConditionMul(s.Condition) * ScaleMul(s) * ShapeMul(s) * (1f - Math.Max(0f, Math.Min(0.9f, (StatusCfg(s.Status)?.DamageCut ?? 0f) * StatusPriceMul(s))));

        /// <summary>Cooldown of a forged attack (seconds), at least the time the cast takes; x the cooldown option.</summary>
        public static float Cooldown(int type, IEnumerable<ForgeStage> stages, ForgeBoosts boosts = null)
        {
            var c = Cfg;
            var cd = type == SKILL_RIGHT ? c.CooldownSkillRight : type == ULTIMATE ? c.CooldownUltimate : c.CooldownSkillLeft;
            // traps and fields stay: the cooldown is at least how long they last
            var length = stages.Sum(s => Math.Max(0, s.DelayMs) / 1000.0 + ForgeSim.StageLasting(s)) + (boosts?.ExtraDelayMs ?? 0) / 1000.0;
            return (float)(Math.Max(cd, length) * Math.Max(1f, boosts?.CooldownMul ?? 1f));
        }

        /// <summary>Cooldown of a book: the cooldown of its fusion when it was fused, else by its stages.</summary>
        public static float BookCooldown(ForgedBook b) =>
            b == null ? 0f : b.FusedCooldown > 0 ? b.FusedCooldown : Cooldown(b.MartialType, b.Stages, b.Boosts);

        /// <summary>
        /// Basis an effect needs (its first element with a basis: weapon arts and the six roots; light, dark... need none)
        /// and how much: by its size, x ReqUltimateFactor for an ultimate. Null: no need.
        /// </summary>
        public static KeyValuePair<string, int>? Requirement(EffectCatalogItem e, int type)
        {
            var el = e?.Element?.FirstOrDefault(x => BASIS_OF.ContainsKey(x));
            if (el == null) return null;
            var c = Cfg;
            var v = e.Size == "small" ? c.ReqSmall : e.Size == "medium" ? c.ReqMedium : e.Size == "large" ? c.ReqLarge : c.ReqUnknown;
            if (type == ULTIMATE) v = (int)Math.Round(v * c.ReqUltimateFactor);
            return new KeyValuePair<string, int>(BASIS_OF[el], v);
        }

        /// <summary>Element of an effect -> basis key of the game (UnitDynPropertyEnum "basisXxx").</summary>
        public static readonly Dictionary<string, string> BASIS_OF = new Dictionary<string, string>
        {
            ["blade"] = "basisBlade", ["spear"] = "basisSpear", ["sword"] = "basisSword", ["fist"] = "basisFist",
            ["palm"] = "basisPalm", ["finger"] = "basisFinger", ["fire"] = "basisFire", ["frost"] = "basisFroze",
            ["thunder"] = "basisThunder", ["wind"] = "basisWind", ["earth"] = "basisEarth", ["wood"] = "basisWood",
        };

        /// <summary>
        /// The kinds of base (basType of the game: "basFire") an attack art of these effects may take: for each effect its first
        /// element with a basis, the one Requirement asks. Empty: no effect with a basis (light, dark, none).
        /// </summary>
        public static List<string> BasTypesOf(IEnumerable<EffectCatalogItem> effects) =>
            (effects ?? Enumerable.Empty<EffectCatalogItem>())
                .Select(e => e?.Element?.FirstOrDefault(x => BASIS_OF.ContainsKey(x)))
                .Where(el => el != null).Select(el => HeartBases.BasType(BASIS_OF[el])).Distinct().ToList();

        /// <summary>The monsters of a summon stay where they are called: chosen so, or a monster that stands still in the game.</summary>
        public static bool SummonStays(ForgeStage s) =>
            s != null && (s.SummonStay || (SummonCatalogHelper.All.FirstOrDefault(x => x.Id == s.SummonId)?.StandsStill ?? false));

        /// <summary>
        /// The weapon type / element of the hits of an effect (its first element that is a weapon or one of the six roots):
        /// the game and the mods (Taoist: basis damage and defense) count the hit as that kind; light, dark, none: 0 / 0
        /// (ForgeBattle.HitDataOf gives such a hit the kind of the martial art it replaces: the game needs one).
        /// </summary>
        public static KeyValuePair<int, int> HitTypes(IEnumerable<string> elements) => ModLib.Helper.HitHelper.TypesOf(elements);

        /// <summary>Damage multiplier of a kind (a step / passive does no damage).</summary>
        public static float TypeDamage(int type)
        {
            var c = Cfg;
            return type == SKILL_RIGHT ? c.PowerSkillRight : type == ULTIMATE ? c.PowerUltimate : type == SKILL_LEFT ? c.PowerSkillLeft : type == ABILITY ? c.PowerAbility : 0f;
        }

        /// <summary>Damage factor of the power options (1: none).</summary>
        public static float BoostMul(ForgeBoosts b)
        {
            if (b == null) return 1f;
            var c = Cfg;
            return 1f + c.BoostPerMpPercent * b.MpPercent + c.BoostPerHpPercent * b.HpPercent + c.BoostPerDelaySec * b.ExtraDelayMs / 1000f
                + c.BoostPerCooldown * Math.Max(0f, b.CooldownMul - 1f) + (b.Desperate ? c.BoostDesperation : 0f);
        }

        /// <summary>Power of an attack of the game at a realm (1..10).</summary>
        public static float RealmPower(int grade)
        {
            var p = Cfg.PowerByRealm;
            if (p == null || p.Length == 0) return 100f;
            return p[Math.Max(0, Math.Min(p.Length - 1, grade - 1))];
        }

        /// <summary>
        /// Power of one cast, all hits on one target together (the unit of the skills of the game: 100 = the attack of the
        /// caster, less the defense of the target); by the realm of the art, not by the attack of its caster.
        /// </summary>
        public static long Budget(int grade, int type, int level, bool fused, ForgeBoosts boosts = null)
        {
            var c = Cfg;
            var v = RealmPower(grade) * TypeDamage(type) * (1 + c.DamagePerLevel * (Math.Max(1, level) - 1)) * (fused ? c.FusionDamageBonus : 1f) * BoostMul(boosts);
            return Math.Max(CastsStages(type) ? 1 : 0, (long)Math.Round(v));
        }

        /// <summary>Damage of one hit of a stage: the budget shared by the stages, then by the hits of the stage.</summary>
        public static long PerHit(long budget, IList<ForgeStage> stages, ForgeStage stage)
        {
            // the budget is shared by the stages that hit (a summon / stance does not hit)
            var hitting = stages.Count(s => s.DoesHit);
            if (hitting == 0 || stage == null || !stage.DoesHit) return 0;
            return Math.Max(budget > 0 ? 1 : 0, (long)Math.Round(budget / (double)hitting / stage.ExpectedHits * StageMul(stage) / ConditionMul(stage.Condition) * ConditionBonus(stages, stage)));
        }

        /// <summary>Score of a creator: insight and luck weighted, + 5 per realm.</summary>
        public static float QualityScore(float talent, float luck, int grade)
        {
            var c = Cfg;
            return talent * c.QualityTalentWeight + luck * c.QualityLuckWeight + 5f * grade;
        }

        public const float QUALITY_SD = 0.9f;

        /// <summary>Mean quality of a score (1..6).</summary>
        public static float MeanQuality(float score) => 1f + 5f * Math.Max(0f, Math.Min(1f, score / Math.Max(1f, Cfg.QualityFullScore)));

        /// <summary>Chances of the qualities 1..6 (index 0..5) for a score.</summary>
        public static double[] QualityOdds(float score)
        {
            var mean = MeanQuality(score);
            var rs = new double[6];
            for (var l = 1; l <= 6; l++)
            {
                var lo = l == 1 ? 0 : Phi((l - 0.5 - mean) / QUALITY_SD);
                var hi = l == 6 ? 1 : Phi((l + 0.5 - mean) / QUALITY_SD);
                rs[l - 1] = Math.Max(0, hi - lo);
            }
            return rs;
        }

        /// <summary>A quality drawn for a score.</summary>
        public static int RollQuality(float score, Random rnd)
        {
            var u1 = 1.0 - rnd.NextDouble();
            var u2 = rnd.NextDouble();
            var n = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
            return Math.Max(1, Math.Min(6, (int)Math.Round(MeanQuality(score) + n * QUALITY_SD)));
        }

        /// <summary>Normal cumulative distribution.</summary>
        public static double Phi(double x)
        {
            // Abramowitz-Stegun 7.1.26
            var t = 1 / (1 + 0.3275911 * Math.Abs(x) / Math.Sqrt(2));
            var y = 1 - (((((1.061405429 * t - 1.453152027) * t) + 1.421413741) * t - 0.284496736) * t + 0.254829592) * t * Math.Exp(-x * x / 2);
            return 0.5 * (1 + Math.Sign(x) * y);
        }

        /// <summary>Dao Essence a unit gets back in a year.</summary>
        public static float YearlyEssence(float talent) => Cfg.YearlyEssence + Cfg.YearlyEssencePerTalent * Math.Max(0, talent);

        /// <summary>
        /// Chance to comprehend an effect seen in a battle, shown by a martial art of realm <paramref name="skillGrade"/> and
        /// quality <paramref name="skillLevel"/>: lower for a martial art above the player's realm and for a high quality.
        /// </summary>
        public static float UnlockChance(float talent, int playerGrade, int skillGrade, int skillLevel)
        {
            var c = Cfg;
            var gradeF = Math.Max(c.UnlockMinFactor, Math.Min(c.UnlockMaxFactor, 1f + c.UnlockGradeFactor * (playerGrade - skillGrade)));
            var levelF = Math.Max(c.UnlockMinFactor, 1f - c.UnlockLevelFactor * (Math.Max(1, skillLevel) - 1));
            return Math.Min(1f, (c.UnlockChance + c.UnlockChancePerTalent * Math.Max(0, talent)) * gradeF * levelF);
        }

        /// <summary>Chance a year an NPC creates a martial art.</summary>
        public static float NpcChance(float talent) => Cfg.NpcYearlyChance * (1 + Math.Max(0, talent) / 100f);

        /// <summary>Elements with a word for names (the others: none).</summary>
        public static readonly string[] NAME_ELEMENTS = { "fire", "frost", "earth", "thunder", "wood", "wind", "sword", "blade", "spear", "fist", "palm", "finger", "none" };

        /// <summary>Text keys of the default name: element word, pattern word, kind word.</summary>
        public static string[] NameKeys(EffectCatalogItem e, ForgePatternEnum pattern, int type)
        {
            var el = e?.Element?.FirstOrDefault(x => x != "none" && NAME_ELEMENTS.Contains(x)) ?? "none";
            var t = type == SKILL_RIGHT ? "right" : type == STEP ? "step" : type == ULTIMATE ? "ultimate" : type == ABILITY ? "ability" : "left";
            return new[] { $"doc_skillforge_el_{el}", $"doc_skillforge_pat_{pattern.ToString().ToLowerInvariant()}", $"doc_skillforge_kind_{t}" };
        }

        /// <summary>The forged arts a unit has learnt, in the shared battle power (BattlePowerHelper contributor): each one
        /// 2^realm x 3000 x (1 + 0.25 x (quality - 1)) - a forged art of a realm counts about as much as a third of an
        /// artifact of that realm.</summary>
        public static double BattlePowerOf(WorldUnitBase w)
        {
            if (w == null || Mod.SkillForgeEvent.Instance == null) return 0d;
            var rs = 0d;
            foreach (var kv in Mod.SkillForgeEvent.Instance.Books)
                if (w.data.unitData.GetActionMartial(kv.Key) != null)
                    rs += ArtPower(kv.Value.Grade, kv.Value.Level);
            return rs;
        }

        /// <summary>The power of one forged art of a realm and a quality (1..6).</summary>
        public static double ArtPower(int grade, int quality) => Math.Pow(2, Math.Max(0, grade)) * 3000d * (1d + 0.25d * Math.Max(0, quality - 1));
    }
}
