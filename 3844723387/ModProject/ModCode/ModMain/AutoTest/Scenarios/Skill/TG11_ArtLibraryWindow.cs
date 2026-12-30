using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;
using FakeSite = MOD_rLvJjS.AutoTest.Scenarios.Skill.TG10_ArtLibrary.FakeSite;

namespace MOD_rLvJjS.AutoTest.Scenarios.Skill
{
    /// <summary>
    /// TG-11 (SkillForgeEvent.Browse, ArtLibrary): the Art Library window against a website of the test (TG-10's local
    /// server, a test session of the account "test"). All arts: the page asked (GET /tol/v1/arts), the first art opened
    /// (GET /tol/v1/arts/{id}: its design described, its effect played), the numbers of the filters (GET .../facets: after
    /// the names of the values, the total under the list), liked (POST .../like), learnt as a draft (GET .../code). Liked
    /// arts (liked=1). My arts (author=test): the author's fields, renamed and described (PATCH), a new design (PATCH with
    /// the code: the art answered in its place), hidden (PATCH), deleted (DELETE, the page asked again, empty). A filter
    /// and a search in the path; a failed answer told in the window. "Back":
    /// Dao Insight on its drafts, the learnt draft selected. The player's drafts and settings are restored.
    /// </summary>
    public class TG11_ArtLibraryWindow : IScenarioDefinition
    {
        public string Id => "TG-11";

        private const string THEIRS = "Library Window Art";
        private const string MINE = "My Library Art";

        private static List<(string method, string path, string auth, string body, string mod)> Requests(AutoTestContext c)
        {
            var site = (FakeSite)c.Bag["site"];
            lock (site.Requests) return site.Requests.ToList();
        }

        private static JObject Summary(long id, string name, string author, string effectPath, int likes) => new JObject
        {
            ["id"] = id, ["name"] = name, ["author"] = author, ["kind"] = "spell", ["effectName"] = "test", ["effectPath"] = effectPath,
            ["element"] = null, ["pattern"] = "Projectile", ["status"] = null, ["realm"] = 2, ["points"] = 12.5, ["likes"] = likes,
            ["copies"] = 3, ["hidden"] = false, ["createdAt"] = 1765584000000L,
        };

