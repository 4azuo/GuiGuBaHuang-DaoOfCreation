using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using Vector2 = UnityEngine.Vector2;
using static MOD_rLvJjS.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static MOD_rLvJjS.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-14 (StatusIcons with several bosses): in a duel, two bosses of the game are called; each gets its own statuses
    /// (one: weaken; the other: poison x2 and burn). Each boss bar of the game shows the row of its own boss (matched by the
    /// HP the bar writes), from the right end of the bar, as large as the game's icons there; a boss killed: its row goes.
    /// </summary>
    public class TB14_StatusIconsBosses : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TB-14";

        /// <summary>Bosses of the game config tried in this order (as TB-07): the first two the game makes a BOSS.</summary>
        private static readonly int[] BOSSES = { 20052, 20053, 20054, 2000221, 2000202, 3100055 };

        public Scenario Create()
        {
            WorldUnitBase npc = null;
            // made in a step: Create() also runs in the unit tests (no game type there)
            List<UnitCtrlBase> bosses = null;
            return new Scenario { Id = "TB-14", Feature = "StatusIcons", Title = "Status icons with several bosses: each bar shows its own boss's statuses", Overlay = false }
                .Step("start duel", c =>
                {
                    bosses = new List<UnitCtrlBase>();
                    npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC to fight")) return;
                    StartRealDuel(npc);
                })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return npc == null || InBattle; }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || StartBattle(); }, 60000, 1000)
                .Step("two bosses called", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null) return;
                    var foe = BattleUnitOf(npc);
                    if (foe != null) BattleHelper.KeepAlive(foe);
                    foreach (var id in BOSSES)
                    {
                        if (bosses.Count >= 2) break;
                        var m = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(id, (Vector2)p.transform.position + new Vector2(4f, 1f + 2.5f * bosses.Count), UnitType.Monst, 10);
                        if (m == null) { c.Info($"{id}: not made"); continue; }
                        if (m.IsBoss()) { m.DelState(UnitStateType.Invincible); bosses.Add(m); continue; }
                        m.Die(false, new MartialTool.HitData(m, null, 0, 0, 0));
                    }
                    c.Info(string.Join("; ", bosses.Select(b => $"boss {b.data.hp}/{b.data.maxHP.value}")));
                    c.Assert(bosses.Count == 2, "two bosses of the game in the battle");
                }, 2000)
                .Step("statuses put", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (bosses == null || bosses.Count < 2 || p == null) return;
                    ForgeStage S(ForgeStatusEnum s, bool stack = false) => new ForgeStage { Pattern = ForgePatternEnum.Strike, Status = s, StatusChance = 100, StatusSec = 10f, StatusStack = stack };
                    ForgeStatuses.Apply(p, bosses[0], S(ForgeStatusEnum.Weaken), 1);
                    for (var i = 0; i < 2; i++) ForgeStatuses.Apply(p, bosses[1], S(ForgeStatusEnum.Poison, true), 1);
                    ForgeStatuses.Apply(p, bosses[1], S(ForgeStatusEnum.Burn), 1);
                    // a status hit again keeps its effect (a crowded battle: never an effect made a hit)
                    var made = ForgeStatuses.FxMade;
                    for (var i = 0; i < 20; i++) ForgeStatuses.Apply(p, bosses[0], S(ForgeStatusEnum.Weaken), 1);
                    c.AssertEqual(made, ForgeStatuses.FxMade, "a status renewed 20 times: no effect made again");
                    // a status of the game on each (its icon under the bar, on the left: the size the mod's follow)
                    foreach (var b in bosses)
                        try { b.AddEffect(313111, b, new SkillCreateData()); } catch (Exception ex) { c.Info($"game effect: {ex.Message}"); }
                }, 1000)
                .Step("each bar its boss", c =>
                {
                    if (bosses == null || bosses.Count < 2) return;
                    var info = g.ui.GetUI<UIBattleInfo>(UIType.BattleInfo)?.uiInfo;
                    var bars = 0;
                    for (var i = 0; i < (info?.goBossRoot?.transform.childCount ?? 0); i++)
                        if (info.goBossRoot.transform.GetChild(i).gameObject.activeInHierarchy) bars++;
                    var rows = StatusIcons.BossRows;
                    c.Info($"boss bars of the game {bars}; rows {string.Join(", ", rows.Select(r => $"{r.Key?.data?.hp}/{r.Key?.data?.maxHP.value}: {r.Value.Key} cells on bar {r.Value.Value?.name}"))}; scale {StatusIcons.BossScale:0.00}");
                    if (!c.Assert(bars >= 2, "the game shows a bar for each boss")) return;
                    c.AssertEqual(2, rows.Count, "a row for each boss bar");
                    var a = rows.FirstOrDefault(r => r.Key != null && r.Key.Pointer == bosses[0].Pointer);
                    var b = rows.FirstOrDefault(r => r.Key != null && r.Key.Pointer == bosses[1].Pointer);
                    // the statuses of each boss (the player's own forged attack may add one): its row shows them all
                    int Count(UnitCtrlBase u) { var l = new List<ForgeStatuses.Shown>(); ForgeStatuses.ShownOn(u, l); return l.Count + (ForgeStatuses.WardOn(u, out _) > 0 ? 1 : 0); }
                    c.Info($"statuses: first boss {Count(bosses[0])}, second {Count(bosses[1])}");
                    c.Assert(Count(bosses[0]) >= 1 && Count(bosses[1]) >= 2, "the statuses put (weaken; poison and burn)");
                    c.AssertEqual(Count(bosses[0]), a.Value.Key, "the first boss's row: its own statuses");
                    c.AssertEqual(Count(bosses[1]), b.Value.Key, "the second boss's row: its own statuses");
                    c.Assert(a.Value.Value != null && b.Value.Value != null && a.Value.Value != b.Value.Value, "on two bars");
                    // the bar a row hangs on writes the HP of its boss
                    foreach (var r in rows)
                    {
                        var hpText = r.Value.Value?.GetComponentsInChildren<UnityEngine.UI.Text>(false).FirstOrDefault(t => t.name == "TextBOSSHP")?.text ?? "";
                        c.Assert(new string(hpText.Where(char.IsDigit).ToArray()) == $"{r.Key.data.hp}{r.Key.data.maxHP.value}", $"the bar of the row writes its boss's HP ({hpText})");
                    }
                    c.Assert(StatusIcons.BossScale < 0.99f, "the boss rows drawn as small as the game's icons there");
                }, 300)
                .Step("a boss killed", c =>
                {
                    if (bosses == null || bosses.Count < 2) return;
                    bosses[0].DelState(UnitStateType.NotDie);
                    PlayerKill(bosses[0]);
                    c.Assert(bosses[0].isDie, "the first boss is dead");
                }, 1500)
                .Step("its row gone", c =>
                {
                    if (bosses == null || bosses.Count < 2) return;
                    var rows = StatusIcons.BossRows;
                    c.Info($"rows {string.Join(", ", rows.Select(r => $"{r.Key?.data?.hp}: {r.Value.Key} cells"))}");
                    c.Assert(rows.All(r => r.Key == null || r.Key.Pointer != bosses[0].Pointer), "no row for the dead boss");
                    c.Assert(rows.Any(r => r.Key != null && r.Key.Pointer == bosses[1].Pointer && r.Value.Key >= 2), "the other boss keeps its row");
                }, 300)
                .Step("win", c => { if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("restore", c =>
                {
                    c.Assert(ForgeStatuses.Count == 0, "no status left after the battle");
                    c.Assert(StatusIcons.BossRows.Count == 0, "no row left after the battle");
                    c.Assert(OnMap, "player back on the world map");
                }, 1000);
        }
    }
}
