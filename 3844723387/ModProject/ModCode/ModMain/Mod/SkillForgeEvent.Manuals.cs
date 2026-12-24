using EBattleTypeData;
using EGameTypeData;
using HarmonyLib;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Object;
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
    /// Manuals: the forms (ForgeForms) the player learnt, studied from their items (option "Study" of the item, or the
    /// Manuals button of Dao Insight); left by bosses the player kills, the basic ones sold in the cities (Manuals button of
    /// the book shop and of the market of a city).
    /// </summary>
    public partial class SkillForgeEvent
    {
        /// <summary>The forms the player learnt.</summary>
        public HashSet<string> Forms { get; set; } = new HashSet<string>();
        /// <summary>A save of before the manuals: the forms of the player's own arts were given.</summary>
        public bool FormsReady { get; set; }

        /// <summary>Saves of before the manuals keep the forms of the arts the player made.</summary>
        private void PrepareForms()
        {
            if (FormsReady) return;
            FormsReady = true;
            foreach (var b in Books.Values.Where(x => x.CreatorId == PlayerId))
                foreach (var f in ForgeForms.Needed(b.MartialType, b.Stages)) Forms.Add(f);
            if (Forms.Count > 0) DebugHelper.WriteLine($"Dao Insight: forms of the arts of this save kept: {string.Join(", ", Forms)}");
        }

        public bool KnowsForm(string form) => form == null || Cfg.UnlockAllForms || Forms.Contains(form);
        public static string FormName(string form) => GameTool.LS($"doc_form_{form.ToLowerInvariant()}");

        /// <summary>The forms a martial art needs that the player has not learnt.</summary>
        public List<string> MissingForms(int type, IEnumerable<ForgeStage> stages) => ForgeForms.Needed(type, stages).Where(f => !KnowsForm(f)).ToList();

        /// <summary>" (locked)" after a choice that needs a manual not studied yet.</summary>
        public static string LockedMark(string form) => Instance == null || Instance.KnowsForm(form) ? "" : $" {GameTool.LS("doc_form_locked")}";

        /// <summary>The player has the insight and the realm to study the manual of a form.</summary>
        public static bool CanStudy(string form) => ForgeForms.CanStudy(form, Talent(g.world.playerUnit), g.world.playerUnit?.GetGradeLvl() ?? 1);
        /// <summary>"insight 85, realm 2".</summary>
        public static string StudyNeeds(string form) => LocalTextHelper.LSF("doc_form_needs", ForgeForms.InsightFor(form), ForgeForms.RealmFor(form));

        /// <summary>A manual of the bag studied: the form learnt, the item used. False: not a manual, not in the bag, already known, not enough insight / realm.</summary>
        public bool StudyManual(int itemId, bool tell = true)
        {
            var form = ForgeForms.FormOf(itemId);
            var w = g.world.playerUnit;
            if (form == null || w == null || w.GetUnitPropCount(itemId) <= 0) return false;
            if (Forms.Contains(form))
            {
                if (tell) UITipItem.AddTip(LocalTextHelper.LSF("doc_form_known", FormName(form)));
                return false;
            }
            if (!CanStudy(form))
            {
                if (tell) UITipItem.AddTip(LocalTextHelper.LSF("doc_form_cannot", FormName(form), StudyNeeds(form)));
                return false;
            }
            w.RemoveUnitProp(itemId, 1);
            Forms.Add(form);
            if (tell) UITipItem.AddTip(LocalTextHelper.LSF("doc_form_learnt", FormName(form)));
            DebugHelper.WriteLine($"Dao Insight: form {form} learnt");
            return true;
        }

        /// <summary>The manuals of the bag.</summary>
        public static List<int> ManualsInBag() => ForgeForms.ALL.Select(ForgeForms.ItemOf).Where(id => g.world.playerUnit.GetUnitPropCount(id) > 0).ToList();

        /// <summary>Dao Insight, button Manuals: those of the bag are studied, then the list of the forms is shown.</summary>
        public static string ClickManuals()
        {
            if (Instance == null) return null;
            var learntForms = ManualsInBag().Where(id => Instance.StudyManual(id, false)).Select(ForgeForms.FormOf).ToList();
            var learntMastery = Instance.StudyMasteryOfBag();
            var learnt = learntForms.Select(FormName).Concat(learntMastery).ToList();
            var tooHard = ManualsInBag().Select(ForgeForms.FormOf).Where(f => !Instance.Forms.Contains(f) && !CanStudy(f)).ToList();
            string Names(IEnumerable<string> forms) => string.Join(", ", forms.Select(FormName).DefaultIfEmpty("-"));
            var text = string.Join("\n\n", new[]
            {
                learnt.Count > 0 ? LocalTextHelper.LSF("doc_form_learnt", string.Join(", ", learnt)) : null,
                // manuals of the bag that cannot be studied yet
                tooHard.Count > 0 ? string.Join("\n", tooHard.Select(f => LocalTextHelper.LSF("doc_form_cannot", FormName(f), StudyNeeds(f)))) : null,
                LocalTextHelper.LSF("doc_form_list_known", Names(ForgeForms.ALL.Where(Instance.KnowsForm))),
                LocalTextHelper.LSF("doc_form_list_basic", Names(ForgeForms.BASIC.Where(f => !Instance.KnowsForm(f)))),
                LocalTextHelper.LSF("doc_form_list_advanced", Names(ForgeForms.ADVANCED.Where(f => !Instance.KnowsForm(f)))),
            }.Where(x => x != null));
            // the window of the manuals (Dao Insight closed, opened again by its Back)
            OpenManuals(learntForms, 0, learntMastery);
            return text;
        }

        private static string ManualsButtonText() => LocalTextHelper.LSF("doc_form_manuals_button", ForgeForms.ALL.Count(f => Instance?.KnowsForm(f) ?? false), ForgeForms.ALL.Length);

        // ------------------------------------------------------------------ bosses

        /// <summary>Manuals left by bosses (tests), the last one.</summary>
        public static int ManualsDropped { get; private set; }
        public static string LastManual { get; private set; }
        /// <summary>Tests: chance of a manual (null: ManualBossChance).</summary>
        public static float? ManualChanceOverride { get; set; }

        /// <summary>A boss, enemy of the player, killed by the player or a unit of its side.</summary>
        private static bool LeftToPlayer(UnitCtrlBase dead, UnitCtrlBase killer)
        {
            var player = ModBattleEvent.PlayerUnit;
            return dead != null && killer != null && player != null && CUnitHelper.IsBoss(dead) && (killer.IsPlayer() || !player.IsEnemy(killer)) && player.IsEnemy(dead);
        }

        /// <summary>A boss killed by the player (or a unit of its side): maybe a manual (of any form, a known one too).</summary>
        public string DropManual(UnitCtrlBase dead, UnitCtrlBase killer)
        {
            if (Cfg.UnlockAllForms || !LeftToPlayer(dead, killer)) return null;
            if (_random.NextDouble() >= (ManualChanceOverride ?? Cfg.ManualBossChance)) return null;
            var w = g.world.playerUnit;
            var form = ForgeForms.Draw(_random, dead.GetGradeLvl());
            // no manual of its realm band
            if (form == null) return null;
            w.AddUnitProp(ForgeForms.ItemOf(form), 1);
            ManualsDropped++;
            LastManual = form;
            UITipItem.AddTip(LocalTextHelper.LSF("doc_form_dropped", FormName(form)));
            return form;
        }

        // ------------------------------------------------------------------ city shop

        public static UICustom1 ManualShop { get; private set; }
        /// <summary>What the shop sells now (forms), its buttons (tests).</summary>
        public static List<string> ShopForms { get; private set; } = new List<string>();
        private static readonly List<UIItemButton> _shopButtons = new List<UIItemButton>();

        /// <summary>Price of a basic manual in a city (its worth x the settings).</summary>
        public static int ManualPrice(string form) => Math.Max(1, Cfg.ManualPrice);

        /// <summary>The Manuals button of the book shop, and of the market of a city.</summary>
        private static void AddShopButton(OpenUIEnd e)
        {
            // no manuals to sell (every form known) and no NPC art: no button
            if (Cfg.UnlockAllForms && Cfg.NpcArtStock <= 0) return;
            try
            {
                MapBuildTown town = null;
                UICoverBase(e, out var cover, out town);
                if (cover == null) return;
                cover.AddButton(cover.MidCol, cover.FirstRow + 1, () => OpenManualShop(town ?? TownOf(e.ui)), GameTool.LS("doc_form_manuals")).Size(170, 36);
                cover.IsAutoUpdate = true;
            }
            catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: manuals button: {ex.Message}"); }
        }

        private static void UICoverBase(OpenUIEnd e, out UICustomBase cover, out MapBuildTown town)
        {
            cover = null;
            town = null;
            if (e.uiType.uiName == UIType.TownMarketBook.uiName) cover = new UICover<UITownMarketBook>(e.ui);
            else if (e.uiType.uiName == UIType.TownMarket.uiName)
            {
                town = TownOf(e.ui) ?? g.world.playerUnit.GetMapBuild<MapBuildTown>();
                if (town != null && town.IsCity()) cover = new UICover<UITownMarket>(e.ui);
            }
        }

        private static MapBuildTown TownOf(UIBase ui) => ui?.TryCast<UITownMarketBook>()?.town ?? ui?.TryCast<UITownMarket>()?.town ?? g.world.playerUnit.GetMapBuild<MapBuildTown>();

        /// <summary>The manuals a city sells this year.</summary>
        public static void OpenManualShop(MapBuildTown town)
        {
            if (town == null) return;
            UICustom1.WhenFree(() =>
            {
                var ui = ManualShop = new UICustom1(GameTool.LS("doc_form_manuals"), GameTool.LS("doc_skillforge_close"), () => ManualShop = null);
                ShopForms = Cfg.UnlockAllForms ? new List<string>() : ForgeForms.Stock(town.buildData.id, g.world.run.roundMonth / 12, Cfg.ManualStock);
                _shopButtons.Clear();
                var left = ui.Columns[ui.FirstCol] + 60f;
                var y = ui.Rows[ui.FirstRow] - 40f;
                var head = ui.AddText(left + 400f, y, "");
                head.Align(TextAnchor.MiddleLeft).Format(Color.black, 16);
                head.Item.Size(800f, 34f);
                head.SetWork(new UIItemWork { UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => ((UIItemText)x).Set(LocalTextHelper.LSF("doc_form_shop_head", g.world.playerUnit.GetUnitMoney().ToString("#,##0")))) });
                y -= 55f;
                foreach (var form in ShopForms)
                {
                    var f = form;
                    var name = ui.AddText(left + 170f, y, "");
                    name.Align(TextAnchor.MiddleLeft).Format(Color.black, 16, FontStyle.Bold);
                    name.Item.Size(340f, 34f);
                    name.Set(FormName(f));
                    var desc = ui.AddText(left + 560f, y, "");
                    desc.Align(TextAnchor.MiddleLeft).Format(new Color(0.35f, 0.24f, 0.13f), 14);
                    desc.Item.Size(420f, 44f);
                    desc.Set($"{GameTool.LS($"doc_formd_{f.ToLowerInvariant()}")} ({StudyNeeds(f)})");
                    var buy = ui.AddButton(left + 900f, y, () => BuyManual(f), "").Size(200f, 38f).Align(TextAnchor.MiddleCenter);
                    buy.SetWork(new UIItemWork
                    {
                        UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => ((UIItemButton)x).Set(Instance.Forms.Contains(f) ? GameTool.LS("doc_form_shop_known") : $"{ManualPrice(f):#,##0}")),
                        EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => CanBuyManual(f)),
                    });
                    _shopButtons.Add(buy);
                    y -= 52f;
                }
                y = AddMasteryRows(ui, town, left, y);
                // martial arts created by the NPCs: a copy of each, once a year
                ShopArts = NpcArtsFor(town);
                if (ShopArts.Count > 0)
                {
                    y -= 10f;
                    var title = ui.AddText(left + 400f, y, GameTool.LS("doc_npcart_title"));
                    title.Align(TextAnchor.MiddleLeft).Format(Color.black, 16, FontStyle.Bold);
                    title.Item.Size(800f, 34f);
                    y -= 48f;
                    foreach (var art in ShopArts)
                    {
                        var b = art;
                        var name = ui.AddText(left + 170f, y, b.Name ?? "-");
                        name.Align(TextAnchor.MiddleLeft).Format(Color.black, 16, FontStyle.Bold);
                        name.Item.Size(340f, 34f);
                        var desc = ui.AddText(left + 560f, y, LocalTextHelper.LSF("doc_npcart_desc", TypeName(b.MartialType), b.Grade, b.Level, CreatorName(b)));
                        desc.Align(TextAnchor.MiddleLeft).Format(new Color(0.35f, 0.24f, 0.13f), 14);
                        desc.Item.Size(420f, 44f);
                        var key = ArtKey(town, b);
                        var buy = ui.AddButton(left + 900f, y, () => BuyNpcArt(town, b), "").Size(200f, 38f).Align(TextAnchor.MiddleCenter);
                        buy.SetWork(new UIItemWork
                        {
                            UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => ((UIItemButton)x).Set(Instance.NpcArtsBought.Contains(key) ? GameTool.LS("doc_npcart_sold") : $"{ForgeFormula.NpcArtPrice(b.Grade, b.Level):#,##0}")),
                            EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => CanBuyNpcArt(town, b)),
                        });
                        _shopButtons.Add(buy);
                        y -= 52f;
                    }
                }
                ui.IsAutoUpdate = true;
            });
        }

        public static bool CanBuyManual(string form) => Instance != null && !Instance.Forms.Contains(form) && g.world.playerUnit.GetUnitPropCount(ForgeForms.ItemOf(form)) == 0
            && g.world.playerUnit.GetUnitMoney() >= ManualPrice(form);

        /// <summary>A manual bought: paid, in the bag.</summary>
        public static bool BuyManual(string form)
        {
            if (!ForgeForms.IsBasic(form) || !CanBuyManual(form)) return false;
            g.world.playerUnit.AddUnitMoney(-ManualPrice(form));
            g.world.playerUnit.AddUnitProp(ForgeForms.ItemOf(form), 1);
            UITipItem.AddTip(LocalTextHelper.LSF("doc_form_bought", FormName(form)));
            return true;
        }

        // ------------------------------------------------------------------ NPC arts in the city shop

        /// <summary>Copies of NPC arts bought (town:year:soleID: one copy of each a year in a city).</summary>
        public HashSet<string> NpcArtsBought { get; set; } = new HashSet<string>();
        /// <summary>The NPC arts the shop sells now (tests).</summary>
        public static List<ForgedBook> ShopArts { get; private set; } = new List<ForgedBook>();

        private static int Year => g.world.run.roundMonth / 12;
        private static string ArtKey(MapBuildTown town, ForgedBook b) => $"{town?.buildData?.id}:{Year}:{b.SoleId}";

        private static string CreatorName(ForgedBook b)
        {
            try { return g.world.unit.GetUnit(b.CreatorId)?.GetName() ?? "?"; } catch { return "?"; }
        }

        /// <summary>
        /// What a city sells this year: arts created (not copies, not fused) by NPCs alive, at most one realm above the
        /// player's, the player has no copy of (NpcArtStock of them).
        /// </summary>
        public static List<ForgedBook> NpcArtsFor(MapBuildTown town)
        {
            if (Instance == null || town == null || Cfg.NpcArtStock <= 0) return new List<ForgedBook>();
            var player = g.world.playerUnit;
            var grade = player.GetGradeLvl();
            var owned = new HashSet<string>(Instance.Books.Values.Where(x => x.SourceId != null && OwnedByPlayer(x.SoleId)).Select(x => x.SourceId));
            var candidates = Instance.Books.Values.Where(b => b.SourceId == null && !b.Fused && b.CreatorId != PlayerId && b.Grade <= grade + 1 && !owned.Contains(b.SoleId))
                .Where(b => { try { var w = g.world.unit.GetUnit(b.CreatorId); return w != null && !w.isDie; } catch { return false; } });
            return ForgeFormula.NpcArtStock(candidates, town.buildData.id, Year, Cfg.NpcArtStock);
        }

        private static bool OwnedByPlayer(string soleId)
        {
            var w = g.world.playerUnit;
            return w.data.unitData.GetActionMartial(soleId) != null || w.GetUnitProps().Any(x => x.soleID == soleId);
        }

        public static bool CanBuyNpcArt(MapBuildTown town, ForgedBook b) => Instance != null && b != null && !Instance.NpcArtsBought.Contains(ArtKey(town, b))
            && g.world.playerUnit.GetUnitMoney() >= ForgeFormula.NpcArtPrice(b.Grade, b.Level);

        /// <summary>A copy of an NPC's art bought: paid, the book in the bag (it keeps the stages). Returns its soleID.</summary>
        public static string BuyNpcArt(MapBuildTown town, ForgedBook b)
        {
            if (!CanBuyNpcArt(town, b)) return null;
            var copy = DocApi.GiveCopy(b.SoleId, g.world.playerUnit.GetUnitId(), false);
            if (copy == null) return null;
            g.world.playerUnit.AddUnitMoney(-ForgeFormula.NpcArtPrice(b.Grade, b.Level));
            // the buys of the years before are forgotten (a copy is sold once a year)
            var year = $":{Year}:";
            Instance.NpcArtsBought.RemoveWhere(k => !k.Contains(year));
            Instance.NpcArtsBought.Add(ArtKey(town, b));
            UITipItem.AddTip(LocalTextHelper.LSF("doc_npcart_bought", b.Name ?? "-"));
            DebugHelper.WriteLine($"Dao Insight: copy {copy} of {b.SoleId} ('{b.Name}' by {b.CreatorId}) bought in {town?.buildData?.id}");
            return copy;
        }

        /// <summary>The option "Study" of a manual (item window of the player's bag).</summary>
        [HarmonyPatch(typeof(UIPropInfo), nameof(UIPropInfo.InitOption))]
        public static class ManualOptionPatch
        {
            public static void Postfix(UIPropInfo __instance)
            {
                try
                {
                    var id = __instance?.propData?.propsID ?? 0;
                    var mastery = ForgeMastery.Of(id) != null;
                    if ((ForgeForms.FormOf(id) == null && !mastery) || Instance == null || !(__instance.unit?.IsPlayer() ?? false)) return;
                    Action study = () =>
                    {
                        if (mastery) Instance.StudyMastery(id); else Instance.StudyManual(id);
                        try { g.ui.CloseUI(__instance); } catch { }
                    };
                    __instance.CreateOption(GameTool.LS("doc_form_study"), study);
                }
                catch (Exception ex) { DebugHelper.WriteLine($"Dao Insight: study option: {ex.Message}"); }
            }
        }
    }
}
