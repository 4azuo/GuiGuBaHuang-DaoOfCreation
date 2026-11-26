using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using static MOD_rLvJjS.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static MOD_rLvJjS.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Skill
{
    /// <summary>
    /// TG-08 (manuals): the items exist with their texts; a martial art of a form not learnt is refused; a manual is studied
    /// from the item window and by the Manuals button; a city sells basic manuals only, bought with spirit stones; a boss
    /// leaves one (any form); studying needs insight and realm; with UnlockAllForms everything is known.
    /// </summary>
    public class TG08_Manuals : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TG-08";

        private static string Why(ForgePatternEnum p) => SkillForgeEvent.Instance.CannotForge(Player, ForgeFormula.SKILL_RIGHT, new List<ForgeStage> { ForgeFormula.DefaultStage(EffectOf("fire"), p) }, true, null, null, 100, 5f);

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            HashSet<string> saved = null;
            string bought = null;
            ForgedBook npcArt = null;
            var dlgOk = false;
            return new Scenario { Id = "TG-08", Feature = "SkillForgeEvent", Title = "Manuals: forms learnt from items, city shop, boss drops" }
                .Step("items", c =>
                {
                    var ev = SkillForgeEvent.Instance;
                    saved = new HashSet<string>(ev.Forms);
                    ev.Forms.Clear();
                    foreach (var f in ForgeForms.ALL)
                    {
                        var item = g.conf.itemProps.GetItem(ForgeForms.ItemOf(f));
                        c.Assert(item != null && GameTool.LS(item.name) != item.name && GameTool.LS(item.desc) != item.desc, $"{f}: item {ForgeForms.ItemOf(f)} '{(item == null ? "-" : GameTool.LS(item.name))}'");
                    }
                    var e = EffectOf("fire");
                    ev.Unlock(e.Path);
                    GiveBasis(60);
                    FillEssence();
                    var talent = Player.GetDynProperty(ModLib.Enum.UnitDynPropertyEnum.Talent);
                    if (talent.value < 100) talent.baseValue += 100 - talent.value;
                    c.Assert(Why(ForgePatternEnum.Projectile) == null, $"projectiles are known to everybody ({Why(ForgePatternEnum.Projectile)})");
                    c.Assert((Why(ForgePatternEnum.Trap) ?? "").Contains(SkillForgeEvent.FormName("Trap")), $"a trap needs its manual: {Why(ForgePatternEnum.Trap)}");
                    c.Assert(ev.CannotForge(Player, ForgeFormula.SKILL_RIGHT, new List<ForgeStage> { ForgeFormula.DefaultStage(e, ForgePatternEnum.Trap) }, false) == null, "NPCs know every form");
                })
                .Step("study from the item", c =>
                {
                    Player.AddUnitProp(ForgeForms.ItemOf("Trap"), 1);
                    var prop = Player.GetUnitProps().FirstOrDefault(x => x.propsID == ForgeForms.ItemOf("Trap"));
                    if (!c.Assert(prop != null, "the manual is in the bag")) return;
                    var ui = g.ui.OpenUISafe<UIPropInfo>(UIType.PropInfo);
                    ui.InitData(Player, prop, UnityEngine.Vector3.zero, true);
                    // the left click of the bag
                    try { ui.OpenOption(true); } catch (Exception ex) { c.Info($"OpenOption: {ex.Message}"); }
                }, 900)
                .Step("option", c =>
                {
                    dlgOk = ScreenTexts().Any(x => x.Trim() == GameTool.LS("doc_form_study"));
                    c.Info($"option Study shown: {dlgOk}; texts: {string.Join(" | ", ScreenTexts().Reverse<string>().Take(14))}");
                    c.Assert(dlgOk, "the item window has the option Study");
                    if (dlgOk) c.Info($"clicked {ClickButton(GameTool.LS("doc_form_study"))}");
                    CloseAll(UIType.PropInfo);
                }, 700)
                .Step("studied", c =>
                {
                    var ev = SkillForgeEvent.Instance;
                    if (!ev.Forms.Contains("Trap")) c.Assert(ev.StudyManual(ForgeForms.ItemOf("Trap")), "studied");
                    c.Assert(ev.Forms.Contains("Trap") && Player.GetUnitPropCount(ForgeForms.ItemOf("Trap")) == 0, "learnt, the manual used");
                    c.Assert(Why(ForgePatternEnum.Trap) == null, $"traps can be made now ({Why(ForgePatternEnum.Trap)})");
                    Player.AddUnitProp(ForgeForms.ItemOf("Trap"), 1);
                    c.Assert(!ev.StudyManual(ForgeForms.ItemOf("Trap")) && Player.GetUnitPropCount(ForgeForms.ItemOf("Trap")) == 1, "a known form: the manual is kept");
                    Player.RemoveUnitProp(ForgeForms.ItemOf("Trap"), 1);
                    // too hard for a first realm: refused, the manual kept
                    var realm = Player.GetGradeLvl();
                    if (realm < ForgeForms.RealmFor("Summon"))
                    {
                        Player.AddUnitProp(ForgeForms.ItemOf("Summon"), 1);
                        c.Assert(!ev.StudyManual(ForgeForms.ItemOf("Summon")) && Player.GetUnitPropCount(ForgeForms.ItemOf("Summon")) == 1, $"not enough for Summon ({SkillForgeEvent.StudyNeeds("Summon")}; insight {SkillForgeEvent.Talent(Player):0}, realm {realm}): refused, kept");
                        Player.RemoveUnitProp(ForgeForms.ItemOf("Summon"), 1);
                    }
                })
                .Step("bosses", c =>
                {
                    var rnd = new Random(3);
                    var got = Enumerable.Range(0, 200).Select(_ => ForgeForms.Draw(rnd)).ToList();
                    c.Assert(got.All(ForgeForms.ALL.Contains) && got.Count(f => !ForgeForms.IsBasic(f)) > 100, $"mostly advanced ({got.Count(f => !ForgeForms.IsBasic(f))}/200)");
                })
                .Step("travel to a city", c => TravelTo(c, FindTown(x => x.IsCity())), 1500)
                .Step("shop", c =>
                {
                    Player.AddUnitMoney(Math.Max(0, ForgeFormula.Cfg.ManualPrice * 3 - Player.GetUnitMoney()));
                    // an NPC of the player's realm creates an art: the city sells a copy of it
                    var npc = Npcs.Where(x => !x.isDie && x.GetGradeLvl() <= Player.GetGradeLvl() + 1).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    npcArt = npc == null ? null : SkillForgeEvent.Instance.NpcCreate(npc, false);
                    c.Info($"NPC art: {npcArt?.Name} ({npcArt?.SoleId}) by {npc?.GetName()}, grade {npcArt?.Grade}, quality {npcArt?.Level}");
                    if (npcArt != null) Player.AddUnitMoney(ForgeFormula.NpcArtPrice(npcArt.Grade, npcArt.Level) * 2);
                    SkillForgeEvent.OpenManualShop(BagTown(c));
                }, 1200)
                .Wait("shop open", c => SkillForgeEvent.ManualShop != null, 8000, 300)
                .Step("buy", c =>
                {
                    c.Info($"sold: {string.Join(", ", SkillForgeEvent.ShopForms)}");
                    c.AssertEqual(ForgeFormula.Cfg.ManualStock, SkillForgeEvent.ShopForms.Count, "manuals of the year");
                    c.Assert(SkillForgeEvent.ShopForms.All(ForgeForms.IsBasic), "basic ones only");
                    bought = SkillForgeEvent.ShopForms.First(f => !SkillForgeEvent.Instance.Forms.Contains(f));
                    var money = Player.GetUnitMoney();
                    c.Assert(SkillForgeEvent.BuyManual(bought), $"bought {bought}");
                    c.AssertEqual(money - SkillForgeEvent.ManualPrice(bought), Player.GetUnitMoney(), "paid");
                    c.AssertEqual(1, Player.GetUnitPropCount(ForgeForms.ItemOf(bought)), "in the bag");
                    c.Assert(!SkillForgeEvent.BuyManual(bought), "not twice");
                    c.Assert(!SkillForgeEvent.BuyManual("Summon"), "an advanced one is not sold");
                }, 900)
                .Step("NPC arts", c =>
                {
                    var town = BagTown(c);
                    c.Info($"NPC arts sold: {string.Join(", ", SkillForgeEvent.ShopArts.Select(x => $"{x.Name} ({x.SoleId}, grade {x.Grade}, {ForgeFormula.NpcArtPrice(x.Grade, x.Level)})"))}");
                    c.Assert(SkillForgeEvent.ShopArts.Count > 0 && SkillForgeEvent.ShopArts.Count <= ForgeFormula.Cfg.NpcArtStock, $"at most {ForgeFormula.Cfg.NpcArtStock} NPC arts a year");
                    c.Assert(SkillForgeEvent.ShopArts.All(x => x.SourceId == null && x.CreatorId != SkillForgeEvent.PlayerId && x.Grade <= Player.GetGradeLvl() + 1), "arts created by NPCs, at most a realm above the player");
                    var art = SkillForgeEvent.ShopArts.FirstOrDefault();
                    if (art == null) return;
                    var money = Player.GetUnitMoney();
                    var copy = SkillForgeEvent.BuyNpcArt(town, art);
                    c.Assert(copy != null, $"a copy of '{art.Name}' bought");
                    c.AssertEqual(money - ForgeFormula.NpcArtPrice(art.Grade, art.Level), Player.GetUnitMoney(), "paid");
                    c.Assert(Player.GetUnitProps().Any(x => x.soleID == copy), "the book in the bag");
                    c.AssertEqual(art.SoleId, SkillForgeEvent.GetBook(copy)?.SourceId, "the copy keeps the art (its book)");
                    c.Assert(SkillForgeEvent.BuyNpcArt(town, art) == null, "once a year");
                    if (copy != null) Player.RemoveUnitProp(copy);
                    SkillForgeEvent.Instance.NpcArtsBought.Clear();
                }, 900)
                .Step("manuals button", c =>
                {
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo);
                    var text = SkillForgeEvent.ClickManuals();
                    c.Assert(SkillForgeEvent.Instance.Forms.Contains(bought), "the manuals of the bag are studied");
                    c.Assert((text ?? "").Contains(SkillForgeEvent.FormName("Summon")), "and what is missing is listed");
                }, 900)
                .Step("option off", c =>
                {
                    CloseAll(UIType.TextInfo);
                    ForgeFormula.Cfg.UnlockAllForms = true;
                    c.Assert(SkillForgeEvent.Instance.KnowsForm("Summon"), "with UnlockAllForms every form is known");
                    ForgeFormula.Cfg.UnlockAllForms = false;
                    SkillForgeEvent.Instance.Forms = saved;
                }, 300);
        }
    }
}
