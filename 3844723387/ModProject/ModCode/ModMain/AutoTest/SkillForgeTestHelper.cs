using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using System.Collections.Generic;
using System.Linq;
using static MOD_rLvJjS.AutoTest.AutoTestHelper;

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
