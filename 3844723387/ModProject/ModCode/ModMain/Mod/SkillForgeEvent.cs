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
    /// - Dao Essence comes back slowly every year; NPCs sometimes create a martial art of their own (yearly).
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
        /// <summary>Arts Fusion opened (after its story).</summary>
        public bool FusionUnlocked { get; set; }
        /// <summary>Starter effects given to the save.</summary>
        public bool StarterGiven { get; set; }
        /// <summary>Martial arts created by NPCs (all years).</summary>
        public int NpcCreated { get; set; }

        private static readonly System.Random _random = new System.Random();
        /// <summary>Effects already rolled for in this battle; comprehension points of this battle.</summary>
        private static readonly HashSet<string> _seenThisBattle = new HashSet<string>();
        private static int _insightThisBattle;

        public static ModStts._SkillForge Cfg => ForgeFormula.Cfg;

        public override void OnLoadGame()
        {
            base.OnLoadGame();
            GiveStarterEffects();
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
            if (id != null) Essence[id] = (float)Math.Round(Math.Max(0, Math.Min(Cfg.MaxEssence, value)), 2);
        }

        /// <summary>A basis of a unit ("basisBlade"...).</summary>
        public static int Basis(WorldUnitBase w, string key)
        {
            var e = EnumObject.GetEnumByVal<UnitDynPropertyEnum>(key);
            return e == null ? 0 : w?.GetDynProperty(e)?.value ?? 0;
        }

        /// <summary>Name of a basis (texts of the mod: doc_skillforge_basis_xxx).</summary>
        public static string BasisName(string key) => GameTool.LS($"doc_skillforge_{key.ToLowerInvariant()}");

        /// <summary>Quality score of a unit (insight, luck, realm).</summary>
        public static float QualityScore(WorldUnitBase w) => ForgeFormula.QualityScore(Talent(w), Luck(w), w?.GetGradeLvl() ?? 1);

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
            return ForgeFormula.UnlockChance(Talent(w), w?.GetGradeLvl() ?? 1, _castGrade, _castLevel);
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
            UITipItem.AddTip(ModTextHelper.LSF("doc_skillforge_comprehended", item.Name));
            DebugHelper.WriteLine($"Dao Insight: comprehended {path}");
        }

        /// <summary>Last effect comprehended in a battle (tests).</summary>
        public static string LastComprehended { get; private set; }

        public override void OnBattleStart(ETypeData e)
        {
            base.OnBattleStart(e);
            _seenThisBattle.Clear();
            _insightThisBattle = 0;
            ForgeBattle.Clear();
            _auraAt = Time.realtimeSinceStartup + AURA_DELAY;
        }

        /// <summary>Passive martial arts show their effects this long after the battle starts (the units are placed).</summary>
        public const float AURA_DELAY = 1.5f;
        private static float _auraAt = -1f;
        public override void OnBattleEnd(BattleEnd e)
        {
            base.OnBattleEnd(e);
            ForgeBattle.Clear();
            ForgePassives.Clear();
        }

        /// <summary>Heart arts that fire when a unit is hit / hits.</summary>
        public override void OnBattleUnitHit(UnitHit e)
        {
            base.OnBattleUnitHit(e);
            ForgePassives.OnHit(e);
        }

        /// <summary>Heart arts that fire when their unit kills.</summary>
        public override void OnBattleUnitDie(UnitDie e)
        {
            base.OnBattleUnitDie(e);
            ForgePassives.OnDie(e);
        }

        /// <summary>Heart arts that fire after a martial art of the game.</summary>
        public override void OnBattleUnitUseSkill(UnitUseSkill e)
        {
            base.OnBattleUnitUseSkill(e);
            ForgePassives.OnUse(e.unit, false);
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
            var dt = Time.deltaTime;
            if (ForgeBattle.Active.Count > 0) ForgeBattle.Update(dt);
            if (_auraAt > 0 && Time.realtimeSinceStartup >= _auraAt && GameHelper.IsInBattlle())
            {
                _auraAt = -1f;
                try { ForgePassives.Start(); } catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
            if (ForgePassives.Count > 0) ForgePassives.Update();
            Preview?.Update(dt);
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
        public string CannotForge(WorldUnitBase w, int type, IList<ForgeStage> stages, bool checkUnlocked)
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
                        return ModTextHelper.LSF("doc_skillforge_err_basis", BasisName(req.Value.Key), req.Value.Value, have);
                }
            }
            var cost = ForgeFormula.Cost(type, stages);
            if (GetEssence(w) + 0.001f < cost) return ModTextHelper.LSF("doc_skillforge_err_essence", cost.ToString("0.0"), GetEssence(w).ToString("0.0"));
            return null;
        }

        /// <summary>
        /// Makes a book of the unit: a random base of the type at the unit's realm, a quality drawn from its insight/luck,
        /// the stages and the name; Dao Essence paid; added to the bag. Null (and <paramref name="error"/>) when it cannot.
        /// </summary>
        public ForgedBook Forge(WorldUnitBase w, int type, IList<ForgeStage> stages, string name, out string error, bool checkUnlocked = true, string desc = null, ForgeBoosts boosts = null, int baseId = 0,
            ForgeTriggerEnum trigger = ForgeTriggerEnum.BattleStart, int triggerChance = 100, float triggerCooldown = 5f, int triggerValue = 0)
        {
            error = CannotForge(w, type, stages, checkUnlocked);
            if (error != null) return null;
            var grade = Math.Max(MIN_GRADE, Math.Min(MAX_GRADE, w.GetGradeLvl()));
            var level = ForgeFormula.RollQuality(QualityScore(w), _random);
            var bases = GetBaseIds((MartialType)type, grade);
            if (bases.Count == 0) { error = GameTool.LS("doc_skillforge_failed"); return null; }
            // the base chosen by the player (its icon), else a random one
            var prop = NewMartial((MartialType)type, bases.Contains(baseId) ? baseId : bases[_random.Next(bases.Count)], grade, level);
            if (prop == null) { error = GameTool.LS("doc_skillforge_failed"); return null; }
            w.AddUnitProp(prop);
            SetEssence(w, GetEssence(w) - ForgeFormula.Cost(type, stages));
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
                MartialType = type,
                Grade = grade,
                Level = level,
                CreatorId = w.GetUnitId(),
            };
            Books[book.SoleId] = book;
            DebugHelper.WriteLine($"Dao Insight: {w.GetName()} made '{book.Name}' ({(MartialType)type}, grade {grade}, level {level}, {stages.Count} stage(s)) {book.SoleId}");
            return book;
        }

        /// <summary>
        /// A new martial art as the game makes its rewards: values [baseID, grade, prefix ids..., -1, prefix values...],
        /// the prefixes drawn by the game for the quality <paramref name="level"/> (RewardTool.RandomPrefixLevel).
        /// </summary>
        public static DataProps.PropsData NewMartial(MartialType type, int baseId, int grade, int level)
        {
            var seed = new RandomSeedData();
            seed.seed = _random.Next(1, int.MaxValue);
            var prefixes = RewardTool.RandomPrefixLevel(type, 0, baseId, grade, level, seed);
            var values = new List<int> { baseId, grade };
            if (prefixes != null)
                values.AddRange(prefixes.ToArray());
            return DataProps.PropsData.NewMartial(type, values.ToArray());
        }

        /// <summary>
        /// Ids of the martial arts of a type the player can get (BattleSkillAttack with a class: type 1/2 attack (left),
        /// 3 spell (right), 4 ultimate; BattleStepBase for a step) that exist at the realm <paramref name="grade"/>.
        /// </summary>
        public static List<int> GetBaseIds(MartialType type, int grade)
        {
            if (type == MartialType.Ability)
                return g.conf.battleAbilityBase._allConfList.ToArray()
                    .Where(x => x.name != "0" && x.className != null && x.className.Length > 0 && x.className[0] > 0)
                    .Where(x => x.gradeMin <= grade && grade <= x.gradeMax)
                    .Select(x => x.id).ToList();
            if (type == MartialType.Step)
                return g.conf.battleStepBase._allConfList.ToArray()
                    .Where(x => x.gradeMin <= grade && grade <= x.gradeMax)
                    .Select(x => x.id).ToList();
            int[] attackTypes;
            switch (type)
            {
                case MartialType.SkillLeft: attackTypes = new[] { 1, 2 }; break;
                case MartialType.SkillRight: attackTypes = new[] { 3 }; break;
                case MartialType.Ultimate: attackTypes = new[] { 4 }; break;
                default: return new List<int>();
            }
            return g.conf.battleSkillAttack._allConfList.ToArray()
                .Where(x => x.className != "0" && x.name != "0" && attackTypes.Contains(x.type))
                .Where(x => x.gradeMin <= grade && grade <= x.gradeMax)
                .Select(x => x.id).ToList();
        }

        /// <summary>The default name of a stage: element + pattern + kind words.</summary>
        public static string DefaultName(EffectCatalogItem e, ForgePatternEnum pattern, int type)
        {
            var k = ForgeFormula.NameKeys(e, pattern, type);
            return ModTextHelper.LSF("doc_skillforge_name", GameTool.LS(k[0]), GameTool.LS(k[1]), GameTool.LS(k[2]));
        }

        // ------------------------------------------------------------------ yearly

        /// <summary>Dao Essence back for every unit that has used some; NPCs may create a martial art.</summary>
        public override void OnYearly()
        {
            base.OnYearly();
            foreach (var id in Essence.Keys.ToList())
            {
                var w = g.world.unit.GetUnit(id);
                if (w == null || w.isDie) { if (id != PlayerId) Essence.Remove(id); continue; }
                SetEssence(w, Essence[id] + ForgeFormula.YearlyEssence(Talent(w)));
            }
            NpcsCreate();
        }

        /// <summary>Martial arts created by NPCs this year (tests).</summary>
        public static int NpcCreatedLastYear { get; private set; }

        /// <summary>Every NPC alive: a small chance (insight) to create an attack martial art, learn and use it.</summary>
        public void NpcsCreate(float chanceFactor = 1f)
        {
            NpcCreatedLastYear = 0;
            var units = ModMain.Store?.WUnits;
            if (units == null) return;
            var npcBooks = Books.Values.Count(x => x.CreatorId != PlayerId && x.SourceId == null);
            foreach (var w in units)
            {
                if (npcBooks >= Cfg.NpcMaxBooks) break;
                if (w == null || w.isDie || w.IsPlayer()) continue;
                if (_random.NextDouble() >= ForgeFormula.NpcChance(Talent(w)) * chanceFactor) continue;
                if (NpcCreate(w) != null) { npcBooks++; NpcCreatedLastYear++; NpcCreated++; }
            }
            if (NpcCreatedLastYear > 0)
                DebugHelper.WriteLine($"Dao Insight: {NpcCreatedLastYear} NPC martial art(s) this year");
        }

        /// <summary>
        /// An NPC creates an attack martial art from a random effect (NPCs know every effect), learns it and puts it in its slot.
        /// </summary>
        public ForgedBook NpcCreate(WorldUnitBase w)
        {
            var pool = EffectCatalogHelper.All.Where(x => x.Kind == "Skill" && !x.Loop && x.DurationMs > 0 && EffectCatalogHelper.IsForgeable(x)
                && x.Usage.Any(u => u == "projectile" || u == "hit" || u == "explosion" || u == "slash" || u == "aoe")).ToList();
            if (pool.Count == 0) return null;
            var e = pool[_random.Next(pool.Count)];
            var pattern = ForgeFormula.AllowedPatterns(e).First();
            var type = _random.NextDouble() < 0.7 ? ForgeFormula.SKILL_LEFT : ForgeFormula.SKILL_RIGHT;
            var stage = ForgeFormula.DefaultStage(e, pattern);
            var book = Forge(w, type, new List<ForgeStage> { stage }, DefaultName(e, pattern, type), out _, false);
            if (book == null) return null;
            var prop = w.GetUnitProps().FirstOrDefault(x => x.soleID == book.SoleId);
            var learnt = prop == null ? null : w.data.unitData.StudyActionMartialProp(prop);
            if (learnt?.data != null)
            {
                if (type == ForgeFormula.SKILL_LEFT && (string.IsNullOrEmpty(w.data.unitData.skillLeft) || _random.NextDouble() < 0.5))
                    w.data.unitData.skillLeft = learnt.data.soleID;
                if (type == ForgeFormula.SKILL_RIGHT && (string.IsNullOrEmpty(w.data.unitData.skillRight) || _random.NextDouble() < 0.5))
                    w.data.unitData.skillRight = learnt.data.soleID;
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
            ui.IsAutoUpdate = true;
        }

        /// <summary>"Arts Fusion" or "Arts Fusion (63/100)" while it is locked.</summary>
        public string FusionLabel() => FusionUnlocked ? GameTool.LS("doc_skillforge_fusion_button")
            : ModTextHelper.LSF("doc_skillforge_fusion_locked_button", Math.Min(Insight, Cfg.FusionInsightNeeded), Cfg.FusionInsightNeeded);
    }
}
