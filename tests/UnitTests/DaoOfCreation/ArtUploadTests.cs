using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Linq;

namespace UnitTests.DaoOfCreation
{
    /// <summary>"Upload" of the drafts to the art library of the Fouru website (ArtUpload, FouruWebsite): the body sent, the
    /// answers of POST /tol/v1/arts read, the page of an art, the account declared as Myriad Races declares it.</summary>
    [TestClass]
    public class ArtUploadTests
    {
        private static ForgeDraft Draft(string name = "Hỏa Long 火龍", string desc = "a test") => new ForgeDraft
        {
            MartialType = ForgeFormula.SKILL_RIGHT,
            Stage = new ForgeStage { EffectPath = "Effect\\Battle\\Skill\\test", Pattern = ForgePatternEnum.Projectile, Count = 3 },
            Name = name,
            Desc = desc,
        };

        [TestMethod, Description("The body: the DOC1 code of the draft (read back), its name and description")]
        public void Body_CodeNameDescription()
        {
            var o = JObject.Parse(ArtUpload.Body(Draft()));
            var code = (string)o["code"];
            Check.True(code.StartsWith(ForgeDraft.CODE_PREFIX), "a DOC1 code", code);
            Check.Eq("Hỏa Long 火龍", ForgeDraft.FromCode(code)?.Name, "the code reads back");
            Check.Eq("Hỏa Long 火龍", (string)o["name"], "name");
            Check.Eq("a test", (string)o["description"], "description");
            Check.Eq(3, o.Properties().Count(), "nothing else (hidden: the website's default)");
            Check.Null(ArtUpload.Body(null), "no draft, no body");
        }

        [TestMethod, Description("The body follows the limits of the website: name 1-60, description 2000; empty ones left out")]
        public void Body_Limits()
        {
            var o = JObject.Parse(ArtUpload.Body(Draft(new string('a', 80) + " ", new string('d', 2500))));
            Check.Eq(ArtUpload.MAX_NAME, ((string)o["name"]).Length, "name cut to 60");
            Check.Eq(ArtUpload.MAX_DESC, ((string)o["description"]).Length, "description cut to 2000");
            var e = JObject.Parse(ArtUpload.Body(Draft("  ", null)));
            Check.Null(e["name"], "a blank name left out (the website names it)");
            Check.Null(e["description"], "no description");
        }

        [TestMethod, Description("The answers of POST /tol/v1/arts (FPage arts.controller.ts / arts.service.ts)")]
        public void Read_Answers()
        {
            var ok = ArtUploadAnswer.Read(201, "{\"id\":42,\"info\":{\"kind\":\"skill\"}}");
            Check.Eq(ArtUploadAnswer.OK, ok.Result, "201: uploaded");
            Check.Eq(42L, ok.Id, "its id");
            Check.Eq(ArtUploadAnswer.ERROR, ArtUploadAnswer.Read(201, "{}").Result, "201 without an id");
            var dup = ArtUploadAnswer.Read(409, "{\"error\":\"duplicate\",\"id\":7}");
            Check.Eq(ArtUploadAnswer.DUPLICATE, dup.Result, "409 duplicate");
            Check.Eq(7L, dup.Id, "the id of the art uploaded before");
            var taken = ArtUploadAnswer.Read(409, "{\"error\":\"taken\",\"id\":9}");
            Check.True(taken.Result == ArtUploadAnswer.TAKEN && taken.Id == 9, "409 taken: the art of another player");
            var hidden = ArtUploadAnswer.Read(409, "{\"error\":\"taken\"}");
            Check.True(hidden.Result == ArtUploadAnswer.TAKEN && hidden.Id == 0, "409 taken by a hidden art: no id");
            var slot = ArtUploadAnswer.Read(409, "{\"error\":\"no_slot\",\"max\":5}");
            Check.Eq(ArtUploadAnswer.NO_SLOT, slot.Result, "409 no_slot");
            Check.Eq(5, slot.Max, "the slots");
            var design = ArtUploadAnswer.Read(422, "{\"error\":\"invalid_design\",\"errors\":[{\"code\":\"range\",\"field\":\"Count\"},{\"code\":\"points\"}]}");
            Check.Eq(ArtUploadAnswer.INVALID_DESIGN, design.Result, "422 invalid_design");
            Check.Seq(new[] { "range Count", "points" }, design.Errors, "the rules broken");
            Check.Eq(ArtUploadAnswer.INVALID_CODE, ArtUploadAnswer.Read(422, "{\"error\":\"invalid_code\"}").Result, "422 invalid_code");
            Check.Eq(ArtUploadAnswer.ERROR, ArtUploadAnswer.Read(400, "{\"error\":\"invalid_input\"}").Result, "400: an error");
            Check.Eq(ArtUploadAnswer.SIGNED_OUT, ArtUploadAnswer.Read(401, "{\"error\":\"unauthorized\"}").Result, "401");
            Check.Eq(ArtUploadAnswer.PERMISSION, ArtUploadAnswer.Read(403, "{\"error\":\"forbidden\",\"reason\":\"client_scope\",\"needs\":\"arts:upload\"}").Result, "403 client_scope");
            Check.Eq(ArtUploadAnswer.PERMISSION, ArtUploadAnswer.Read(403, "{\"error\":\"client_unknown\"}").Result, "403 client_unknown");
            Check.Eq(ArtUploadAnswer.BANNED, ArtUploadAnswer.Read(403, "{\"error\":\"banned\"}").Result, "403 banned");
            Check.Eq(ArtUploadAnswer.OUTDATED, ArtUploadAnswer.Read(426, "{\"error\":\"client_outdated\",\"minVersion\":\"1.3.0\"}").Result, "426");
            Check.Eq(ArtUploadAnswer.BUSY, ArtUploadAnswer.Read(429, "{\"error\":\"rate_limited\"}").Result, "429");
            Check.Eq(ArtUploadAnswer.UNREACHABLE, ArtUploadAnswer.Read(0, null).Result, "no answer");
            Check.Eq(ArtUploadAnswer.ERROR, ArtUploadAnswer.Read(500, "<html>oops</html>").Result, "500, not JSON");
            Check.Eq(ArtUploadAnswer.ERROR, ArtUploadAnswer.Read(502, "{broken").Result, "a broken JSON");
        }

