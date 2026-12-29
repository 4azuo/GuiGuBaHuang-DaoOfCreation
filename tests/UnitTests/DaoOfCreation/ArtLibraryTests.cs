using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_rLvJjS.Helper;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Linq;

namespace UnitTests.DaoOfCreation
{
    /// <summary>The Art Library window (ArtLibrary): the paths of the list with its filters, of an art and its like, the body
    /// of an author's change, the answers read (FPage arts.controller.ts / arts.service.ts).</summary>
    [TestClass]
    public class ArtLibraryTests
    {
        [TestMethod, Description("A page of the library: the filters set, the empty ones left out, the text escaped")]
        public void ListPath_Filters()
        {
            Check.Eq("tol/v1/arts?sort=new&page=1", ArtLibrary.ListPath(new ArtFilter()), "no filter");
            Check.Eq("tol/v1/arts?sort=new&page=1", ArtLibrary.ListPath(null), "null");
            var f = new ArtFilter { Search = "  fire rain&x ", Kind = "spell", Element = "fire", Pattern = "Rain", Status = "Burn", Realm = 3, Author = "Lý Phàm", Sort = "liked", Page = 2 };
            Check.Eq("tol/v1/arts?q=fire%20rain%26x&kind=spell&element=fire&pattern=Rain&status=Burn&realm=3&author=L%C3%BD%20Ph%C3%A0m&sort=liked&page=2",
                ArtLibrary.ListPath(f), "every filter");
            Check.Eq("tol/v1/arts?sort=new&page=500", ArtLibrary.ListPath(new ArtFilter { Sort = "bad", Page = 9999, Realm = 11 }), "an unknown order, a page and a realm out of bounds");
            Check.Eq("tol/v1/arts?sort=new&page=1", ArtLibrary.ListPath(new ArtFilter { Page = 0 }), "page 0");
            var longText = new string('a', 80);
            Check.True(ArtLibrary.ListPath(new ArtFilter { Search = longText }).Contains("q=" + new string('a', ArtLibrary.MAX_SEARCH) + "&"), "the search cut to 60");
        }

        [TestMethod, Description("The paths of an art and of its like")]
        public void Paths()
        {
            Check.Eq("tol/v1/arts/42", ArtLibrary.ArtPath(42), "an art");
            Check.Eq("tol/v1/arts/42/like", ArtLibrary.LikePath(42), "its like");
        }

        [TestMethod, Description("The kinds of the website are the martial types of the game")]
        public void Kinds()
        {
            Check.Eq(ForgeFormula.SKILL_LEFT, ArtLibrary.MartialTypeOf("attack"), "attack");
            Check.Eq(ForgeFormula.SKILL_RIGHT, ArtLibrary.MartialTypeOf("spell"), "spell");
            Check.Eq(ForgeFormula.STEP, ArtLibrary.MartialTypeOf("step"), "step");
            Check.Eq(ForgeFormula.ULTIMATE, ArtLibrary.MartialTypeOf("ultimate"), "ultimate");
            Check.Eq(ForgeFormula.ABILITY, ArtLibrary.MartialTypeOf("heart"), "heart");
            Check.Eq(0, ArtLibrary.MartialTypeOf("other"), "unknown");
            foreach (var t in ForgeFormula.TYPES)
                Check.Eq(t, ArtLibrary.MartialTypeOf(ArtLibrary.KindOf(t)), "both ways: " + t);
        }

        [TestMethod, Description("An author's change: name and description trimmed and cut, an empty description removed, hidden alone")]
        public void ChangeBody()
        {
            Check.Eq("{\"name\":\"Fire Rain\",\"description\":\"Hot\"}", ArtLibrary.ChangeBody(" Fire Rain ", " Hot ", null), "name and description");
            Check.Eq("{\"name\":\"Fire Rain\",\"description\":null}", ArtLibrary.ChangeBody("Fire Rain", "  ", null), "no description");
            Check.Eq("{\"hidden\":true}", ArtLibrary.ChangeBody(null, null, true), "hidden only");
            Check.Eq("{}", ArtLibrary.ChangeBody("  ", null, null), "an empty name is not sent");
            var o = JObject.Parse(ArtLibrary.ChangeBody(new string('n', 70), new string('d', 2100), false));
            Check.Eq(ArtUpload.MAX_NAME, ((string)o["name"]).Length, "name cut");
            Check.Eq(ArtUpload.MAX_DESC, ((string)o["description"]).Length, "description cut");
            Check.Eq(false, (bool)o["hidden"], "shown");
        }

