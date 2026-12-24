using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Linq;
using Vector2 = UnityEngine.Vector2;
using Time = UnityEngine.Time;
using static ModLib.AutoTest.AutoTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-15 (ForgeBattle.AddFor): a stance (+20 % attack) cast 10 times while it lasts. Renewed: +20 % all along; stacking:
    /// +20 % of the attack without the buffs for each cast (+200 %, never a buff on a buff: x6.2). Both end by themselves.
    /// </summary>
    public class TB15_StanceStacking : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3844723387/tests/scenarios.json).</summary>
        public string Id => "TB-15";

        private const int CASTS = 10, PERCENT = 20, LIFE_MS = 8000;

        public Scenario Create()
        {
            WorldUnitBase npc = null;
            ForgedBook renewBook = null, stackBook = null;
            int baseAttack = 0, stances = 0;
            float lastCast = 0f;

            void Begin()
            {
                var p = ModBattleEvent.PlayerUnit;
                if (p == null) return;
                baseAttack = p.data.attack.value;
                stances = ForgeBattle.StanceCount;
                lastCast = 0f;
            }

            // a cast every 0.3 s (its cooldown taken off) until the stance was taken CASTS times
            bool CastAll(ForgedBook book)
            {
                ProtectPlayer();
                var p = ModBattleEvent.PlayerUnit;
                if (book == null || p == null || !InBattle) return true;
                if (ForgeBattle.StanceCount - stances >= CASTS) return true;
                if (Time.time - lastCast < 0.3f) return false;
                lastCast = Time.time;
                ForgeBattle.ResetCooldowns();
                ForgeBattle.Cast(p, book, p.transform.position, Vector2.right);
                return false;
            }

            void Check(AutoTestContext c, string name, int percent)
            {
                var p = ModBattleEvent.PlayerUnit;
                if (p == null || !InBattle) return;
                var taken = ForgeBattle.StanceCount - stances;
                var now = p.data.attack.value;
                c.Info($"{name}: {taken} stances, attack {baseAttack} -> {now} (x{now / (double)Math.Max(1, baseAttack):0.00}), without the buffs {ForgeBattle.WithoutBuffs(p.data.attack)}");
                c.AssertEqual(CASTS, taken, $"{name}: every cast taken");
                // a part is rounded: one unit a cast
                c.Assert(Math.Abs(now - baseAttack * (1 + percent / 100.0)) <= CASTS * Math.Max(1, p.data.attack.scaleGetValue), $"{name}: +{percent} % attack");
                c.Assert(Math.Abs(ForgeBattle.WithoutBuffs(p.data.attack) - baseAttack) <= 1, $"{name}: the attack without the buffs unchanged");
            }

            bool Over()
            {
                ProtectPlayer();
                return !InBattle || Time.time - lastCast > LIFE_MS / 1000f + 1f;
            }

            void CheckOver(AutoTestContext c, string name)
            {
                var p = ModBattleEvent.PlayerUnit;
                if (p != null && InBattle) c.AssertEqual(baseAttack, p.data.attack.value, $"{name}: the attack back once it ended");
            }

            return new Scenario { Id = "TB-15", Feature = "ForgeBattle", Title = "A stance cast again: renewed or stacking, never a buff on a buff", Overlay = false }
                .Step("prepare", c =>
                {
                    ForgedBook Stance(bool stack) => Forge(c, ForgeFormula.SKILL_RIGHT, EffectFor(ForgeFormula.ABILITY), ForgePatternEnum.Stance,
                        s => { s.HealPercent = 0; s.AttackPercent = PERCENT; s.DefensePercent = 0; s.LifeMs = LIFE_MS; s.StanceStack = stack; });
                    renewBook = Stance(false);
                    stackBook = Stance(true);
                    if (renewBook != null && stackBook != null)
                        c.Assert(ForgeFormula.Points(ForgeFormula.SKILL_RIGHT, stackBook.Stages) > ForgeFormula.Points(ForgeFormula.SKILL_RIGHT, renewBook.Stages), "stacking needs more insight");
                    npc = Npcs.Where(x => !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC to fight")) return;
                    StartRealDuel(npc);
                })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return npc == null || InBattle; }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || StartBattle(); }, 60000, 1000)
                .Step("opponent kept away", c =>
                {
                    // its arts could change the player's attack
                    var foe = BattleUnitOf(npc);
                    if (foe != null) { BattleHelper.KeepAlive(foe); foe.AddState(UnitStateType.NotMove, 120f); foe.AddState(UnitStateType.NotUserAllSkill, 120f); }
                    ClearWildMonsters();
                }, 1000)
                .Step("renewed: start", c => Begin())
                .Wait("renewed: cast again and again", c => CastAll(renewBook), 20000, 50)
                .Step("renewed", c => Check(c, "renewed", PERCENT), 100)
                .Wait("renewed: over", c => Over(), 20000, 200)
                .Step("renewed: back", c => { CheckOver(c, "renewed"); Begin(); })
                .Wait("stacking: cast again and again", c => CastAll(stackBook), 20000, 50)
                .Step("stacking", c => Check(c, "stacking", PERCENT * CASTS), 100)
                .Wait("stacking: over", c => Over(), 20000, 200)
                .Step("stacking: back", c => CheckOver(c, "stacking"))
                .Step("win", c => { if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("restore", c => c.Assert(OnMap, "player back on the world map"), 1000);
        }
    }
}
