using EBattleTypeData;
using EGameTypeData;
using MOD_rLvJjS.Const;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Object;
using ModLib.Attributes;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_rLvJjS.Mod
{
    /// <summary>
    /// Dao Insight (Ngộ Pháp) and Arts Fusion (Hợp Pháp), buttons of the martial art tab of the player window:
    /// - Dao Insight: pick an effect the player has comprehended, set how it hits (stages: pattern, numbers), watch the
    ///   cast with its damage, pay Dao Essence: a martial art book of the player's realm, of a quality drawn from insight
    ///   (talent) and luck, named by the player.
    /// - In battle a forged attack replaces the shot of the game (SkillForgePatches, ForgeBattle); effects seen in a
    ///   battle may be comprehended; using forged martial arts gives comprehension points.
    /// - Arts Fusion (opened by comprehension points + realm, then a story): two forged books of a kind become one with
    ///   the stages of both.
    /// - Dao Essence comes back slowly: the player every year, the NPCs on their growth turns (GrowTurnHelper, Taoist GrowUpSpeed); NPCs sometimes create a martial art of their own (on their turns too).
    /// </summary>
    [Cache(ModConst.SKILL_FORGE_EVENT, CacheType = CacheAttribute.CType.Local, WorkOn = CacheAttribute.WType.Local)]
    public partial class SkillForgeEvent : ModEvent
    {
        public static SkillForgeEvent Instance { get; set; }

        /// <summary>Kinds of martial art the forge makes (MartialType): attack, spell, step, ultimate, passive.</summary>
        public static readonly MartialType[] MARTIAL_TYPES = { MartialType.SkillLeft, MartialType.SkillRight, MartialType.Step, MartialType.Ultimate, MartialType.Ability };
        public const int MIN_GRADE = 1;
        public const int MAX_GRADE = 10;
        public const int MIN_LEVEL = 1;
        public const int MAX_LEVEL = 6;

        /// <summary>The books made by the forge (player and NPCs), by soleID of the martial art.</summary>
        public Dictionary<string, ForgedBook> Books { get; set; } = new Dictionary<string, ForgedBook>();
        /// <summary>Dao Essence by unit id (a unit not in it has StartEssence).</summary>
        public Dictionary<string, float> Essence { get; set; } = new Dictionary<string, float>();
        /// <summary>Effects the player has comprehended (paths).</summary>
        public HashSet<string> Unlocked { get; set; } = new HashSet<string>();
        /// <summary>Comprehension points of the player (uses of forged martial arts in battle).</summary>
        public int Insight { get; set; }
        /// <summary>
        /// HP a target lost / (power x attack / 10000) of the forged hits the player dealt (the game takes off the defense and
        /// the resistance, the mods add theirs), by the realm of the target minus the player's (-2..2): [sum of ratios, hits].
        /// The estimate on a target.
        /// </summary>
        public Dictionary<int, double[]> Passed { get; set; } = new Dictionary<int, double[]>();

        /// <summary>A forged hit of the player landed: the share of power x attack the target lost (a ratio kept per realm gap).</summary>
        public void NoteLanded(int gradeGap, double ratio)
        {
            if (double.IsNaN(ratio) || ratio <= 0 || ratio > 10) return;
            var k = Math.Max(-2, Math.Min(2, gradeGap));
            if (!Passed.TryGetValue(k, out var v)) Passed[k] = v = new double[2];
            // the last 200 hits weigh the most (an older measure fades)
            if (v[1] >= 200) { v[0] *= 199.0 / v[1]; v[1] = 199; }
            v[0] += ratio;
            v[1] += 1;
        }

        /// <summary>The share of power x attack a target of this realm gap loses: measured (and how many hits), else the default.</summary>
        public double LandedRatio(int gradeGap, out int hits)
        {
            var k = Math.Max(-2, Math.Min(2, gradeGap));
            hits = 0;
            if (Passed.TryGetValue(k, out var v) && v[1] >= 5) { hits = (int)v[1]; return v[0] / v[1]; }
            var all = Passed.Values.Where(x => x[1] > 0).ToList();
            if (all.Sum(x => x[1]) >= 5) { hits = (int)all.Sum(x => x[1]); return all.Sum(x => x[0]) / all.Sum(x => x[1]); }
            return Cfg.DefaultLandedRatio;
        }
        /// <summary>Arts Fusion opened (after its story).</summary>
        public bool FusionUnlocked { get; set; }
        /// <summary>Starter effects given to the save.</summary>
        public bool StarterGiven { get; set; }
        /// <summary>Martial arts created by NPCs (all years).</summary>
        public int NpcCreated { get; set; }
        /// <summary>Drafts of the player (Dao Insight: saved settings, structures noted from NPCs' arts).</summary>
        public List<ForgeDraft> Drafts { get; set; } = new List<ForgeDraft>();

        private static readonly System.Random _random = new System.Random();
        /// <summary>Effects already rolled for in this battle; comprehension points of this battle.</summary>
        private static readonly HashSet<string> _seenThisBattle = new HashSet<string>();
        private static int _insightThisBattle;

        public static ModStts._SkillForge Cfg => ForgeFormula.Cfg;

        public override void OnLoadGame()
        {
            base.OnLoadGame();
            GiveStarterEffects();
            PrepareForms();
            PrepareMastery();
        }

        // ------------------------------------------------------------------ units

        public static string PlayerId => g.world.playerUnit?.GetUnitId();
        public static float Talent(WorldUnitBase w) => w?.GetDynProperty(UnitDynPropertyEnum.Talent)?.value ?? 0;
        public static float Luck(WorldUnitBase w) => w?.GetDynProperty(UnitDynPropertyEnum.Luck)?.value ?? 0;

        /// <summary>Dao Essence of a unit.</summary>
        public float GetEssence(WorldUnitBase w)
        {
            var id = w?.GetUnitId();
            if (id == null) return 0;
            return Essence.TryGetValue(id, out var e) ? e : Cfg.StartEssence;
        }

        public void SetEssence(WorldUnitBase w, float value)
        {
            var id = w?.GetUnitId();
            if (id != null) Essence[id] = (float)Math.Round(Math.Max(0, Math.Min(Cfg.MaxEssence, value)), 3);
        }

        /// <summary>A basis of a unit ("basisBlade"...).</summary>
        public static int Basis(WorldUnitBase w, string key)
        {
            var e = BasisProperty(key);
            return e == null ? 0 : w?.GetDynProperty(e)?.value ?? 0;
        }

        /// <summary>The dynamic property of a basis key of ForgeFormula.BASIS_OF ("basisFire": its Value, ModLib 2.3.00).</summary>
        public static UnitDynPropertyEnum BasisProperty(string key) => string.IsNullOrEmpty(key) ? null : UnitDynPropertyEnum.GetEnumByVal<UnitDynPropertyEnum>(key);

        /// <summary>Name of a basis (texts of the mod: doc_skillforge_basis_xxx).</summary>
        public static string BasisName(string key) => GameTool.LS($"doc_skillforge_{key.ToLowerInvariant()}");

        /// <summary>Quality score of a unit (insight, luck, realm).</summary>
        public static float QualityScore(WorldUnitBase w) => DocAchievements.Quality(w, ForgeFormula.QualityScore(Talent(w), Luck(w), w?.GetGradeLvl() ?? 1));

        // ------------------------------------------------------------------ effects comprehended

        /// <summary>Normalised path of an effect ("Effect\Battle\Skill\x").</summary>
        public static string NormPath(string path) => EffectCatalogHelper.Find(path)?.Path ?? path?.Replace('/', '\\').Trim();

        public bool IsUnlocked(string path) => Unlocked.Contains(NormPath(path));

        /// <summary>The player comprehends an effect; false when already known, not in the catalog or screen-wide.</summary>
        public bool Unlock(string path)
        {
            path = NormPath(path);
            if (string.IsNullOrEmpty(path) || !EffectCatalogHelper.IsForgeable(EffectCatalogHelper.Find(path))) return false;
            return Unlocked.Add(path);
        }

        /// <summary>
        /// A new save: StarterEffects effects that hit (projectile, hit, explosion, slash, aoe), drawn with the player's id.
        /// </summary>
        public void GiveStarterEffects()
        {
            if (StarterGiven || g.world?.playerUnit == null) return;
            var pool = EffectCatalogHelper.All.Where(x => x.Kind == "Skill" && !x.Loop && x.DurationMs > 0 && EffectCatalogHelper.IsForgeable(x)
                && x.Usage.Any(u => u == "projectile" || u == "hit" || u == "explosion" || u == "slash" || u == "aoe")).ToList();
            var rnd = new System.Random(PlayerId?.GetHashCode() ?? 1);
            foreach (var e in pool.OrderBy(x => rnd.Next()).Take(Cfg.StarterEffects))
                Unlocked.Add(NormPath(e.Path));
            StarterGiven = true;
            DebugHelper.WriteLine($"Dao Insight: {Unlocked.Count} starter effects");
        }

        /// <summary>Effects shown this long after a cast belong to that martial art.</summary>
        public const double CAST_WINDOW_SEC = 2.5;
        private static DateTime _castTime = DateTime.MinValue;
        private static int _castGrade, _castLevel;

        /// <summary>A unit uses a martial art (realm, quality): the effects shown next come from it.</summary>
        public static void NoteCast(int grade, int level)
        {
            _castTime = DateTime.Now;
            _castGrade = Math.Max(1, grade);
            _castLevel = Math.Max(1, level);
        }

        /// <summary>A game martial art used (SkillAttack / step): its realm and quality noted.</summary>
        public static void NoteCast(DataProps.MartialData m)
        {
            if (m == null) return;
            NoteCast(m.grade, m.martialInfo?.level ?? 1);
        }

        /// <summary>Chance to comprehend an effect shown now (0: no martial art showed it).</summary>
        public static float SeeChance()
        {
            if ((DateTime.Now - _castTime).TotalSeconds > CAST_WINDOW_SEC) return 0f;
            var w = g.world.playerUnit;
            return DocAchievements.Comprehend(w, ForgeFormula.UnlockChance(Talent(w), w?.GetGradeLvl() ?? 1, _castGrade, _castLevel));
        }

        /// <summary>
        /// An effect shows in a battle the player is in (SkillForgePatches): a chance to comprehend it, once a battle, by the
        /// martial art that showed it (realm, quality against the player's realm). Screen-wide effects are never learnt.
        /// </summary>
        public void SeeEffect(string path)
        {
            path = NormPath(path);
            if (string.IsNullOrEmpty(path) || Unlocked.Contains(path) || !_seenThisBattle.Add(path)) return;
            var item = EffectCatalogHelper.Find(path);
            if (!EffectCatalogHelper.IsForgeable(item)) return;
            var chance = SeeChance();
            if (chance <= 0f || _random.NextDouble() >= chance) return;
            Unlocked.Add(path);
            LastComprehended = item.Name;
            UITipItem.AddTip(LocalTextHelper.LSF("doc_skillforge_comprehended", item.Name));
            DebugHelper.WriteLine($"Dao Insight: comprehended {path}");
        }

        /// <summary>Last effect comprehended in a battle (tests).</summary>
        public static string LastComprehended { get; private set; }

        // ------------------------------------------------------------------ drafts

        /// <summary>
        /// Saves a draft (null and <paramref name="error"/> when the drafts are full). A draft with the same name is
        /// replaced.
        /// </summary>
        public ForgeDraft SaveDraft(ForgeDraft d, out string error)
        {
            error = null;
            if (d?.Stage == null) { error = GameTool.LS("doc_skillforge_err_no_effect"); return null; }
            d = d.Clone();
            d.SavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            var same = Drafts.FindIndex(x => !x.FromNpc && !string.IsNullOrEmpty(d.Name) && x.Name == d.Name);
            if (same >= 0) { Drafts[same] = d; return d; }
            if (Drafts.Count >= Math.Max(1, Cfg.MaxDrafts))
            {
                error = LocalTextHelper.LSF("doc_skillforge_draft_full", Cfg.MaxDrafts);
                return null;
            }
            Drafts.Add(d);
            return d;
        }

        /// <summary>
        /// A draft from a code of another player (ForgeDraft.ToCode) added to the drafts; null and the reason when it is
        /// not a code, its kind or effect is unknown here, or the drafts are full. Its effect, forms and insight are checked
        /// when it is written, as for any draft.
        /// </summary>
        public ForgeDraft ImportDraft(string code, out string error)
        {
            error = null;
            var d = ForgeDraft.FromCode(code);
            if (d == null) { error = GameTool.LS("doc_skillforge_draft_bad_code"); return null; }
            if (!ForgeFormula.TYPES.Contains(d.MartialType) || EffectCatalogHelper.Find(d.Stage.EffectPath) == null)
            {
                error = GameTool.LS("doc_skillforge_draft_unknown");
                return null;
            }
            // never over a draft of the player with the same name
            var name = string.IsNullOrWhiteSpace(d.Name) ? "?" : d.Name.Trim();
            for (var i = 2; Drafts.Any(x => x.Name == name); i++) name = $"{d.Name} ({i})";
            d.Name = name;
            return SaveDraft(d, out error);
        }

        public bool DeleteDraft(int index)
        {
            if (index < 0 || index >= Drafts.Count) return false;
            Drafts.RemoveAt(index);
            return true;
        }

        /// <summary>Forged arts of NPCs already rolled for in this battle (structure noted or not).</summary>
        private static readonly HashSet<string> _techniquesThisBattle = new HashSet<string>();
        /// <summary>Tests: chance to note an NPC's art (null: by insight, realm and quality).</summary>
        public static float? TechniqueChanceOverride { get; set; }
        /// <summary>Last structure noted (tests).</summary>
        public static string LastTechnique { get; private set; }

        /// <summary>
        /// The player is hit by an NPC's forged art: once a battle per art, a chance (comprehension chance of its realm and
        /// quality x TechniqueChanceFactor) to note its structure as a draft (when the drafts are not full).
        /// </summary>
        public void SeeTechnique(ForgedBook book, UnitCtrlBase caster)
        {
            if (book == null || book.CreatorId == PlayerId || !_techniquesThisBattle.Add(book.SourceId ?? book.SoleId)) return;
            if (Drafts.Count >= Math.Max(1, Cfg.MaxDrafts)) return;
            var src = book.SourceId != null && Books.TryGetValue(book.SourceId, out var s) ? s : book;
            if (Drafts.Any(x => x.FromNpc && x.Name == src.Name)) return;
            var w = g.world.playerUnit;
            var chance = TechniqueChanceOverride ?? ForgeFormula.UnlockChance(Talent(w), w?.GetGradeLvl() ?? 1, book.Grade, book.Level) * Cfg.TechniqueChanceFactor;
            if (_random.NextDouble() >= chance) return;
            var d = ForgeDraft.Of(src);
            if (d == null) return;
            d.FromNpc = true;
            d.Source = caster?.GetWorldUnit()?.GetName();
            if (SaveDraft(d, out _) == null) return;
            LastTechnique = d.Name;
            UITipItem.AddTip(LocalTextHelper.LSF("doc_skillforge_technique_noted", d.Name, d.Source ?? "?"));
            DebugHelper.WriteLine($"Dao Insight: noted the structure of '{d.Name}' ({book.SoleId})");
        }

        public override void OnBattleStart(ETypeData e)
        {
            base.OnBattleStart(e);
            _seenThisBattle.Clear();
            _techniquesThisBattle.Clear();
            _insightThisBattle = 0;
            ForgeStatuses.Clear();
            ForgeZones.Clear();
            ForgeBattle.Clear();
            ForgeBattle.BattleStartTime = Time.time;
            _castsAtStart = ForgeBattle.PlayerCasts;
            _auraAt = Time.realtimeSinceStartup + AURA_DELAY;
        }

        /// <summary>Passive martial arts show their effects this long after the battle starts (the units are placed).</summary>
        public const float AURA_DELAY = 1.5f;
        private static float _auraAt = -1f;
        private static int _castsAtStart;
        public override void OnBattleEnd(BattleEnd e)
        {
            base.OnBattleEnd(e);
            _auraAt = -1f;
            DocStats.BattleEnd(Time.time - ForgeBattle.BattleStartTime, ForgeBattle.PlayerCasts - _castsAtStart);
            ForgeBattle.Clear();
            ForgePassives.Clear();
            ForgeStatuses.Clear();
            ForgeZones.Clear();
            BattlePanel.Clear();
            StatusIcons.Clear();
        }

        /// <summary>Heart arts that fire when a unit is hit / hits.</summary>
        public override void OnBattleUnitHit(UnitHit e)
        {
            base.OnBattleUnitHit(e);
            var t = ProfileHelper.Now();
            try { ForgePassives.OnHit(e); }
            finally { ProfileHelper.Add("hook hit", t); }
        }

        /// <summary>Heart arts that fire when their unit kills.</summary>
        public override void OnBattleUnitDie(UnitDie e)
        {
            base.OnBattleUnitDie(e);
            ForgePassives.OnDie(e);
            try
            {
                DropManual(e?.unit, e?.hitData?.attackUnit);
                if (LeftToPlayer(e?.unit, e?.hitData?.attackUnit)) DropMastery(e.unit.GetGradeLvl());
            }
            catch (Exception ex) { DebugHelper.WriteLine(ex); }
        }

        /// <summary>Heart arts that fire after a martial art of the game.</summary>
        public override void OnBattleUnitUseSkill(UnitUseSkill e)
        {
            base.OnBattleUnitUseSkill(e);
            var t = ProfileHelper.Now();
            string soleId = null;
            if (ForgePassives.UseLog != null)
                try { soleId = e?.skill?.TryCast<SkillAttack>()?.skillData?.data?.soleID; } catch { }
            ForgePassives.OnUse(e.unit, false, false, soleId);
            ProfileHelper.Add("hook use", t);
        }

        /// <summary>Heart arts that fire after a step.</summary>
        public override void OnBattleUnitUseStep(UnitUseStep e)
        {
            base.OnBattleUnitUseStep(e);
            ForgePassives.OnUse(e.unit, true);
        }

        /// <summary>The player used a forged martial art in battle: a comprehension point (InsightPerBattleMax a battle).</summary>
        public void AddInsight()
        {
            if (_insightThisBattle >= Cfg.InsightPerBattleMax) return;
            _insightThisBattle++;
            Insight++;
        }

        /// <summary>Casts in battle and the preview move on every frame.</summary>
        public override void OnMonoUpdate()
        {
            base.OnMonoUpdate();
            CheckLibraryAnswers();
            var dt = Time.deltaTime;
            var t = ProfileHelper.Now();
            if (ForgeBattle.Busy) ForgeBattle.Update(dt);
            ProfileHelper.Add("casts", t);
            // the battle may still be in its preparation (no unit list yet): Start waits for a later frame
            if (_auraAt > 0 && Time.realtimeSinceStartup >= _auraAt && GameHelper.IsInBattlle())
            {
                try { if (ForgePassives.Start()) _auraAt = -1f; }
                catch (Exception ex) { _auraAt = -1f; DebugHelper.WriteLine(ex); }
            }
            t = ProfileHelper.Now();
            if (ForgePassives.Count > 0) ForgePassives.Update();
            ProfileHelper.Add("heart arts", t);
            t = ProfileHelper.Now();
            if (ForgeStatuses.Count > 0) ForgeStatuses.Update();
            ProfileHelper.Add("statuses", t);
            t = ProfileHelper.Now();
            try { BlindOverlay.Update(); } catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: blind overlay: {ex.Message}"); BlindOverlay.Clear(); }
            ProfileHelper.Add("blind", t);
            t = ProfileHelper.Now();
            try { BattlePanel.Update(); } catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: battle panel: {ex.Message}"); BattlePanel.Clear(); }
            ProfileHelper.Add("panel", t);
            t = ProfileHelper.Now();
            try { StatusIcons.Update(); } catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: status icons: {ex.Message}"); StatusIcons.Clear(); }
            ProfileHelper.Add("status icons", t);
            t = ProfileHelper.Now();
            if (ForgeZones.Count > 0) ForgeZones.Update();
            ProfileHelper.Add("zones", t);
            Preview?.Update(dt);
            t = ProfileHelper.Now();
            try { BookTooltip.Update(dt); } catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: book tooltip: {ex.Message}"); BookTooltip.Clear(); }
            ProfileHelper.Add("book tooltip", t);
            ProfileHelper.Frame(Time.unscaledDeltaTime);
        }

        // ------------------------------------------------------------------ books

        /// <summary>The book of a martial art (null: not forged).</summary>
        public static ForgedBook GetBook(string soleId)
        {
            if (Instance == null || string.IsNullOrEmpty(soleId)) return null;
            return Instance.Books.TryGetValue(soleId, out var book) ? book : null;
        }

        /// <summary>
        /// A martial art made by the game from a forged one (learnt, taught: new soleID) gets the book of its source.
        /// False when the source is not a forged book or the copy is the same martial art.
        /// </summary>
        public bool RegisterCopy(string sourceId, string copyId, string how)
        {
            if (string.IsNullOrEmpty(sourceId) || string.IsNullOrEmpty(copyId) || sourceId == copyId) return false;
            if (!Books.TryGetValue(sourceId, out var src)) return false;
            Books[copyId] = src.CopyAs(copyId, sourceId);
            DebugHelper.WriteLine($"Dao Insight: {how} {sourceId} -> {copyId} keeps {src.Name}");
            return true;
        }

        /// <summary>Why a unit cannot forge these stages now (null: it can).</summary>
        public string CannotForge(WorldUnitBase w, int type, IList<ForgeStage> stages, bool checkUnlocked) =>
            CannotForge(w, type, stages, checkUnlocked, null, null, 100, 5f);

        /// <summary>Why a unit cannot forge this martial art now (null: it can): effects, basis, creation points, Dao Essence.</summary>
        public string CannotForge(WorldUnitBase w, int type, IList<ForgeStage> stages, bool checkUnlocked, ForgeBoosts boosts, IList<ForgeFlawEnum> flaws,
            int triggerChance, float triggerCooldown, ForgeTriggerEnum? trigger = null, int triggerValue = 0)
        {
            if (w == null || stages == null || stages.Count == 0 || stages.Any(s => string.IsNullOrEmpty(s.EffectPath))) return GameTool.LS("doc_skillforge_err_no_effect");
            if (stages.Any(s => !EffectCatalogHelper.IsForgeable(EffectCatalogHelper.Find(s.EffectPath)))) return GameTool.LS("doc_skillforge_err_too_big");
            if (checkUnlocked && stages.Any(s => !IsUnlocked(s.EffectPath))) return GameTool.LS("doc_skillforge_err_locked");
            if (checkUnlocked)
            {
                foreach (var s in stages)
                {
                    var req = ForgeFormula.Requirement(EffectCatalogHelper.Find(s.EffectPath), type);
                    if (req == null) continue;
                    var have = Basis(w, req.Value.Key);
                    if (have < req.Value.Value)
                        return LocalTextHelper.LSF("doc_skillforge_err_basis", BasisName(req.Value.Key), req.Value.Value, have);
                }
                var forms = MissingForms(type, stages);
                if (forms.Count > 0) return LocalTextHelper.LSF("doc_form_err", string.Join(", ", forms.Select(FormName)));
                var above = MasteryError(type, stages, boosts, trigger, triggerCooldown);
                if (above != null) return above;
            }
            var conflict = ConflictText(type, stages, boosts, flaws, trigger, triggerValue);
            if (conflict != null) return conflict;
            // a special effect must suit the look of its effect (a fire burst cannot slow time)
            var misfits = ForgeFormula.Misfits(stages);
            if (misfits.Count > 0) return LocalTextHelper.LSF("doc_special_err_misfit", string.Join(", ", misfits.Select(FormName)));
            var points = ForgeFormula.Points(type, stages, boosts, flaws, triggerChance, triggerCooldown);
            var limit = ForgeFormula.PointsLimit(Talent(w));
            if (points > limit + 0.001f) return LocalTextHelper.LSF("doc_skillforge_err_points", points.ToString("0.#"), limit.ToString("0.#"));
            var cost = ForgeFormula.Cost(type, stages, flaws, trigger, triggerValue);
            if (GetEssence(w) + 0.001f < cost) return LocalTextHelper.LSF("doc_skillforge_err_essence", cost.ToString("0.0"), GetEssence(w).ToString("0.0"));
            return null;
        }

        /// <summary>The text of ForgeFormula.Conflict (null: the choices work together): the MP of a cast shown with it.</summary>
        public static string ConflictText(int type, IEnumerable<ForgeStage> stages, ForgeBoosts boosts, IEnumerable<ForgeFlawEnum> flaws,
            ForgeTriggerEnum? trigger, int triggerValue, int extraMpPercent = 0)
        {
            var key = ForgeFormula.Conflict(type, stages, boosts, flaws, trigger, triggerValue, extraMpPercent);
            if (key == null) return null;
            return key == "doc_skillforge_err_mp"
                ? LocalTextHelper.LSF(key, ForgeFormula.TotalMpPercent(boosts, stages, extraMpPercent, flaws))
                : GameTool.LS(key);
        }

        /// <summary>
        /// Makes a book of the unit: a random base of the type at the unit's realm, a quality drawn from its insight/luck,
        /// the stages and the name; Dao Essence paid; added to the bag. Null (and <paramref name="error"/>) when it cannot.
        /// </summary>
        public ForgedBook Forge(WorldUnitBase w, int type, IList<ForgeStage> stages, string name, out string error, bool checkUnlocked = true, string desc = null, ForgeBoosts boosts = null, int baseId = 0,
            ForgeTriggerEnum trigger = ForgeTriggerEnum.BattleStart, int triggerChance = 100, float triggerCooldown = 5f, int triggerValue = 0, IList<ForgeFlawEnum> flaws = null)
        {
            // a step casts nothing: no status, no flaw
            flaws = ForgeFormula.CastsStages(type) ? (flaws ?? new List<ForgeFlawEnum>()).Distinct().ToList() : new List<ForgeFlawEnum>();
            if (!ForgeFormula.CastsStages(type)) stages = stages?.Select(x => { var c = x.Clone(); c.Status = ForgeStatusEnum.None; return c; }).ToList();
            var keptBoosts = ForgeFormula.IsAttack(type) ? boosts : null;
            error = CannotForge(w, type, stages, checkUnlocked, keptBoosts, flaws, triggerChance, triggerCooldown, trigger, triggerValue);
            if (error != null) return null;
            var grade = Math.Max(MIN_GRADE, Math.Min(MAX_GRADE, w.GetGradeLvl()));
            // flaws: a better quality
            // flaws and the insight left unused: a better quality
            var points = ForgeFormula.Points(type, stages, keptBoosts, flaws, triggerChance, triggerCooldown, trigger, triggerValue);
            var level = ForgeFormula.RollQuality(QualityScore(w) + ForgeFormula.FlawQuality(flaws, type, stages, trigger, triggerValue) + ForgeFormula.LeftoverQuality(points, ForgeFormula.PointsLimit(Talent(w))), _random);
            var bases = SkillHelper.GetMartialBaseIds((MartialType)type, grade);
            if (bases.Count == 0) { error = GameTool.LS("doc_skillforge_failed"); return null; }
            // the base chosen by the player (its icon), else a random one among those that suit the effect
            var suited = SuitedBases(bases, type, new[] { EffectCatalogHelper.Find(stages[0].EffectPath) });
            // an attack: never a base of another basis than its effect (a draft kept from before)
            if (ForgeFormula.IsAttack(type) && !suited.Contains(baseId)) baseId = 0;
            // a heart art: a base of the element of its effect (the basis it asks to be learnt)
            if (type == ForgeFormula.ABILITY && !bases.Contains(baseId)) suited = HeartBases.ForEffect(EffectCatalogHelper.Find(stages[0].EffectPath), bases);
            var prop = SkillHelper.NewMartial((MartialType)type, bases.Contains(baseId) ? baseId : suited[_random.Next(suited.Count)], grade, level);
            if (prop == null) { error = GameTool.LS("doc_skillforge_failed"); return null; }
            w.AddUnitProp(prop);
            SetEssence(w, GetEssence(w) - ForgeFormula.Cost(type, stages, flaws, trigger, triggerValue));
            var book = new ForgedBook
            {
                SoleId = prop.soleID,
                Name = string.IsNullOrWhiteSpace(name) ? null : name.Trim(),
                Desc = string.IsNullOrWhiteSpace(desc) ? null : desc.Trim(),
                Stages = stages.Select(x => x.Clone()).ToList(),
                Boosts = ForgeFormula.IsAttack(type) && boosts != null ? boosts.Clone() : new ForgeBoosts(),
                Trigger = trigger,
                TriggerChance = Math.Max(1, Math.Min(100, triggerChance)),
                TriggerCooldown = Math.Max(0.5f, triggerCooldown),
                TriggerValue = triggerValue,
                Flaws = flaws.ToList(),
                MartialType = type,
                Grade = grade,
                Level = level,
                CreatorId = w.GetUnitId(),
            };
            Books[book.SoleId] = book;
            DocStats.Created(book, w.IsPlayer(), points, ForgeFormula.PointsLimit(Talent(w)));
            DebugHelper.WriteLine($"Dao Insight: {w.GetName()} made '{book.Name}' ({(MartialType)type}, grade {grade}, level {level}, {stages.Count} stage(s)) {book.SoleId}");
            return book;
        }

        /// <summary>
        /// The bases that suit the effects, the best icon first. An attack: those of the basis of the effects (the game asks
        /// the basis of the base to learn the art and shows it as its kind: a palm art with a red icon is no fire art). Effects
        /// without a basis, a step, or no such base at the realm: those whose icon shows an element of the effects.
        /// </summary>
        public static List<int> SuitedBases(IList<int> bases, int type, IList<EffectCatalogItem> effects)
        {
            var looks = effects.Where(e => e != null).SelectMany(e => e.Attributes()).Distinct().ToList();
            if (ForgeFormula.IsAttack(type))
            {
                var kinds = ForgeFormula.BasTypesOf(effects);
                var of = bases.Where(b => kinds.Contains(AttackBasType(b))).ToList();
                if (of.Count > 0) return of.OrderByDescending(b => EffectCatalogHelper.Icons.Score(IconName(b, type), looks)).ToList();
            }
            return EffectCatalogHelper.Icons.Suited(bases, looks, b => IconName(b, type));
        }

        /// <summary>The basis (basType) of a base of attack art, null when it is not one.</summary>
        public static string AttackBasType(int baseId)
        {
            try { return g.conf.battleSkillAttack.GetItem(baseId)?.basType; }
            catch { return null; }
        }

        /// <summary>The default name of a stage: element + pattern + kind words.</summary>
        public static string DefaultName(EffectCatalogItem e, ForgePatternEnum pattern, int type)
        {
            var k = ForgeFormula.NameKeys(e, pattern, type);
            return LocalTextHelper.LSF("doc_skillforge_name", GameTool.LS(k[0]), GameTool.LS(k[1]), GameTool.LS(k[2]));
        }

        // ------------------------------------------------------------------ yearly

        /// <summary>The player's Dao Essence of the year; the dead taken out of Essence; the books of the dead forgotten.</summary>
        public override void OnYearly()
        {
            base.OnYearly();
            foreach (var id in Essence.Keys.ToList())
            {
                var w = g.world.unit.GetUnit(id);
                if ((w == null || w.isDie) && id != PlayerId) Essence.Remove(id);
            }
            PlayerYearlyEssence();
            ForgetUnownedBooks();
        }

        /// <summary>The NPCs on their growth turn: Dao Essence back, maybe a martial art created (NpcsGrow).</summary>
        public override void OnMonthly()
        {
            base.OnMonthly();
            NpcsGrow();
        }

        /// <summary>Dao Essence of a year back to the player, whether it has spent some or not (StartEssence before).</summary>
        public void PlayerYearlyEssence()
        {
            var w = g.world.playerUnit;
            if (w == null || w.isDie) return;
            SetEssence(w, GetEssence(w) + DocAchievements.Essence(w, ForgeFormula.YearlyEssence(Talent(w))));
        }

        /// <summary>
        /// Dao Essence of an NPC for <paramref name="turns"/> growth turns: a twelfth of its year a turn (12 turns = a year;
        /// with Taoist a turn comes every GrowUpSpeed months, the NPCs grow slower, as in Taoist). Whether it has spent some
        /// or not (StartEssence before).
        /// </summary>
        public void NpcEssence(WorldUnitBase w, int turns)
        {
            if (w == null || w.isDie || w.IsPlayer() || turns <= 0) return;
            SetEssence(w, GetEssence(w) + ForgeFormula.YearlyEssence(Talent(w)) * turns / 12f);
        }

        /// <summary>Books forgotten (tests).</summary>
        public static int BooksForgotten { get; private set; }

        /// <summary>
        /// Once a year: the books (not the player's) whose creator is dead and that no living unit has learnt or carries count
        /// a year without an owner; forgotten after ForgetBooksYears (a manual may lie in a shop or on the ground meanwhile).
        /// </summary>
        public int ForgetUnownedBooks()
        {
            var units = ModMain.Store?.WUnits;
            if (units == null || Cfg.ForgetBooksYears <= 0) return 0;
            var suspects = Books.Values.Where(b => b.CreatorId != PlayerId && (g.world.unit.GetUnit(b.CreatorId)?.isDie ?? true)).Select(b => b.SoleId).ToList();
            if (suspects.Count == 0) return 0;
            var owned = new HashSet<string>();
            foreach (var w in units)
            {
                if (w == null || w.isDie || owned.Count == suspects.Count) continue;
                var ud = w.data?.unitData;
                if (ud == null) continue;
                foreach (var id in suspects)
                    if (!owned.Contains(id) && (ud.GetActionMartial(id) != null || w.GetUnitProp(id) != null)) owned.Add(id);
            }
            var n = 0;
            foreach (var id in suspects)
            {
                var b = Books[id];
                b.UnownedYears = owned.Contains(id) ? 0 : b.UnownedYears + 1;
                if (b.UnownedYears < Cfg.ForgetBooksYears) continue;
                Books.Remove(id);
                n++;
            }
            BooksForgotten += n;
            if (n > 0) DebugHelper.WriteLine($"Dao Insight: {n} book(s) of the dead forgotten, {Books.Count} left");
            return n;
        }

        /// <summary>Martial arts created by NPCs in the last NpcsGrow (tests).</summary>
        public static int NpcCreatedLastRun { get; private set; }

        /// <summary>
        /// Every NPC alive on its growth turn (ModLib GrowTurnHelper: every month without Taoist; with Taoist one group of
        /// NPCs a month, a turn every GrowUpSpeed months): Dao Essence back (NpcEssence), and a small chance (insight) to
        /// create a martial art, learn and use it: NpcYearlyChance a year, a twelfth of it a turn.
        /// </summary>
        public void NpcsGrow()
        {
            NpcCreatedLastRun = 0;
            var units = ModMain.Store?.WUnits;
            if (units == null) return;
            var npcBooks = Books.Values.Count(x => x.CreatorId != PlayerId && x.SourceId == null);
            foreach (var w in units)
            {
                if (w == null || w.isDie || w.IsPlayer()) continue;
                var turns = GrowTurnHelper.Turns(w);
                if (turns <= 0) continue;
                NpcEssence(w, turns);
                if (npcBooks >= Cfg.NpcMaxBooks) continue;
                if (_random.NextDouble() >= ForgeFormula.NpcChance(Talent(w)) * turns / 12f) continue;
                if (NpcCreate(w) != null) { npcBooks++; NpcCreatedLastRun++; NpcCreated++; }
            }
            if (NpcCreatedLastRun > 0)
                DebugHelper.WriteLine($"Dao Insight: {NpcCreatedLastRun} NPC martial art(s) this month");
        }

        /// <summary>
        /// An NPC creates a martial art from a random effect (NPCs know every effect), learns it and puts it in its slot: an
        /// attack, a spell, or (NpcHeartShare) a heart art with a drawn trigger.
        /// </summary>
        public ForgedBook NpcCreate(WorldUnitBase w) => NpcCreate(w, _random.NextDouble() < Cfg.NpcHeartShare);

        /// <summary>The trigger of an NPC's heart art, with a value and a chance it can pay (the insight of the NPC).</summary>
        private static void DrawTrigger(WorldUnitBase w, ForgeStage stage, out ForgeTriggerEnum trigger, out int chance, out float cooldown, out int value)
        {
            trigger = TRIGGERS[_random.Next(TRIGGERS.Length)];
            var range = TriggerRange(trigger);
            value = range == null ? 0 : (int)Math.Round(range[0] + _random.NextDouble() * (range[1] - range[0]));
            // once a battle: always; the others by chance
            chance = trigger == ForgeTriggerEnum.BattleStart || trigger == ForgeTriggerEnum.LowHp || trigger == ForgeTriggerEnum.LowMp ? 100 : 30 + 10 * _random.Next(6);
            cooldown = 5f + _random.Next(11);
            while (chance > 10 && ForgeFormula.Points(ForgeFormula.ABILITY, new[] { stage }, null, null, chance, cooldown) > ForgeFormula.PointsLimit(Talent(w))) chance -= 10;
        }

        public ForgedBook NpcCreate(WorldUnitBase w, bool heart)
        {
            var pool = EffectCatalogHelper.All.Where(x => x.Kind == "Skill" && !x.Loop && x.DurationMs > 0 && EffectCatalogHelper.IsForgeable(x)
                && x.Usage.Any(u => u == "projectile" || u == "hit" || u == "explosion" || u == "slash" || u == "aoe")).ToList();
            if (pool.Count == 0) return null;
            var e = pool[_random.Next(pool.Count)];
            var pattern = ForgeFormula.AllowedPatterns(e).First();
            var type = heart ? ForgeFormula.ABILITY : _random.NextDouble() < 0.7 ? ForgeFormula.SKILL_LEFT : ForgeFormula.SKILL_RIGHT;
            var stage = ForgeFormula.DefaultStage(e, pattern);
            // their projectiles fly in different ways now and then
            if (pattern == ForgePatternEnum.Projectile && _random.NextDouble() < 0.5)
            {
                stage.Path = (ForgePathEnum)_random.Next(System.Enum.GetValues(typeof(ForgePathEnum)).Length);
                stage.Rhythm = (ForgeRhythmEnum)_random.Next(System.Enum.GetValues(typeof(ForgeRhythmEnum)).Length);
                if (stage.Rhythm == ForgeRhythmEnum.Sequence) stage.IntervalMs = 150;
                if (ForgeFormula.Points(type, new[] { stage }) > ForgeFormula.PointsLimit(Talent(w))) { stage.Path = ForgePathEnum.Straight; stage.Rhythm = ForgeRhythmEnum.Together; }
            }
            // sometimes a status of its element (when the NPC's insight allows it)
            var statuses = ForgeFormula.StatusesFor(e);
            if (statuses.Count > 0 && _random.NextDouble() < 0.4)
            {
                stage.Status = statuses[_random.Next(statuses.Count)];
                stage.StatusSec = ForgeFormula.StatusCfg(stage.Status)?.DefaultSec ?? 3f;
                if (ForgeFormula.Points(type, new[] { stage }) > ForgeFormula.PointsLimit(Talent(w))) stage.Status = ForgeStatusEnum.None;
            }
            ForgeTriggerEnum trigger = ForgeTriggerEnum.BattleStart;
            int chance = 100, value = 0;
            var cooldown = 5f;
            if (heart) DrawTrigger(w, stage, out trigger, out chance, out cooldown, out value);
            var book = Forge(w, type, new List<ForgeStage> { stage }, DefaultName(e, pattern, type), out _, false, null, null, 0, trigger, chance, cooldown, value);
            if (book == null) return null;
            var prop = w.GetUnitProps().FirstOrDefault(x => x.soleID == book.SoleId);
            var learnt = prop == null ? null : w.data.unitData.StudyActionMartialProp(prop);
            if (learnt?.data != null)
            {
                // strings written into the unit with the GC write barrier (ModLib Il2CppWriteHelper: a plain set can leave a collected
                // string in the saved data: "Fail to save the game")
                if (type == ForgeFormula.SKILL_LEFT && (string.IsNullOrEmpty(w.data.unitData.skillLeft) || _random.NextDouble() < 0.5))
                    Il2CppWriteHelper.SetField(w.data.unitData, "skillLeft", learnt.data.soleID);
                if (type == ForgeFormula.SKILL_RIGHT && (string.IsNullOrEmpty(w.data.unitData.skillRight) || _random.NextDouble() < 0.5))
                    Il2CppWriteHelper.SetField(w.data.unitData, "skillRight", learnt.data.soleID);
                if (heart)
                {
                    // a free slot of heart art, else now and then the last one
                    var slots = w.data.unitData.abilitys;
                    if (slots != null && slots.Length > 0)
                    {
                        var i = 0;
                        while (i < slots.Length && !string.IsNullOrEmpty(slots[i])) i++;
                        if (i == slots.Length && _random.NextDouble() < 0.3) i = slots.Length - 1;
                        if (i < slots.Length)
                        {
                            Il2CppWriteHelper.SetItem(slots, i, learnt.data.soleID);
                            DebugHelper.WriteLine($"SkillForgeEvent: heart art {learnt.data.soleID} of {w.GetUnitId()} in slot {i}/{slots.Length}");
                        }
                    }
                }
            }
            return book;
        }

        // ------------------------------------------------------------------ player window buttons

        /// <summary>Buttons of the martial art tab of the player window (tests).</summary>
        public static UIItemButton InsightButton { get; private set; }
        public static UIItemButton FusionButton { get; private set; }

        /// <summary>Player window: "Dao Insight" and "Arts Fusion" next to the train button of the martial art tab.</summary>
        [EventCondition(IsInGame = HandleEnum.True, IsInBattle = HandleEnum.False)]
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (e.uiType.uiName == UIType.TownMarketBook.uiName || e.uiType.uiName == UIType.TownMarket.uiName) AddShopButton(e);
            if (e.uiType.uiName != UIType.PlayerInfo.uiName) return;
            var info = e.ui.TryCast<UIPlayerInfo>();
            // right of "Unlearn", after "Filter by Type" (left of "Upgrade Skill" is under the menu of the window)
            var anchor = info?.uiSkill?.btnMartialUnequip;
            if (anchor == null) return;
            var ui = new UICover<UIPlayerInfo>(e.ui);
            var parent = anchor.transform.parent;
            var w = anchor.GetComponent<RectTransform>().sizeDelta.x;
            InsightButton = (UIItemButton)ui.AddButton(0, 0, OpenWindow, GameTool.LS("doc_skillforge_button"), anchor)
                .SetParentTransform(parent).Pos(anchor.gameObject, w * 2.9f, 0f);
            FusionButton = (UIItemButton)ui.AddButton(0, 0, OpenFusion, GameTool.LS("doc_skillforge_fusion_button"), anchor)
                .SetParentTransform(parent).Pos(anchor.gameObject, w * 4.0f, 0f);
            FusionButton.SetWork(new UIItemWork
            {
                UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => ((UIItemButton)x).Set(FusionLabel())),
            });
            AlignButtons(info.uiSkill);
            ui.IsAutoUpdate = true;
        }

        /// <summary>
        /// The two buttons on the row of "Filter by Type" (same height), "Arts Fusion" ending at the right edge of the list
        /// of martial arts, "Dao Insight" left of it.
        /// </summary>
        private static void AlignButtons(UIPlayerInfoBase.Skill tab)
        {
            try
            {
                var list = tab?.srItemRoot?.GetComponent<RectTransform>();
                var row = tab?.tglOpenSelect?.transform;
                if (list == null || row == null || InsightButton == null || FusionButton == null) return;
                // the right edge of the frame of the list: its last tab (Ultimate) ends there
                var right = Math.Max(UIHelper.GetWorldCorners(list)[2].x, tab.tglUltimate != null ? UIHelper.GetWorldCorners(tab.tglUltimate.GetComponent<RectTransform>())[2].x : 0f);
                var fusion = FusionButton.Item.GetComponent<RectTransform>();
                var insight = InsightButton.Item.GetComponent<RectTransform>();
                var fw = UIHelper.GetWorldCorners(fusion)[2].x - UIHelper.GetWorldCorners(fusion)[0].x;
                var iw = UIHelper.GetWorldCorners(insight)[2].x - UIHelper.GetWorldCorners(insight)[0].x;
                var gap = fw * 0.12f;
                var y = row.position.y;
                fusion.position = new Vector3(right - fw / 2f, y, fusion.position.z);
                insight.position = new Vector3(right - fw - gap - iw / 2f, y, insight.position.z);
            }
            catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: buttons: {ex.Message}"); }
        }

        /// <summary>"Arts Fusion" or "Arts Fusion (63/100)" while it is locked.</summary>
        public string FusionLabel() => FusionUnlocked ? GameTool.LS("doc_skillforge_fusion_button")
            : LocalTextHelper.LSF("doc_skillforge_fusion_locked_button", Math.Min(Insight, Cfg.FusionInsightNeeded), Cfg.FusionInsightNeeded);
    }
}