        [TestMethod, Description("A page, an art and a like read from the website")]
        public void Read_Answers()
        {
            var page = ArtLibraryAnswer.Read(200, "{\"arts\":[{\"id\":7,\"name\":\"Fire Rain\",\"author\":\"someone\",\"kind\":\"spell\",\"effectName\":\"Fire\",\"effectPath\":\"a/b\","
                + "\"element\":\"fire\",\"pattern\":\"Rain\",\"status\":null,\"realm\":3,\"points\":12.5,\"likes\":4,\"copies\":9,\"hidden\":false,\"createdAt\":1765584000000},"
                + "{\"id\":0},{\"name\":\"no id\"}],\"more\":true}");
            Check.Eq(ArtLibraryAnswer.OK, page.Result, "200");
            Check.Eq(1, page.Arts.Count, "the arts with an id");
            Check.True(page.More, "a next page");
            var a = page.Arts[0];
            Check.Eq(7L, a.Id, "id");
            Check.Eq("Fire Rain", a.Name, "name");
            Check.Eq("someone", a.Author, "author");
            Check.Eq("spell", a.Kind, "kind");
            Check.Eq("a/b", a.EffectPath, "effect");
            Check.Eq(3, a.Realm, "realm");
            Check.Eq(12.5, a.Points, "points");
            Check.Eq(4, a.Likes, "likes");
            Check.Eq(9, a.Copies, "copies");
            Check.Eq(1765584000000L, a.CreatedAt, "time");
            Check.True(a.Status == null && !a.Detailed, "no status; not opened");

            var view = ArtLibraryAnswer.Read(200, "{\"art\":{\"id\":7,\"name\":\"Fire Rain\",\"description\":\"Hot\",\"code\":\"DOC1:x\",\"stillValid\":false,\"hidden\":true},\"liked\":true,\"mine\":true,\"staff\":false}");
            Check.True(view.Art != null && view.Art.Detailed, "an art opened");
            Check.Eq("Hot", view.Art.Description, "its description");
            Check.Eq("DOC1:x", view.Art.Code, "its code");
            Check.True(!view.Art.StillValid && view.Art.Hidden, "no longer valid, hidden");
            Check.True(view.Liked && view.Mine, "liked, the player's");

            var like = ArtLibraryAnswer.Read(200, "{\"ok\":true,\"liked\":true,\"likes\":6}");
            Check.Eq(6, like.Likes, "the likes now");
            Check.Eq(-1, ArtLibraryAnswer.Read(200, "{\"ok\":true}").Likes, "no likes in the answer");
        }

        [TestMethod, Description("The failed answers of the library")]
        public void Read_Failures()
        {
            Check.Eq(ArtLibraryAnswer.NOT_FOUND, ArtLibraryAnswer.Read(404, "{\"error\":\"not_found\"}").Result, "404");
            Check.Eq(ArtLibraryAnswer.SIGNED_OUT, ArtLibraryAnswer.Read(401, "{}").Result, "401");
            Check.Eq(ArtLibraryAnswer.PERMISSION, ArtLibraryAnswer.Read(403, "{\"error\":\"forbidden\",\"reason\":\"client_scope\",\"needs\":\"arts:like\"}").Result, "403 client_scope");
            Check.Eq(ArtLibraryAnswer.BANNED, ArtLibraryAnswer.Read(403, "{\"error\":\"muted\"}").Result, "403 muted (a like)");
            Check.Eq(ArtLibraryAnswer.BANNED, ArtLibraryAnswer.Read(403, "{\"error\":\"banned\"}").Result, "403 banned");
            Check.Eq(ArtLibraryAnswer.OWN_ART, ArtLibraryAnswer.Read(400, "{\"error\":\"own_art\"}").Result, "400 own_art");
            Check.Eq(ArtLibraryAnswer.INVALID, ArtLibraryAnswer.Read(400, "{\"error\":\"invalid_input\",\"fields\":{}}").Result, "400 invalid_input");
            Check.Eq(ArtLibraryAnswer.OUTDATED, ArtLibraryAnswer.Read(426, "{}").Result, "426");
            Check.Eq(ArtLibraryAnswer.BUSY, ArtLibraryAnswer.Read(429, "{}").Result, "429");
            Check.Eq(ArtLibraryAnswer.MAINTENANCE, ArtLibraryAnswer.Read(503, "{\"error\":\"maintenance\"}").Result, "503");
            Check.Eq(ArtLibraryAnswer.UNREACHABLE, ArtLibraryAnswer.Read(0, null).Result, "no answer");
            Check.Eq(ArtLibraryAnswer.ERROR, ArtLibraryAnswer.Read(500, "<html/>").Result, "500");
        }

