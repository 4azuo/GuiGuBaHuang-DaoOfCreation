using System.Collections.Generic;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// The timed parts added to one battle value (ForgeBattle.AddFor): each lasts until its own end. A part with a key is
    /// renewed by the next one of the same key (its number and its end replaced), one without a key is added to the others.
    /// The buffs can be left out (BuffsOff) to read the value a percent is taken of: a buff never grows on a buff.
    /// </summary>
    public class TimedParts
    {
        private class Part { public int Add; public float End; public string Key; public bool Buff; }

        private readonly List<Part> _parts = new List<Part>();

        /// <summary>The buffs are left out of the sum (while the value without them is read).</summary>
        public bool BuffsOff { get; set; }

        /// <summary>Parts kept now, the ended ones included until the next Sum (tests).</summary>
        public int Count => _parts.Count;

        /// <summary>A part until <paramref name="end"/>; <paramref name="key"/>: it takes the place of the part of this key (the
        /// later end is kept), null: one more part.</summary>
        public void Add(int add, float end, float now, string key = null, bool buff = false)
        {
            _parts.RemoveAll(p => now >= p.End);
            var same = key == null ? null : _parts.Find(p => p.Key == key);
            if (same == null) { _parts.Add(new Part { Add = add, End = end, Key = key, Buff = buff }); return; }
            same.Add = add;
            same.End = System.Math.Max(same.End, end);
            same.Buff = buff;
        }

        /// <summary>Every part dropped (the battle over).</summary>
        public void Clear() => _parts.Clear();

        /// <summary>The sum of the parts that last, kept within +/- <paramref name="limit"/> (what an int value can hold: many
        /// stacks would else turn it over to a negative number).</summary>
        public int Sum(float now, int limit = int.MaxValue)
        {
            if (_parts.Count == 0) return 0;
            _parts.RemoveAll(p => now >= p.End);
            var sum = 0L;
            foreach (var p in _parts) if (!p.Buff || !BuffsOff) sum += p.Add;
            return (int)System.Math.Max(-(long)limit, System.Math.Min(limit, sum));
        }
    }
}
