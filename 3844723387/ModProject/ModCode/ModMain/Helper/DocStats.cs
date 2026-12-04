using MOD_rLvJjS.Object;
using ModLib.Helper;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// Balance numbers of Dao of Creation (ModLib BalanceStatsHelper: balance-stats.json in the global cache folder of
    /// the mod, only on the player's computer; option SkillForge.BalanceStats). What a player sends with a "too strong /
    /// too weak" report:
    /// - hit/&lt;kind&gt;/&lt;target&gt;/d&lt;realm difference&gt;: % of the max HP a forged hit took (player's casts; npc-on-player: an NPC's
    ///   forged art on the player), target = cultivator / monster / boss
    /// - capped/&lt;kind&gt;: hits cut by the cap of a cast (ForgeHitEvent), value = % of the hit kept
    /// - battle/length: seconds of a battle with forged casts of the player; battle/casts: forged casts of the player in it
    /// - create/&lt;kind&gt;/&lt;player|npc&gt;: quality (1-6) of a created book; create-points/&lt;kind&gt;: share of the insight used (%)
    /// The calls never throw (ModLib BalanceStatsClient, 2.3.17).
    /// </summary>
    public static class DocStats
    {
        /// <summary>The balance numbers of the mod (ModLib 2.3.17: the wrapper Taoist and Dao of Creation each wrote).</summary>
        public static readonly BalanceStatsClient Client = new BalanceStatsClient(() => ModMain.ModObj?.ModId ?? "rLvJjS", "DaoOfCreation");

        public static string KindName(int type)
        {
            switch (type)
            {
                case ForgeFormula.SKILL_LEFT: return "attack";
                case ForgeFormula.SKILL_RIGHT: return "spell";
                case ForgeFormula.STEP: return "step";
                case ForgeFormula.ABILITY: return "heart";
                case ForgeFormula.ULTIMATE: return "ultimate";
                default: return "type" + type;
            }
        }

        public static string HitKey(int type, string target, int realmDiff, bool onPlayer) =>
            $"{KindName(type)}/{(onPlayer ? "npc-on-player" : target)}/d{(realmDiff > 0 ? "+" : "")}{realmDiff}";

        /// <summary>At the load of the mod and of a world (the option may have changed).</summary>
        public static void Init(string modId, string version, bool enabled) => Client.Init(version, enabled);

        public static void Add(string group, string key, double value) => Client.Add(group, key, value);
        /// <summary>A forged hit landed: the share of the target's max HP it took.</summary>
        public static void Hit(ForgedBook book, bool casterIsPlayer, bool targetIsPlayer, string target, int realmDiff, long lost, long maxHp)
        {
            if (book == null || maxHp <= 0 || lost <= 0 || !(casterIsPlayer || targetIsPlayer)) return;
            Add("hit", HitKey(book.MartialType, target, realmDiff, targetIsPlayer && !casterIsPlayer), lost * 100.0 / maxHp);
        }

        public static void Capped(ForgedBook book, long from, long to)
        {
            if (book == null || from <= 0) return;
            Add("capped", KindName(book.MartialType), to * 100.0 / from);
        }

        public static void BattleEnd(float seconds, int playerCasts)
        {
            if (playerCasts <= 0) return;
            Add("battle", "length", seconds);
            Add("battle", "casts", playerCasts);
        }

        public static void Created(ForgedBook book, bool byPlayer, float points, float limit)
        {
            if (book == null) return;
            Add("create", $"{KindName(book.MartialType)}/{(byPlayer ? "player" : "npc")}", book.Level);
            if (byPlayer && limit > 0) Add("create-points", KindName(book.MartialType), points * 100.0 / limit);
        }
    }
}