        [TestMethod, Description("The arts the player liked, the numbers of the filters: the search without its order and page")]
        public void LikedAndFacetsPaths()
        {
            Check.Eq("tol/v1/arts?liked=1&sort=liked&page=2", ArtLibrary.ListPath(new ArtFilter { Liked = true, Sort = "liked", Page = 2 }), "the liked arts");
            Check.Eq("tol/v1/arts/facets", ArtLibrary.FacetsPath(new ArtFilter { Sort = "points", Page = 3 }), "no filter: no query");
            Check.Eq("tol/v1/arts/facets", ArtLibrary.FacetsPath(null), "null");
            Check.Eq("tol/v1/arts/facets?q=rain&kind=spell&realm=2&author=test&liked=1",
                ArtLibrary.FacetsPath(new ArtFilter { Search = " rain ", Kind = "spell", Realm = 2, Author = "test", Liked = true, Page = 4 }), "the filters");
        }

        [TestMethod, Description("The numbers of the filters read: objects of value: number, the website's lists ignored")]
        public void Read_Facets()
        {
            var a = ArtLibraryAnswer.Read(200, "{\"total\":7,\"kind\":{\"spell\":4,\"attack\":3},\"element\":{\"fire\":2},\"pattern\":{},\"realm\":{\"2\":5},"
                + "\"kinds\":[{\"v\":\"spell\",\"n\":4}],\"status\":{\"Burn\":\"x\"}}");
            Check.True(a.Ok && a.Facets != null, "read");
            Check.Eq(7, a.Facets.Total, "total");
            Check.Eq(4, a.Facets.Count("kind", "spell"), "a kind");
            Check.Eq(0, a.Facets.Count("kind", "step"), "a kind left out: 0");
            Check.Eq(5, a.Facets.Count("realm", "2"), "a realm");
            Check.Eq(0, a.Facets.Count("status", "Burn"), "not a number: ignored");
            Check.Eq(0, a.Facets.Count("unknown", "x"), "an unknown group");
            Check.True(ArtLibraryAnswer.Read(200, "{\"arts\":[],\"more\":false}").Facets == null, "a page has none");
        }

        [TestMethod, Description("A new design: the code of the draft only; the art answered with its time of change, or refused")]
        public void Design()
        {
            Check.True(ArtLibrary.DesignBody(null) == null, "no draft");
            var d = new MOD_rLvJjS.Object.ForgeDraft { Name = "ignored", Desc = "ignored" };
            var o = JObject.Parse(ArtLibrary.DesignBody(d));
            Check.Eq(1, o.Count, "one field");
            Check.Eq(d.ToCode(), (string)o["code"], "the code");

            var ok = ArtLibraryAnswer.ReadDesign(200, "{\"ok\":true,\"art\":{\"id\":42,\"name\":\"A\",\"code\":\"DOC1:x\",\"points\":20,\"updatedAt\":1765670400000,\"createdAt\":1765584000000},\"liked\":false,\"mine\":true}");
            Check.Eq(ArtLibraryAnswer.OK, ok.Result, "kept");
            Check.Eq(1765670400000L, ok.Art.UpdatedAt, "its time of change");
            Check.True(ok.Mine && ok.Art.Detailed, "mine, with its code");
            Check.Eq(ArtLibraryAnswer.UNSUPPORTED, ArtLibraryAnswer.ReadDesign(200, "{\"ok\":true}").Result, "an older website: no art");
            Check.Eq(ArtLibraryAnswer.UNSUPPORTED, ArtLibraryAnswer.ReadDesign(200, "{\"ok\":true,\"art\":{\"id\":42,\"code\":\"DOC1:x\",\"updatedAt\":null}}").Result, "an older website: never changed");
            Check.Eq(ArtLibraryAnswer.UNSUPPORTED, ArtLibraryAnswer.ReadDesign(400, "{\"error\":\"invalid_input\"}").Result, "an older website: refused as a change without name");
            Check.Eq(ArtLibraryAnswer.INVALID_CODE, ArtLibraryAnswer.ReadDesign(422, "{\"error\":\"invalid_code\"}").Result, "not a DOC1");
            var bad = ArtLibraryAnswer.ReadDesign(422, "{\"error\":\"invalid_design\",\"errors\":[{\"code\":\"too_many\",\"field\":\"count\"},{\"code\":\"cost\"}]}");
            Check.Eq(ArtLibraryAnswer.INVALID_DESIGN, bad.Result, "against the rules");
            Check.Eq("too_many count, cost", string.Join(", ", bad.Errors), "the rules broken");
            var dup = ArtLibraryAnswer.ReadDesign(409, "{\"error\":\"duplicate\",\"id\":17}");
            Check.True(dup.Result == ArtLibraryAnswer.DUPLICATE && dup.Id == 17, "another art of the player has it");
            var taken = ArtLibraryAnswer.ReadDesign(409, "{\"error\":\"taken\",\"id\":9}");
            Check.True(taken.Result == ArtLibraryAnswer.TAKEN && taken.Id == 9, "an art of another player has it");
            var hidden = ArtLibraryAnswer.ReadDesign(409, "{\"error\":\"taken\"}");
            Check.True(hidden.Result == ArtLibraryAnswer.TAKEN && hidden.Id == 0, "a hidden art of another player has it: no id");
            Check.Eq(ArtLibraryAnswer.NOT_FOUND, ArtLibraryAnswer.ReadDesign(404, "{\"error\":\"not_found\"}").Result, "not the author's");
            Check.Eq(ArtLibraryAnswer.BUSY, ArtLibraryAnswer.ReadDesign(429, "{\"error\":\"rate_limited\"}").Result, "too many changes");
        }

