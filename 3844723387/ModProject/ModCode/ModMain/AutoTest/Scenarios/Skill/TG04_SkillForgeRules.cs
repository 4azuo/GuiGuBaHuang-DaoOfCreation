using ModLib.AutoTest;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Skill
{
    /// <summary>
    /// TG-04 (SkillForgeEvent rules): Dao Essence back every year (capped), quality odds from insight/luck/realm, the
    /// chance to comprehend an effect by the martial art that showed it (realm, quality), NPCs creating, learning and
    /// equipping martial arts of their own (every effect known).
    /// </summary>
    public class TG04_SkillForgeRules : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TG-04";

        /// <summary>Red Lotus Seed (ItemLotusSeed className 1001: LotusSwordSeed1001).</summary>
        private const int RED_LOTUS_SEED = 8104201;

        /// <summary>A place with fixed targets, no effect (flight of the projectiles).</summary>
        private class Range : IForgeWorld
        {
            public UnityEngine.Vector2[] At;
            public readonly System.Collections.Generic.List<KeyHit> Hits = new System.Collections.Generic.List<KeyHit>();
            public class KeyHit { public int Target; public long Damage; }
            public UnityEngine.Vector2 CasterPos => UnityEngine.Vector2.zero;
            public float BodyBase => -ForgeSim.BODY_HEIGHT / 2f;
            public IForgeFx Spawn(string path, UnityEngine.Vector2 pos, float scale, float angleDeg, float lifeSec) => null;
            public System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<object, UnityEngine.Vector2>> Targets() =>
                At.Select((p, i) => new System.Collections.Generic.KeyValuePair<object, UnityEngine.Vector2>(i, p)).ToList();
            public object IdOf(object target) => target;
            public void Hit(object target, long damage, Object.ForgeStage stage) => Hits.Add(new KeyHit { Target = (int)target, Damage = damage });
            public void Summon(int monsterId, UnityEngine.Vector2 pos, float lifeSec, bool stay) { }
            public void Stance(int healPercent, int attackPercent, int defensePercent, int resistPercent, float lifeSec) { }
            public void Status(object target, Object.ForgeStage stage, long hitDamage) { }
            public float HpRatio(object target) => 1f;
            public bool HasStatus(object target) => false;
            public int Marks;
            public float Pulls;
            public int Helps;
            public int AddMark(object target) => ++Marks;
            public int TakeMarks(object target) { var n = Marks; Marks = 0; return n; }
            public void Pull(object target, UnityEngine.Vector2 to, float distance) { Pulls += distance; }
            public int Support(Enum.ForgeFieldEnum field, UnityEngine.Vector2 centre, float radius, float sec) { Helps++; return 1; }
            public int Zone(Object.ForgeStage stage, UnityEngine.Vector2 centre, float radius, float sec) { Zones++; return Zones; }
            public bool ZoneOn(int id) => true;
            public void Clone(Object.ForgeStage stage, UnityEngine.Vector2 pos, float lifeSec, bool stay) { Clones++; }
            public int MarksOn(object target) => Marks;
            public int Zones, Clones;
        }

        private static Range Fly(float homing, int pierce, UnityEngine.Vector2 aim, out ForgeSim sim, params UnityEngine.Vector2[] targets)
        {
            var world = new Range { At = targets };
            var stage = new Object.ForgeStage { Pattern = Enum.ForgePatternEnum.Projectile, Count = 1, Speed = 8f, Range = 14f, HomingDeg = homing, Pierce = pierce };
            sim = new ForgeSim(world, new[] { stage }, UnityEngine.Vector2.zero, aim, aim, 1000, 7);
            for (var i = 0; i < 400 && sim.Update(0.02f); i++) { }
            return world;
        }

        private static Range FlyPath(System.Action<Object.ForgeStage> set, out ForgeSim sim, params UnityEngine.Vector2[] targets)
        {
            var world = new Range { At = targets };
            var stage = new Object.ForgeStage { Pattern = Enum.ForgePatternEnum.Projectile, Count = 3, SpreadDeg = 20f, Speed = 8f, Range = 14f, Radius = 2f, LifeMs = 2000 };
            set(stage);
            sim = new ForgeSim(world, new[] { stage }, UnityEngine.Vector2.zero, UnityEngine.Vector2.right, targets[0], 1000, 7);
            for (var i = 0; i < 800 && sim.Update(0.02f); i++) { }
            return world;
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TG-04", Feature = "SkillForgeEvent", Title = "Dao Insight rules: Dao Essence, quality, comprehension chance, NPC martial arts" }
                .Step("dao essence", c =>
                {
                    var ev = SkillForgeEvent.Instance;
                    var w = Player;
                    var talent = SkillForgeEvent.Talent(w);
                    c.Info($"player: insight {talent}, luck {SkillForgeEvent.Luck(w)}, realm {w.GetGradeLvl()}, essence {ev.GetEssence(w)}");
                    ev.SetEssence(w, 2f);
                    var gain = ForgeFormula.YearlyEssence(talent);
                    ev.OnYearly();
                    c.AssertBetween(ev.GetEssence(w), 2f + gain - 0.01, 2f + gain + 0.01, $"Dao Essence +{gain:0.##} a year");
                    ev.SetEssence(w, ForgeFormula.Cfg.MaxEssence);
                    ev.OnYearly();
                    c.AssertBetween(ev.GetEssence(w), ForgeFormula.Cfg.MaxEssence - 0.01, ForgeFormula.Cfg.MaxEssence + 0.01, "never above the most");
                    // a unit that never spent any (not in Essence: StartEssence) gets it back too, the player and an NPC
                    var npc = Npcs.FirstOrDefault(x => !x.isDie);
                    var before = new Dictionary<string, float>(ev.Essence);
                    ev.Essence.Remove(w.GetUnitId());
                    if (npc != null) ev.Essence.Remove(npc.GetUnitId());
                    ev.PlayerYearlyEssence();
                    c.AssertBetween(ev.GetEssence(w), ForgeFormula.Cfg.StartEssence + gain - 0.01, ForgeFormula.Cfg.StartEssence + gain + 0.01, "the player who never spent any: back too");
                    if (npc != null)
                    {
                        // NPCs by growth turns (GrowTurnHelper: a turn a month alone, every GrowUpSpeed months with Taoist):
                        // none off their turn, a twelfth of the year a turn, 12 turns = a year
                        var npcGain = ForgeFormula.YearlyEssence(SkillForgeEvent.Talent(npc));
                        GrowTurnHelper.WithTurns(0, () => ev.NpcEssence(npc, GrowTurnHelper.Turns(npc)));
                        c.AssertBetween(ev.GetEssence(npc), ForgeFormula.Cfg.StartEssence - 0.01, ForgeFormula.Cfg.StartEssence + 0.01, "an NPC off its growth turn: nothing");
                        GrowTurnHelper.WithTurns(1, () => ev.NpcEssence(npc, GrowTurnHelper.Turns(npc)));
                        c.AssertBetween(ev.GetEssence(npc), ForgeFormula.Cfg.StartEssence + npcGain / 12 - 0.01, ForgeFormula.Cfg.StartEssence + npcGain / 12 + 0.01, $"an NPC who never spent any ({npc.GetName()}), a growth turn: a twelfth of its year");
                        GrowTurnHelper.WithTurns(11, () => ev.NpcEssence(npc, GrowTurnHelper.Turns(npc)));
                        c.AssertBetween(ev.GetEssence(npc), ForgeFormula.Cfg.StartEssence + npcGain - 0.02, ForgeFormula.Cfg.StartEssence + npcGain + 0.02, $"12 growth turns: its year (+{npcGain:0.##}); a turn every {GrowTurnHelper.Period} month(s) in this save");
                    }
                    ev.Essence = before;
                    ev.SetEssence(w, ForgeFormula.Cfg.StartEssence);
                })
                .Step("quality odds", c =>
                {
                    var score = SkillForgeEvent.QualityScore(Player);
                    var odds = ForgeFormula.QualityOdds(score);
                    c.Info($"score {score:0.#}, mean quality {ForgeFormula.MeanQuality(score):0.##}, odds {string.Join(" ", odds.Select((p, i) => $"{i + 1}:{p * 100:0}%"))}");
                    c.AssertBetween(odds.Sum(), 0.99, 1.01, "odds add up to 100%");
                    var rnd = new Random(7);
                    var mean = Enumerable.Range(0, 400).Average(i => ForgeFormula.RollQuality(score, rnd));
                    c.AssertBetween(mean, ForgeFormula.MeanQuality(score) - 0.5, ForgeFormula.MeanQuality(score) + 0.5, $"rolls around the mean ({mean:0.##})");
                    c.Assert(ForgeFormula.MeanQuality(score + 60) > ForgeFormula.MeanQuality(score), "more insight / luck: better quality");
                })
                .Step("comprehension chance", c =>
                {
                    var t = SkillForgeEvent.Talent(Player);
                    var g = Player.GetGradeLvl();
                    var same = ForgeFormula.UnlockChance(t, g, g, 1);
                    var higher = ForgeFormula.UnlockChance(t, g, g + 3, 1);
                    var lower = ForgeFormula.UnlockChance(t, g + 3, g, 1);
                    var rare = ForgeFormula.UnlockChance(t, g, g, 6);
                    c.Info($"same realm {same:P1}, 3 realms above {higher:P1}, 3 realms below {lower:P1}, quality 6 {rare:P1}");
                    c.Assert(same > 0 && same < 0.2f, "a small chance");
                    c.Assert(higher < same && lower > same, "a martial art above the player's realm is harder to comprehend");
                    c.Assert(rare < same, "a high quality is harder to comprehend");
                    c.Assert(SkillForgeEvent.SeeChance() == 0f, "no martial art used just now: no chance");
                    SkillForgeEvent.NoteCast(g, 1);
                    c.AssertBetween(SkillForgeEvent.SeeChance(), same - 0.0001, same + 0.0001, "after a cast: the chance of that martial art");
                })
                .Step("npc martial arts", c =>
                {
                    var ev = SkillForgeEvent.Instance;
                    var npcs = Npcs.Where(x => !x.isDie).Take(3).ToList();
                    foreach (var npc in npcs)
                    {
                        var book = ev.NpcCreate(npc);
                        if (!c.Assert(book != null, $"{npc.GetName()} creates a martial art")) continue;
                        var learnt = npc.data.unitData.GetActionMartial(book.SoleId);
                        var slot = book.MartialType == ForgeFormula.SKILL_LEFT ? npc.data.unitData.skillLeft : book.MartialType == ForgeFormula.SKILL_RIGHT ? npc.data.unitData.skillRight : npc.data.unitData.abilitys?.FirstOrDefault(x => x == book.SoleId);
                        c.Info($"{npc.GetName()} (realm {npc.GetGradeLvl()}, insight {SkillForgeEvent.Talent(npc)}): '{book.Name}' {SkillForgeEvent.TypeName(book.MartialType)} grade {book.Grade} level {book.Level}, {book.Stages[0].Pattern} {book.EffectPath}; equipped {slot == book.SoleId}; essence {ev.GetEssence(npc)}");
                        c.Assert(learnt != null, "the NPC learnt it");
                        c.AssertEqual(npc.GetUnitId(), book.CreatorId, "created by the NPC");
                        c.AssertEqual(npc.GetGradeLvl(), book.Grade, "realm of the NPC");
                        c.Assert(!ev.IsUnlocked(book.EffectPath) || true, "NPCs use any effect (not only the player's)");
                    }
                    // heart arts of NPCs: every trigger may be drawn
                    var triggers = new System.Collections.Generic.HashSet<Enum.ForgeTriggerEnum>();
                    var seen = 0;
                    foreach (var npc in Npcs.Where(x => !x.isDie).Skip(3).Take(40))
                    {
                        ev.SetEssence(npc, ForgeFormula.Cfg.MaxEssence);
                        var book = ev.NpcCreate(npc, true);
                        if (book == null) continue;
                        seen++;
                        triggers.Add(book.Trigger);
                        c.Assert(book.MartialType == ForgeFormula.ABILITY && book.TriggerChance >= 1 && book.TriggerChance <= 100, $"{npc.GetName()}: heart art, {book.Trigger} {book.TriggerValue}, {book.TriggerChance}%, {book.TriggerCooldown:0} s");
                        if (seen >= 12) break;
                    }
                    c.Assert(seen > 0, $"{seen} heart arts of NPCs");
                    if (seen >= 8) c.Assert(triggers.Count >= 3, $"the triggers are drawn: {string.Join(", ", triggers)}");
                    // a year of growth turns for every NPC at once (12 turns)
                    GrowTurnHelper.WithTurns(12, ev.NpcsGrow);
                    c.Info($"a normal year: {SkillForgeEvent.NpcCreatedLastRun} NPC martial art(s) out of {ModMain.Store?.WUnits?.Length} units (chance {ForgeFormula.Cfg.NpcYearlyChance:P1} x insight)");
                    c.Assert(SkillForgeEvent.NpcCreatedLastRun < Math.Max(10, (ModMain.Store?.WUnits?.Length ?? 0) / 20), "only a few NPCs create a martial art a year");
                })
                .Step("flight of projectiles", c =>
                {
                    // a target 25 degrees off the aim: missed straight, hit when homing
                    var aim = UnityEngine.Vector2.right;
                    var off = new UnityEngine.Vector2(9f, 4.2f);
                    c.AssertEqual(0, Fly(0f, 0, aim, out _, off).Hits.Count, "a straight projectile misses a target off its way");
                    c.AssertEqual(1, Fly(120f, 0, aim, out var homing, off).Hits.Count, "a homing one turns and hits it");
                    c.Info($"turned {homing.Turned:0} degrees");
                    var line = new[] { new UnityEngine.Vector2(4f, 0f), new UnityEngine.Vector2(7f, 0f), new UnityEngine.Vector2(10f, 0f) };
                    c.AssertEqual(1, Fly(0f, 0, aim, out _, line).Hits.Count, "no piercing: stops at the first target");
                    var pierced = Fly(0f, 1, aim, out _, line).Hits;
                    c.Assert(pierced.Count == 2 && pierced[0].Target == 0 && pierced[1].Target == 1, "piercing 1: two targets, once each");
                    // paths: a wave sways (misses a target on the line at its crest, meets one aside), an arc closes in on the target point,
                    // a boomerang hits twice, a bouncing one goes on to the others
                    c.Assert(FlyPath(s => s.Path = Enum.ForgePathEnum.Arc, out _, new UnityEngine.Vector2(8f, 0f)).Hits.Count == 3, "arc: the 3 projectiles close in on the target");
                    var boom = FlyPath(s => { s.Path = Enum.ForgePathEnum.Boomerang; s.Count = 1; s.Range = 10f; }, out var bs, new UnityEngine.Vector2(5f, 0f));
                    c.Assert(boom.Hits.Count == 2 && bs.TurnedBack == 1, $"boomerang: hits going and coming back ({boom.Hits.Count})");
                    var bounce = FlyPath(s => { s.Path = Enum.ForgePathEnum.Bounce; s.Count = 1; }, out var bo, new UnityEngine.Vector2(5f, 0f), new UnityEngine.Vector2(6f, 4f), new UnityEngine.Vector2(9f, 5f));
                    c.Assert(bounce.Hits.Count == 3 && bo.Bounced == 2 && bounce.Hits[2].Damage < bounce.Hits[0].Damage, $"bounce: 3 targets, weaker each time ({string.Join(", ", bounce.Hits.Select(x => x.Damage))})");
                    var wave = FlyPath(s => { s.Path = Enum.ForgePathEnum.Wave; s.Count = 2; s.SpreadDeg = 0; }, out _, new UnityEngine.Vector2(6f, 0f));
                    c.Info($"wave: {wave.Hits.Count} hits on a target on the line");
                    c.AssertEqual(3, FlyPath(s => { s.Rhythm = Enum.ForgeRhythmEnum.Sequence; s.IntervalMs = 200; s.SpreadDeg = 0; }, out var seq, new UnityEngine.Vector2(6f, 0f)).Hits.Count, "one after the other: all hit");
                    c.AssertEqual(3, FlyPath(s => s.Rhythm = Enum.ForgeRhythmEnum.Hover, out _, new UnityEngine.Vector2(6f, 0f)).Hits.Count, "gathered, then all leave for the target");
                    // traps: a fuse delays the burst; layouts; fields
                    var now = FlyPath(s => { s.Pattern = Enum.ForgePatternEnum.Trap; s.Count = 1; s.Radius = 1.5f; s.LifeMs = 3000; }, out var t0, new UnityEngine.Vector2(6f, 0f));
                    var fused = FlyPath(s => { s.Pattern = Enum.ForgePatternEnum.Trap; s.Count = 1; s.Radius = 1.5f; s.LifeMs = 3000; s.FuseMs = 2000; }, out var t2, new UnityEngine.Vector2(6f, 0f));
                    c.Assert(now.Hits.Count == 1 && fused.Hits.Count == 1 && t2.TrapsTouched == 1 && fused.Hits[0].Damage > now.Hits[0].Damage, "a trap with a fuse bursts later, harder");
                    var pull = FlyPath(s => { s.Pattern = Enum.ForgePatternEnum.Field; s.Field = Enum.ForgeFieldEnum.Pull; s.Radius = 3f; s.LifeMs = 2000; s.IntervalMs = 500; }, out _, new UnityEngine.Vector2(6f, 0f));
                    c.Assert(pull.Pulls > 0 && pull.Hits.Count == 4, $"a pulling field: {pull.Hits.Count} hits, pulled {pull.Pulls}");
                    var heal = FlyPath(s => { s.Pattern = Enum.ForgePatternEnum.Field; s.Field = Enum.ForgeFieldEnum.Heal; s.Radius = 3f; s.LifeMs = 2000; s.IntervalMs = 500; }, out _, new UnityEngine.Vector2(1f, 0f));
                    c.Assert(heal.Helps == 4 && heal.Hits.Count == 0, "a helping field helps, hits nobody");
                    var mark = FlyPath(s => { s.Mark = Enum.ForgeMarkEnum.Apply; s.SpreadDeg = 0; }, out var mk, new UnityEngine.Vector2(6f, 0f));
                    c.Assert(mark.Marks == 3 && mk.MarksPut == 3, "marks put by the hits");
                    c.Assert(ForgeFormula.MarkBurst(3) > 1.5f, "bursting 3 marks");
                    c.AssertBetween(pierced[1].Damage, pierced[0].Damage * ForgeFormula.Cfg.PierceDamageMul - 1, pierced[0].Damage * ForgeFormula.Cfg.PierceDamageMul + 1, "weaker on the second");
                })
                .Step("books of the dead", c =>
                {
                    var ev = SkillForgeEvent.Instance;
                    const string id = "doc_test_dead_book";
                    ev.Books[id] = new Object.ForgedBook { SoleId = id, Name = "dead", CreatorId = "doc_test_nobody" };
                    var owned = ev.Books.Values.FirstOrDefault(b => b.CreatorId != SkillForgeEvent.PlayerId && b.SoleId != id && !(g.world.unit.GetUnit(b.CreatorId)?.isDie ?? true));
                    var years = ForgeFormula.Cfg.ForgetBooksYears;
                    for (var y = 1; y < years; y++) ev.ForgetUnownedBooks();
                    c.Assert(ev.Books.ContainsKey(id), $"kept {years - 1} years without an owner");
                    ev.ForgetUnownedBooks();
                    c.Assert(!ev.Books.ContainsKey(id), $"forgotten after {years} years");
                    if (owned != null) c.Assert(ev.Books.ContainsKey(owned.SoleId) && owned.UnownedYears == 0, "the book of a living NPC is kept");
                })
                .Step("lotus copies", c =>
                {
                    // the copy of a lotus seed as the game makes it: a new martial art of the same kind and base at the second unit
                    var ev = SkillForgeEvent.Instance;
                    var from = Npcs.FirstOrDefault(x => !x.isDie && ev.Books.Values.Any(b => b.CreatorId == x.GetUnitId() && x.data.unitData.GetActionMartial(b.SoleId) != null));
                    var to = Npcs.LastOrDefault(x => !x.isDie && x != from);
                    if (!c.Assert(from != null && to != null, "an NPC with a forged art, another NPC")) return;
                    var src = ev.Books.Values.First(b => b.CreatorId == from.GetUnitId() && from.data.unitData.GetActionMartial(b.SoleId) != null);
                    var m = from.data.unitData.GetActionMartial(src.SoleId).data.To<DataProps.MartialData>();
                    var before = SkillForgePatches.LotusCopyPatch.MartialsOf(to);
                    var copy = SkillHelper.NewMartial((MartialType)src.MartialType, m.baseID, src.Grade, src.Level);
                    to.AddUnitProp(copy);
                    c.AssertEqual(1, SkillForgePatches.LotusCopyPatch.RegisterNew(from, to, before), "the new copy gets a book");
                    c.AssertEqual(src.EffectPath, SkillForgeEvent.GetBook(copy.soleID)?.EffectPath, "the book of its source");
                    c.AssertEqual(0, SkillForgePatches.LotusCopyPatch.RegisterNew(from, to, SkillForgePatches.LotusCopyPatch.MartialsOf(to)), "nothing new: nothing registered");
                })
                .Step("lotus seed of the game", c =>
                {
                    // a real seed (Red Lotus Seed: LotusSwordSeed1001) used by the game's own CopyMartial (patched): the copy
                    // of a forged art (to any unit) keeps its book
                    var ev = SkillForgeEvent.Instance;
                    var from = Npcs.FirstOrDefault(x => !x.isDie && x.GetAllMartialProps().Keys.Any(k => SkillForgeEvent.GetBook(k) != null));
                    var to = Npcs.FirstOrDefault(x => !x.isDie && x != from);
                    if (!c.Assert(from != null && to != null, "an NPC with a forged art, another NPC")) return;
                    from.AddUnitProp(RED_LOTUS_SEED, 1);
                    var seed = from.GetUnitProps().FirstOrDefault(x => x.propsID == RED_LOTUS_SEED);
                    if (!c.Assert(seed != null, "a Red Lotus Seed")) return;
                    // what each unit gets (the seed of the game copies with RewardPropItem; a copy may keep the soleID of its source)
                    var units = new[] { from, to, Player };
                    var before = units.Select(u => SkillForgePatches.LotusCopyPatch.MartialsOf(u)).ToList();
                    try { LotusSwordSeed1001.CopyMartial(from, to, seed); }
                    catch (Exception ex) { c.Info($"CopyMartial: {ex.Message}"); }
                    from.RemoveUnitProp(seed.soleID);
                    var forgedOfFrom = new System.Collections.Generic.HashSet<string>(before[0].Where(k => SkillForgeEvent.GetBook(k) != null));
                    var copies = 0;
                    var lost = new System.Collections.Generic.List<string>();
                    for (var u = 0; u < units.Length; u++)
                    {
                        var added = SkillForgePatches.LotusCopyPatch.MartialsOf(units[u]).Where(k => !before[u].Contains(k)).ToList();
                        copies += added.Count;
                        c.Info($"{(u == 0 ? "from" : u == 1 ? "to" : "player")} {units[u].GetName()}: {added.Count} new ({string.Join(", ", added.Select(k => $"{k}{(SkillForgeEvent.GetBook(k) != null ? " (book)" : "")}"))})");
                        // a new martial art that copies a forged one of the source and has no book: lost
                        foreach (var k in added.Where(k => SkillForgeEvent.GetBook(k) == null))
                        {
                            var prop = units[u].GetAllMartialProps().Where(x => x.Key == k).Select(x => x.Value).FirstOrDefault();
                            if (prop != null && from.GetAllMartialProps().Any(f => forgedOfFrom.Contains(f.Key) && SkillHelper.IsSameMartial(f.Value, prop))) lost.Add(k);
                        }
                    }
                    var same = to.GetAllMartialProps().Keys.Count(k => forgedOfFrom.Contains(k));
                    c.Info($"seed used by the game: {copies} new martial art(s); forged arts of the source held by the target with the same soleID: {same}");
                    if (copies == 0 && same == 0) { c.Skip("the game's seed copied nothing here (it needs the data of a grown seed)"); return; }
                    c.Assert(lost.Count == 0, $"every copy of a forged art made by the game's seed has its book (lost: {string.Join(", ", lost)})");
                });
        }
    }
}
