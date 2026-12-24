using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_rLvJjS.Helper;

namespace UnitTests.DaoOfCreation
{
    /// <summary>The timed parts of a battle value (ForgeBattle.AddFor): renewed by their key or added, their ends, the buffs left out.</summary>
    [TestClass]
    public class TimedPartsTests
    {
        [TestMethod, Description("A part of the same key is renewed (its number, the later end), without a key it is added")]
        public void RenewedOrAdded()
        {
            var renewed = new TimedParts();
            for (var i = 0; i < 20; i++) renewed.Add(50, i + 20f, i, "stance", true);
            Check.Eq(50, renewed.Sum(19.5f), "cast 20 times: one part");
            Check.Eq(50, renewed.Sum(38.9f), "until the end of the last cast");
            Check.Eq(0, renewed.Sum(39f), "then over");

            var stacked = new TimedParts();
            for (var i = 0; i < 20; i++) stacked.Add(50, i + 20f, i, null, true);
            Check.Eq(1000, stacked.Sum(19.5f), "20 parts");
            Check.Eq(500, stacked.Sum(29f), "each its own end");
        }

        [TestMethod, Description("A renewed part never ends sooner; another key is another part")]
        public void KeepsTheLaterEnd()
        {
            var t = new TimedParts();
            t.Add(50, 20f, 0f, "a", true);
            t.Add(30, 5f, 1f, "a", true);
            t.Add(10, 20f, 1f, "b", true);
            Check.Eq(40, t.Sum(10f), "the last number until the later end, + the other key");
        }

        [TestMethod, Description("The buffs left out: only they; the sum stays within what an int value holds")]
        public void BuffsOffAndLimit()
        {
            var t = new TimedParts();
            t.Add(50, 20f, 0f, null, true);
            t.Add(-20, 20f, 0f);
            Check.Eq(30, t.Sum(1f), "a buff and a loss");
            t.BuffsOff = true;
            Check.Eq(-20, t.Sum(1f), "the loss alone");
            t.BuffsOff = false;
            for (var i = 0; i < 5; i++) t.Add(int.MaxValue, 20f, 0f, null, true);
            Check.Eq(int.MaxValue, t.Sum(1f), "never turned over to a negative number");
            Check.Eq(1000, t.Sum(1f, 1000), "the limit asked");
        }
    }
}
