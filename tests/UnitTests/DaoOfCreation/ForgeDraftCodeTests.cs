using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Object;
using System.Collections.Generic;

namespace UnitTests.DaoOfCreation
{
    /// <summary>Draft codes (ForgeDraft.ToCode / FromCode): a draft shared between players as a text.</summary>
    [TestClass]
    public class ForgeDraftCodeTests
    {
        private static ForgeDraft Draft() => new ForgeDraft
        {
            MartialType = ForgeFormula.SKILL_RIGHT,
            Stage = new ForgeStage { EffectPath = "Effect\\Battle\\Skill\\test", Pattern = ForgePatternEnum.Projectile, Count = 3, Status = ForgeStatusEnum.Burn, StatusChance = 40 },
            Boosts = new ForgeBoosts { MpPercent = 10 },
            Flaws = new List<ForgeFlawEnum> { ForgeFlawEnum.Backlash },
            Name = "Hỏa Long 火龍",
            Desc = "test",
            FromNpc = true,
            Source = "an NPC",
            SavedAt = "2026-11-26 10:00",
        };

        [TestMethod, Description("DocApi.BookCode: a forged art gives back the design it was made with; a fused one: none")]
        public void BookCode_IsTheDesign()
        {
            var d = Draft();
            var book = new ForgedBook { MartialType = d.MartialType, Stages = new List<ForgeStage> { d.Stage.Clone() }, Boosts = d.Boosts.Clone(), Flaws = d.Flaws, Name = d.Name, Desc = d.Desc };
            Check.Eq(d.ToCode(), ForgeDraft.CodeOf(book), "the code of the draft");
            book.Fused = true;
            Check.Eq(null, ForgeDraft.CodeOf(book), "fused");
            Check.Eq(null, ForgeDraft.CodeOf(null), "not forged");
        }

        [TestMethod, Description("ToCode -> FromCode keeps the martial art, not where the draft came from")]
        public void Code_RoundTrip()
        {
            var code = Draft().ToCode();
            Check.True(code.StartsWith(ForgeDraft.CODE_PREFIX), "prefix", code);
            var d = ForgeDraft.FromCode(code);
            Check.True(d != null, "read back");
            Check.Eq(ForgeFormula.SKILL_RIGHT, d.MartialType, "kind");
            Check.Eq("Effect\\Battle\\Skill\\test", d.Stage.EffectPath, "effect");
            Check.Eq(3, d.Stage.Count, "count");
            Check.Eq(ForgeStatusEnum.Burn, d.Stage.Status, "status");
            Check.Eq(10, d.Boosts.MpPercent, "power option");
            Check.Eq(ForgeFlawEnum.Backlash, d.Flaws[0], "flaw");
            Check.Eq("Hỏa Long 火龍", d.Name, "name (unicode)");
            Check.Eq(false, d.FromNpc, "not from an NPC");
            Check.Eq(true, d.Source == null, "no source");
        }

        [TestMethod, Description("FromCode: spaces / line breaks and text around the code are ignored; not a code: null")]
        public void Code_Tolerant_AndRefusals()
        {
            var code = Draft().ToCode();
            var spaced = "my art: " + code.Substring(0, 20) + "\n " + code.Substring(20) + "  ";
            Check.True(ForgeDraft.FromCode(spaced) != null, "text around, spaces, line break");
            Check.True(ForgeDraft.FromCode(null) == null, "null");
            Check.True(ForgeDraft.FromCode("hello") == null, "no prefix");
            Check.True(ForgeDraft.FromCode(ForgeDraft.CODE_PREFIX + "!!notbase64") == null, "not base64");
            Check.True(ForgeDraft.FromCode(code.Substring(0, code.Length / 2)) == null, "cut in half");
            Check.True(ForgeDraft.FromCode(new ForgeDraft { MartialType = 1 }.ToCode()) == null, "no stage");
        }
    }
}
