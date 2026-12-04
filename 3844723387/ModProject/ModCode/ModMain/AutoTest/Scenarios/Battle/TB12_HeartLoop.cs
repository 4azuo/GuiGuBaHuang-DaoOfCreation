using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using ModLib.Mod;
using System.Collections.Generic;
using System.Linq;
using Vector2 = UnityEngine.Vector2;
using Time = UnityEngine.Time;
using static MOD_rLvJjS.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static MOD_rLvJjS.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-12: a heart art never fires itself or another heart art through its own hits (ForgePassives.OnHit, the source of
    /// the hit). In a duel, the opponent sent far away and bound, a hostile monster beside the player (kept alive):
    /// (1) a heart art of the player every hit, a field of many hits: one plain hit of the player fires it once; with the
    /// guard off (ForgePassives.HeartHitsFire, to show the loop) its field fires it again and again; (2) the player and the
    /// monster each with a heart art when hit: one plain hit, the monster answers once; guard off: they answer each other;
    /// (3) a resistance (stance): a status / knockback shrugged off; a stance cast with ResistPercent gives it; (4) a
    /// knockback by body size (PushFactor; none above PushMaxBodySize); (5) Blind: the player's screen darkened but a
    /// circle, a blinded monster's forged cast aimed wide, the screen clear after; the effect of Blind on a monster (picture);
    /// (6) Seal by kind: one slot (its state of the game, its forged art refused and told), at random, the heart arts, the
    /// treasures; a frozen unit's heart art refused; (7) a refused cast told to the player (MP short, more than all the MP), once
    /// in a while.
    /// </summary>
    public class TB12_HeartLoop : IScenarioDefinition
    {
        public string Id => "TB-12";

        /// <summary>A window long enough for a loop to show (cooldown 1 s of the heart arts).</summary>
        private const float WINDOW = 6f;

        public Scenario Create()
        {
            WorldUnitBase npc = null;
            ForgedBook plainBook = null, everyBook = null, onHitBook = null, monstBook = null, stanceBook = null;
            string leftId = null, oldLeft = null;
            UnitCtrlBase monst = null;
            float t0 = 0f;
            int every0 = 0, onHit0 = 0, seen0 = 0, skipped0 = 0;
            int everyOn = -1, everyOff = -1, answerOn = -1, answerOff = -1;
            bool eventsCome = false;

            UnitCtrlBase Foe() => BattleUnitOf(npc);

            int FiresOf(ForgeTriggerEnum t) => ForgePassives.Fires.TryGetValue(t, out var n) ? n : 0;
            int FiresOfBook(ForgedBook b) => b != null && ForgePassives.FiresByBook.TryGetValue(b.SoleId, out var n) ? n : 0;
            int player0 = 0, monst0 = 0;
            var dramas = 0;

            // other enemies near the player cleared (tests: how many)
            var Cleared = 0;
            void KeepAll()
            {
                ProtectPlayer();
                // a drama of the game stops the battle (the town guards step in a duel in a town...): closed
                if (DismissDramas() > 0) dramas++;
                // the duel opponent kept far and silent: its own hits on the player would fire the player's heart art
                var foe = Foe();
                var pl = ModBattleEvent.PlayerUnit;
                if (foe != null && pl != null && !foe.isDie)
                {
                    if (((Vector2)foe.transform.position - (Vector2)pl.transform.position).magnitude < 12f) foe.MoveUnit((Vector2)pl.transform.position + new Vector2(18f, 0f));
                    if (!foe.IsState(UnitStateType.NotMove)) foe.AddState(UnitStateType.NotMove, 120f);
                    if (!foe.IsState(UnitStateType.NotUserAllSkill)) foe.AddState(UnitStateType.NotUserAllSkill, 120f);
                }
                if (monst != null && !monst.isDie) { BattleHelper.KeepAlive(monst); monst.data.hp = monst.data.maxHP.value; }
                // the other enemies near the player (monsters of the place): the heart arts aim at the nearest enemy
                if (pl != null && monst != null) Cleared += ClearWildMonsters(0f, monst);
                var p = ModBattleEvent.PlayerUnit;
                // HP and MP full: a loop is never stopped by a price
                if (p != null) { p.data.hp = p.data.maxHP.value; p.data.mp = p.data.maxMP.value; }
            }

            // plain forged hits of the player on the monster (2: a heart art every 2 hits): what starts every loop - the second
            // 0.3 s after the first (two hits in one frame: the game may take only one)
            var secondHitAt = -1f;
            void OneHit()
            {
                var p = ModBattleEvent.PlayerUnit;
                if (p == null || monst == null || plainBook == null) return;
                ForgeBattle.Hit(p, monst, plainBook.Stages[0], ForgeFormula.Budget(plainBook.Grade, plainBook.MartialType, plainBook.Level, plainBook.Fused, plainBook.Boosts), plainBook);
            }
            void PlainHit(int hits)
            {
                OneHit();
                if (hits > 1) secondHitAt = Time.time + 0.3f;
            }

            // hits: 2 for the heart art every 2 hits, 1 for the answers (a second hit after the monster's cooldown would be
            // answered again)
            void Begin(int hits = 1)
            {
                KeepAll();
                // the player held where it stands: an answer (1.2 s late) must find it, else the exchange ends by a miss
                ModBattleEvent.PlayerUnit?.AddState(UnitStateType.NotMove, WINDOW + 1f);
                player0 = FiresOfBook(onHitBook);
                monst0 = FiresOfBook(monstBook);
                every0 = FiresOf(ForgeTriggerEnum.EveryHits);
                onHit0 = FiresOf(ForgeTriggerEnum.OnHit);
                seen0 = ForgePassives.ForgedHitsSeen;
                skipped0 = ForgePassives.HeartHitsSkipped;
                PlainHit(hits);
                t0 = Time.time;
            }

            bool Waited()
            {
                KeepAll();
                if (secondHitAt > 0f && Time.time >= secondHitAt) { secondHitAt = -1f; OneHit(); }
                return Time.time - t0 >= WINDOW;
            }

            string Counts() => $"every hits fired {FiresOf(ForgeTriggerEnum.EveryHits) - every0}, when hit fired {FiresOf(ForgeTriggerEnum.OnHit) - onHit0}, forged hits seen {ForgePassives.ForgedHitsSeen - seen0}, hits of heart arts skipped {ForgePassives.HeartHitsSkipped - skipped0}";

            void Stop(params ForgedBook[] books)
            {
                foreach (var b in books) ForgePassives.Remove(b);
                ForgePassives.HeartHitsFire = false;
                ForgeBattle.StopAll();
            }

            return new Scenario { Id = "TB-12", Feature = "ForgePassives", Title = "Heart arts never fire themselves through their own hits; resistance; push by body; blind; seal kinds; refused casts told", Overlay = false }
                .Step("prepare", c =>
                {
                    // the monster is kept silent by NotUserAllSkill, yet its heart art must answer (parts 1, 2)
                    ForgeStatuses.HeartsIgnoreGameStates = true;
                    npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC to fight")) return;
                    plainBook = Forge(c, ForgeFormula.SKILL_LEFT, TestEffect("explosion"), ForgePatternEnum.Strike, s => { s.Hits = 1; s.Radius = 2f; });
                    // a field of ~5 hits; every 2 hits, chance 100 %, cooldown 1 s (the insight of a new character)
                    everyBook = Forge(c, ForgeFormula.ABILITY, TestEffect("explosion"), ForgePatternEnum.Field, s => { s.Radius = 3f; s.LifeMs = 2000; s.IntervalMs = 400; }, null, ForgeTriggerEnum.EveryHits, 100, 1f, 2);
                    // an answer lands after the cooldown (1.2 s > 1 s): else the cooldown alone ends the exchange
                    onHitBook = Forge(c, ForgeFormula.ABILITY, TestEffect("explosion"), ForgePatternEnum.Strike, s => { s.Hits = 1; s.Radius = 2f; s.DelayMs = 1200; }, null, ForgeTriggerEnum.OnHit, 100, 1f);
                    monstBook = Forge(c, ForgeFormula.ABILITY, TestEffect("explosion"), ForgePatternEnum.Strike, s => { s.Hits = 1; s.Radius = 2f; s.DelayMs = 1200; }, null, ForgeTriggerEnum.OnHit, 100, 1f);
                    stanceBook = Forge(c, ForgeFormula.SKILL_RIGHT, TestEffect("explosion"), ForgePatternEnum.Stance, s => { s.HealPercent = 0; s.AttackPercent = 0; s.DefensePercent = 0; s.ResistPercent = 60; s.LifeMs = 8000; s.DelayMs = 0; });
                    c.Assert(plainBook != null && everyBook != null && onHitBook != null && monstBook != null && stanceBook != null, "the books made");
                    // the plain book learnt in the martial art slot (the battle panel shows it)
                    var learnt = plainBook != null ? Learn(c, plainBook) : null;
                    if (learnt != null) { leftId = learnt.data.soleID; oldLeft = Player.data.unitData.skillLeft; Il2CppWriteHelper.SetField(Player.data.unitData, "skillLeft", leftId); }
                }, 500)
                .Step("start duel", c => { if (npc != null) StartRealDuel(npc); })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return npc == null || InBattle; }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || StartBattle(); }, 60000, 1000)
                .Step("monster beside the player", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    var foe = Foe();
                    if (!c.Assert(InBattle && p != null, "in the battle")) return;
                    // the opponent far away and bound: the heart arts aim at the monster
                    if (foe != null)
                    {
                        BattleHelper.KeepAlive(foe);
                        foe.MoveUnit((Vector2)p.transform.position + new Vector2(18f, 0f));
                        foe.AddState(UnitStateType.NotMove, 120f);
                        foe.AddState(UnitStateType.NotUserAllSkill, 120f);
                    }
                    var id = SummonCatalogHelper.All.First(x => !x.StandsStill).Id;
                    monst = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(id, (Vector2)p.transform.position + new Vector2(2f, 0f), UnitType.Monst, 10);
                    if (!c.Assert(monst != null, "a hostile monster")) return;
                    monst.AddState(UnitStateType.NotMove, 120f);
                    monst.AddState(UnitStateType.NotUserAllSkill, 120f);
                    KeepAll();
                    c.Info($"monster {id}: enemy of the player {p.IsEnemy(monst)}, body {ForgeBattle.BodySize(monst):0.00}; heart arts of the battle {ForgePassives.Count}");
                }, 1000)

                // (1) every hit: the guard on, then off
                .Step("every hits: guard on", c => { ForgePassives.Add(ModBattleEvent.PlayerUnit, everyBook); Begin(2); }, 0)
                .Wait("every hits: window", c => Waited(), 20000, 100)
                .Step("every hits: guard on report", c =>
                {
                    everyOn = FiresOf(ForgeTriggerEnum.EveryHits) - every0;
                    eventsCome = ForgePassives.ForgedHitsSeen > seen0;
                    c.Info($"[guard on] {Counts()}");
                    Stop(everyBook);
                    if (!c.Assert(eventsCome, "a forged hit on the monster raises the game's hit event (else no loop can be built)")) return;
                    c.Assert(everyOn == 1, $"fired once, by the plain hit only ({everyOn})");
                    c.Assert(ForgePassives.HeartHitsSkipped > skipped0, "the hits of its field were skipped");
                }, 2500)
                .Step("every hits: guard off", c => { ForgePassives.HeartHitsFire = true; ForgePassives.Add(ModBattleEvent.PlayerUnit, everyBook); Begin(2); }, 0)
                .Wait("every hits: window off", c => Waited(), 20000, 100)
                .Step("every hits: guard off report", c =>
                {
                    everyOff = FiresOf(ForgeTriggerEnum.EveryHits) - every0;
                    c.Info($"[guard off] {Counts()}");
                    Stop(everyBook);
                    if (eventsCome) c.Assert(everyOff >= 3, $"without the guard its own field fires it again and again ({everyOff} in {WINDOW} s): the loop is real");
                }, 2500)

                // (2) both hit when hit: the guard on, then off
                .Step("answer: guard on", c =>
                {
                    ForgePassives.HitLog = new List<string>();
                    ForgePassives.Add(ModBattleEvent.PlayerUnit, onHitBook);
                    ForgePassives.Add(monst, monstBook);
                    Begin();
                }, 0)
                .Wait("answer: window", c => Waited(), 20000, 100)
                .Step("answer: guard on report", c =>
                {
                    answerOn = FiresOf(ForgeTriggerEnum.OnHit) - onHit0;
                    var byMonst = FiresOfBook(monstBook) - monst0;
                    var byPlayer = FiresOfBook(onHitBook) - player0;
                    c.Info($"[answer, guard on] {Counts()}; the monster's art {byMonst}, the player's {byPlayer}; hits seen: {string.Join(" | ", ForgePassives.HitLog ?? new List<string>())}");
                    ForgePassives.HitLog = null;
                    Stop(onHitBook, monstBook);
                    if (eventsCome) c.Assert(byMonst == 1 && byPlayer == 0, $"the monster answers the plain hit once, the player not its answer (monster {byMonst}, player {byPlayer})");
                }, 2500)
                .Step("answer: guard off", c =>
                {
                    ForgePassives.HitLog = new List<string>();
                    ForgePassives.HeartHitsFire = true;
                    ForgePassives.Add(ModBattleEvent.PlayerUnit, onHitBook);
                    ForgePassives.Add(monst, monstBook);
                    Begin();
                }, 0)
                .Wait("answer: window off", c => Waited(), 20000, 100)
                .Step("answer: guard off report", c =>
                {
                    answerOff = FiresOf(ForgeTriggerEnum.OnHit) - onHit0;
                    c.Info($"[answer, guard off] {Counts()}; hits seen: {string.Join(" | ", ForgePassives.HitLog ?? new List<string>())}");
                    ForgePassives.HitLog = null;
                    Stop(onHitBook, monstBook);
                    if (eventsCome) c.Assert(answerOff >= 4, $"without the guard they answer each other ({answerOff} in {WINDOW} s)");
                }, 2500)

                // (3) resistance
                .Step("resistance", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null || monst == null) return;
                    var chill = new ForgeStage { EffectPath = TestEffect("explosion")?.Path, Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Chill, StatusChance = 100, StatusSec = 3f };
                    var knock = new ForgeStage { EffectPath = chill.EffectPath, Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Knockback, StatusChance = 100, StatusSec = 1f };
                    int Applied(ForgeStatusEnum s) => ForgeStatuses.Applied.TryGetValue(s, out var n) ? n : 0;
                    var chill0 = Applied(ForgeStatusEnum.Chill);
                    var resisted0 = ForgeStatuses.Resisted;
                    ForgeStatuses.Ward(monst, 100, Time.time + 2f);
                    ForgeStatuses.Apply(p, monst, chill, 100);
                    Vector2 at = monst.transform.position;
                    ForgeStatuses.Apply(p, monst, knock, 100);
                    var moved = ((Vector2)monst.transform.position - at).magnitude;
                    c.Info($"[resistance 100 %] chill put {Applied(ForgeStatusEnum.Chill) - chill0}, knockback moved {moved:0.00}, shrugged off {ForgeStatuses.Resisted - resisted0}");
                    c.Assert(Applied(ForgeStatusEnum.Chill) == chill0 && moved < 0.1f && ForgeStatuses.Resisted - resisted0 == 2, "a full resistance shrugs off the chill and the knockback");
                    // the player's stance with 60 % resistance
                    p.data.mp = p.data.maxMP.value;
                    ForgeBattle.Cast(p, stanceBook, p.transform.position, Vector2.right);
                }, 1000)
                .Step("resistance: stance", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null) return;
                    var r = ForgeStatuses.ResistOf(p);
                    c.Info($"[resistance] player after a stance of 60 %: {r * 100f:0} %");
                    c.Assert(System.Math.Abs(r - 0.6f) < 0.01f, "the stance gives its resistance to its caster");
                }, 500)
                // lasting resistances of a unit (DocApi 2: the races of Myriad Races), drawn after the stance
                .Step("resistance: lasting (DocApi)", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null || monst == null) return;
                    var id = p.GetWorldUnit().GetUnitId();
                    // the cap of the lasting resistances (StatusResistCap) lifted for these checks: 100 % is then certain
                    var cap0 = ForgeFormula.Cfg.StatusResistCap;
                    ForgeFormula.Cfg.StatusResistCap = 1f;
                    c.Assert(DocApi.SetStatusResist(id, "Chill", 100) && DocApi.SetStatusResist(id, "All", 50), "DocApi sets a resistance to a status and to every status");
                    c.Assert(!DocApi.SetStatusResist(id, "NoSuchStatus", 10), "an unknown status is refused");
                    c.AssertEqual(100, DocApi.GetStatusResist(id, "chill"), "resistance to the chill (any case)");
                    c.AssertEqual(50, DocApi.GetStatusResist(id, "Burn"), "resistance to the burn: the one to every status");
                    var chillR = ForgeStatuses.ResistOf(p, ForgeStatusEnum.Chill);
                    var burnR = ForgeStatuses.ResistOf(p, ForgeStatusEnum.Burn);
                    c.Info($"[lasting resistance] with the stance of 60 %: chill {chillR * 100f:0} %, burn {burnR * 100f:0} %");
                    c.Assert(System.Math.Abs(chillR - 1f) < 0.01f && System.Math.Abs(burnR - 0.8f) < 0.01f, "the stance and the lasting resistance drawn one after the other: 100 %, 1 - 0.4 x 0.5 = 80 %");
                    int Applied(ForgeStatusEnum s) => ForgeStatuses.Applied.TryGetValue(s, out var n) ? n : 0;
                    var chill0 = Applied(ForgeStatusEnum.Chill);
                    ForgeStatuses.Apply(monst, p, new ForgeStage { EffectPath = TestEffect("explosion")?.Path, Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Chill, StatusChance = 100, StatusSec = 3f }, 100);
                    c.AssertEqual(chill0, Applied(ForgeStatusEnum.Chill), "a chill on a unit with 100 % resistance to it is shrugged off");
                    DocApi.SetStatusResist(id, "Chill", 0);
                    DocApi.SetStatusResist(id, "All", 0);
                    c.AssertEqual(0, DocApi.GetStatusResist(id, "Chill"), "0 takes the resistance off");
                    ForgeFormula.Cfg.StatusResistCap = cap0;

                    // DocApi 3: sources do not replace each other (1 - Π(1 - r)), a provider, the cap
                    DocApi.SetStatusResist("test.a", id, "Poison", 50);
                    DocApi.SetStatusResist("test.b", id, "Poison", 50);
                    c.AssertEqual(50, DocApi.GetStatusResist("test.a", id, "Poison"), "the resistance of one source");
                    c.AssertEqual(75, DocApi.GetStatusResist(id, "Poison"), "two sources of 50 %: 1 - 0.5 x 0.5 = 75 %");
                    DocApi.RegisterStatusResistProvider("test.c", new System.Func<string, string, int>((u, s) => u == id && s == "Poison" ? 100 : 0));
                    c.AssertEqual((int)System.Math.Round(ForgeFormula.Cfg.StatusResistCap * 100f), DocApi.GetStatusResist(id, "Poison"), "a provider of 100 %: the total held at StatusResistCap");
                    c.AssertEqual(0, DocApi.GetStatusResist(id, "Burn"), "the provider and the sources only for the poison");
                    DocApi.RegisterStatusResistProvider("test.c", null);
                    DocApi.SetStatusResist("test.a", id, "Poison", 0);
                    DocApi.SetStatusResist("test.b", id, "Poison", 0);
                    c.AssertEqual(0, DocApi.GetStatusResist(id, "Poison"), "sources and provider taken off");

                    // DocApi 3: a status put outside a forged art (a monster on the player)
                    var weaken0 = Applied(ForgeStatusEnum.Weaken);
                    ForgeStatuses.Unward(p);
                    var put = DocApi.Inflict(monst, p, "Weaken", 2f, 100);
                    c.Info($"[inflict] weaken on the player: {put}, applied {Applied(ForgeStatusEnum.Weaken) - weaken0}");
                    c.Assert(put && Applied(ForgeStatusEnum.Weaken) == weaken0 + 1, "Inflict puts a status of the forged arts outside a forged art");
                    c.Assert(!DocApi.Inflict(monst, p, "NoSuchStatus", 2f, 100) && !DocApi.Inflict(null, p, "Weaken", 2f, 100), "unknown status or no caster: nothing");
                }, 500)

                // (4) push: a larger body is pushed less (PushFactor), none above PushMaxBodySize
                .Step("push: by body", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null) return;
                    var knock = new ForgeStage { EffectPath = TestEffect("explosion")?.Path, Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Knockback, StatusChance = 100, StatusSec = 1f };
                    var full = ForgeFormula.Cfg.Statuses["Knockback"].Value;
                    var picks = new[] { SummonCatalogHelper.All.First(x => !x.StandsStill), SummonCatalogHelper.All.FirstOrDefault(x => x.Name == "Bear"), SummonCatalogHelper.All.OrderByDescending(x => x.Hp).First() }
                        .Where(x => x != null).ToList();
                    var i = 0;
                    foreach (var m in picks)
                    {
                        var u = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(m.Id, (Vector2)p.transform.position + new Vector2(-3f, 2.5f * (i++ - 1)), UnitType.Monst, 10);
                        if (!c.Assert(u != null, $"monster {m.Name}")) continue;
                        BattleHelper.KeepAlive(u);
                        u.AddState(UnitStateType.NotMove, 10f);
                        var body = ForgeBattle.BodySize(u);
                        var expect = body > ForgeFormula.Cfg.PushMaxBodySize ? 0f : full * ForgeBattle.PushFactor(u);
                        Vector2 at = u.transform.position;
                        ForgeStatuses.Apply(p, u, knock, 100);
                        var moved = ((Vector2)u.transform.position - at).magnitude;
                        c.Info($"[push] {m.Name}: body {body:0.00}, pushed {moved:0.00} of {full} (expected {expect:0.00}; full up to {ForgeFormula.Cfg.PushRefBodySize}, none above {ForgeFormula.Cfg.PushMaxBodySize})");
                        c.Assert(System.Math.Abs(moved - expect) < 0.2f, $"{m.Name} pushed by its body ({moved:0.00} ~ {expect:0.00})");
                        try { u.Die(false, new MartialTool.HitData(u, null, 0, 0, 0)); } catch { }
                    }
                }, 500)

                // (5) blind: the player's screen dark but a circle; a blinded caster's forged casts aimed wide
                .Step("blind: put", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null) return;
                    KeepAll();
                    var blind = new ForgeStage { EffectPath = TestEffect("explosion")?.Path, Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Blind, StatusChance = 100, StatusSec = 5f };
                    // the resistances of the steps before taken off (the player's stance lasts 8 s)
                    ForgeStatuses.Unward(p);
                    ForgeStatuses.Unward(monst);
                    ForgeStatuses.Apply(monst ?? p, p, blind, 100);
                    if (monst != null) ForgeStatuses.Apply(p, monst, blind, 100);
                    c.Info($"[blind] player {ForgeStatuses.Has(p, ForgeStatusEnum.Blind)}, monster {ForgeStatuses.Has(monst, ForgeStatusEnum.Blind)}");
                    // at once: a step of the runner may take longer than the blindness
                    var casts0 = ForgeBattle.BlindCasts;
                    if (monst != null && plainBook != null)
                    {
                        monst.data.mp = monst.data.maxMP.value;
                        var sim = ForgeBattle.Cast(monst, plainBook, monst.transform.position, (Vector2)p.transform.position - (Vector2)monst.transform.position);
                        c.Info($"[blind] monster cast {(sim != null ? "made" : "refused")}, aimed wide {ForgeBattle.BlindCasts - casts0}");
                        c.Assert(ForgeBattle.BlindCasts > casts0, "a blinded monster's forged cast is aimed wide");
                    }
                }, 0)
                .Wait("blind: shown", c => { KeepAll(); return BlindOverlay.Shown; }, 3000, 50)
                .Step("blind: shown check", c =>
                {
                    c.Snap("blind");
                    c.Assert(BlindOverlay.Shown, $"the player blinded: the screen dark but a circle around them ({BlindOverlay.State})");
                }, 0)
                .Wait("blind: over", c => { KeepAll(); return !BlindOverlay.Shown; }, 10000, 100)
                .Step("blind: over check", c => c.Assert(!BlindOverlay.Shown && !ForgeStatuses.Has(ModBattleEvent.PlayerUnit, ForgeStatusEnum.Blind), "the screen clear again when the blindness ends"), 500)
                // the effect of Blind on a monster alone (the screen of the player clear): seen in the picture
                .Step("blind: effect on a monster", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null || monst == null) return;
                    KeepAll();
                    var blind = new ForgeStage { EffectPath = TestEffect("explosion")?.Path, Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Blind, StatusChance = 100, StatusSec = 4f };
                    ForgeStatuses.Apply(p, monst, blind, 100);
                    c.Info($"[blind effect] {ForgeFormula.StatusCfg(ForgeStatusEnum.Blind)?.Effect}: made {ForgeStatuses.HasFx(monst, ForgeStatusEnum.Blind)}");
                    c.Assert(ForgeStatuses.HasFx(monst, ForgeStatusEnum.Blind), "the effect of Blind follows the blinded monster");
                }, 700)
                .Step("blind: effect picture", c => { KeepAll(); c.Snap("blind-effect"); }, 1500)
                .Step("blind: effect picture 2", c => { KeepAll(); c.Snap("blind-effect-2"); }, 300)

                // (6) seal by kind
                .Step("seal: kinds", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null || monst == null) return;
                    KeepAll();
                    ForgeStatuses.HeartsIgnoreGameStates = false;
                    ForgeStatuses.Unward(p);
                    ForgeStage Seal(ForgeSealEnum k) => new ForgeStage { EffectPath = TestEffect("explosion")?.Path, Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Seal, SealKind = k, StatusChance = 100, StatusSec = 4f };
                    // one slot: the martial art slot of the player
                    ForgeStatuses.Apply(monst, p, Seal(ForgeSealEnum.SkillLeft), 100);
                    var left = p.IsState(UnitStateType.NotUserSkilllLeft);
                    var all = p.IsState(UnitStateType.NotUserAllSkill);
                    c.Info($"[seal left] NotUserSkilllLeft {left}, NotUserAllSkill {all}; blocks: left {ForgeStatuses.Blocks(p, ForgeFormula.SKILL_LEFT)}, right {ForgeStatuses.Blocks(p, ForgeFormula.SKILL_RIGHT)}, heart {ForgeStatuses.Blocks(p, ForgeFormula.ABILITY)}");
                    c.Assert(left && !all, "a seal of the martial art slot puts its state of the game only");
                    c.Assert(ForgeStatuses.Blocks(p, ForgeFormula.SKILL_LEFT) && !ForgeStatuses.Blocks(p, ForgeFormula.SKILL_RIGHT) && !ForgeStatuses.Blocks(p, ForgeFormula.ABILITY), "it blocks that slot only");
                    // the forged art of that slot refused and told
                    var refused0 = ForgeBattle.SealRefused;
                    var told0 = ForgeBattle.Told;
                    p.data.mp = p.data.maxMP.value;
                    ForgeBattle.ResetCooldowns();
                    var sim = ForgeBattle.Cast(p, plainBook, p.transform.position, Vector2.right);
                    c.Info($"[seal left] cast {(sim == null ? "refused" : "made")}, told: {ForgeBattle.LastTold}");
                    c.Assert(sim == null && ForgeBattle.SealRefused == refused0 + 1 && ForgeBattle.Told == told0 + 1, "the sealed forged art is refused and the player told");
                    c.Snap("seal-told");
                    // the shot of the game on that slot (does the game check its state there?)
                    var calls0 = SkillForgePatches.SkillAttackCreatePatch.Calls;
                    try { p.TryCast<UnitCtrlPlayer>()?.CreateSkillAttack(MartialType.SkillLeft); } catch { }
                    c.Info($"[seal left] the game's shot of the slot while sealed: shots seen {SkillForgePatches.SkillAttackCreatePatch.Calls - calls0}");
                    // the treasures
                    ForgeStatuses.Apply(monst, p, Seal(ForgeSealEnum.Treasure), 100);
                    c.Assert(p.IsState(UnitStateType.NotUserPill) && p.IsState(UnitStateType.NotUserMagicWeapon), "a seal of the treasures: pills and magic weapon");
                    // at random: one of the four slots
                    int Put(ForgeSealEnum k) => ForgeStatuses.SealsPut.TryGetValue(k, out var n) ? n : 0;
                    int Slots() => Put(ForgeSealEnum.SkillLeft) + Put(ForgeSealEnum.SkillRight) + Put(ForgeSealEnum.Step) + Put(ForgeSealEnum.Ultimate);
                    var slots0 = Slots();
                    // on the player (on the monster it could seal its martial art slot: the check of the heart arts below)
                    ForgeStatuses.Apply(monst, p, Seal(ForgeSealEnum.Random), 100);
                    c.Assert(Slots() == slots0 + 1 && Put(ForgeSealEnum.Random) == 0, "a seal at random seals one of the four slots");
                    // the heart arts of the monster
                    ForgeStatuses.Apply(p, monst, Seal(ForgeSealEnum.Heart), 100);
                    monst.data.mp = monst.data.maxMP.value;
                    var heart = ForgeBattle.Cast(monst, monstBook, monst.transform.position, Vector2.left);
                    c.Assert(heart == null && ForgeStatuses.Blocks(monst, ForgeFormula.ABILITY) && !ForgeStatuses.Blocks(monst, ForgeFormula.SKILL_LEFT), "a seal of the heart arts refuses them only");
                }, 500)
                .Step("panel: sealed", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null) return;
                    KeepAll();
                    BattlePanel.SetFolded(false);
                    var states = BattlePanel.States;
                    c.Info($"[panel] shown {BattlePanel.Shown}, rows {BattlePanel.RowCount}: {string.Join("; ", states.Select(x => x.Key + " = " + x.Value))}");
                    c.Assert(BattlePanel.Shown && BattlePanel.RowCount >= 1, "the battle panel shows the arts of the player");
                    if (leftId != null && c.Assert(states.ContainsKey(leftId), "the forged martial art in the panel"))
                    {
                        c.Assert(states[leftId].Contains(GameTool.LS("doc_bp_sealed")), $"its row tells it is sealed ({states[leftId]})");
                        var tip = BattlePanel.TipOf(leftId) ?? "";
                        c.Info($"[panel] tip of the martial art: {tip.Replace("\n", " | ")}");
                        c.Assert(tip.Contains(LocalTextHelper.LSF("doc_skillforge_nocast_sealed", "").Trim()), "its tip tells why");
                    }
                    // its tip shown (the mouse taken over the row)
                    BattlePanel.HoverOverride = leftId;
                }, 300)
                .Step("panel: tip", c => { c.Snap("panel-tip"); }, 500)
                .Step("panel: fold", c => { BattlePanel.HoverOverride = null; BattlePanel.SetFolded(true); }, 300)
                .Step("panel: folded", c =>
                {
                    c.Snap("panel-folded");
                    c.Assert(BattlePanel.Folded && BattlePanel.Shown, "its title folds it (still shown)");
                    BattlePanel.SetFolded(false);
                }, 300)
                .Step("seal: frozen heart", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null) return;
                    KeepAll();
                    // the player's heart art while frozen (a state of the game: no art at all)
                    var freeze = new ForgeStage { EffectPath = TestEffect("explosion")?.Path, Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Freeze, StatusChance = 100, StatusSec = 2f };
                    ForgeStatuses.Apply(monst ?? p, p, freeze, 100);
                    p.data.mp = p.data.maxMP.value;
                    var sim = ForgeBattle.Cast(p, onHitBook, p.transform.position, Vector2.right);
                    c.Assert(sim == null && ForgeStatuses.Blocks(p, ForgeFormula.ABILITY), "a frozen unit's heart art is not cast");
                }, 2500)

                // (9) a plain status and stacks of the same kind: the stronger part counts, whatever came first
                .Step("mix: plain then stacks", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null || monst == null) return;
                    KeepAll();
                    ForgeStatuses.Clear();
                    ForgeStatuses.Unward(monst);
                    var plain = new ForgeStage { EffectPath = TestEffect("explosion")?.Path, Pattern = ForgePatternEnum.Strike, Status = ForgeStatusEnum.Chill, StatusChance = 100, StatusSec = 5f };
                    var stack = plain.Clone(); stack.StatusStack = true;
                    var speed0 = monst.data.moveSpeed.value;
                    ForgeStatuses.Apply(p, monst, plain, 100);
                    var a = ForgeStatuses.StrengthOf(monst, ForgeStatusEnum.Chill);
                    var speedPlain = monst.data.moveSpeed.value;
                    ForgeStatuses.Apply(p, monst, stack, 100);
                    ForgeStatuses.Apply(p, monst, stack, 100);
                    var b = ForgeStatuses.StrengthOf(monst, ForgeStatusEnum.Chill);
                    for (var i = 0; i < 4; i++) ForgeStatuses.Apply(p, monst, stack, 100);
                    var full = ForgeStatuses.StrengthOf(monst, ForgeStatusEnum.Chill);
                    var speedFull = monst.data.moveSpeed.value;
                    c.Info($"[mix] plain {a:0.00} (speed {speed0} -> {speedPlain}), + 2 stacks {b:0.00}, + 4 more {full:0.00} (speed {speedFull})");
                    c.Assert(System.Math.Abs(a - 1f) < 0.01f && System.Math.Abs(b - 1f) < 0.01f, "plain then 2 stacks: the plain counts (1)");
                    var max = ForgeFormula.Cfg.StatusStackMax * ForgeFormula.Cfg.StatusStackValue;
                    c.Assert(System.Math.Abs(full - max) < 0.01f, $"stacks beyond the plain: they count ({full:0.00} = {max:0.00}), plain first never stops them");
                    c.Assert(speedFull < speedPlain && speedPlain < speed0, "the speed lowered more by the stacks");
                    // stacks first, then a plain hit: the plain counts in full
                    ForgeStatuses.Clear();
                    ForgeStatuses.Apply(p, monst, stack, 100);
                    ForgeStatuses.Apply(p, monst, stack, 100);
                    var s2 = ForgeStatuses.StrengthOf(monst, ForgeStatusEnum.Chill);
                    ForgeStatuses.Apply(p, monst, plain, 100);
                    var s3 = ForgeStatuses.StrengthOf(monst, ForgeStatusEnum.Chill);
                    c.Info($"[mix] 2 stacks {s2:0.00}, then plain {s3:0.00}");
                    c.Assert(System.Math.Abs(s2 - 2 * ForgeFormula.Cfg.StatusStackValue) < 0.01f && System.Math.Abs(s3 - 1f) < 0.01f, "stacks then plain: the plain counts in full");
                    ForgeStatuses.Clear();
                }, 300)

                // (7) refused casts told to the player
                .Step("refused: told", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    if (!InBattle || p == null) return;
                    KeepAll();
                    ForgeStatuses.Clear();
                    ForgeBattle.StopAll();
                    foreach (var st in new[] { UnitStateType.NotUserSkilllLeft, UnitStateType.NotUserAllSkill }) p.DelState(st);
                    // MP short (a price of 10 % MP): told once in a while
                    var told0 = ForgeBattle.Told;
                    var old = plainBook.Boosts;
                    plainBook.Boosts = new ForgeBoosts { MpPercent = 10 };
                    var need = (int)System.Math.Ceiling(p.data.maxMP.value * ForgeFormula.TotalMpPercent(plainBook.Boosts, plainBook.Stages, plainBook.ExtraMpPercent, plainBook.Flaws) / 100.0);
                    p.data.mp = 0;
                    ForgeBattle.ResetCooldowns();
                    var a = ForgeBattle.Cast(p, plainBook, p.transform.position, Vector2.right);
                    var first = ForgeBattle.LastTold;
                    var b = ForgeBattle.Cast(p, plainBook, p.transform.position, Vector2.right);
                    c.Info($"[refused] MP 0 of {need} needed: told '{first}'; told {ForgeBattle.Told - told0} for 2 refusals");
                    c.Assert(a == null && b == null && ForgeBattle.Told == told0 + 1 && need > 0 && (first ?? "").Contains(need.ToString()), "a cast short of MP is told once, with the MP needed");
                    c.Snap("refused-mp");
                    // a book dearer than all the MP (an old book whose price went up): refused, nothing paid
                    plainBook.Boosts = new ForgeBoosts { MpPercent = 120 };
                    p.data.mp = p.data.maxMP.value;
                    var d = ForgeBattle.Cast(p, plainBook, p.transform.position, Vector2.right);
                    plainBook.Boosts = old;
                    c.Info($"[refused] over all the MP: told '{ForgeBattle.LastTold}'");
                    c.Assert(d == null && ForgeBattle.Told == told0 + 2 && p.data.mp == p.data.maxMP.value, "a book dearer than all the MP is refused (nothing paid) and told");
                }, 1500)
                .Step("summary", c => c.Info($"SUMMARY dramas closed {dramas}, other enemies near cleared {Cleared}; every hits: guard on {everyOn}, off {everyOff}; answer: guard on {answerOn}, off {answerOff}; hit events come {eventsCome}"), 100)
                .Step("win", c =>
                {
                    ForgePassives.HeartHitsFire = false;
                    try { if (monst != null && !monst.isDie) monst.Die(false, new MartialTool.HitData(monst, null, 0, 0, 0)); } catch { }
                    if (InBattle) EndBattle(true);
                }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("restore", c =>
                {
                    ForgePassives.HeartHitsFire = false;
                    ForgeStatuses.HeartsIgnoreGameStates = false;
                    if (oldLeft != null) Il2CppWriteHelper.SetField(Player.data.unitData, "skillLeft", oldLeft);
                    c.Assert(OnMap, "player back on the world map");
                }, 1000);
        }
    }
}
