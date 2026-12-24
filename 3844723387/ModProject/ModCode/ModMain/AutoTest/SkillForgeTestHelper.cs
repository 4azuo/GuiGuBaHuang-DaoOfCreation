using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using ModLib.Object;

namespace MOD_rLvJjS.AutoTest
{
    /// <summary>Dao Insight scenarios: books made by code (the player's Dao Essence filled first) and learnt by the player.</summary>
    public static class SkillForgeTestHelper
    {
        /// <summary>A forgeable effect of the catalog that does not loop (one with this usage when there is one).</summary>
        public static EffectCatalogItem TestEffect(string usage = "explosion")
        {
            var skills = EffectCatalogHelper.All.Where(x => x.Kind == "Skill" && !x.Loop && x.DurationMs > 300 && EffectCatalogHelper.IsForgeable(x)).ToList();
            return skills.FirstOrDefault(x => x.Usage.Contains(usage)) ?? skills.FirstOrDefault();
        }

        /// <summary>A forgeable Skill effect of an element (fire, frost...) that does not loop; any forgeable one when none.</summary>
        public static EffectCatalogItem EffectOf(params string[] elements) =>
            EffectCatalogHelper.All.FirstOrDefault(x => x.Kind == "Skill" && !x.Loop && x.DurationMs > 300 && EffectCatalogHelper.IsForgeable(x) && x.Element.Any(elements.Contains))
            ?? TestEffect();

        /// <summary>A forgeable Skill effect that suits this kind of martial art first.</summary>
        public static EffectCatalogItem EffectFor(int type) =>
            EffectCatalogHelper.All.FirstOrDefault(x => x.Kind == "Skill" && EffectCatalogHelper.IsForgeable(x) && ForgeFormula.SuitableTypes(x)[0] == type)
            ?? TestEffect();

        /// <summary>
        /// Every basis of the player at least <paramref name="min"/> (a new character has almost none: every effect has an
        /// attribute of the game, most need some basis; large ones / ultimates still need more).
        /// </summary>
        public static void GiveBasis(int min)
        {
            // the property of the unit (UnitPropertyEnum: what the game keeps; its dyn value follows it)
            foreach (var key in ForgeFormula.BASIS_OF.Values.Distinct())
                RaiseBasis(key, min);
        }

        /// <summary>The player has the basis an effect needs for a kind (every effect has an attribute of the game: most need one).</summary>
        public static void EnsureBasis(EffectCatalogItem e, int type)
        {
            if (!(ForgeFormula.Requirement(e, type) is KeyValuePair<string, int> r)) return;
            var have = SkillForgeEvent.Basis(Player, r.Key);
            if (have >= r.Value) return;
            RaiseBasis(r.Key, r.Value);
        }

        /// <summary>A basis of the player ("basisThunder"...) at least <paramref name="min"/>.</summary>
        public static void RaiseBasis(string key, int min)
        {
            var have = SkillForgeEvent.Basis(Player, key);
            if (have >= min) return;
            var p = SkillForgeEvent.BasisProperty(key);
            if (p != null) Player.GetDynProperty(p).baseValue += min - have;
        }

        /// <summary>Every mastery book studied (tests of the window that use the highest numbers).</summary>
        public static void MasterAll()
        {
            foreach (var s in ForgeMastery.KEYS) SkillForgeEvent.Instance.Studied[s] = ForgeMastery.Levels(s);
        }

        /// <summary>The player's Dao Essence at its most (tests that make books).</summary>
        public static void FillEssence() => SkillForgeEvent.Instance?.SetEssence(Player, ForgeFormula.Cfg.MaxEssence);

        /// <summary>
        /// A book of the type made by the player (Dao Essence filled, the effect comprehended first): pattern and numbers
        /// changed by <paramref name="setup"/>.
        /// </summary>
        public static ForgedBook Forge(AutoTestContext c, int type, EffectCatalogItem effect, ForgePatternEnum pattern, System.Action<ForgeStage> setup = null, ForgeBoosts boosts = null,
            ForgeTriggerEnum trigger = ForgeTriggerEnum.BattleStart, int chance = 100, float cooldown = 5f, int value = 0, List<ForgeFlawEnum> flaws = null, WorldUnitBase owner = null)
        {
            var w = owner ?? Player;
            var ev = SkillForgeEvent.Instance;
            if (!c.Assert(ev != null && effect != null, "Dao Insight loaded, an effect to use")) return null;
            if (owner == null) FillEssence();
            else ev.SetEssence(owner, ForgeFormula.Cfg.MaxEssence);
            ev.Unlock(effect.Path);
            var stage = ForgeFormula.DefaultStage(effect, pattern);
            setup?.Invoke(stage);
            // the basis needed by the effect is not checked here (TG-02 checks it in the window)
            var book = ev.Forge(w, type, new List<ForgeStage> { stage }, $"Test {effect.Name}", out var error, false, "made by a test", boosts, 0, trigger, chance, cooldown, value, flaws);
            c.Assert(book != null, $"{SkillForgeEvent.TypeName(type)} book made with {effect.Name} ({pattern}){(error != null ? ": " + error : "")}");
            return book;
        }

