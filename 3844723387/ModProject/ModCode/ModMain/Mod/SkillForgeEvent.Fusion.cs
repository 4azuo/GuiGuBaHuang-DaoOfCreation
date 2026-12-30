using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_rLvJjS.Mod
{
    /// <summary>
    /// Arts Fusion (Hợp Pháp): two forged martial arts of a kind owned by the player (in the bag or learnt) become one with
    /// the stages of both (MaxStages at most), the highest realm and quality (+1 by chance), FusionDamageBonus; Dao
    /// Essence FusionCost. Opened when the comprehension points and the realm are enough, by a story (drama).
    /// The window has 3 steps: ① the first martial art, ② the second (same kind), ③ the fused cast, name, description, Fuse.
    /// </summary>
    public partial class SkillForgeEvent
    {
        public static UICustom1 FusionWindow { get; private set; }
        /// <summary>Books chosen (0-2 soleIDs, in click order).</summary>
        public static List<string> FusionPicks { get; } = new List<string>();
        public const int FUSION_ROWS = 12;

        private static UIItemText _fusionText, _fusionPicked, _fusionEssence, _fusionNameLabel, _fusionDescLabel;
        private static UIItemInput _fusionName, _fusionDesc;
        private static UIItemButton _fusionNext, _fusionBack, _fusionDo;
        /// <summary>The steps, left of the window.</summary>
        public static UISideRail FusionRail { get; private set; }
        /// <summary>Step of the window (1: first art, 2: second art, 3: fuse).</summary>
        public static int FusionStep { get; private set; } = 1;
        /// <summary>The learnt forged martial arts and the rows shown by the step.</summary>
        private static List<KeyValuePair<DataProps.PropsData, ForgedBook>> _fusionAll = new List<KeyValuePair<DataProps.PropsData, ForgedBook>>();
        private static readonly List<UIItemButton> _fusionRows = new List<UIItemButton>();
        /// <summary>Detail line under each row (kind, realm, quality, training).</summary>
        private static readonly List<UIItemText> _fusionDetails = new List<UIItemText>();
        /// <summary>Game icons of the martial arts of the list (one container per row).</summary>
        private static readonly List<GameObject> _fusionIcons = new List<GameObject>();
        private static float _fl, _fr, _ft, _fb;
        private static List<KeyValuePair<DataProps.PropsData, ForgedBook>> _fusionList = new List<KeyValuePair<DataProps.PropsData, ForgedBook>>();
        private static bool _storyAsked;

        // ------------------------------------------------------------------ unlock

        /// <summary>Comprehension points and realm are enough.</summary>
        public bool FusionReady() => Insight >= Cfg.FusionInsightNeeded && (g.world.playerUnit?.GetGradeLvl() ?? 0) >= Cfg.FusionMinGrade;

        /// <summary>On the map, once a game: the story that opens Arts Fusion when it is ready.</summary>
        public static void CheckFusionStory()
        {
            if (Instance == null || Instance.FusionUnlocked || _storyAsked || !Instance.FusionReady()) return;
            // the map quiet (ModLib 2.3.17: not under the loading window of a battle's end either, where a drama is lost)
            if (!GameHelper.IsMapIdle()) return;
            OpenFusionStory();
        }

        /// <summary>The story of Arts Fusion; its option opens the feature.</summary>
        public static void OpenFusionStory()
        {
            _storyAsked = true;
            DramaHelper.OpenDrama1(GameTool.LS("doc_skillforge_story"), new List<string> { GameTool.LS("doc_skillforge_story_opt") }, opt =>
            {
                if (Instance == null) return;
                Instance.FusionUnlocked = true;
                UITipItem.AddTip(GameTool.LS("doc_skillforge_fusion_opened"));
                DebugHelper.WriteLine("Dao Insight: Arts Fusion opened");
            });
        }

        // ------------------------------------------------------------------ books owned

        /// <summary>
        /// Forged martial arts the unit has learnt (a book disappears when it is learnt: only learnt martial arts can be
        /// fused).
        /// </summary>
        public List<KeyValuePair<DataProps.PropsData, ForgedBook>> OwnedBooks(WorldUnitBase w)
        {
            var rs = new List<KeyValuePair<DataProps.PropsData, ForgedBook>>();
            if (w == null) return rs;
            foreach (var kv in w.data.unitData.allActionMartial)
            {
                var p = kv.Value?.data;
                if (p != null && Books.TryGetValue(p.soleID, out var b) && rs.All(x => x.Key.soleID != p.soleID))
                    rs.Add(new KeyValuePair<DataProps.PropsData, ForgedBook>(p, b));
            }
            return rs;
        }

        /// <summary>Highest training (mastery) level of the game (BattleSkillMastery), or FusionMastery when set.</summary>
        public static int MaxMastery => Cfg.FusionMastery > 0 ? Cfg.FusionMastery : g.conf.battleSkillMastery._allConfList.ToArray().Max(x => x.id);

        /// <summary>
        /// Highest training level a learnt martial art can reach: quality + realm of the martial art + 1, at most the highest
        /// of the game (measured: realm 1 quality 6 -> VIII, realm 3 quality 6 -> X, same for every kind; FusionMastery
        /// overrides it when set).
        /// </summary>
        public static int MaxMasteryOf(WorldUnitBase w, string soleId)
        {
            if (Cfg.FusionMastery > 0) return Cfg.FusionMastery;
            var top = g.conf.battleSkillMastery._allConfList.ToArray().Max(x => x.id);
            var m = w?.data?.unitData?.GetActionMartial(soleId)?.data?.To<DataProps.MartialData>();
            if (m == null) return top;
            return Math.Min(top, (m.martialInfo?.level ?? 1) + m.grade + 1);
        }

        /// <summary>Training level of a learnt martial art of the unit (0: not learnt).</summary>
        public static int Mastery(WorldUnitBase w, string soleId)
        {
            var am = w?.data?.unitData?.GetActionMartial(soleId);
            return am == null ? 0 : am.masteryItem?.id ?? 1;
        }

        /// <summary>Why these two books cannot be fused now (null: they can).</summary>
        public string CannotFuse(WorldUnitBase w, string a, string b)
        {
            if (!FusionUnlocked) return GameTool.LS("doc_skillforge_fusion_locked");
            var owned = OwnedBooks(w);
            var ba = owned.FirstOrDefault(x => x.Value.SoleId == a).Value;
            var bb = owned.FirstOrDefault(x => x.Value.SoleId == b).Value;
            if (ba == null || bb == null || a == b) return GameTool.LS("doc_skillforge_fusion_pick2");
            if (ba.MartialType != bb.MartialType) return GameTool.LS("doc_skillforge_fusion_same_kind");
            if (Mastery(w, a) < MaxMasteryOf(w, a) || Mastery(w, b) < MaxMasteryOf(w, b)) return GameTool.LS("doc_skillforge_fusion_mastery");
            if (ba.Stages.Count + bb.Stages.Count > Math.Max(1, Cfg.MaxStages)) return LocalTextHelper.LSF("doc_skillforge_fusion_too_many", ba.Stages.Count + bb.Stages.Count, Cfg.MaxStages);
            // the choices of both must work together (Bound of one, Desperation of the other; the MP of both...)
            var conflict = ConflictText(ba.MartialType, FusedStages(ba, bb), ForgeFormula.IsAttack(ba.MartialType) ? FusedBoosts(ba, bb) : null, FusedFlaws(ba, bb),
                ba.Trigger, ba.TriggerValue, FusedMpPercent(ba, bb));
            if (conflict != null) return conflict;
            var cost = FusionEssence(ba, bb);
            if (GetEssence(w) + 0.001f < cost) return LocalTextHelper.LSF("doc_skillforge_err_essence", cost.ToString("0.0"), GetEssence(w).ToString("0.0"));
            // the fused art may need at most the player's insight
            var points = FusedPoints(ba, bb);
            var limit = ForgeFormula.PointsLimit(Talent(w));
            if (points > limit + 0.001f) return LocalTextHelper.LSF("doc_skillforge_err_points", points.ToString("0.#"), limit.ToString("0.#"));
            return null;
        }

        /// <summary>Creation points of the fusion of two books (stages of both, power options of the first, flaws of both).</summary>
        public static float FusedPoints(ForgedBook a, ForgedBook b) =>
            ForgeFormula.Points(a.MartialType, FusedStages(a, b), FusedBoosts(a, b), FusedFlaws(a, b), a.TriggerChance, a.TriggerCooldown, a.Trigger, a.TriggerValue);

        /// <summary>The power options of a fusion: the higher of each of the two.</summary>
        public static ForgeBoosts FusedBoosts(ForgedBook a, ForgedBook b)
        {
            var x = a.Boosts ?? new ForgeBoosts();
            var y = b.Boosts ?? new ForgeBoosts();
            return new ForgeBoosts
            {
                MpPercent = Math.Max(x.MpPercent, y.MpPercent),
                HpPercent = Math.Max(x.HpPercent, y.HpPercent),
                ExtraDelayMs = Math.Max(x.ExtraDelayMs, y.ExtraDelayMs),
                CooldownMul = Math.Max(x.CooldownMul, y.CooldownMul),
                Desperate = x.Desperate || y.Desperate,
            };
        }

        /// <summary>Realm of a fusion: the mean of the two (rounded up at .5).</summary>
        public static int FusedGrade(ForgedBook a, ForgedBook b) => (int)Math.Round((a.Grade + b.Grade) / 2.0, MidpointRounding.AwayFromZero);

        /// <summary>Quality of a fusion before its chance of +1: the mean of the two (rounded up at .5).</summary>
        public static int FusedLevel(ForgedBook a, ForgedBook b) => (int)Math.Round((a.Level + b.Level) / 2.0, MidpointRounding.AwayFromZero);

        /// <summary>MP % of the max spent beyond the options: both sources' + FusionMpPercent.</summary>
        public static int FusedMpPercent(ForgedBook a, ForgedBook b) => a.ExtraMpPercent + b.ExtraMpPercent + Math.Max(0, Cfg.FusionMpPercent);

        /// <summary>Cooldown of a fusion: the longest of the two x FusionCooldownMul.</summary>
        public static float FusedCooldownSec(ForgedBook a, ForgedBook b) =>
            (float)Math.Round(Math.Max(ForgeFormula.BookCooldown(a), ForgeFormula.BookCooldown(b)) * Math.Max(1f, Cfg.FusionCooldownMul), 1);

        /// <summary>Dao Essence of a fusion: the price of the fused art (its stages, statuses, flaws) x FusionEssenceFactor, at least FusionCost.</summary>
        public static float FusionEssence(ForgedBook a, ForgedBook b) =>
            (float)Math.Round(Math.Max(Cfg.FusionCost, ForgeFormula.Cost(a.MartialType, FusedStages(a, b), FusedFlaws(a, b), a.Trigger, a.TriggerValue) * Cfg.FusionEssenceFactor), 1);

        /// <summary>The flaws of a fusion: those of both.</summary>
        public static List<ForgeFlawEnum> FusedFlaws(ForgedBook a, ForgedBook b) =>
            (a.Flaws ?? new List<ForgeFlawEnum>()).Concat(b.Flaws ?? new List<ForgeFlawEnum>()).Distinct().ToList();

        /// <summary>Step 3: the condition of each stage after the first (index 0 = stage 2).</summary>
        public static List<ForgeConditionEnum> FusionConditions { get; } = new List<ForgeConditionEnum>();

        /// <summary>The stages of a fusion: both, MaxStages at most.</summary>
        public static List<ForgeStage> FusedStages(ForgedBook a, ForgedBook b, IList<ForgeConditionEnum> conditions = null)
        {
            var rs = a.Stages.Concat(b.Stages).Take(Math.Max(1, Cfg.MaxStages)).Select(x => x.Clone()).ToList();
            rs[0].Condition = ForgeConditionEnum.Always;
            // the conditions chosen in step 3 (else those the stages had)
            if (conditions != null)
                for (var i = 1; i < rs.Count; i++)
                    rs[i].Condition = i - 1 < conditions.Count ? conditions[i - 1] : ForgeConditionEnum.Always;
            // "the previous stage hit" after a stage that never hits: always skipped - played always instead
            for (var i = 1; i < rs.Count; i++)
                if (rs[i].Condition == ForgeConditionEnum.PrevHit && !ForgeFormula.PrevHitAllowed(rs, i)) rs[i].Condition = ForgeConditionEnum.Always;
            return rs;
        }

        /// <summary>Fuses two books of the unit: both removed, the new one in the bag. Null (and <paramref name="error"/>) when it cannot.</summary>
        public ForgedBook Fuse(WorldUnitBase w, string a, string b, string name, out string error, string desc = null, IList<ForgeConditionEnum> conditions = null, int baseId = 0)
        {
            error = CannotFuse(w, a, b);
            if (error != null) return null;
            var owned = OwnedBooks(w);
            var pa = owned.First(x => x.Value.SoleId == a);
            var pb = owned.First(x => x.Value.SoleId == b);
            var ba = pa.Value;
            var bb = pb.Value;
            // realm and quality: the mean of the two; a chance of +1 (insight, luck, realm, flaws, insight left unused)
            var grade = Math.Max(MIN_GRADE, Math.Min(MAX_GRADE, FusedGrade(ba, bb)));
            var mean = FusedLevel(ba, bb);
            var flaws = FusedFlaws(ba, bb);
            var score = QualityScore(w) + ForgeFormula.FlawQuality(flaws, ba.MartialType, FusedStages(ba, bb), ba.Trigger, ba.TriggerValue) + ForgeFormula.LeftoverQuality(FusedPoints(ba, bb), ForgeFormula.PointsLimit(Talent(w)));
            var level = Math.Min(MAX_LEVEL, mean + (ForgeFormula.RollQuality(score, _random) > mean ? 1 : 0));
            var type = (MartialType)ba.MartialType;
            // the base chosen (its icon) when it exists at the realm, else the base of the first
            var bases = SkillHelper.GetMartialBaseIds(type, grade);
            if (!bases.Contains(baseId)) baseId = pa.Key.To<DataProps.MartialData>()?.baseID ?? 0;
            if (baseId <= 0) baseId = bases.FirstOrDefault();
            var cost = FusionEssence(ba, bb);
            var prop = SkillHelper.NewMartial(type, baseId, grade, level);
            if (prop == null) { error = GameTool.LS("doc_skillforge_failed"); return null; }
            RemoveMartial(w, a);
            RemoveMartial(w, b);
            // the fused martial art is learnt at once (its sources were learnt): see below
            w.AddUnitProp(prop);
            SetEssence(w, GetEssence(w) - cost);
            var book = new ForgedBook
            {
                SoleId = prop.soleID,
                Name = string.IsNullOrWhiteSpace(name) ? ba.Name : name.Trim(),
                Desc = string.IsNullOrWhiteSpace(desc) ? null : desc.Trim(),
                Stages = FusedStages(ba, bb, conditions),
                Flaws = flaws,
                Boosts = FusedBoosts(ba, bb),
                ExtraMpPercent = FusedMpPercent(ba, bb),
                FusedCooldown = FusedCooldownSec(ba, bb),
                Trigger = ba.Trigger,
                TriggerChance = ba.TriggerChance,
                TriggerCooldown = ba.TriggerCooldown,
                TriggerValue = ba.TriggerValue,
                MartialType = ba.MartialType,
                Grade = grade,
                Level = level,
                CreatorId = w.GetUnitId(),
                Fused = true,
            };
            Books[book.SoleId] = book;
            var learnt = w.data.unitData.StudyActionMartialProp(prop);
            if (learnt?.data == null) DebugHelper.WriteLine($"Dao Insight: fusion {book.SoleId} not learnt");
            DebugHelper.WriteLine($"Dao Insight: fusion {a} + {b} -> '{book.Name}' {book.SoleId} ({book.Stages.Count} stages, grade {grade}, level {level})");
            return book;
        }

        /// <summary>A martial art removed from the unit (bag or learnt, unequipped) and from the books.</summary>
        private void RemoveMartial(WorldUnitBase w, string soleId)
        {
            var d = w.data.unitData;
            // written with the GC write barrier (ModLib Il2CppWriteHelper: a plain set can leave a collected string in the saved data)
            if (d.skillLeft == soleId) Il2CppWriteHelper.SetField(d, "skillLeft", "");
            if (d.skillRight == soleId) Il2CppWriteHelper.SetField(d, "skillRight", "");
            if (d.step == soleId) Il2CppWriteHelper.SetField(d, "step", "");
            if (d.ultimate == soleId) Il2CppWriteHelper.SetField(d, "ultimate", "");
            var slots = d.abilitys;
            if (slots != null)
                for (var i = 0; i < slots.Length; i++)
                    if (slots[i] == soleId) Il2CppWriteHelper.SetItem(slots, i, "");
            if (d.GetActionMartial(soleId) != null) d.DelActionMartial(soleId);
            if (w.GetUnitProps().Any(x => x.soleID == soleId)) w.RemoveUnitProp(soleId);
            Books.Remove(soleId);
        }

        // ------------------------------------------------------------------ window

        public const float FUSION_ROW = 60f;
        /// <summary>Scale of the game icons of the list (UIIconTool.CreateMartialSkillIcon size).</summary>
        public const float ICON_SCALE = 0.45f;

        /// <summary>Opens Arts Fusion: the story when it is ready, the requirements while it is locked.</summary>
        public static void OpenFusion()
        {
            if (Instance == null) return;
            if (!Instance.FusionUnlocked)
            {
                if (Instance.FusionReady()) { OpenFusionStory(); return; }
                g.ui.MsgBox(GameTool.LS("doc_skillforge_fusion_title"), LocalTextHelper.LSF("doc_skillforge_fusion_requirements",
                    Instance.Insight, Cfg.FusionInsightNeeded, Cfg.FusionMinGrade, g.world.playerUnit.GetGradeLvl()));
                return;
            }
            CloseWindow();
            CloseFusion();
            // a UITextInfoLong of the game: made once no other one is open (it would get these texts over its own)
            UICustom1.WhenFree(BuildFusion);
        }

        /// <summary>The Arts Fusion window made and filled (UICustom1.WhenFree: no other UITextInfoLong open).</summary>
        private static void BuildFusion()
        {
            var ui = FusionWindow = new UICustom1(GameTool.LS("doc_skillforge_fusion_title"), GameTool.LS("doc_skillforge_close"), CloseFusion);
            _fl = ui.Columns[ui.FirstCol];
            _fr = ui.Columns[ui.LastCol];
            _ft = ui.Rows[ui.FirstRow] + ForgeLook.TOP_UP;
            _fb = ui.Rows[ui.LastRow];
            FusionPicks.Clear();
            FusionConditions.Clear();
            _fusionRows.Clear();
            _fusionDetails.Clear();
            _fusionAll = Instance.OwnedBooks(g.world.playerUnit);

            // the steps in a rail left of the window, Dao Essence at the top right (the line of the title)
            FusionRail = ForgeLook.Rail(ui, GameTool.LS("doc_skillforge_fusion_title"), Enumerable.Range(1, 3).Select(i => GameTool.LS($"doc_skillforge_fstep{i}")), i => ShowFusionStep(i + 1));
            _fusionEssence = ui.AddText(_fr - 182f, _ft + ForgeLook.HEAD_Y, "");
            _fusionEssence.Align(TextAnchor.MiddleRight).Format(Color.black, 15);
            _fusionEssence.Item.Size(300f, 34f);

            _fusionHelp.Clear();
            FusionHelp(ui, "essence", _fr - 12f, _ft + ForgeLook.HEAD_Y);
            FusionHelp(ui, "fusion", (_fl + _fr) / 2f + 142f, _ft + ForgeLook.HEAD_Y);
            FusionHelp(ui, "icon", _fl + COL_B + 70f + FUSION_ICONS * 62f + 48f, _ft + BAND_Y);
            // the cards under the columns: steps 1-2 (list, art), step 3 (stages, fused art)
            _fusionPickCards = new[]
            {
                ForgeLook.Card(ui, _fl, _ft - 20f, 380f, _ft - 20f - (_fb + 68f)),
                ForgeLook.Card(ui, _fr - 362f, _ft - 20f, 362f, _ft - 20f - (_fb + 68f)),
            };
            _fusionStepCards = AddPanelCard(ui, _fl + COL_A + 2f, _ft + PANEL_TOP, COL_A_W - 8f)
                .Concat(AddPanelCard(ui, _fl + COL_C, _ft + PANEL_TOP, _fr - _fl - COL_C)).ToArray();
            FusionHelp(ui, "condition", _fl + COL_A + COL_A_W - 28f, _ft + PANEL_TOP);
            FusionHelp(ui, "fused", _fr - 20f, _ft + PANEL_TOP);
            // the list: a flat row for each art, its game icon at the left, its name, its details under it
            var hint = ui.AddText(_fl + 190f, _ft - 38f, "");
            hint.Align(TextAnchor.MiddleCenter).Format(new Color(0.35f, 0.24f, 0.13f), 12);
            hint.Item.Size(364f, 28f);
            hint.Set(LocalTextHelper.LSF("doc_skillforge_fusion_hint", "-"));
            _fusionPicked = hint;
            _fusionRowGlow = UIGlowHelper.Add(ui, 310f, 38f);
            for (var i = 0; i < FUSION_ROWS; i++)
            {
                var index = i;
                var y = _ft - 85f - i * FUSION_ROW;
                if (y < _fb + 90f) break;
                var row = ForgeLook.Flat(ui.AddButton(_fl + 190f, y, () => Pick(index), ""), 360f, FUSION_ROW - 6f, false, 52f);
                // the name in the upper half of the row
                row.ButtonLabel.rectTransform.sizeDelta = new Vector2(row.ButtonLabel.rectTransform.sizeDelta.x, 28f);
                row.ButtonLabel.rectTransform.anchoredPosition += new Vector2(0f, 10f);
                _fusionRows.Add(row);
                var detail = ui.AddText(_fl + 217f, y - 14f, "");
                detail.Item.raycastTarget = false;
                detail.Align(TextAnchor.MiddleLeft).Format(new Color(0.35f, 0.24f, 0.13f), 12);
                detail.Item.Size(286f, 20f);
                _fusionDetails.Add(detail);
            }
            Preview = new EffectPreview(ui.UI.canvas.transform, new Vector2(_fl + 608f, _ft - 240f), 430f);
            _fusionText = ui.AddText(_fr - 181f, (_ft - 34f + _fb + 74f) / 2f, "");
            _fusionText.Align(TextAnchor.UpperLeft, VerticalWrapMode.Truncate, HorizontalWrapMode.Wrap).Format(Color.black, 14);
            _fusionText.Item.Size(342f, _ft - 34f - (_fb + 74f));

            // step 3 (as page 4 of Dao Insight): column A the stages, name, description; B the preview; C the fused art;
            // the band under B-C: the icon (base art) of the fused art (those that suit its effects), the notice
            var brown = new Color(0.35f, 0.24f, 0.13f);
            _fusionResultTitle = AddPanelTitle(ui, _fl + COL_C, _ft + PANEL_TOP, _fr - _fl - COL_C, "diejiacengshu", "doc_skillforge_panel_fused");
            _fusionResult = AddPanelText(ui, _fl + COL_C, _ft + PANEL_TOP - 24f, _fr - _fl - COL_C - 8f, PANEL_H);
            _fusionIconFrame = AddIconFrame(ui, _fl + COL_B, _ft + BAND_Y, FUSION_ICONS);
            _fusionIconGlow = UIGlowHelper.Add(ui);
            _fusionIconText = ui.AddText(_fl + COL_B + 300f, _ft + BAND_Y, "");
            _fusionIconText.Align(TextAnchor.MiddleLeft).Format(brown, 14);
            _fusionIconText.Item.Size(600f, 26f);
            var iconsY = _ft + BAND_Y - 42f;
            _fusionIconPrev = ui.AddButton(_fl + COL_B + 20f, iconsY, () => ShowFusionIcons(_fusionIconPage - 1), "<").Size(32f, 52f).Align(TextAnchor.MiddleCenter);
            _fusionIconButtons.Clear();
            _fusionIconImages.Clear();
            for (var i = 0; i < FUSION_ICONS; i++)
            {
                var index = i;
                var x = _fl + COL_B + 70f + i * 62f;
                _fusionIconButtons.Add(ui.AddButton(x, iconsY, () => ClickFusionIcon(index), "").Size(56f, 56f));
                var img = ui.AddImage(x, iconsY, null).Size(46f, 46f);
                img.Item.raycastTarget = false;
                _fusionIconImages.Add(img);
            }
            _fusionIconNext = ui.AddButton(_fl + COL_B + 70f + FUSION_ICONS * 62f - 12f, iconsY, () => ShowFusionIcons(_fusionIconPage + 1), ">").Size(32f, 52f).Align(TextAnchor.MiddleCenter);
            _fusionNotice = AddPanelText(ui, _fl + COL_B + 5f, iconsY - 34f, 70f + FUSION_ICONS * 62f + 10f, 64f, 14);

            // column A: each stage (the icon of its source A / B, its line, its numbers), its condition under it (after the first)
            _stageIcons.Clear();
            _condLabels.Clear();
            _condSelects.Clear();
            _stageTexts.Clear();
            var conds = CONDITIONS.Select(ForgeUIHelper.ConditionText).ToArray();
            _stagesTitle = AddPanelTitle(ui, _fl + COL_A, _ft + PANEL_TOP, COL_A_W, "diejiacengshu", "doc_skillforge_stages");
            for (var i = 0; i < Math.Max(1, Cfg.MaxStages); i++)
            {
                var y = StageY(i);
                var img = ui.AddImage(_fl + COL_A + 16f, y - 8f, null).Size(30f, 30f);
                img.Item.raycastTarget = false;
                _stageIcons.Add(img);
                var st = AddPanelText(ui, _fl + COL_A + 38f, y + 8f, COL_A_W - 38f, 40f, 13);
                _stageTexts.Add(st);
            }
            for (var i = 0; i < Math.Max(1, Cfg.MaxStages) - 1; i++)
            {
                var index = i;
                // under the lines of stage i + 2
                var y = StageY(i + 1) - 56f;
                var label = ui.AddText(_fl + COL_A + 85f, y, "");
                label.Align(TextAnchor.MiddleRight).Format(brown, 13);
                label.Item.Size(110f, 28f);
                label.Set($"{ForgeUIHelper.Icon("zhandouxiaoguo")} {GameTool.LS("doc_skillforge_cond_label")}");
                var sel = ui.AddSelect(_fl + COL_A + 265f, y, conds, 0).Size(250f, 28f);
                sel.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => SetFusionCondition(index, (int)v)) });
                _condLabels.Add(label);
                _condSelects.Add(sel);
            }

            // column A, under the stages: name, description (as page 4)
            var nameY = _ft + PANEL_TOP - PREVIEW_SIZE - 32f;
            _fusionNameLabel = ui.AddText(_fl + COL_A + 45f, nameY, "");
            _fusionNameLabel.Align(TextAnchor.MiddleRight).Format(brown, 14);
            _fusionNameLabel.Item.Size(90f, 30f);
            _fusionNameLabel.Set($"{ForgeUIHelper.Icon("shengwang")} {GameTool.LS("doc_skillforge_name_label")}");
            _fusionName = ui.AddInput(_fl + COL_A + 245f, nameY, "").Size(290f, 30f);
            _fusionDescLabel = ui.AddText(_fl + COL_A + 45f, nameY - 38f, "");
            _fusionDescLabel.Align(TextAnchor.MiddleRight).Format(brown, 14);
            _fusionDescLabel.Item.Size(90f, 30f);
            _fusionDescLabel.Set($"{ForgeUIHelper.Icon("citiaoqianzhui_2")} {GameTool.LS("doc_skillforge_desc_label")}");
            _fusionDesc = ui.AddInput(_fl + COL_A + 245f, nameY - 88f, "").Size(290f, 116f);
            _fusionDesc.Item.lineType = UnityEngine.UI.InputField.LineType.MultiLineNewline;
            _fusionDesc.Item.characterLimit = 300;
            _fusionDesc.Item.textComponent.alignment = TextAnchor.UpperLeft;
            _fusionDesc.Item.textComponent.horizontalOverflow = HorizontalWrapMode.Wrap;

            _fusionBack = ui.AddButton(_fl + 110f, _fb + 40f, () => ShowFusionStep(FusionStep - 1), GameTool.LS("doc_skillforge_fusion_back")).Size(200f, 38f).Align(TextAnchor.MiddleCenter);
            _fusionNext = ui.AddButton(_fr - 110f, _fb + 40f, () => ShowFusionStep(FusionStep + 1), GameTool.LS("doc_skillforge_fusion_next")).Size(200f, 38f).Align(TextAnchor.MiddleCenter);
            _fusionNext.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => FusionPicks.Count >= FusionStep) });
            _fusionDo = ui.AddButton(_fr - 120f, _fb + 40f, () => ClickFuse(), GameTool.LS("doc_skillforge_fusion_do")).Size(220f, 40f).Align(TextAnchor.MiddleCenter);
            _fusionDo.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => FusionPicks.Count == 2 && Instance?.CannotFuse(g.world.playerUnit, FusionPicks[0], FusionPicks[1]) == null) });
            ui.IsAutoUpdate = true;
            ShowFusionStep(1);
            ForgeLook.Theme(WindowTheme.Cultivation);
        }

        private static readonly ForgeConditionEnum[] CONDITIONS = (ForgeConditionEnum[])System.Enum.GetValues(typeof(ForgeConditionEnum));
        private static readonly List<UIItemText> _condLabels = new List<UIItemText>();
        private static readonly List<UIItemSelect> _condSelects = new List<UIItemSelect>();
        private static readonly List<UIItemText> _stageTexts = new List<UIItemText>();
        private static UIItemText _stagesTitle;
        private static bool _condLoading;

        public const int FUSION_ICONS = 8;
        private static UIItemText _fusionResultTitle, _fusionResult, _fusionNotice;
        private static UIItemImage[] _fusionIconFrame = new UIItemImage[0];
        private static UIItemImage _fusionIconGlow, _fusionRowGlow;
        private static UIItemImage[] _fusionPickCards = new UIItemImage[0], _fusionStepCards = new UIItemImage[0];

        /// <summary>y of the line of stage <paramref name="i"/> (step 3, column A): 78 apart, a condition under each after the first.</summary>
        private static float StageY(int i) => _ft + PANEL_TOP - 40f - i * 80f;
        private static readonly List<UIItemButton> _fusionIconButtons = new List<UIItemButton>();
        private static readonly List<UIItemImage> _fusionIconImages = new List<UIItemImage>();
        private static readonly List<UIItemImage> _stageIcons = new List<UIItemImage>();
        private static UIItemText _fusionIconText;
        private static UIItemButton _fusionIconPrev, _fusionIconNext;
        private static int _fusionIconPage;
        /// <summary>Step 3: the bases offered (their icons suit the effects of the stages), the base chosen (0: the first art's).</summary>
        public static List<int> FusionIconBases { get; private set; } = new List<int>();
        public static int FusionBaseId { get; private set; }

        /// <summary>The base art of a learnt forged art.</summary>
        public static int BaseOf(string soleId) => _fusionAll.FirstOrDefault(x => x.Value.SoleId == soleId).Key?.To<DataProps.MartialData>()?.baseID ?? 0;

        /// <summary>The skill icon of a learnt forged art (its base).</summary>
        private static Sprite SourceIcon(string soleId)
        {
            var b = Book(soleId);
            return b == null ? null : SkillIcon(BaseOf(soleId), b.MartialType, b.Level);
        }

        /// <summary>The bases of the kind at the realm of the fusion that suit its effects (SuitedBases); the first art's base chosen by default.</summary>
        private static void LoadFusionIcons()
        {
            var a = Book(FusionPicks[0]);
            var b = Book(FusionPicks[1]);
            if (a == null || b == null) return;
            var grade = Math.Max(MIN_GRADE, Math.Min(MAX_GRADE, FusedGrade(a, b)));
            FusionIconBases = SuitedBases(SkillHelper.GetMartialBaseIds((MartialType)a.MartialType, grade), a.MartialType,
                a.Stages.Concat(b.Stages).Select(s => EffectCatalogHelper.Find(s.EffectPath)).ToList());
            var baseA = BaseOf(a.SoleId);
            if (FusionBaseId == 0 || !FusionIconBases.Contains(FusionBaseId)) FusionBaseId = FusionIconBases.Contains(baseA) ? baseA : FusionIconBases.FirstOrDefault();
            ShowFusionIcons(Math.Max(0, FusionIconBases.IndexOf(FusionBaseId)) / FUSION_ICONS);
        }

        private static void ShowFusionIcons(int page)
        {
            var a = FusionPicks.Count > 0 ? Book(FusionPicks[0]) : null;
            if (a == null) return;
            var pages = Math.Max(1, (FusionIconBases.Count + FUSION_ICONS - 1) / FUSION_ICONS);
            _fusionIconPage = Math.Max(0, Math.Min(pages - 1, page));
            var glowAt = -1;
            for (var i = 0; i < FUSION_ICONS; i++)
            {
                var k = _fusionIconPage * FUSION_ICONS + i;
                var show = k < FusionIconBases.Count && FusionStep == 3;
                _fusionIconButtons[i].Active(show);
                _fusionIconImages[i].Active(show);
                if (!show) continue;
                _fusionIconImages[i].Item.sprite = SkillIcon(FusionIconBases[k], a.MartialType, a.Level);
                _fusionIconButtons[i].Item.image.color = Color.white;
                if (FusionIconBases[k] == FusionBaseId) glowAt = i;
            }
            // the arrows only with more than one page
            _fusionIconPrev.Active(FusionStep == 3 && pages > 1);
            _fusionIconNext.Active(FusionStep == 3 && pages > 1);
            UIGlowHelper.Place(_fusionIconGlow, glowAt >= 0 ? _fusionIconButtons[glowAt] : null, glowAt >= 0 && FusionStep == 3);
            _fusionIconText?.Set(ForgeUIHelper.Line("jineng", GameTool.LS("doc_skillforge_icon"), IconPickText(true, _fusionIconPage, pages, FusionIconBases.Count)));
        }

        /// <summary>Clicks icon <paramref name="index"/> of the page: the fused art takes that base (tests).</summary>
        public static void ClickFusionIcon(int index)
        {
            var k = _fusionIconPage * FUSION_ICONS + index;
            if (FusionWindow == null || k < 0 || k >= FusionIconBases.Count) return;
            FusionBaseId = FusionIconBases[k];
            ShowFusionIcons(_fusionIconPage);
        }

        /// <summary>Icons shown in step 3 (tests).</summary>
        public static int FusionIconsShown => _fusionIconImages.Count(x => x.IsActive() && x.Item.sprite != null);

        /// <summary>"The previous stage hit" refused after a stage that never hits (tests).</summary>
        public static int PrevHitRefused { get; private set; }

        /// <summary>The condition of stage <paramref name="index"/> + 2 of the fusion (step 3, tests).</summary>
        public static void SetFusionCondition(int index, int value)
        {
            if (_condLoading || index < 0 || value < 0 || value >= CONDITIONS.Length) return;
            while (FusionConditions.Count <= index) FusionConditions.Add(ForgeConditionEnum.Always);
            // "the previous stage hit" after a stage that never hits (stance, summon, clone, support field): refused
            if (CONDITIONS[value] == ForgeConditionEnum.PrevHit && FusionPicks.Count == 2 && Book(FusionPicks[0]) != null && Book(FusionPicks[1]) != null
                && !ForgeFormula.PrevHitAllowed(FusedStages(Book(FusionPicks[0]), Book(FusionPicks[1])), index + 1))
            {
                PrevHitRefused++;
                try { UITipItem.AddTip(GameTool.LS("doc_skillforge_cond_prevhit_no")); } catch { }
                value = Array.IndexOf(CONDITIONS, ForgeConditionEnum.Always);
            }
            FusionConditions[index] = CONDITIONS[value];
            if (index < _condSelects.Count)
            {
                _condLoading = true;
                try { _condSelects[index].SelectIndex(value, true); } finally { _condLoading = false; }
            }
            RefreshFusion();
        }

        /// <summary>Condition selects shown in step 3 (tests).</summary>
        public static int ConditionsShown => _condSelects.Count(x => x.IsActive());

        public static void CloseFusion()
        {
            ClearFusionIcons();
            if (FusionWindow != null)
            {
                Preview?.Dispose();
                Preview = null;
                var w = FusionWindow;
                FusionWindow = null;
                if (UIHelper.IsAlive(w)) w.Dispose();
            }
            FusionPicks.Clear();
            FusionConditions.Clear();
        }

        private static void ClearFusionIcons()
        {
            foreach (var go in _fusionIcons) if (go != null) UnityEngine.Object.Destroy(go);
            _fusionIcons.Clear();
        }

        /// <summary>Game icons (UIIconTool) of the martial arts of the list (tests).</summary>
        public static int FusionIconCount => _fusionIcons.Count(x => x != null && x.transform.childCount > 0);

        /// <summary>The game icon of a learnt martial art, left of its row.</summary>
        private static void AddFusionIcon(int row, DataProps.PropsData prop)
        {
            try
            {
                var am = g.world.playerUnit.data.unitData.GetActionMartial(prop.soleID);
                if (am == null || FusionWindow == null) return;
                var holder = new GameObject("DOC_FusionIcon");
                holder.transform.SetParent(FusionWindow.UI.canvas.transform, false);
                var rt = holder.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(42f, 42f);
                rt.anchoredPosition = new Vector2(_fl + 38f, _ft - 85f - row * FUSION_ROW);
                // the size of UIIconTool is a scale of the icon (42 made it cover the whole screen): ~0.45 = 42 px
                UIIconTool.CreateMartialSkillIcon(g.world.playerUnit, am, holder.transform, ICON_SCALE, true, false);
                _fusionIcons.Add(holder);
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"Arts Fusion: icon {prop?.soleID}: {ex.Message}");
            }
        }

        /// <summary>Learnt forged martial arts listed by the step (tests).</summary>
        public static List<ForgedBook> FusionList => _fusionList.Select(x => x.Value).ToList();

        /// <summary>
        /// Shows step <paramref name="step"/>: 1 every learnt forged martial art, 2 those of the kind of the first, 3 the
        /// fusion (needs two picks).
        /// </summary>
        /// <summary>"?" buttons of Arts Fusion by subject (those of step 3 shown there only).</summary>
        private static readonly Dictionary<string, UIItemButton> _fusionHelp = new Dictionary<string, UIItemButton>();
        private static void FusionHelp(UICustom1 ui, string subject, float x, float y) => _fusionHelp[subject] = ForgeUIHelper.AddHelp(ui, subject, x, y);

        /// <summary>Subjects of the "?" shown now (tests); a click on one.</summary>
        public static List<string> FusionHelpShown => _fusionHelp.Where(x => x.Value.IsActive()).Select(x => x.Key).ToList();
        public static bool ClickFusionHelp(string subject)
        {
            if (!_fusionHelp.TryGetValue(subject, out var b) || !b.IsActive()) return false;
            b.Item.onClick.Invoke();
            return true;
        }

        public static void ShowFusionStep(int step)
        {
            if (FusionWindow == null) return;
            step = Math.Max(1, Math.Min(3, step));
            if (step > FusionPicks.Count + 1) step = FusionPicks.Count + 1;
            FusionStep = step;
            var first = FusionPicks.Count > 0 ? Book(FusionPicks[0]) : null;
            _fusionList = step == 1 ? _fusionAll
                : step == 2 ? _fusionAll.Where(x => first != null && x.Value.SoleId != first.SoleId && x.Value.MartialType == first.MartialType).ToList()
                : new List<KeyValuePair<DataProps.PropsData, ForgedBook>>();
            FusionRail?.Select(step - 1);
            var fuse = step == 3;
            foreach (var k in new[] { "condition", "fused", "icon" }) if (_fusionHelp.TryGetValue(k, out var hb)) hb.Active(fuse);
            _fusionNameLabel.Active(fuse);
            _fusionName.Active(fuse);
            _fusionDescLabel.Active(fuse);
            _fusionDesc.Active(fuse);
            _fusionDo.Active(fuse);
            _fusionNext.Active(!fuse);
            _fusionBack.Active(step > 1);
            if (fuse && FusionPicks.Count > 0) _fusionName.Set(BookName(Book(FusionPicks[0]), null));
            // one condition per stage after the first (the stages of both)
            var stageCount = fuse && FusionPicks.Count == 2 ? FusedStages(Book(FusionPicks[0]), Book(FusionPicks[1])).Count : 0;
            if (fuse && FusionConditions.Count != Math.Max(0, stageCount - 1))
            {
                FusionConditions.Clear();
                for (var i = 1; i < stageCount; i++) FusionConditions.Add(ForgeConditionEnum.Always);
            }
            var shownStages = fuse && FusionPicks.Count == 2 ? FusedStages(Book(FusionPicks[0]), Book(FusionPicks[1]), FusionConditions) : new List<ForgeStage>();
            var countA = fuse && FusionPicks.Count == 2 ? Book(FusionPicks[0]).Stages.Count : 0;
            foreach (var x in _fusionPickCards) x.Active(!fuse);
            foreach (var x in _fusionStepCards) x.Active(fuse);
            _stagesTitle.Active(fuse);
            _fusionResultTitle.Active(fuse);
            _fusionResult.Active(fuse);
            _fusionNotice.Active(fuse);
            _fusionText.Active(!fuse);
            for (var i = 0; i < _stageIcons.Count; i++)
            {
                var show = fuse && i < shownStages.Count;
                _stageIcons[i].Active(show);
                if (show) _stageIcons[i].Item.sprite = SourceIcon(FusionPicks[i < countA ? 0 : 1]);
            }
            _fusionIconText.Active(fuse);
            foreach (var f in _fusionIconFrame) f.Active(fuse);
            if (!fuse) { _fusionIconPrev.Active(false); _fusionIconNext.Active(false); _fusionIconGlow.Active(false); }
            if (fuse) LoadFusionIcons();
            else foreach (var x in _fusionIconButtons.Cast<UIItemBase>().Concat(_fusionIconImages)) x.Active(false);
            for (var i = 0; i < _stageTexts.Count; i++)
            {
                var show = fuse && i < shownStages.Count;
                _stageTexts[i].Active(show);
                if (show) _stageTexts[i]?.Set($"<b>{LocalTextHelper.LSF("doc_skillforge_cond_stage", i + 1)}</b>  {StageText(shownStages[i]).Replace($"[{ForgeUIHelper.ConditionText(shownStages[i].Condition)}] ", "")}\n{ForgeUIHelper.Paint(ForgeUIHelper.LABEL, StageNumbers(shownStages, i))}");
            }
            for (var i = 0; i < _condSelects.Count; i++)
            {
                var show = fuse && i < stageCount - 1;
                _condLabels[i].Active(show);
                _condSelects[i].Active(show);
                if (show)
                {
                    _condLoading = true;
                    try { _condSelects[i].SelectIndex(Array.IndexOf(CONDITIONS, FusionConditions[i]), true); } finally { _condLoading = false; }
                }
            }
            // step 3: the preview in the middle; 1-2: right of the list
            Preview?.Place(fuse ? new Vector2(_fl + COL_B + COL_B_W / 2f, _ft + PANEL_TOP - COL_B_W / 2f) : new Vector2(_fl + 608f, _ft - 240f), fuse ? COL_B_W : 410f);
            RefreshFusion();
        }

        private static ForgedBook Book(string id) => _fusionAll.FirstOrDefault(x => x.Value.SoleId == id).Value;

        /// <summary>Clicks row <paramref name="index"/> of the step: the first (step 1) / second (step 2) martial art.</summary>
        public static void Pick(int index)
        {
            if (FusionWindow == null || index < 0 || index >= _fusionList.Count || FusionStep > 2) return;
            var id = _fusionList[index].Value.SoleId;
            if (FusionStep == 1)
            {
                FusionPicks.Clear();
                FusionConditions.Clear();
                FusionPicks.Add(id);
            }
            else
            {
                while (FusionPicks.Count > 1) FusionPicks.RemoveAt(1);
                FusionBaseId = 0;
                FusionConditions.Clear();
                FusionPicks.Add(id);
            }
            RefreshFusion();
        }

        private static void RefreshFusion()
        {
            var w = g.world.playerUnit;
            _fusionEssence?.Set(ForgeUIHelper.Line("daodian", GameTool.LS("doc_skillforge_essence"), $"{Instance.GetEssence(w):0.0}/{Cfg.MaxEssence:0}"));
            ClearFusionIcons();
            var picked = FusionPicks.Select(Book).Where(x => x != null).ToList();
            var glowAt = -1;
            for (var i = 0; i < _fusionRows.Count; i++)
            {
                if (i < _fusionList.Count)
                {
                    var b = _fusionList[i].Value;
                    var n = FusionPicks.IndexOf(b.SoleId);
                    var m = Mastery(w, b.SoleId);
                    var max = MaxMasteryOf(w, b.SoleId);
                    var ready = m >= max;
                    var mark = n >= 0 ? ForgeUIHelper.Paint(ForgeUIHelper.TITLE, $"[{n + 1}] ") : "";
                    // the art picked in this step glows
                    if (n == FusionStep - 1) glowAt = i;
                    _fusionRows[i].Set($"{mark}{ForgeUIHelper.Icon(ForgeUIHelper.TypeIcon(b.MartialType))} {BookName(b, _fusionList[i].Key)}");
                    ForgeLook.Choose(_fusionRows[i], n >= 0, 14, ready ? PanelKit.TEXT : PanelKit.GREY);
                    _fusionRows[i].Active(true);
                    _fusionDetails[i].Set($"{TypeName(b.MartialType)} · {ForgeUIHelper.Icon("jingli")}{b.Grade} · {ForgeUIHelper.Icon("huafu")}{b.Level} · " +
                        $"{ForgeUIHelper.Paint(ready ? ForgeUIHelper.GOOD : ForgeUIHelper.BAD, LocalTextHelper.LSF("doc_skillforge_fusion_mastery_short", m, max))}");
                    _fusionDetails[i].Active(true);
                    AddFusionIcon(i, _fusionList[i].Key);
                }
                else
                {
                    _fusionRows[i].Active(false);
                    _fusionDetails[i].Active(false);
                }
            }
            UIGlowHelper.Place(_fusionRowGlow, glowAt >= 0 ? _fusionRows[glowAt] : null, glowAt >= 0 && FusionStep < 3);
            _fusionPicked.Set(FusionStep == 1 ? GameTool.LS("doc_skillforge_fusion_hint1")
                : FusionStep == 2 ? (_fusionList.Count == 0 ? ForgeUIHelper.Paint(ForgeUIHelper.BAD, GameTool.LS("doc_skillforge_fusion_none_kind")) : GameTool.LS("doc_skillforge_fusion_hint2"))
                : "");
            var lines = new List<string>();
            if (_fusionAll.Count == 0) lines.Add(ForgeUIHelper.Paint(ForgeUIHelper.BAD, GameTool.LS("doc_skillforge_fusion_none")));
            if (FusionStep < 3)
            {
                // the martial art of the step (picked, else none)
                var shown = FusionStep == 1 ? picked.FirstOrDefault() : picked.Skip(1).FirstOrDefault();
                if (FusionStep == 2 && picked.Count > 0) lines.Add(ForgeUIHelper.Line("diejiacengshu", GameTool.LS("doc_skillforge_fusion_first"), $"{ForgeUIHelper.Icon(ForgeUIHelper.TypeIcon(picked[0].MartialType))}{BookName(picked[0], null)}"));
                if (shown != null)
                {
                    lines.Add(BookLines(w, shown));
                    Preview?.Simulate(shown.Stages, PlayerBudget(shown.MartialType, shown.Level, shown.Fused, shown.Boosts, shown.Grade), shown.Boosts?.ExtraDelayMs ?? 0);
                }
                else
                {
                    lines.Add(ForgeUIHelper.Paint(ForgeUIHelper.LABEL, GameTool.LS(FusionStep == 1 ? "doc_skillforge_fusion_hint1" : "doc_skillforge_fusion_hint2")));
                    Preview?.StopSim();
                }
            }
            else if (picked.Count == 2)
            {
                lines = FusedLines(w, picked[0], picked[1]);
                var error = Instance.CannotFuse(w, picked[0].SoleId, picked[1].SoleId);
                _fusionNotice?.Set(error != null ? ForgeUIHelper.Paint(ForgeUIHelper.BAD, $"{ForgeUIHelper.Icon("huixin")} {error}") : ForgeUIHelper.Paint(ForgeUIHelper.GOOD, GameTool.LS("doc_skillforge_fusion_ready")));
                _fusionResult?.Set(string.Join("\n", lines));
                ForgeLook.Fit(_fusionResult, 13);
                // the stage lines (column A): their numbers follow the conditions
                var shown = FusedStages(picked[0], picked[1], FusionConditions);
                for (var i = 0; i < _stageTexts.Count && i < shown.Count; i++)
                    _stageTexts[i]?.Set($"<b>{LocalTextHelper.LSF("doc_skillforge_cond_stage", i + 1)}</b>  {StageText(shown[i]).Replace($"[{ForgeUIHelper.ConditionText(shown[i].Condition)}] ", "")}\n{ForgeUIHelper.Paint(ForgeUIHelper.LABEL, StageNumbers(shown, i))}");
                var boostsF = FusedBoosts(picked[0], picked[1]);
                Preview?.Simulate(ForgeFormula.PlayedStages(shown, FusedFlaws(picked[0], picked[1])), PlayerBudget(picked[0].MartialType, FusedLevel(picked[0], picked[1]), true, boostsF, FusedGrade(picked[0], picked[1])), boostsF.ExtraDelayMs);
                return;
            }
            _fusionText?.Set(string.Join("\n", lines));
            ForgeLook.Fit(_fusionText, 14);
        }

        /// <summary>Step 3, column C: what the fused art will be (sources, kind, realm, quality, insight, damage, MP, cooldown, Dao Essence).</summary>
        private static List<string> FusedLines(WorldUnitBase w, ForgedBook a, ForgedBook b)
        {
            var lines = new List<string>();
            var picked = new List<ForgedBook> { a, b };
            {
                var stages = FusedStages(picked[0], picked[1], FusionConditions);
                var level = FusedLevel(picked[0], picked[1]);
                var boosts = FusedBoosts(picked[0], picked[1]);
                var budget = PlayerBudget(picked[0].MartialType, level, true, boosts, FusedGrade(picked[0], picked[1]));
                lines.Add($"{ForgeUIHelper.Icon(ForgeUIHelper.TypeIcon(picked[0].MartialType))}<b>{BookName(picked[0], null)}</b>");
                lines.Add($"  + {ForgeUIHelper.Icon(ForgeUIHelper.TypeIcon(picked[1].MartialType))}<b>{BookName(picked[1], null)}</b>");
                lines.Add("");
                lines.Add(ForgeUIHelper.Line(ForgeUIHelper.TypeIcon(picked[0].MartialType), GameTool.LS("doc_skillforge_martial_type"), TypeName(picked[0].MartialType)));
                lines.Add(ForgeUIHelper.Line("jingli", GameTool.LS("doc_skillforge_realm"), LocalTextHelper.LSF("doc_skillforge_fusion_mean", FusedGrade(picked[0], picked[1]), picked[0].Grade, picked[1].Grade)));
                lines.Add(ForgeUIHelper.Line("huafu", GameTool.LS("doc_skillforge_quality"), $"{level} ~ {Math.Min(MAX_LEVEL, level + 1)} ({picked[0].Level}, {picked[1].Level})"));
                lines.Add(ForgeUIHelper.Line("diejiacengshu", GameTool.LS("doc_skillforge_stages"), $"{stages.Count} / {Cfg.MaxStages}"));
                // the conditions of the later stages and how much harder they hit
                for (var i = 1; i < stages.Count; i++)
                    if (stages[i].Condition != ForgeConditionEnum.Always)
                        lines.Add($"   {LocalTextHelper.LSF("doc_skillforge_cond_stage", i + 1)}: {ForgeUIHelper.ConditionText(stages[i].Condition)} (x{ForgeFormula.ConditionBonus(stages, stages[i]):0.##} {GameTool.LS("doc_skillforge_dmg_short")})");
                lines.Add("");
                var points = FusedPoints(picked[0], picked[1]);
                var limit = ForgeFormula.PointsLimit(Talent(w));
                lines.Add(ForgeUIHelper.Line("wuxing", GameTool.LS("doc_skillforge_points"), $"{ForgeUIHelper.Paint(points <= limit ? ForgeUIHelper.GOOD : ForgeUIHelper.BAD, points.ToString("0.#"))} / {limit:0.#}"));
                var flaws = FusedFlaws(picked[0], picked[1]);
                if (flaws.Count > 0) lines.Add(ForgeUIHelper.Line("huixin", GameTool.LS("doc_skillforge_flaws"), string.Join(", ", flaws.Select(ForgeUIHelper.FlawText))));
                if (ForgeFormula.IsAttack(picked[0].MartialType))
                    lines.Add(ForgeUIHelper.Line("shanghaiweili", GameTool.LS("doc_skillforge_hit_power"), $"{budget} (x{Cfg.FusionDamageBonus:0.##})"));
                // MP: the base art's (game) + both arts' + the options; cooldown: the longest x FusionCooldownMul
                var mp = ForgeFormula.TotalMpPercent(boosts, stages, FusedMpPercent(picked[0], picked[1]), flaws);
                lines.Add(ForgeUIHelper.Line("lingli", GameTool.LS("doc_skillforge_price"), $"{GameTool.LS("doc_skillforge_price_base_mp")} +{mp}% {GameTool.LS("doc_skillforge_price_max_mp")}"));
                var maxMp = w.GetDynProperty(ModLib.Enum.UnitDynPropertyEnum.MpMax)?.value ?? 0;
                if (mp > 0 && maxMp > 0) lines.Add($"   {ForgeUIHelper.Paint(ForgeUIHelper.LABEL, LocalTextHelper.LSF("doc_skillforge_mp_now", maxMp * mp / 100))}");
                if (ForgeFormula.CastsStages(picked[0].MartialType))
                    lines.Add(ForgeUIHelper.Line("jinenglengque", GameTool.LS("doc_skillforge_cooldown"), LocalTextHelper.LSF("doc_skillforge_fusion_cooldown", FusedCooldownSec(picked[0], picked[1]).ToString("0.#"), ForgeFormula.BookCooldown(picked[0]).ToString("0.#"), ForgeFormula.BookCooldown(picked[1]).ToString("0.#"), Cfg.FusionCooldownMul.ToString("0.##"))));
                lines.Add(ForgeUIHelper.Line("daodian", GameTool.LS("doc_skillforge_cost"), $"{FusionEssence(picked[0], picked[1]):0.0} / {Instance.GetEssence(w):0.0}"));
            }
            return lines;
        }

        /// <summary>The numbers of stage <paramref name="i"/> of a fusion: damage of a hit x hits, where it hits.</summary>
        private static string StageNumbers(List<ForgeStage> stages, int i)
        {
            var a = Book(FusionPicks[0]);
            var b = FusionPicks.Count > 1 ? Book(FusionPicks[1]) : null;
            var st = stages[i];
            if (a == null || b == null || !st.DoesHit || !ForgeFormula.CastsStages(a.MartialType)) return $"   {AreaText(st)}";
            var budget = PlayerBudget(a.MartialType, FusedLevel(a, b), true, FusedBoosts(a, b), FusedGrade(a, b));
            return $"   {LocalTextHelper.LSF("doc_skillforge_stage_numbers", ForgeFormula.PerHit(budget, stages, st), st.ExpectedHits, AreaText(st))}";
        }

        /// <summary>What a forged martial art is (steps 1-2).</summary>
        public static string BookLines(WorldUnitBase w, ForgedBook b)
        {
            var m = Mastery(w, b.SoleId);
            var max = MaxMasteryOf(w, b.SoleId);
            var lines = new List<string>
            {
                $"{ForgeUIHelper.Icon(ForgeUIHelper.TypeIcon(b.MartialType))} <size=120%><b>{ForgeUIHelper.Paint(ForgeUIHelper.TITLE, BookName(b, null))}</b></size>",
            };
            if (!string.IsNullOrEmpty(b.Desc)) lines.Add($"<i>{b.Desc}</i>");
            lines.Add("");
            lines.Add(ForgeUIHelper.Line(ForgeUIHelper.TypeIcon(b.MartialType), GameTool.LS("doc_skillforge_martial_type"), TypeName(b.MartialType)));
            lines.Add(ForgeUIHelper.Line("jingli", GameTool.LS("doc_skillforge_realm"), b.Grade));
            lines.Add(ForgeUIHelper.Line("huafu", GameTool.LS("doc_skillforge_quality"), b.Level));
            lines.Add(ForgeUIHelper.Line("diejiacengshu", GameTool.LS("doc_skillforge_stages"), b.Stages.Count.ToString()));
            for (var i = 0; i < b.Stages.Count; i++)
                lines.Add($"   {i + 1}. {StageText(b.Stages[i])}");
            if (b.Flaws != null && b.Flaws.Count > 0) lines.Add(ForgeUIHelper.Line("huixin", GameTool.LS("doc_skillforge_flaws"), string.Join(", ", b.Flaws.Select(ForgeUIHelper.FlawText))));
            lines.Add(ForgeUIHelper.Line("jineng", GameTool.LS("doc_skillforge_training"), ForgeUIHelper.Paint(m >= max ? ForgeUIHelper.GOOD : ForgeUIHelper.BAD, $"{m}/{max}")));
            return string.Join("\n", lines);
        }

        /// <summary>A stage in a line: its condition, pattern, hits, status.</summary>
        public static string StageText(ForgeStage s)
        {
            var cond = s.Condition == ForgeConditionEnum.Always ? "" : $"[{ForgeUIHelper.ConditionText(s.Condition)}] ";
            var status = s.Status == ForgeStatusEnum.None ? "" : $" {ForgeUIHelper.Icon(ForgeUIHelper.StatusIcon(s.Status))}{ForgeUIHelper.StatusText(s)}";
            return $"{cond}{PatternName(s.Pattern)} x{s.ExpectedHits}{status}";
        }

        /// <summary>The name shown for a book: its own name, else the game's.</summary>
        public static string BookName(ForgedBook b, DataProps.PropsData p) =>
            b == null ? "-" : !string.IsNullOrEmpty(b.Name) ? b.Name : p?.To<DataProps.MartialData>()?.martialInfo?.name ?? b.SoleId;

        /// <summary>The text of the fusion window (tests).</summary>
        /// <summary>Step 3: the icon (of this page) that glows; steps 1-2: the row of the art picked in this step that glows.</summary>
        public static int FusionIconGlowed => UIGlowHelper.FramedIndex(_fusionIconGlow, _fusionIconButtons);
        public static int FusionRowGlowed => UIGlowHelper.FramedIndex(_fusionRowGlow, _fusionRows);
        /// <summary>Step 3: the frame of the icons is level with the name box (top) and the description box (bottom).</summary>
        public static bool FusionBandAligned => BandAligned(_fusionIconFrame.FirstOrDefault(), _fusionName, _fusionDesc);

        public static string FusionText => FusionStep == 3
            ? string.Join("\n", new[] { _fusionResult, _fusionNotice }.Concat(_stageTexts).Select(x => x?.Get()?.ToString() ?? ""))
            : _fusionText?.Get()?.ToString();
        public static ForgedBook LastFused { get; private set; }

        /// <summary>"Fuse" (step 3): the book made and learnt (null: message with the reason).</summary>
        public static ForgedBook ClickFuse()
        {
            if (Instance == null || FusionPicks.Count != 2) return null;
            var book = Instance.Fuse(g.world.playerUnit, FusionPicks[0], FusionPicks[1], _fusionName?.Get()?.ToString(), out var error, _fusionDesc?.Get()?.ToString(), FusionConditions.ToList(), FusionBaseId);
            LastFused = book;
            if (book == null)
            {
                g.ui.MsgBox(GameTool.LS("doc_ui_warning"), error ?? GameTool.LS("doc_skillforge_failed"));
                return null;
            }
            g.ui.MsgBox(GameTool.LS("doc_skillforge_fusion_title"), LocalTextHelper.LSF("doc_skillforge_fusion_done", book.Name, book.Stages.Count, book.Grade, book.Level));
            FusionPicks.Clear();
            FusionConditions.Clear();
            _fusionAll = Instance.OwnedBooks(g.world.playerUnit);
            ShowFusionStep(1);
            return book;
        }
    }
}