        public Scenario Create()
        {
            return new Scenario { Id = "TG-11", Feature = "SkillForgeEvent", Title = "Art library window: browse, search, learn, like, change and delete one's own arts" }
                .Step("a website of the test, the window", c =>
                {
                    CloseAll(UIType.TextInfo, UIType.TextInfoLong);
                    var ev = SkillForgeEvent.Instance;
                    c.Assert(ev != null, "SkillForgeEvent loaded in the save");
                    c.Bag["drafts"] = ev.Drafts.ToList();
                    ev.Drafts = new List<ForgeDraft>();
                    var effect = TestEffect();
                    c.Assert(effect != null, "a forgeable effect");
                    var design = new ForgeDraft
                    {
                        MartialType = ForgeFormula.SKILL_RIGHT,
                        Stage = new ForgeStage { EffectPath = effect.Path, Pattern = ForgePatternEnum.Projectile, Count = 2 },
                        Name = THEIRS,
                    };
                    var mine = design.Clone();
                    mine.Name = MINE;
                    var theirs = Summary(77, THEIRS, "tester", effect.Path, 5);
                    var theirsFull = (JObject)theirs.DeepClone();
                    theirsFull["description"] = "Shared by the autotest";
                    theirsFull["code"] = design.ToCode();
                    theirsFull["stillValid"] = true;
                    var my = Summary(42, MINE, "test", effect.Path, 0);
                    var myFull = (JObject)my.DeepClone();
                    myFull["code"] = mine.ToCode();
                    // the new design: the renamed art with the code of another draft, its points counted again
                    var redesign = design.Clone();
                    redesign.Name = "Redesigned draft";
                    redesign.Stage.Count = 3;
                    c.Bag["redesign"] = redesign;
                    var myNew = (JObject)myFull.DeepClone();
                    myNew["name"] = "Renamed Art";
                    myNew["description"] = "A new description";
                    myNew["code"] = redesign.ToCode();
                    myNew["points"] = 20;
                    myNew["updatedAt"] = 1765670400000L;
                    myNew["stillValid"] = true;
                    var theirsLiked = (JObject)theirsFull.DeepClone();
                    theirsLiked["likes"] = 6;
                    string J(JObject o) => o.ToString(Newtonsoft.Json.Formatting.None);
                    var site = new FakeSite(new[]
                    {
                        (200, J(new JObject { ["arts"] = new JArray(theirs), ["more"] = true })),
                        (200, J(new JObject { ["art"] = theirsFull, ["liked"] = false, ["mine"] = false, ["staff"] = false })),
                        (200, "{\"ok\":true,\"liked\":true,\"likes\":6}"),
                        (200, J(new JObject { ["code"] = design.ToCode(), ["name"] = THEIRS, ["author"] = "tester" })),
                        (200, J(new JObject { ["arts"] = new JArray(theirs), ["more"] = false })),
                        (200, J(new JObject { ["art"] = theirsLiked, ["liked"] = true, ["mine"] = false, ["staff"] = false })),
                        (200, J(new JObject { ["arts"] = new JArray(my), ["more"] = false })),
                        (200, J(new JObject { ["art"] = myFull, ["liked"] = false, ["mine"] = true, ["staff"] = false })),
                        (200, "{\"ok\":true}"),
                        (200, J(new JObject { ["ok"] = true, ["art"] = myNew, ["liked"] = false, ["mine"] = true, ["staff"] = false })),
                        (200, "{\"ok\":true}"),
                        (200, "{\"ok\":true}"),
                        (200, "{\"arts\":[],\"more\":false}"),
                        (200, "{\"arts\":[],\"more\":false}"),
                        (503, "{\"error\":\"maintenance\"}"),
                    }, new Dictionary<string, (int, string)>
                    {
                        // the numbers of the filters (the website's own lists [{v,n}] left aside)
                        ["/tol/v1/arts/facets"] = (200, "{\"total\":1,\"kind\":{\"spell\":1},\"element\":{},\"pattern\":{\"Projectile\":1},\"status\":{},\"realm\":{\"2\":1},\"kinds\":[{\"v\":\"spell\",\"n\":1}]}"),
                    });
                    c.Bag["site"] = site;
                    var account = FouruWebsite.Account;
                    c.Bag["syncOn"] = account.SyncOn;
                    account.SetSyncOn(true);
                    account.SetTestSession($"http://127.0.0.1:{site.Port}/api/integrate", "test-token", "test");
                    c.Assert(SkillForgeEvent.ClickLibrary(), "the window opens (the account linked)");
                }, 1500)
                .Wait("the first art opened", c => SkillForgeEvent.LibraryWindow != null && SkillForgeEvent.LibraryIdle && SkillForgeEvent.SelectedArt?.Detailed == true, 20000)
                .Step("all arts", c =>
                {
                    var reqs = Requests(c);
                    c.AssertEqual(2, reqs.Count, "two calls: the page, the art");
                    c.AssertEqual("GET", reqs[0].method, "GET");
                    c.AssertEqual("/api/integrate/tol/v1/arts?sort=new&page=1", reqs[0].path, "the first page, newest first");
                    c.AssertEqual("Bearer test-token", reqs[0].auth, "the token in the header");
                    c.AssertEqual(ArtUpload.WEBSITE_CLIENT, reqs[0].mod, "as Dao of Creation (X-Fouru-Mod)");
                    c.AssertEqual("/api/integrate/tol/v1/arts/77", reqs[1].path, "the art's page");
                    c.Assert(SkillForgeEvent.Window == null, "Dao Insight closed under the library");
                    c.AssertEqual(1, SkillForgeEvent.LibraryArts.Count, "one art listed");
                    c.Assert(SkillForgeEvent.LibraryMore, "a next page");
                    var art = SkillForgeEvent.SelectedArt;
                    c.Assert(art.Description == "Shared by the autotest" && !string.IsNullOrEmpty(art.Code), "its description and code");
                    c.Assert(!SkillForgeEvent.LibraryMine && !SkillForgeEvent.LibraryLiked, "another's art, not liked");
                    c.Assert(!SkillForgeEvent.LibraryEditShown, "no author's fields");
                    var site = (FakeSite)c.Bag["site"];
                    lock (site.Requests) c.Assert(site.Routed.FirstOrDefault() == "/api/integrate/tol/v1/arts/facets", $"the numbers of the filters asked: {string.Join(", ", site.Routed)}");
                    c.AssertEqual(1, SkillForgeEvent.LibraryFacets?.Total ?? -1, "the total of the search");
                    var spell = SkillForgeEvent.LibraryFilterText("kind", 2);
                    c.Assert(spell != null && spell.EndsWith("(1)"), $"the arts of a kind after its name: {spell}");
                    var attack = SkillForgeEvent.LibraryFilterText("kind", 1);
                    c.Assert(attack != null && attack.EndsWith("(0)"), $"a kind without art: {attack}");
                    c.Assert(SkillForgeEvent.LibraryInfoInside, "the text of the art inside its card");
                    c.Snap("all-arts");
                    c.Assert(SkillForgeEvent.ClickLikeArt(), "liked");
                }, 1500)
                .Wait("like answered", c => SkillForgeEvent.LibraryIdle && SkillForgeEvent.LibraryLiked, 20000)
                .Step("liked, learnt", c =>
                {
                    var r = Requests(c).Last();
                    c.AssertEqual("POST", r.method, "POST");
                    c.AssertEqual("/api/integrate/tol/v1/arts/77/like", r.path, "the like of the art");
                    c.AssertEqual(6, SkillForgeEvent.SelectedArt.Likes, "its likes now");
                    c.Bag["before"] = SkillForgeEvent.LastDownload;
                    c.Assert(SkillForgeEvent.ClickLearnArt(), "learn");
                }, 500)
                .Wait("learnt", c => !SkillForgeEvent.Downloading && !ReferenceEquals(SkillForgeEvent.LastDownload, c.Bag["before"]), 20000)
                .Step("a draft of the art", c =>
                {
                    var r = Requests(c).Last();
                    c.AssertEqual("/api/integrate/tol/v1/arts/77/code", r.path, "its code asked");
                    var d = SkillForgeEvent.LastDownloadedDraft;
                    c.Assert(d != null && d.Name == THEIRS && SkillForgeEvent.Instance.Drafts.Contains(d), "a draft of the art");
                    c.Snap("learnt");
                    g.ui.CloseUI(UIType.CheckPopup);
                    SkillForgeEvent.LibraryRail.Click(SkillForgeEvent.LIB_TAB_LIKED);
                    c.AssertEqual(SkillForgeEvent.LIB_TAB_LIKED, SkillForgeEvent.LibraryRail.Selected, "the rail: the liked arts chosen");
                }, 800)
                .Wait("liked arts", c => SkillForgeEvent.LibraryIdle && SkillForgeEvent.LibraryTab == SkillForgeEvent.LIB_TAB_LIKED && SkillForgeEvent.SelectedArt?.Detailed == true, 20000)
                .Step("liked arts", c =>
                {
                    var reqs = Requests(c);
                    c.AssertEqual("/api/integrate/tol/v1/arts?liked=1&sort=new&page=1", reqs[reqs.Count - 2].path, "the arts the player liked");
                    c.Assert(SkillForgeEvent.LibraryLiked && !SkillForgeEvent.LibraryMine, "liked, another's");
                    var site = (FakeSite)c.Bag["site"];
                    lock (site.Requests) c.AssertEqual("/api/integrate/tol/v1/arts/facets?liked=1", site.Routed.LastOrDefault(), "the numbers of the liked arts");
                    c.Assert(SkillForgeEvent.LibraryInfoInside, "the text of the art inside its card");
                    c.Snap("liked-arts");
                    SkillForgeEvent.ShowLibraryTab(true);
                }, 800)
                .Wait("my arts", c => SkillForgeEvent.LibraryIdle && SkillForgeEvent.LibraryMine, 20000)
                .Step("my arts", c =>
                {
                    var reqs = Requests(c);
                    c.AssertEqual("/api/integrate/tol/v1/arts?author=test&sort=new&page=1", reqs[reqs.Count - 2].path, "the arts of the account");
                    c.AssertEqual("/api/integrate/tol/v1/arts/42", reqs.Last().path, "my art's page");
                    c.Assert(SkillForgeEvent.LibraryEditShown && SkillForgeEvent.LibraryEditName == MINE, $"the author's fields, with its name: {SkillForgeEvent.LibraryEditName}");
                    c.Assert(!SkillForgeEvent.ClickLikeArt(), "one's own art is not liked");
                    c.Assert(SkillForgeEvent.LibraryInfoInside, "the text of the art inside its card");
                    c.Snap("my-arts");
                    c.Assert(SkillForgeEvent.ClickSaveArt("Renamed Art", "A new description"), "saved");
                }, 800)
                .Wait("saved", c => SkillForgeEvent.LibraryIdle && SkillForgeEvent.SelectedArt?.Name == "Renamed Art", 20000)
                .Step("renamed, a new design", c =>
                {
                    var r = Requests(c).Last();
                    c.AssertEqual("PATCH", r.method, "PATCH");
                    c.AssertEqual("/api/integrate/tol/v1/arts/42", r.path, "of my art");
                    var o = JObject.Parse(r.body);
                    c.Assert((string)o["name"] == "Renamed Art" && (string)o["description"] == "A new description" && o["hidden"] == null, $"its name and description: {r.body}");
                    c.Assert((SkillForgeEvent.LastLibraryText ?? "").Contains("Renamed Art"), $"the player told: {SkillForgeEvent.LastLibraryText}");
                    g.ui.CloseUI(UIType.CheckPopup);
                    c.Assert(SkillForgeEvent.ClickDesignArt((ForgeDraft)c.Bag["redesign"], false), "a new design sent");
                }, 500)
                .Wait("redesigned", c => SkillForgeEvent.LibraryIdle && SkillForgeEvent.SelectedArt?.UpdatedAt > 0, 20000)
                .Step("redesigned, hidden", c =>
                {
                    var r = Requests(c).Last();
                    c.AssertEqual("PATCH", r.method, "PATCH");
                    c.AssertEqual("/api/integrate/tol/v1/arts/42", r.path, "of my art");
                    var code = ((ForgeDraft)c.Bag["redesign"]).ToCode();
                    c.AssertEqual(new JObject { ["code"] = code }.ToString(Newtonsoft.Json.Formatting.None), r.body, "the code of the draft only");
                    var art = SkillForgeEvent.SelectedArt;
                    c.Assert(art.Id == 42 && art.Code == code && art.Points == 20, $"the art answered in its place: {art.Id} {art.Points}");
                    c.Assert(SkillForgeEvent.LibraryMine && SkillForgeEvent.LibraryEditName == "Renamed Art", "still mine, its name kept");
                    c.Snap("redesigned");
                    c.Assert(SkillForgeEvent.ClickHideArt(), "hidden");
                }, 500)
                .Wait("hidden", c => SkillForgeEvent.LibraryIdle && SkillForgeEvent.SelectedArt?.Hidden == true, 20000)
                .Step("deleted", c =>
                {
                    var r = Requests(c).Last();
                    c.AssertEqual("{\"hidden\":true}", r.body, "hidden only");
                    c.Snap("hidden");
                    c.Assert(SkillForgeEvent.ClickDeleteArt(false), "deleted");
                }, 500)
                .Wait("the page again", c => SkillForgeEvent.LibraryIdle && SkillForgeEvent.LibraryArts.Count == 0, 20000)
                .Step("my arts empty", c =>
                {
                    var reqs = Requests(c);
                    var del = reqs[reqs.Count - 2];
                    c.AssertEqual("DELETE", del.method, "DELETE");
                    c.AssertEqual("/api/integrate/tol/v1/arts/42", del.path, "of my art");
                    c.AssertEqual("/api/integrate/tol/v1/arts?author=test&sort=new&page=1", reqs.Last().path, "the page asked again");
                    c.Assert(SkillForgeEvent.SelectedArt == null, "nothing selected");
                    c.Snap("empty");
                    SkillForgeEvent.SetLibraryFilter("kind", 2);
                }, 800)
                .Wait("filtered", c => SkillForgeEvent.LibraryIdle && Requests(c).Count == 14, 20000)
                .Step("a filter, a search", c =>
                {
                    c.AssertEqual("/api/integrate/tol/v1/arts?kind=spell&author=test&sort=new&page=1", Requests(c).Last().path, "the kind in the path");
                    SkillForgeEvent.ShowLibraryTab(false);
                }, 300)
                .Wait("searched", c => SkillForgeEvent.LibraryIdle && Requests(c).Count == 15, 20000)
                .Step("a failed answer", c =>
                {
                    c.AssertEqual("/api/integrate/tol/v1/arts?kind=spell&sort=new&page=1", Requests(c).Last().path, "all arts of the kind");
                    c.AssertEqual(ArtLibraryAnswer.MAINTENANCE, SkillForgeEvent.LastLibraryAnswer?.Result, "503");
                    c.AssertEqual(0, SkillForgeEvent.LibraryArts.Count, "nothing listed");
                    c.Snap("maintenance");
                    SkillForgeEvent.CloseLibrary(true);
                }, 800)
                .Wait("Dao Insight again", c => SkillForgeEvent.Window != null && SkillForgeEvent.DraftsMode, 10000)
                .Step("back on the drafts", c =>
                {
                    c.Assert(SkillForgeEvent.LibraryWindow == null, "the library closed");
                    var d = SkillForgeEvent.LastDownloadedDraft;
                    c.AssertEqual(SkillForgeEvent.Instance.Drafts.IndexOf(d), SkillForgeEvent.SelectedDraft, "the learnt draft selected");
                    c.Snap("back");
                }, 500)
                .Step("restore", c =>
                {
                    if (c.Bag.TryGetValue("site", out var site)) ((FakeSite)site).Dispose();
                    var account = FouruWebsite.Account;
                    account.ClearTestSession();
                    if (c.Bag.TryGetValue("syncOn", out var on)) account.SetSyncOn((bool)on);
                    if (c.Bag.TryGetValue("drafts", out var drafts)) SkillForgeEvent.Instance.Drafts = (List<ForgeDraft>)drafts;
                    SkillForgeEvent.CloseLibrary(false);
                    SkillForgeEvent.CloseWindow();
                    g.ui.CloseUI(UIType.CheckPopup);
                    g.ui.CloseUI(UIType.TextInfo);
                });
        }
    }
}
