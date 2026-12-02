using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static MOD_rLvJjS.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-08 (tool: a probe, not a feature test; docs/DaoOfCreation/06-Special-Effects-Survey.md section 5). In a duel
    /// against the weakest NPC, measures what members of the game really do before special effects are built on them:
    /// game projectiles (BattleMartialMgr.allBullet: speed, reflect, destroy), the speed of the projectiles of a martial
    /// art, the animation speed, the cooldown rates, the control states (each one alone and the statuses of the mod: how
    /// far the opponent moves, how many projectiles it fires), taunt, attack-friend, a continuous pull, the global time
    /// scale, MP / SP drained every tick. Everything is reported (INFO); the checks only say that the measure was possible.
    /// </summary>
    public class TB08_SpecialEffectsProbe : IScenarioDefinition
    {
        public string Id => "TB-08";

        /// <summary>What a window saw: the opponent's moves and projectiles, the speeds of the projectiles.</summary>
        private class Window
        {
            public string Name;
            public float Start, End, Moved, RealStart;
            /// <summary>Last position of the opponent (floats: a Window is a generic argument in Create(), no Unity type in it).</summary>
            public float LastFoeX, LastFoeY;
            public int FoeShots, PlayerShots, AimedAtDecoy, AimedAtPlayer, AimedAtFriend;
            public readonly List<float> Speeds = new List<float>();
            public readonly List<float> SpeedFields = new List<float>();
            public int MpStart, SpStart;
        }

        private class Probe
        {
            // floats: the JIT of Create() loads this class, and a Unity field would load UnityEngine (not in the unit tests)
            private float _rx, _ry, _wx, _wy;
            public Vector2 ReflectDir { get => new Vector2(_rx, _ry); set { _rx = value.x; _ry = value.y; } }
            public Vector2 Well { get => new Vector2(_wx, _wy); set { _wx = value.x; _wy = value.y; } }
            // object: no game generic type in the fields either
            public readonly List<object> MissileSpeeds = new List<object>();
            public readonly List<int> MissileOld = new List<int>();
            public object Ds;

            public string MissileSpeedsText()
            {
                var parts = new List<string>();
                for (var i = 0; i < MissileSpeeds.Count; i++) parts.Add($"{MissileOld[i]}->{((DynInt)MissileSpeeds[i]).value}");
                return string.Join(", ", parts);
            }
        }

        private class Seen
        {
            public BulletBase Bullet;
            // floats: the static dictionary of Seen is loaded with the class (Create() runs in the unit tests, no Unity there)
            private float _fx, _fy, _lx, _ly;
            public Vector2 First { get => new Vector2(_fx, _fy); set { _fx = value.x; _fy = value.y; } }
            public Vector2 Last { get => new Vector2(_lx, _ly); set { _lx = value.x; _ly = value.y; } }
            public float FirstT, LastT;
            public bool Foe, Aimed;
            public int Samples;
        }

        /// <summary>Made in the first step: Seen holds Unity values (the unit tests build Create() without Unity).</summary>
        private static Dictionary<IntPtr, Seen> _seen;

        private static BulletBase[] Bullets()
        {
            try { return ModBattleEvent.SceneBattle?.martial?.allBullet?.ToArray() ?? new BulletBase[0]; }
            catch { return new BulletBase[0]; }
        }

        private static Vector2? PosOf(BulletBase b)
        {
            try { var go = b?.effectGo; return go == null ? (Vector2?)null : (Vector2)go.transform.position; } catch { return null; }
        }

        /// <summary>A state of the game by its name (game enums only inside the steps).</summary>
        private static UnitStateType StateOf(string name) => (UnitStateType)System.Enum.Parse(typeof(UnitStateType), name);

        private static float AngleBetween(Vector2 a, Vector2 b) => a.sqrMagnitude < 1e-6f || b.sqrMagnitude < 1e-6f ? 180f : Vector2.Angle(a, b);

        /// <summary>One sample of a window: the opponent's way, the projectiles seen (new ones: owner, aim; known ones: speed).</summary>
        private static void Sample(Window w, UnitCtrlBase p, UnitCtrlBase foe, UnitCtrlBase decoy, UnitCtrlBase friend, Action<BulletBase, bool> onNew)
        {
            var now = Time.time;
            if (foe != null && !foe.isDie)
            {
                Vector2 fp = foe.transform.position;
                w.Moved += (fp - new Vector2(w.LastFoeX, w.LastFoeY)).magnitude;
                w.LastFoeX = fp.x;
                w.LastFoeY = fp.y;
            }
            foreach (var b in Bullets())
            {
                if (b == null) continue;
                var pos = PosOf(b);
                if (pos == null) continue;
                if (!_seen.TryGetValue(b.Pointer, out var s))
                {
                    UnitCtrlBase owner = null;
                    try { owner = b.missile?.unit; } catch { }
                    var isFoe = owner != null && foe != null && owner.Pointer == foe.Pointer;
                    var isPlayer = owner != null && p != null && owner.Pointer == p.Pointer;
                    s = new Seen { Bullet = b, First = pos.Value, Last = pos.Value, FirstT = now, LastT = now, Foe = isFoe };
                    _seen[b.Pointer] = s;
                    if (isFoe) w.FoeShots++;
                    if (isPlayer) w.PlayerShots++;
                    try { w.SpeedFields.Add(b.speed); } catch { }
                    onNew?.Invoke(b, isFoe);
                    continue;
                }
                var dt = now - s.LastT;
                if (dt > 0.02f)
                {
                    var d = (pos.Value - s.Last).magnitude;
                    // a teleport (pooled / re-used bullet) is not a speed
                    if (d / dt < 200f && d > 0.0001f) w.Speeds.Add(d / dt);
                    if (s.Foe && !s.Aimed && (pos.Value - s.First).magnitude > 0.3f)
                    {
                        s.Aimed = true;
                        var dir = pos.Value - s.First;
                        var best = 30f;
                        string to = null;
                        void Try(UnitCtrlBase u, string n)
                        {
                            if (u == null || u.isDie) return;
                            var a = AngleBetween(dir, (Vector2)u.transform.position - s.First);
                            if (a < best) { best = a; to = n; }
                        }
                        Try(p, "player"); Try(decoy, "decoy"); Try(friend, "friend");
                        if (to == "player") w.AimedAtPlayer++;
                        else if (to == "decoy") w.AimedAtDecoy++;
                        else if (to == "friend") w.AimedAtFriend++;
                    }
                    s.Last = pos.Value;
                    s.LastT = now;
                    s.Samples++;
                }
            }
        }

        private static string Report(Window w, UnitCtrlBase p)
        {
            var sec = Math.Max(0.01f, w.End - w.Start);
            var speed = w.Speeds.Count == 0 ? 0f : w.Speeds.OrderBy(x => x).ElementAt(w.Speeds.Count / 2);
            var field = w.SpeedFields.Count == 0 ? 0f : w.SpeedFields.Average();
            var mp = p?.data == null ? "" : $", player MP {w.MpStart} -> {p.data.mp}/{p.data.maxMP.value}, SP {w.SpStart} -> {p.data.sp}/{p.data.maxSP.value}";
            return $"[{w.Name}] {sec:0.0} s (real {Time.realtimeSinceStartup - w.RealStart:0.0} s): opponent moved {w.Moved:0.0} ({w.Moved / sec:0.00}/s), " +
                $"its shots {w.FoeShots}, player shots {w.PlayerShots}; projectile speed measured (median) {speed:0.0}/s over {w.Speeds.Count} samples, " +
                $"speed field at creation {field:0.0}; aimed at player {w.AimedAtPlayer}, decoy {w.AimedAtDecoy}, friend {w.AimedAtFriend}{mp}";
        }

        public Scenario Create()
        {
            WorldUnitBase npc = null;
            Window w = null;
            Dictionary<string, Window> results = null;
            UnitCtrlBase decoy = null, friend = null;
            Action<BulletBase, bool> onNew = null;
            Action<UnitCtrlBase, UnitCtrlBase> onTick = null;
            float lastPlayerShot = 0f;
            BulletBase reflected = null, destroyed = null;
            // values of Unity / game types live in a Probe made in the first step (Create() also runs in the unit tests)
            Probe pr = null;
            float timeAt = 0f, realAt = 0f;

            UnitCtrlBase Foe() => BattleUnitOf(npc);

            // a window: reset, sample every 50 ms for sec, report
            Scenario AddWindow(Scenario sc, string name, float sec, Action<AutoTestContext, UnitCtrlBase, UnitCtrlBase> setup,
                Action<AutoTestContext, UnitCtrlBase, UnitCtrlBase> teardown = null, bool playerShoots = false)
            {
                return sc
                    .Step($"setup {name}", c =>
                    {
                        var p = ModBattleEvent.PlayerUnit;
                        var foe = Foe();
                        if (!InBattle || p == null || foe == null) return;
                        ProtectPlayer();
                        BattleHelper.KeepAlive(foe);
                        onNew = null;
                        onTick = null;
                        if (((Vector2)(foe.transform.position - p.transform.position)).magnitude > 6f)
                            foe.MoveUnit((Vector2)p.transform.position + new Vector2(4f, 0f));
                        try { setup?.Invoke(c, p, foe); } catch (Exception ex) { c.Info($"[{name}] setup: {ex.GetType().Name} {ex.Message}"); }
                        w = new Window { Name = name, Start = Time.time, End = Time.time + sec, RealStart = Time.realtimeSinceStartup, LastFoeX = foe.transform.position.x, LastFoeY = foe.transform.position.y, MpStart = p.data.mp, SpStart = p.data.sp };
                        _seen.Clear();
                        foreach (var b in Bullets()) if (b != null) _seen[b.Pointer] = new Seen { Bullet = b, LastT = Time.time, Last = PosOf(b) ?? Vector2.zero, First = PosOf(b) ?? Vector2.zero, Aimed = true };
                    }, 50)
                    .Wait($"window {name}", c =>
                    {
                        var p = ModBattleEvent.PlayerUnit;
                        var foe = Foe();
                        if (!InBattle || p == null || foe == null || w == null) return true;
                        ProtectPlayer();
                        BattleHelper.KeepAlive(foe);
                        try { onTick?.Invoke(p, foe); } catch (Exception ex) { c.Info($"[{name}] tick: {ex.Message}"); onTick = null; }
                        if (playerShoots && Time.time - lastPlayerShot > 0.7f)
                        {
                            lastPlayerShot = Time.time;
                            try { p.TryCast<UnitCtrlPlayer>()?.CreateSkillAttack(MartialType.SkillLeft); } catch { }
                        }
                        Sample(w, p, foe, decoy, friend, onNew);
                        return Time.time >= w.End;
                    }, (int)(sec * 1000) + 20000, 50)
                    .Step($"report {name}", c =>
                    {
                        var p = ModBattleEvent.PlayerUnit;
                        var foe = Foe();
                        if (w == null || p == null) return;
                        w.End = Time.time;
                        c.Info(Report(w, p));
                        results[name] = w;
                        try { teardown?.Invoke(c, p, foe); } catch (Exception ex) { c.Info($"[{name}] teardown: {ex.Message}"); }
                        onNew = null;
                        onTick = null;
                    }, 400);
            }

            var sc0 = new Scenario { Id = "TB-08", Feature = "SpecialEffectsProbe", Title = "Probe: game members for special effects (slowed time, binding, control, upkeep)", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("start duel", c =>
                {
                    pr = new Probe();
                    _seen = new Dictionary<IntPtr, Seen>();
                    results = new Dictionary<string, Window>();
                    npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC to fight")) return;
                    StartRealDuel(npc);
                })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return npc == null || InBattle; }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || StartBattle(); }, 60000, 1000)
                .Step("units", c =>
                {
                    var p = ModBattleEvent.PlayerUnit;
                    var foe = Foe();
                    if (!c.Assert(InBattle && p != null && foe != null, "the duel opponent in the battle")) return;
                    BattleHelper.KeepAlive(foe);
                    c.Info($"opponent {npc.GetName()} grade {foe.GetGradeLvl()}, move speed {foe.data.moveSpeed.value}, skills {foe.skills?.Count}; " +
                        $"player MP {p.data.mp}/{p.data.maxMP.value} (+{p.data.mpRestore.value}), SP {p.data.sp}/{p.data.maxSP.value} (+{p.data.spRestore.value}), skillLeft {Player.data.unitData.skillLeft}");
                    c.Info($"opponent rates: skillCDRate {foe.data.skillCDRate.value} (base {foe.data.skillCDRate.baseValue}), stepCDRate {foe.data.stepCDRate.value}, ultimateCDRate {foe.data.ultimateCDRate.value}; " +
                        $"anim speed {foe.anim?.animSpeed}, animator speed {foe.anim?.anim?.speed}; taunt units {ModBattleEvent.SceneBattle.martial.tauntUnits?.Count}");
                }, 2000);

            // 1. baseline (the player shoots too: game projectiles of both sides)
            sc0 = AddWindow(sc0, "baseline", 4f, null, null, true);

            // 2. game projectiles slowed (speed x 0.3 on creation); one reflected, one destroyed
            sc0 = AddWindow(sc0, "bullets slowed", 4f, (c, p, foe) =>
            {
                reflected = destroyed = null;
                onNew = (b, isFoe) =>
                {
                    try { b.speed *= 0.3f; } catch (Exception ex) { c.Info($"speed set: {ex.Message}"); }
                };
            }, (c, p, foe) =>
            {
                var measured = results["bullets slowed"].Speeds;
                c.Info($"speed set on {results["bullets slowed"].FoeShots + results["bullets slowed"].PlayerShots} new projectiles");
            }, true);
            sc0 = AddWindow(sc0, "reflect and destroy", 3f, (c, p, foe) =>
            {
                onNew = (b, isFoe) =>
                {
                    if (!isFoe) return;
                    try
                    {
                        if (reflected == null) { reflected = b; }
                        else if (destroyed == null) { destroyed = b; b.Destroy(); c.Info($"destroyed a projectile: isDestroy {b.isDestroy}"); }
                    }
                    catch (Exception ex) { c.Info($"destroy: {ex.Message}"); }
                };
                onTick = (pp, ff) =>
                {
                    if (reflected == null || pr.ReflectDir != Vector2.zero) return;
                    if (_seen.TryGetValue(reflected.Pointer, out var s) && s.Samples >= 2)
                    {
                        pr.ReflectDir = s.Last - s.First;
                        try { reflected.Reflect(); c.Info($"reflected a projectile (dir before {pr.ReflectDir.normalized})"); }
                        catch (Exception ex) { c.Info($"reflect: {ex.Message}"); reflected = null; }
                        s.First = s.Last;
                        s.FirstT = s.LastT;
                    }
                };
            }, (c, p, foe) =>
            {
                if (reflected != null && _seen.TryGetValue(reflected.Pointer, out var s))
                {
                    var after = s.Last - s.First;
                    c.Info($"reflected projectile: direction after {after.normalized} (angle to before {AngleBetween(after, pr.ReflectDir):0} deg), isDestroy {reflected.isDestroy}");
                }
                else c.Info("no projectile of the opponent to reflect");
                if (destroyed != null) c.Info($"destroyed projectile still listed: {Bullets().Any(x => x != null && x.Pointer == destroyed.Pointer)}");
                pr.ReflectDir = Vector2.zero;
            });

            // 3. the projectiles of the opponent's martial arts slower at the source (MissileDataBase.speed)
            sc0 = AddWindow(sc0, "missile speed", 4f, (c, p, foe) =>
            {
                pr.MissileSpeeds.Clear();
                pr.MissileOld.Clear();
                foreach (var sk in foe.skills.ToArray())
                {
                    var dyn = sk?.missile?.data?.speed;
                    if (dyn == null) continue;
                    pr.MissileSpeeds.Add(dyn);
                    pr.MissileOld.Add(dyn.baseValue);
                    dyn.baseValue = Math.Max(1, dyn.baseValue * 3 / 10);
                }
                c.Info($"missile speeds of {pr.MissileSpeeds.Count} skills x0.3: {pr.MissileSpeedsText()}");
            }, (c, p, foe) => { for (var i = 0; i < pr.MissileSpeeds.Count; i++) ((DynInt)pr.MissileSpeeds[i]).baseValue = pr.MissileOld[i]; });

            // 4. animation speed
            sc0 = AddWindow(sc0, "anim speed", 4f, (c, p, foe) =>
            {
                foe.anim.animSpeed = 0.3f;
                onTick = (pp, ff) => { };
            }, (c, p, foe) =>
            {
                c.Info($"anim speed after the window {foe.anim.animSpeed} (set 0.3), animator speed {foe.anim.anim?.speed}");
                foe.anim.animSpeed = 1f;
            });
            sc0 = AddWindow(sc0, "animator speed", 4f, (c, p, foe) =>
            {
                onTick = (pp, ff) => { if (ff.anim?.anim != null) ff.anim.anim.speed = 0.3f; };
            }, (c, p, foe) => { if (foe.anim?.anim != null) foe.anim.anim.speed = 1f; });

            // 5. cooldown rates: the cooldown of each skill read with several values of the rate
            sc0 = sc0.Step("cooldown rates", c =>
            {
                var foe = Foe();
                if (!InBattle || foe == null) return;
                var rate = foe.data.skillCDRate;
                var old = rate.baseValue;
                string Cds() => string.Join(" ", foe.skills.ToArray().Select(s => s?.TryCast<SkillAttack>()?.data).Where(d => d != null).Select(d => $"cd {d.cd.value} cdTime {d.cdTime:0.00}"));
                foreach (var v in new[] { old, old + 100, old + 500, old - 50, old })
                {
                    rate.baseValue = v;
                    c.Info($"skillCDRate base {v} (value {rate.value}): {Cds()} (Time {Time.time:0.00})");
                }
                rate.baseValue = old;
            }, 200);
            sc0 = AddWindow(sc0, "cd rate +500", 5f, (c, p, foe) =>
            {
                foe.data.skillCDRate.baseValue += 500;
                onTick = (pp, ff) => { };
            }, (c, p, foe) =>
            {
                foe.data.skillCDRate.baseValue -= 500;
                c.Info("cooldown after: " + string.Join(" ", foe.skills.ToArray().Select(s => s?.TryCast<SkillAttack>()?.data).Where(d => d != null).Select(d => $"cd {d.cd.value} cdTime {d.cdTime:0.00}")));
            });
            sc0 = AddWindow(sc0, "cd rate -80", 5f, (c, p, foe) => foe.data.skillCDRate.baseValue -= 80,
                (c, p, foe) => foe.data.skillCDRate.baseValue += 80);

            // 6. control: states of the game alone, then the statuses of the mod
            foreach (var st in new[] { "NotMove", "NotUserAllSkill", "NotUserSkilll", "LoseControl", "NotUserStep", "GoBlind", "Hide" })
            {
                var name = st;
                sc0 = AddWindow(sc0, $"state {name}", 4f, (c, p, foe) =>
                {
                    var state = StateOf(name);
                    foe.AddState(state, 4f);
                    c.Info($"{state} on the opponent: {foe.IsState(state)}");
                }, (c, p, foe) => { var state = StateOf(name); c.Info($"{state} still on at the end: {foe.IsState(state)}"); foe.DelState(state); });
            }
            foreach (var status in new[] { ForgeStatusEnum.Stun, ForgeStatusEnum.Freeze, ForgeStatusEnum.Paralyze, ForgeStatusEnum.Seal, ForgeStatusEnum.Chill })
            {
                var s = status;
                sc0 = AddWindow(sc0, $"status {s}", 4f, (c, p, foe) =>
                {
                    ForgeStatuses.Apply(p, foe, new ForgeStage { Pattern = ForgePatternEnum.Strike, Status = s, StatusChance = 100, StatusSec = 4f }, 100);
                    c.Info($"status {s} on the opponent: {ForgeStatuses.Has(foe, s)}, move speed {foe.data.moveSpeed.value}");
                });
            }
            // a control renewed at every tick (a zone): it must not stop working
            sc0 = AddWindow(sc0, "NotMove renewed every 0.5 s", 4f, (c, p, foe) =>
            {
                var next = 0f;
                onTick = (pp, ff) => { if (Time.time >= next) { next = Time.time + 0.5f; ff.AddState(UnitStateType.NotMove, 0.7f); } };
            });

            // 7. continuous pull (a gravity well): moved a little every tick towards a point
            sc0 = AddWindow(sc0, "pull every tick", 3f, (c, p, foe) =>
            {
                pr.Well = (Vector2)p.transform.position + new Vector2(0f, 3f);
                c.Info($"opponent {((Vector2)foe.transform.position - pr.Well).magnitude:0.0} from the well");
                onTick = (pp, ff) =>
                {
                    Vector2 at = ff.transform.position;
                    var d = pr.Well - at;
                    if (d.magnitude > 0.2f) ff.MoveUnit(at + d.normalized * Math.Min(0.25f, d.magnitude));
                };
            }, (c, p, foe) => c.Info($"opponent {((Vector2)foe.transform.position - pr.Well).magnitude:0.0} from the well at the end"));

            // 8. taunt: a monster of the player's side away from the player, put in tauntUnits; attack-friend: a monster of the opponent's side
            sc0 = sc0.Step("decoy", c =>
            {
                var p = ModBattleEvent.PlayerUnit;
                var foe = Foe();
                if (!InBattle || p == null || foe == null) return;
                var id = (SummonCatalogHelper.All.FirstOrDefault(x => x.StandsStill) ?? SummonCatalogHelper.All.First()).Id;
                decoy = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(id, (Vector2)p.transform.position + new Vector2(0f, -4f), UnitType.PlayerNPC, 10);
                if (decoy != null) BattleHelper.KeepAlive(decoy);
                c.Info($"decoy {id}: made {decoy != null}, enemy of the opponent {decoy != null && foe.IsEnemy(decoy)}");
            }, 500);
            sc0 = AddWindow(sc0, "decoy, no taunt", 4f, (c, p, foe) => { if (decoy != null) BattleHelper.KeepAlive(decoy); });
            sc0 = AddWindow(sc0, "decoy in tauntUnits", 4f, (c, p, foe) =>
            {
                if (decoy == null) return;
                var list = ModBattleEvent.SceneBattle.martial.tauntUnits;
                list.Add(decoy);
                c.Info($"taunt units {list.Count}");
                onTick = (pp, ff) => BattleHelper.KeepAlive(decoy);
            }, (c, p, foe) =>
            {
                try { ModBattleEvent.SceneBattle.martial.tauntUnits.Remove(decoy); } catch { }
                decoy?.Die(false, new MartialTool.HitData(decoy, null, 0, 0, 0));
                decoy = null;
            });
            sc0 = AddWindow(sc0, "attack friend", 4f, (c, p, foe) =>
            {
                var id = (SummonCatalogHelper.All.FirstOrDefault(x => x.StandsStill) ?? SummonCatalogHelper.All.First()).Id;
                friend = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(id, (Vector2)foe.transform.position + new Vector2(1.5f, 1.5f), foe.data.unitType, 10);
                if (friend == null) return;
                BattleHelper.KeepAlive(friend);
                foe.data.isAttackFriend.baseValue = 1;
                c.Info($"friend of the opponent made (enemy of it {foe.IsEnemy(friend)}), isAttackFriend {foe.data.isAttackFriend.value}, friend hp {friend.data.hp}");
            }, (c, p, foe) =>
            {
                foe.data.isAttackFriend.baseValue = 0;
                if (friend != null) c.Info($"friend hp at the end {friend.data.hp}/{friend.data.maxHP.value}");
                friend?.Die(false, new MartialTool.HitData(friend, null, 0, 0, 0));
                friend = null;
            });

            // 9. upkeep: MP and SP of the player drained every 0.5 s (2 % of the max each)
            sc0 = AddWindow(sc0, "upkeep MP SP", 4f, (c, p, foe) =>
            {
                var next = 0f;
                onTick = (pp, ff) =>
                {
                    if (Time.time < next) return;
                    next = Time.time + 0.5f;
                    var d = pp.data;
                    d.AddMP(-Math.Max(1, d.maxMP.value / 50), false);
                    if (d.maxSP.value > 0) d.AddSP(-Math.Max(1, d.maxSP.value / 50), false);
                };
            }, (c, p, foe) => c.Info($"upkeep: 8 drains of 2 % (16 % of the max) + the regeneration of 4 s"));

            // 10. global time scale (look only)
            sc0 = sc0.Step("time scale", c =>
            {
                if (!InBattle) return;
                c.Info($"time scale {Time.timeScale}, min {GameTool.GetMinTimeScale()}, lock {GameTool.lockSetTimeScale}");
                var ds = new DataStruct<float>(0.3f);
                pr.Ds = ds;
                GameTool.AddTimeScale(ds, TimeScaleType.SlowTime);
                timeAt = Time.time;
                realAt = Time.realtimeSinceStartup;
                c.Info($"after AddTimeScale(0.3, SlowTime): time scale {Time.timeScale}");
            }, 1500)
            .Step("time scale back", c =>
            {
                if (pr?.Ds == null) return;
                c.Info($"in 1.5 s real ({Time.realtimeSinceStartup - realAt:0.00}): game time {Time.time - timeAt:0.00}, time scale {Time.timeScale}");
                GameTool.DelTimeScale((DataStruct<float>)pr.Ds);
                pr.Ds = null;
                c.Info($"after DelTimeScale: time scale {Time.timeScale}");
            }, 500)
            .Step("seen", c =>
            {
                var shots = 0;
                if (results != null) foreach (var x in results.Values) shots += x.FoeShots + x.PlayerShots;
                c.Assert(shots > 0, $"game projectiles were seen in BattleMartialMgr.allBullet ({shots})");
            }, 200)
            .Step("win", c => { if (InBattle) EndBattle(true); }, 1500)
            .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
            .Step("restore", c =>
            {
                if (pr?.Ds != null) { GameTool.DelTimeScale((DataStruct<float>)pr.Ds); pr.Ds = null; }
                _seen?.Clear();
                c.Assert(OnMap, "player back on the world map");
            }, 1000);
            return sc0;
        }
    }
}