        /// <summary>A learnt martial art trained to the highest level (AddMartialExp of the game).</summary>
        public static int Master(AutoTestContext c, string soleId)
        {
            var before = SkillForgeEvent.Mastery(Player, soleId);
            // the game stops the training at the highest level of the martial art (quality + realm + 1)
            var after = before;
            for (var i = 0; i < 20; i++)
            {
                Player.data.unitData.AddMartialExp(soleId, 99999999);
                after = SkillForgeEvent.Mastery(Player, soleId);
            }
            c.Info($"training of {soleId}: {before} -> {after} (highest {SkillForgeEvent.MaxMastery})");
            return after;
        }

        /// <summary>Monsters of the place cleared by ClearWildMonsters since the game started (tests).</summary>
        public static int WildCleared { get; private set; }

        /// <summary>
        /// The monsters of the place (hostile, not cultivators) within <paramref name="range"/> of the player (0: anywhere in the
        /// battle) die, but those kept: a start spot of a new character may be full of them (some shoot from afar), their hits
        /// stop the player's arts, draw the heart arts and take the shots.
        /// </summary>
        public static int ClearWildMonsters(float range = 0f, params UnitCtrlBase[] keep)
        {
            var p = ModLib.Mod.ModBattleEvent.PlayerUnit;
            if (p == null) return 0;
            var n = 0;
            foreach (var o in ForgeBattle.Units())
            {
                if (o == null || o.isDie || !p.IsEnemy(o) || o.data?.TryCast<UnitDataHuman>() != null) continue;
                if (keep != null && keep.Any(k => k != null && k.Pointer == o.Pointer)) continue;
                if (range > 0f && ((UnityEngine.Vector2)o.transform.position - (UnityEngine.Vector2)p.transform.position).magnitude > range) continue;
                try { o.Die(false, new MartialTool.HitData(o, null, 0, 0, 0)); n++; } catch { }
            }
            WildCleared += n;
            if (n > 0) ForgeBattle.UnitsChanged();
            return n;
        }

        /// <summary>
        /// Why the player may not use an art now (tests: a shot of the game not made): the states of the game that refuse arts,
        /// and each attack of the player (soleID, the game lets it be used, created now, in use, its cooldown left).
        /// </summary>
        public static string ArtsProbe(UnitCtrlBase p)
        {
            if (p == null) return "no player unit";
            var states = new[] { UnitStateType.NotUserAllSkill, UnitStateType.NotUserSkilll, UnitStateType.NotUserSkilllLeft, UnitStateType.NotUserSkilllRight,
                UnitStateType.NotUserUltimate, UnitStateType.NotUserStep, UnitStateType.LoseControl, UnitStateType.NotMove }
                .Where(s => { try { return p.IsState(s); } catch { return false; } }).Select(s => s.ToString());
            var skills = new List<string>();
            try
            {
                foreach (var s in p.skills)
                {
                    var a = s?.TryCast<SkillAttack>();
                    if (a?.data == null) continue;
                    string create, cost;
                    try { create = a.IsCreate().ToString(); } catch (System.Exception ex) { create = "error " + ex.Message; }
                    try { cost = a.IsCost().ToString(); } catch (System.Exception ex) { cost = "error " + ex.Message; }
                    skills.Add($"{a.skillData?.data?.soleID}: enabled {a.enableUseSkill}, disableCreate {a.disableCreate}, IsCreate {create}, IsCost {cost}, mpCost {a.data.mpCost?.value} (mp {p.data.mp}, sp {p.data.sp}), isUse {a.data.isUse}, createOne {a.data.isCreateOne}, cdUse {a.data.cdUseTime:0.0}, ignore condition {a.data.ingoreCondition?.value}, left {System.Math.Max(0f, a.data.lastShotTime + a.data.cdTime - UnityEngine.Time.time):0.0}/{a.data.cdTime:0.0} s");
                }
            }
            catch (System.Exception ex) { skills.Add("skills: " + ex.Message); }
            return $"states [{string.Join(", ", states)}]; dead {p.isDie}; skills: {string.Join(" | ", skills)}";
        }

        /// <summary>The prop of a book in the bag.</summary>
        public static DataProps.PropsData BookProp(ForgedBook book) => book == null ? null : Player.GetUnitProps().FirstOrDefault(x => x.soleID == book.SoleId);

        /// <summary>The player learns the book; the learnt martial art (null: not learnt).</summary>
        public static DataUnit.ActionMartialData Learn(AutoTestContext c, ForgedBook book)
        {
            var prop = BookProp(book);
            if (!c.Assert(prop != null, $"book {book?.SoleId} in the bag")) return null;
            var am = Player.data.unitData.StudyActionMartialProp(prop);
            if (!c.Assert(am?.data != null, $"book learnt ({prop.soleID})")) return null;
            c.Info($"learnt: book {prop.soleID} -> martial art {am.data.soleID} ({(am.data.soleID == prop.soleID ? "same soleID" : "new soleID")})");
            c.Assert(SkillForgeEvent.GetBook(am.data.soleID) != null, "the learnt martial art keeps its book");
            return am;
        }
    }
}