        [TestMethod, Description("Every text of the window is in website_localText.json and its 8 locale files")]
        public void Texts_Exist()
        {
            var conf = TestSetup.Repo("3844723387", "ModProject", "ModConf");
            var keys = JArray.Parse(File.ReadAllText(Path.Combine(conf, "website_localText.json"))).Select(x => (string)x["key"]).ToList();
            var all = Directory.GetFiles(conf, "*_localText.json").SelectMany(f => JArray.Parse(File.ReadAllText(f)).Select(x => (string)x["key"])).ToList();
            foreach (var r in new[] { ArtLibraryAnswer.NOT_FOUND, ArtLibraryAnswer.SIGNED_OUT, ArtLibraryAnswer.PERMISSION, ArtLibraryAnswer.BANNED,
                ArtLibraryAnswer.OWN_ART, ArtLibraryAnswer.INVALID, ArtLibraryAnswer.OUTDATED, ArtLibraryAnswer.BUSY, ArtLibraryAnswer.MAINTENANCE,
                ArtLibraryAnswer.UNREACHABLE, ArtLibraryAnswer.ERROR, ArtLibraryAnswer.INVALID_CODE, ArtLibraryAnswer.INVALID_DESIGN,
                ArtLibraryAnswer.DUPLICATE, ArtLibraryAnswer.TAKEN, ArtLibraryAnswer.UNSUPPORTED })
                Check.True(keys.Contains(ArtLibrary.TextKey(r)), "text of " + r, ArtLibrary.TextKey(r));
            foreach (var e in ArtLibrary.ELEMENTS) Check.True(keys.Contains("doc_lib_el_" + e), "element " + e);
            foreach (var s in ArtLibrary.SORTS) Check.True(keys.Contains("doc_lib_sort_" + s), "order " + s);
            foreach (var p in ArtLibrary.PATTERNS) Check.True(all.Contains("doc_skillforge_pattern_" + p.ToLowerInvariant()), "pattern " + p);
            foreach (var s in ArtLibrary.STATUSES) Check.True(all.Contains("doc_skillforge_status_" + s.ToLowerInvariant()), "status " + s);
            foreach (var l in new[] { "de", "es", "fr", "ja", "la", "ru", "th", "vi" })
            {
                var loc = JArray.Parse(File.ReadAllText(Path.Combine(conf, l, "website_localText.json"))).Select(x => (string)x["key"]).ToList();
                Check.True(keys.All(loc.Contains) && loc.Count == keys.Count, "every text in " + l);
            }
        }

        [TestMethod, Description("Every doc_lib_* / doc_web_* key the C# uses has its text")]
        public void Texts_UsedInCode()
        {
            var conf = TestSetup.Repo("3844723387", "ModProject", "ModConf");
            var keys = JArray.Parse(File.ReadAllText(Path.Combine(conf, "website_localText.json"))).Select(x => (string)x["key"]).ToList();
            var code = TestSetup.Repo("3844723387", "ModProject", "ModCode", "ModMain");
            var used = Directory.GetFiles(code, "*.cs", SearchOption.AllDirectories)
                .SelectMany(f => System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), "\"(doc_(?:lib|web)_[a-z_]+)\"").Cast<System.Text.RegularExpressions.Match>())
                .Select(m => m.Groups[1].Value)
                .Where(k => !k.EndsWith("_"))
                .Distinct();
            foreach (var k in used) Check.True(keys.Contains(k), "text of " + k, k);
        }
    }
}
