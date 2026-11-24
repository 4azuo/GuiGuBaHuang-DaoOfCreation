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
        private static readonly List<UIItemButton> _fusionTabs = new List<UIItemButton>();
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
            if (GameHelper.IsInBattlle() || !g.ui.HasUI(UIType.MapMain) || DramaHelper.GetOpenDrama() != null) return;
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
            if (GetEssence(w) + 0.001f < Cfg.FusionCost) return ModTextHelper.LSF("doc_skillforge_err_essence", Cfg.FusionCost.ToString("0.0"), GetEssence(w).ToString("0.0"));
            return null;
        }

        /// <summary>The stages of a fusion: both, MaxStages at most.</summary>
        public static List<ForgeStage> FusedStages(ForgedBook a, ForgedBook b) =>
            a.Stages.Concat(b.Stages).Take(Math.Max(1, Cfg.MaxStages)).Select(x => x.Clone()).ToList();

        /// <summary>Fuses two books of the unit: both removed, the new one in the bag. Null (and <paramref name="error"/>) when it cannot.</summary>
        public ForgedBook Fuse(WorldUnitBase w, string a, string b, string name, out string error, string desc = null)
        {
            error = CannotFuse(w, a, b);
            if (error != null) return null;
            var owned = OwnedBooks(w);
            var pa = owned.First(x => x.Value.SoleId == a);
            var pb = owned.First(x => x.Value.SoleId == b);
            var ba = pa.Value;
            var bb = pb.Value;
            var grade = Math.Max(ba.Grade, bb.Grade);
            var top = Math.Max(ba.Level, bb.Level);
            var level = Math.Min(MAX_LEVEL, top + (ForgeFormula.RollQuality(QualityScore(w), _random) > top ? 1 : 0));
            var baseId = pa.Key.To<DataProps.MartialData>()?.baseID ?? 0;
            var type = (MartialType)ba.MartialType;
            if (baseId <= 0) baseId = GetBaseIds(type, grade).FirstOrDefault();
            var prop = NewMartial(type, baseId, grade, level);
            if (prop == null) { error = GameTool.LS("doc_skillforge_failed"); return null; }
            RemoveMartial(w, a);
            RemoveMartial(w, b);
            // the fused martial art is learnt at once (its sources were learnt): see below
            w.AddUnitProp(prop);
            SetEssence(w, GetEssence(w) - Cfg.FusionCost);
            var book = new ForgedBook
            {
                SoleId = prop.soleID,
                Name = string.IsNullOrWhiteSpace(name) ? ba.Name : name.Trim(),
                Desc = string.IsNullOrWhiteSpace(desc) ? null : desc.Trim(),
                Stages = FusedStages(ba, bb),
                Boosts = (ba.Boosts ?? new ForgeBoosts()).Clone(),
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
            if (d.skillLeft == soleId) d.skillLeft = "";
            if (d.skillRight == soleId) d.skillRight = "";
            if (d.step == soleId) d.step = "";
            if (d.ultimate == soleId) d.ultimate = "";
            var slots = d.abilitys;
            if (slots != null)
                for (var i = 0; i < slots.Length; i++)
                    if (slots[i] == soleId) slots[i] = "";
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
                g.ui.MsgBox(GameTool.LS("doc_skillforge_fusion_title"), ModTextHelper.LSF("doc_skillforge_fusion_requirements",
                    Instance.Insight, Cfg.FusionInsightNeeded, Cfg.FusionMinGrade, g.world.playerUnit.GetGradeLvl()));
                return;
            }
            CloseWindow();
            CloseFusion();
            var ui = FusionWindow = new UICustom1(GameTool.LS("doc_skillforge_fusion_title"), GameTool.LS("doc_skillforge_close"), CloseFusion);
            _fl = ui.Columns[ui.FirstCol];
            _fr = ui.Columns[ui.LastCol];
            _ft = ui.Rows[ui.FirstRow];
            _fb = ui.Rows[ui.LastRow];
            FusionPicks.Clear();
            _fusionRows.Clear();
            _fusionDetails.Clear();
            _fusionTabs.Clear();
            _fusionAll = Instance.OwnedBooks(g.world.playerUnit);

            // steps (top left), Dao Essence (top right)
            for (var i = 0; i < 3; i++)
            {
                var step = i + 1;
                _fusionTabs.Add(ui.AddButton(_fl + 85f + i * 145f, _ft + 4f, () => ShowFusionStep(step), GameTool.LS($"doc_skillforge_fstep{step}")).Size(138f, 34f).Align(TextAnchor.MiddleCenter).Format(Color.black, 14));
            }
            _fusionEssence = ui.AddText(_fr - 150f, _ft + 4f, "");
            _fusionEssence.Align(TextAnchor.MiddleRight).Format(Color.black, 15);
            _fusionEssence.Item.Size(300f, 34f);

            // the list: game icon + button + detail line
            var hint = ui.AddText(_fl + 200f, _ft - 40f, "");
            hint.Align(TextAnchor.MiddleCenter).Format(new Color(0.35f, 0.24f, 0.13f), 12);
            hint.Item.Size(380f, 28f);
            hint.Set(ModTextHelper.LSF("doc_skillforge_fusion_hint", "-"));
            _fusionPicked = hint;
            for (var i = 0; i < FUSION_ROWS; i++)
            {
                var index = i;
                var y = _ft - 85f - i * FUSION_ROW;
                if (y < _fb + 90f) break;
                _fusionRows.Add(ui.AddButton(_fl + 215f, y + 9f, () => Pick(index), "").Size(300f, 32f).Format(Color.black, 14).Align(TextAnchor.MiddleCenter));
                var detail = ui.AddText(_fl + 215f, y - 17f, "");
                detail.Align(TextAnchor.MiddleCenter).Format(new Color(0.35f, 0.24f, 0.13f), 12);
                detail.Item.Size(300f, 20f);
                _fusionDetails.Add(detail);
            }
            Preview = new EffectPreview(ui.UI.canvas.transform, new Vector2(_fl + 600f, _ft - 250f), 400f);
            _fusionText = ui.AddText(_fr - 175f, _ft - 250f, "");
            _fusionText.Align(TextAnchor.UpperLeft, VerticalWrapMode.Truncate, HorizontalWrapMode.Wrap).Format(Color.black, 14);
            _fusionText.Item.Size(340f, 420f);

            // step 3: name, description, Fuse
            _fusionNameLabel = ui.AddText(_fl + 450f, _ft - 485f, "");
            _fusionNameLabel.Align(TextAnchor.MiddleRight).Format(new Color(0.35f, 0.24f, 0.13f), 14);
            _fusionNameLabel.Item.Size(150f, 30f);
            _fusionNameLabel.Set($"{ForgeUIHelper.Icon("shengwang")} {GameTool.LS("doc_skillforge_name_label")}");
            _fusionName = ui.AddInput(_fl + 680f, _ft - 485f, "").Size(300f, 30f);
            _fusionDescLabel = ui.AddText(_fl + 450f, _ft - 522f, "");
            _fusionDescLabel.Align(TextAnchor.MiddleRight).Format(new Color(0.35f, 0.24f, 0.13f), 14);
            _fusionDescLabel.Item.Size(150f, 30f);
            _fusionDescLabel.Set($"{ForgeUIHelper.Icon("citiaoqianzhui_2")} {GameTool.LS("doc_skillforge_desc_label")}");
            _fusionDesc = ui.AddInput(_fl + 680f, _ft - 522f, "").Size(300f, 30f);

            _fusionBack = ui.AddButton(_fl + 110f, _fb + 40f, () => ShowFusionStep(FusionStep - 1), GameTool.LS("doc_skillforge_fusion_back")).Size(200f, 38f).Align(TextAnchor.MiddleCenter);
            _fusionNext = ui.AddButton(_fr - 110f, _fb + 40f, () => ShowFusionStep(FusionStep + 1), GameTool.LS("doc_skillforge_fusion_next")).Size(200f, 38f).Align(TextAnchor.MiddleCenter);
            _fusionNext.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => FusionPicks.Count >= FusionStep) });
            _fusionDo = ui.AddButton(_fr - 120f, _fb + 40f, () => ClickFuse(), GameTool.LS("doc_skillforge_fusion_do")).Size(220f, 40f).Align(TextAnchor.MiddleCenter);
            _fusionDo.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => FusionPicks.Count == 2 && Instance?.CannotFuse(g.world.playerUnit, FusionPicks[0], FusionPicks[1]) == null) });
            ui.IsAutoUpdate = true;
            ShowFusionStep(1);
        }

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
                rt.anchoredPosition = new Vector2(_fl + 40f, _ft - 85f - row * FUSION_ROW);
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
            for (var i = 0; i < 3; i++)
                _fusionTabs[i].Format(i + 1 == step ? new Color(0.6f, 0.1f, 0.1f) : Color.black, 14, i + 1 == step ? FontStyle.Bold : FontStyle.Normal);
            var fuse = step == 3;
            _fusionNameLabel.Active(fuse);
            _fusionName.Active(fuse);
            _fusionDescLabel.Active(fuse);
            _fusionDesc.Active(fuse);
            _fusionDo.Active(fuse);
            _fusionNext.Active(!fuse);
            _fusionBack.Active(step > 1);
            if (fuse && FusionPicks.Count > 0) _fusionName.Set(BookName(Book(FusionPicks[0]), null));
            // step 3: the preview in the middle; 1-2: right of the list
            Preview?.Place(new Vector2(_fl + 600f, _ft - 250f), fuse ? 400f : 380f);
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
                FusionPicks.Add(id);
            }
            else
            {
                while (FusionPicks.Count > 1) FusionPicks.RemoveAt(1);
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
                    _fusionRows[i].Set($"{mark}{ForgeUIHelper.Icon(ForgeUIHelper.TypeIcon(b.MartialType))} {BookName(b, _fusionList[i].Key)}");
                    _fusionRows[i].Format(n >= 0 ? new Color(0.55f, 0.1f, 0.1f) : ready ? Color.black : Color.gray, 14, n >= 0 ? FontStyle.Bold : FontStyle.Normal);
                    _fusionRows[i].Active(true);
                    _fusionDetails[i].Set($"{TypeName(b.MartialType)} · {ForgeUIHelper.Icon("jingli")}{b.Grade} · {ForgeUIHelper.Icon("huafu")}{b.Level} · " +
                        $"{ForgeUIHelper.Paint(ready ? ForgeUIHelper.GOOD : ForgeUIHelper.BAD, ModTextHelper.LSF("doc_skillforge_fusion_mastery_short", m, max))}");
                    _fusionDetails[i].Active(true);
                    AddFusionIcon(i, _fusionList[i].Key);
                }
                else
                {
                    _fusionRows[i].Active(false);
                    _fusionDetails[i].Active(false);
                }
            }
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
                    Preview?.Simulate(shown.Stages, PlayerBudget(shown.MartialType, shown.Level, shown.Fused, shown.Boosts), shown.Boosts?.ExtraDelayMs ?? 0);
                }
                else
                {
                    lines.Add(ForgeUIHelper.Paint(ForgeUIHelper.LABEL, GameTool.LS(FusionStep == 1 ? "doc_skillforge_fusion_hint1" : "doc_skillforge_fusion_hint2")));
                    Preview?.StopSim();
                }
            }
            else if (picked.Count == 2)
            {
                var stages = FusedStages(picked[0], picked[1]);
                var level = Math.Max(picked[0].Level, picked[1].Level);
                var budget = PlayerBudget(picked[0].MartialType, level, true, picked[0].Boosts);
                lines.Add($"{ForgeUIHelper.Icon(ForgeUIHelper.TypeIcon(picked[0].MartialType))}{BookName(picked[0], null)}  {ForgeUIHelper.Icon("diejiacengshu")}  {ForgeUIHelper.Icon(ForgeUIHelper.TypeIcon(picked[1].MartialType))}{BookName(picked[1], null)}");
                lines.Add("");
                lines.Add(ForgeUIHelper.Line(ForgeUIHelper.TypeIcon(picked[0].MartialType), GameTool.LS("doc_skillforge_martial_type"), TypeName(picked[0].MartialType)));
                lines.Add(ForgeUIHelper.Line("jingli", GameTool.LS("doc_skillforge_realm"), Math.Max(picked[0].Grade, picked[1].Grade)));
                lines.Add(ForgeUIHelper.Line("huafu", GameTool.LS("doc_skillforge_quality"), $"{level} ~ {Math.Min(MAX_LEVEL, level + 1)}"));
                lines.Add(ForgeUIHelper.Line("diejiacengshu", GameTool.LS("doc_skillforge_stages"), string.Join(" → ", stages.Select(s => $"{PatternName(s.Pattern)} x{s.ExpectedHits}"))));
                if (ForgeFormula.IsAttack(picked[0].MartialType))
                    lines.Add(ForgeUIHelper.Line("shanghaiweili", GameTool.LS("doc_skillforge_hit_power"), $"{budget} (x{Cfg.FusionDamageBonus:0.##})"));
                lines.Add("");
                lines.Add(ForgeUIHelper.Line("daodian", GameTool.LS("doc_skillforge_cost"), $"{Cfg.FusionCost:0.0} / {Instance.GetEssence(w):0.0}"));
                var error = Instance.CannotFuse(w, picked[0].SoleId, picked[1].SoleId);
                if (error != null) lines.Add(ForgeUIHelper.Paint(ForgeUIHelper.BAD, error));
                Preview?.Simulate(stages, budget, picked[0].Boosts?.ExtraDelayMs ?? 0);
            }
            _fusionText?.Set(string.Join("\n", lines));
        }

        /// <summary>What a forged martial art is (steps 1-2).</summary>
        private static string BookLines(WorldUnitBase w, ForgedBook b)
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
            lines.Add(ForgeUIHelper.Line("diejiacengshu", GameTool.LS("doc_skillforge_stages"), string.Join(" → ", b.Stages.Select(s => $"{PatternName(s.Pattern)} x{s.ExpectedHits}"))));
            lines.Add(ForgeUIHelper.Line("jineng", GameTool.LS("doc_skillforge_training"), ForgeUIHelper.Paint(m >= max ? ForgeUIHelper.GOOD : ForgeUIHelper.BAD, $"{m}/{max}")));
            return string.Join("\n", lines);
        }

        /// <summary>The name shown for a book: its own name, else the game's.</summary>
        public static string BookName(ForgedBook b, DataProps.PropsData p) =>
            b == null ? "-" : !string.IsNullOrEmpty(b.Name) ? b.Name : p?.To<DataProps.MartialData>()?.martialInfo?.name ?? b.SoleId;

        /// <summary>The text of the fusion window (tests).</summary>
        public static string FusionText => _fusionText?.Get()?.ToString();
        public static ForgedBook LastFused { get; private set; }

        /// <summary>"Fuse" (step 3): the book made and learnt (null: message with the reason).</summary>
        public static ForgedBook ClickFuse()
        {
            if (Instance == null || FusionPicks.Count != 2) return null;
            var book = Instance.Fuse(g.world.playerUnit, FusionPicks[0], FusionPicks[1], _fusionName?.Get()?.ToString(), out var error, _fusionDesc?.Get()?.ToString());
            LastFused = book;
            if (book == null)
            {
                g.ui.MsgBox(GameTool.LS("doc_ui_warning"), error ?? GameTool.LS("doc_skillforge_failed"));
                return null;
            }
            g.ui.MsgBox(GameTool.LS("doc_skillforge_fusion_title"), ModTextHelper.LSF("doc_skillforge_fusion_done", book.Name, book.Stages.Count, book.Grade, book.Level));
            FusionPicks.Clear();
            _fusionAll = Instance.OwnedBooks(g.world.playerUnit);
            ShowFusionStep(1);
            return book;
        }
    }
}
