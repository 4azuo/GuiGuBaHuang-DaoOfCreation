using ModLib.AutoTest;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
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
    /// TB-09 (tool: the second probe of docs/DaoOfCreation/06-Special-Effects-Survey.md, after TB-08). Measured frame by
    /// frame (AutoTestEvent.EveryFrame) in a duel with the weakest NPC: the speed of the game projectiles art by art (their
    /// missile), the missile speed set at the source, a flying projectile moved back every frame (two ways), a long taunt
    /// test, a pull / a push every frame, and clones of the player: a human unit made from the player's data (moving, then
    /// bound), a monster given the player's values (EffectTool.CopyUnitAttr). Reported as INFO lines.
    /// No Unity type in the fields of the nested classes: Create() runs in the unit tests.
    /// </summary>
    public class TB09_SpecialEffectsProbe2 : IScenarioDefinition
    {
        public string Id => "TB-09";

        private const float SLOW = 0.3f;

        /// <summary>A projectile followed frame by frame.</summary>
        private class Track
        {
            public IntPtr Missile;
            public int Owner; // 1 opponent, 2 clone, 3 player
            public float X0, Y0, LX, LY;
            public bool Aimed;
            public int Frames;
        }

        /// <summary>A window of measures.</summary>
        private class Win
        {
            public string Name;
            public float Start, End, Moved, FX, FY, MinDist = 999f, LastDist;
            public int FoeShots, CloneShots, AtPlayer, AtDecoy, AtClone, Other;
            /// <summary>missile -> steps of its projectiles (distance a second, each frame).</summary>
            public readonly Dictionary<IntPtr, List<float>> Raw = new Dictionary<IntPtr, List<float>>();
            public readonly Dictionary<IntPtr, int> MissileSpeed = new Dictionary<IntPtr, int>();
            public int Mode; // 0 none, 1 back by MovePosi, 2 back by transform
            public int PullMode; // 0 none, 1 pull to the point, 2 push out of the circle
            public float PX, PY, Radius;
            public float CloneMoved, CLX, CLY;
        }

        private static Dictionary<IntPtr, Track> _tracks;

        private static BulletBase[] Bullets()
        {
            try { return ModBattleEvent.SceneBattle?.martial?.allBullet?.ToArray() ?? new BulletBase[0]; }
            catch { return new BulletBase[0]; }
        }

        private static bool Pos(BulletBase b, out Vector2 p)
        {
            p = Vector2.zero;
            try { var go = b?.effectGo; if (go == null) return false; p = go.transform.position; return true; } catch { return false; }
        }

        private static float Median(List<float> l) => l == null || l.Count == 0 ? 0f : l.OrderBy(x => x).ElementAt(l.Count / 2);

        /// <summary>One frame of a window.</summary>
        private static void Frame(Win w, UnitCtrlBase p, UnitCtrlBase foe, UnitCtrlBase decoy, UnitCtrlBase clone)
        {
            var dt = Time.deltaTime;
            if (dt <= 0f || foe == null || foe.isDie) return;
            Vector2 fp = foe.transform.position;
            w.Moved += (fp - new Vector2(w.FX, w.FY)).magnitude;
            // pull to / push out of a point, every frame (6 a second, more than a walk)
            if (w.PullMode != 0)
            {
                var centre = new Vector2(w.PX, w.PY);
                var d = centre - fp;
                if (w.PullMode == 1 && d.magnitude > 0.2f) foe.MoveUnit(fp + d.normalized * Math.Min(d.magnitude, 6f * dt));
                if (w.PullMode == 2 && d.magnitude < w.Radius) foe.MoveUnit(centre - (d.sqrMagnitude < 1e-4f ? Vector2.right : d.normalized) * Math.Min(w.Radius, d.magnitude + 6f * dt + 0.5f * (w.Radius - d.magnitude)));
                fp = foe.transform.position;
                w.LastDist = (fp - centre).magnitude;
                w.MinDist = Math.Min(w.MinDist, w.LastDist);
            }
            w.FX = fp.x;
            w.FY = fp.y;
            if (clone != null && !clone.isDie)
            {
                Vector2 cp = clone.transform.position;
                if (w.CLX != 0f || w.CLY != 0f) w.CloneMoved += (cp - new Vector2(w.CLX, w.CLY)).magnitude;
                w.CLX = cp.x;
                w.CLY = cp.y;
            }
            foreach (var b in Bullets())
            {
                if (b == null || !Pos(b, out var pos)) continue;
                if (!_tracks.TryGetValue(b.Pointer, out var t))
                {
                    UnitCtrlBase owner = null;
                    MissileBase mis = null;
                    try { mis = b.missile; owner = mis?.unit; } catch { }
                    var who = owner == null ? 0 : owner.Pointer == foe.Pointer ? 1 : clone != null && owner.Pointer == clone.Pointer ? 2 : p != null && owner.Pointer == p.Pointer ? 3 : 0;
                    t = new Track { Missile = mis?.Pointer ?? IntPtr.Zero, Owner = who, X0 = pos.x, Y0 = pos.y, LX = pos.x, LY = pos.y };
                    _tracks[b.Pointer] = t;
                    if (who == 1) w.FoeShots++;
                    if (who == 2) w.CloneShots++;
                    if (who == 1 && mis != null && !w.MissileSpeed.ContainsKey(t.Missile))
                    {
                        try { w.MissileSpeed[t.Missile] = mis.data.speed.value; } catch { }
                    }
                    continue;
                }
                var last = new Vector2(t.LX, t.LY);
                var step = pos - last;
                // a jump (a re-used projectile) is not a move
                if (step.magnitude / dt > 200f) { t.LX = pos.x; t.LY = pos.y; continue; }
                if (t.Owner == 1 && step.sqrMagnitude > 1e-8f)
                {
                    if (!w.Raw.TryGetValue(t.Missile, out var l)) w.Raw[t.Missile] = l = new List<float>();
                    l.Add(step.magnitude / dt);
                }
                t.Frames++;
                var now = pos;
                if (t.Owner == 1 && w.Mode != 0 && t.Frames > 1)
                {
                    // moved back: only SLOW of its step kept
                    now = last + step * SLOW;
                    try
                    {
                        if (w.Mode == 1) b.MovePosi(now);
                        else b.effectGo.transform.position = new Vector3(now.x, now.y, b.effectGo.transform.position.z);
                    }
                    catch { }
                }
                t.LX = now.x;
                t.LY = now.y;
                if (t.Owner == 1 && !t.Aimed && (now - new Vector2(t.X0, t.Y0)).magnitude > 0.3f)
                {
                    t.Aimed = true;
                    var dir = now - new Vector2(t.X0, t.Y0);
                    var best = 30f;
                    var to = 0;
                    void Try(UnitCtrlBase u, int n)
                    {
                        if (u == null || u.isDie) return;
                        var a = Vector2.Angle(dir, (Vector2)u.transform.position - new Vector2(t.X0, t.Y0));
                        if (a < best) { best = a; to = n; }
                    }
                    Try(p, 1); Try(decoy, 2); Try(clone, 3);
                    if (to == 1) w.AtPlayer++; else if (to == 2) w.AtDecoy++; else if (to == 3) w.AtClone++; else w.Other++;
                }
            }
        }

        private static string Report(Win w)
        {
            var sec = Math.Max(0.01f, w.End - w.Start);
            var arts = string.Join("; ", w.Raw.Where(x => x.Value.Count >= 5).Select(x =>
                $"art {(w.MissileSpeed.TryGetValue(x.Key, out var s) ? s.ToString() : "?")}: {Median(x.Value):0.0}/s ({x.Value.Count} frames)"));
            var pull = w.PullMode == 0 ? "" : $", distance to the point: min {w.MinDist:0.0}, end {w.LastDist:0.0} (radius {w.Radius:0.0})";
            var clone = w.CloneMoved > 0f || w.CloneShots > 0 ? $", clone moved {w.CloneMoved:0.0}, clone shots {w.CloneShots}" : "";
            return $"[{w.Name}] {sec:0.0} s: opponent moved {w.Moved:0.0} ({w.Moved / sec:0.00}/s), its shots {w.FoeShots}; aimed at player {w.AtPlayer}, decoy {w.AtDecoy}, clone {w.AtClone}, other {w.Other}{pull}{clone}; speed by art (missile speed: measured) {arts}";
        }

        public Scenario Create()
        {
            WorldUnitBase npc = null;
            UnitCtrlBase decoy = null, clone = null, copy = null;
            Win w = null;
            List<object> slowed = null;
            List<int> slowedOld = null;

            UnitCtrlBase Foe() => BattleUnitOf(npc);

            Scenario Window(Scenario sc, string name, float sec, Action<AutoTestContext, UnitCtrlBase, UnitCtrlBase, Win> setup, Action<AutoTestContext, UnitCtrlBase, UnitCtrlBase> teardown = null)
            {
                return sc
                    .Step($"setup {name}", c =>
                    {
                        var p = ModBattleEvent.PlayerUnit;
                        var foe = Foe();
                        if (!InBattle || p == null || foe == null) return;
                        ProtectPlayer();
                        BattleHelper.KeepAlive(foe);
                        if (((Vector2)(foe.transform.position - p.transform.position)).magnitude > 6f)
                            foe.MoveUnit((Vector2)p.transform.position + new Vector2(4f, 0f));
                        w = new Win { Name = name, Start = Time.time, End = Time.time + sec, FX = foe.transform.position.x, FY = foe.transform.position.y };
                        try { setup?.Invoke(c, p, foe, w); } catch (Exception ex) { c.Info($"[{name}] setup: {ex.GetType().Name} {ex.Message}"); }
                        _tracks.Clear();
                        foreach (var b in Bullets()) if (b != null && Pos(b, out var bp)) _tracks[b.Pointer] = new Track { Owner = -1, Aimed = true, LX = bp.x, LY = bp.y };
                        var win = w;
                        AutoTestEvent.EveryFrame = () => { if (InBattle) Frame(win, ModBattleEvent.PlayerUnit, Foe(), decoy, clone); };
                    }, 50)
                    .Wait($"window {name}", c =>
                    {
                        var foe = Foe();
                        if (!InBattle || foe == null || w == null) return true;
                        ProtectPlayer();
                        BattleHelper.KeepAlive(foe);
                        if (decoy != null) BattleHelper.KeepAlive(decoy);
                        if (clone != null) BattleHelper.KeepAlive(clone);
                        return Time.time >= w.End;
                    }, (int)(sec * 1000) + 30000, 200)
                    .Step($"report {name}", c =>
                    {
                        AutoTestEvent.EveryFrame = null;
                        if (w == null) return;
                        w.End = Time.time;
                        c.Info(Report(w));
                        try { teardown?.Invoke(c, ModBattleEvent.PlayerUnit, Foe()); } catch (Exception ex) { c.Info($"[{name}] teardown: {ex.Message}"); }
                    }, 300);
            }

            var sc0 = new Scenario { Id = "TB-09", Feature = "SpecialEffectsProbe", Title = "Probe 2: projectiles art by art, taunt, pull / push every frame, clones", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("start duel", c =>
                {
                    _tracks = new Dictionary<IntPtr, Track>();
                    slowed = new List<object>();
                    slowedOld = new List<int>();
                    npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC to fight")) return;
                    StartRealDuel(npc);
                })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return npc == null || InBattle; }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || StartBattle(); }, 60000, 1000)
                .Step("units", c =>
                {
                    var foe = Foe();
                    if (!c.Assert(InBattle && foe != null, "the duel opponent in the battle")) return;
                    BattleHelper.KeepAlive(foe);
                    var arts = foe.skills.ToArray().Select(s => $"missile speed {s?.missile?.data?.speed?.value}");
                    c.Info($"opponent {npc.GetName()} grade {foe.GetGradeLvl()}: {string.Join(", ", arts)}");
                }, 2000);

            // 1. projectiles art by art, then the missile speed x SLOW at the source, then moved back every frame (two ways)
            sc0 = Window(sc0, "baseline", 8f, null);
            sc0 = Window(sc0, "missile speed x0.3", 8f, (c, p, foe, win) =>
            {
                slowed.Clear(); slowedOld.Clear();
                foreach (var sk in foe.skills.ToArray())
                {
                    var dyn = sk?.missile?.data?.speed;
                    if (dyn == null) continue;
                    slowed.Add(dyn); slowedOld.Add(dyn.baseValue);
                    dyn.baseValue = Math.Max(1, (int)(dyn.baseValue * SLOW));
                }
            }, (c, p, foe) => { for (var i = 0; i < slowed.Count; i++) ((DynInt)slowed[i]).baseValue = slowedOld[i]; });
            sc0 = Window(sc0, "moved back by MovePosi", 8f, (c, p, foe, win) => win.Mode = 1);
            sc0 = Window(sc0, "moved back by transform", 8f, (c, p, foe, win) => win.Mode = 2);

            // 2. pull to a point / push out of a circle, every frame
            sc0 = Window(sc0, "pull every frame", 5f, (c, p, foe, win) =>
            {
                win.PullMode = 1;
                win.PX = p.transform.position.x;
                win.PY = p.transform.position.y + 4f;
                win.Radius = 0f;
            });
            sc0 = Window(sc0, "push out every frame", 6f, (c, p, foe, win) =>
            {
                // the circle around the player: the opponent (who comes to fight) is kept out of it
                win.PullMode = 2;
                win.PX = p.transform.position.x;
                win.PY = p.transform.position.y;
                win.Radius = 5f;
            });

            // 3. taunt, long windows: a still monster of the player's side, then the same in tauntUnits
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
            sc0 = Window(sc0, "decoy, no taunt", 12f, null);
            sc0 = Window(sc0, "decoy in tauntUnits", 12f, (c, p, foe, win) =>
            {
                if (decoy == null) return;
                ModBattleEvent.SceneBattle.martial.tauntUnits.Add(decoy);
            }, (c, p, foe) =>
            {
                var list = ModBattleEvent.SceneBattle.martial.tauntUnits;
                c.Info($"taunt units at the end {list.Count}, decoy in it {decoy != null && list.ToArray().Any(x => x != null && x.Pointer == decoy.Pointer)}");
                try { list.Remove(decoy); } catch { }
                decoy?.Die(false, new MartialTool.HitData(decoy, null, 0, 0, 0));
                decoy = null;
            });

            // 4. clone of the player: a human unit made from the player's data, on the player's side
            sc0 = sc0.Step("clone made", c =>
            {
                var p = ModBattleEvent.PlayerUnit;
                var foe = Foe();
                if (!InBattle || p == null || foe == null) return;
                var mgr = ModBattleEvent.SceneBattle.unit;
                try { clone = mgr.CreateUnitHuman<UnitCtrlHumanNPC>(g.world.playerUnit.data, UnitType.PlayerNPC, null, null); }
                catch (Exception ex) { c.Info($"CreateUnitHuman<UnitCtrlHumanNPC>: {ex.GetType().Name} {ex.Message}"); }
                if (clone == null)
                {
                    try { clone = mgr.CreateUnitHuman<UnitCtrlHuman>(g.world.playerUnit.data, UnitType.PlayerNPC, null, null); }
                    catch (Exception ex) { c.Info($"CreateUnitHuman<UnitCtrlHuman>: {ex.GetType().Name} {ex.Message}"); }
                }
                if (!c.Assert(clone != null, "a clone of the player made (CreateUnitHuman with the player's data)")) return;
                clone.MoveUnit((Vector2)p.transform.position + new Vector2(-2f, 2f));
                BattleHelper.KeepAlive(clone);
                c.Info($"clone: type {clone.data?.unitType}, hp {clone.data?.hp}/{clone.data?.maxHP?.value} (player {p.data.maxHP.value}), attack {clone.data?.attack?.value} (player {p.data.attack.value}), " +
                    $"skills {clone.skills?.Count}, enemy of the opponent {foe.IsEnemy(clone)}, ally of the player {!p.IsEnemy(clone)}; units {ForgeBattle.Units().Length}");
            }, 1500)
            .Step("clone picture", c => { if (clone != null) c.Snap("clone"); }, 300);
            sc0 = Window(sc0, "clone moving", 12f, null);
            sc0 = Window(sc0, "clone bound (NotMove)", 12f, (c, p, foe, win) => { if (clone != null) clone.AddState(UnitStateType.NotMove, 12f); });
            sc0 = sc0.Step("clone ends", c =>
            {
                if (clone == null) return;
                clone.DelState(UnitStateType.NotDie);
                try { clone.Die(false, new MartialTool.HitData(clone, null, 0, 0, 0)); } catch (Exception ex) { c.Info($"clone Die: {ex.Message}"); }
                c.Info($"clone dead {clone.isDie}");
            }, 3000)
            .Step("after the clone", c =>
            {
                var p = ModBattleEvent.PlayerUnit;
                c.Info($"after the clone's death: in battle {InBattle}, player unit dead {p?.isDie}, world player dead {g.world.playerUnit.isDie}, player hp {p?.data?.hp}/{p?.data?.maxHP?.value}");
                c.Assert(InBattle && p != null && !p.isDie && !g.world.playerUnit.isDie, "the battle and the player go on after the clone's death");
                clone = null;
            }, 300);

            // 5. a monster given the player's values (EffectTool.CopyUnitAttr)
            sc0 = sc0.Step("monster copy", c =>
            {
                var p = ModBattleEvent.PlayerUnit;
                if (!InBattle || p == null) return;
                var id = SummonCatalogHelper.All.First(x => !x.StandsStill).Id;
                copy = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(id, (Vector2)p.transform.position + new Vector2(-2f, -2f), UnitType.PlayerNPC, 10);
                if (!c.Assert(copy != null, "a monster for the copy")) return;
                var before = $"hp {copy.data.maxHP.value}, attack {copy.data.attack.value}, defense {copy.data.defense.value}, move {copy.data.moveSpeed.value}";
                try { EffectTool.CopyUnitAttr(copy, p); } catch (Exception ex) { c.Info($"CopyUnitAttr: {ex.GetType().Name} {ex.Message}"); }
                c.Info($"monster {id} before: {before}; after CopyUnitAttr: hp {copy.data.maxHP.value}, attack {copy.data.attack.value}, defense {copy.data.defense.value}, move {copy.data.moveSpeed.value} " +
                    $"(player hp {p.data.maxHP.value}, attack {p.data.attack.value}, defense {p.data.defense.value}, move {p.data.moveSpeed.value})");
                try { p.anim.CreateGhost(new Color(0.6f, 0.8f, 1f, 0.6f), 3f, 0.1f, 0f, 0.4f); c.Info("afterimages of the player (UnitAnimBase.CreateGhost) for 3 s"); }
                catch (Exception ex) { c.Info($"CreateGhost: {ex.Message}"); }
            }, 1500)
            .Step("monster copy picture", c => { if (copy != null) c.Snap("monster copy and afterimages"); copy?.Die(false, new MartialTool.HitData(copy, null, 0, 0, 0)); copy = null; }, 500)
            .Step("win", c => { AutoTestEvent.EveryFrame = null; if (InBattle) EndBattle(true); }, 1500)
            .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
            .Step("restore", c =>
            {
                AutoTestEvent.EveryFrame = null;
                _tracks?.Clear();
                c.Assert(OnMap, "player back on the world map");
            }, 1000);
            return sc0;
        }
    }
}