        [TestMethod, Description("The page of an art on the website, from the address of its API")]
        public void ArtPage_FromApiBase()
        {
            Check.Eq("http://127.0.0.1:8787/tol/arts/view?id=5", ArtUpload.ArtPage("http://127.0.0.1:8787/api/integrate", 5), "dev server");
            Check.Eq("https://example.com/tol/arts/view?id=12", ArtUpload.ArtPage("https://example.com/api/integrate/", 12), "a trailing /");
            Check.Null(ArtUpload.ArtPage("", 5), "no address");
            Check.Null(ArtUpload.ArtPage("https://example.com/api/integrate", 0), "no id");
        }

        [TestMethod, Description("Every result has its text in website_localText.json")]
        public void TextKey_EveryResult()
        {
            var keys = JArray.Parse(File.ReadAllText(TestSetup.Repo("3844723387", "ModProject", "ModConf", "website_localText.json")))
                .Select(x => (string)x["key"]).ToList();
            foreach (var r in new[] { ArtUploadAnswer.OK, ArtUploadAnswer.DUPLICATE, ArtUploadAnswer.TAKEN, ArtUploadAnswer.NO_SLOT, ArtUploadAnswer.INVALID_CODE,
                ArtUploadAnswer.INVALID_DESIGN, ArtUploadAnswer.SIGNED_OUT, ArtUploadAnswer.PERMISSION, ArtUploadAnswer.BANNED,
                ArtUploadAnswer.OUTDATED, ArtUploadAnswer.BUSY, ArtUploadAnswer.UNREACHABLE, ArtUploadAnswer.ERROR })
                Check.True(keys.Contains(ArtUpload.TextKey(r)), "text of " + r, ArtUpload.TextKey(r));
        }

        [TestMethod, Description("The Fouru account is declared as Myriad Races declares it (one link shared), Dao of Creation as its mod client")]
        public void FouruWebsite_Declaration()
        {
            var a = FouruWebsite.Account;
            Check.Eq("fouru", a.Id, "id shared with Myriad Races");
            Check.Same(a, WebAccount.Get("fouru"), "the registered account");
            Check.Eq("tol/modlib", a.ClientId, "the sign-in client of ModLib");
            Check.Eq("X-Fouru-Client", a.ClientHeaderName, "client header");
            Check.Eq("X-Fouru-Mod", a.ModHeaderName, "mod header");
            Check.Eq("FOURU_API_BASE", a.ApiBaseEnv, "dev server variable");
            Check.True(a.TakesOldKeys, "the keys of ModLib 2.4.6 - 2.4.7 taken over");
            Check.Eq("https://fpage.site/api/integrate", a.ApiBase, "the address of the website (the same in Myriad Races)");
            Check.True(ArtUpload.WEBSITE_CLIENT.StartsWith("tol/dao-of-creation@"), "mod client", ArtUpload.WEBSITE_CLIENT);
            Check.Eq("tol/v1/arts", ArtUpload.PATH, "the path");
        }
    }
}
