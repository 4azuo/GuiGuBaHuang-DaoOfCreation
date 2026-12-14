using ModLib.Helper;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// The Fouru website (repository FPage), declared for ModLib's website accounts (WebAccount, ModLib 2.4.8) exactly as
    /// Myriad Races declares it (its Helper/FouruWebsite.cs): the same id "fouru" is the same account, one link for the
    /// mods of Fouru. Linked only when the player uses a feature that needs it ("Upload" of the drafts in Dao Insight:
    /// WebAccount.RequireLink, straight in the browser, no window of the game). No game type here: the unit tests read it.
    /// </summary>
    public static class FouruWebsite
    {
        /// <summary>Its id (the key of its keys in ModLib's global cache; shared with Myriad Races).</summary>
        public const string ID = "fouru";

        /// <summary>The address of its /api/integrate (the same as Myriad Races': the first declaration of "fouru" is the one
        /// every mod gets, so both must be identical).</summary>
        public const string API_BASE = "https://fpage.site/api/integrate";

        /// <summary>Environment variable: another address of /api/integrate (development: http://127.0.0.1:8787/api/integrate).</summary>
        public const string API_BASE_ENV = "FOURU_API_BASE";

        /// <summary>The sign-in client of the game on the website (FPage packages/core/src/spaces.ts).</summary>
        public const string CLIENT_ID = "tol/modlib";

        /// <summary>The account (declared once; Myriad Races declaring "fouru" first gives this same account).</summary>
        public static readonly WebAccount Account = WebAccount.Register(new WebAccount
        {
            Id = ID,
            Name = () => GameTool.LS("doc_web_fouru_name"),
            Intro = () => GameTool.LS("doc_web_fouru_intro"),
            ApiBase = API_BASE,
            ApiBaseEnv = API_BASE_ENV,
            ClientId = CLIENT_ID,
            ClientHeaderName = "X-Fouru-Client",
            ModHeaderName = "X-Fouru-Mod",
            TakesOldKeys = true,
            Order = int.MinValue,
        });
    }
}
