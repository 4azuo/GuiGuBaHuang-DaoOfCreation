using ModLib.AutoTest;
using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Mod;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using static MOD_rLvJjS.AutoTest.SkillForgeTestHelper;

namespace MOD_rLvJjS.AutoTest.Scenarios.Skill
{
    /// <summary>
    /// TG-10 (SkillForgeEvent, ArtUpload, ArtDownload): the art library of the Fouru website from the drafts of Dao Insight,
    /// against a website of the test (a local server, a test session of the account: FouruWebsite.Account.SetTestSession).
    /// Upload: the button under "Copy code", the draft sent (POST /api/integrate/tol/v1/arts, the token, X-Fouru-Mod of Dao
    /// of Creation, its DOC1 code), the answers told (uploaded with its page, already uploaded, no permission). Download: the
    /// art named by the address of its page (GET /api/integrate/tol/v1/arts/{id}/code), made a draft, an art not found. The
    /// player's sync off, no buttons and no link while the website has no address. The player's drafts and settings are
    /// restored.
    /// </summary>
    public class TG10_ArtLibrary : IScenarioDefinition
    {
        public string Id => "TG-10";

        /// <summary>A website of the test: answers every request with the next answer of its list (status, JSON); also TG-11.
        /// A request whose path contains a key of <c>routes</c> gets that answer instead (every time), kept apart in Routed.</summary>
        internal class FakeSite : IDisposable
        {
            private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
            private readonly Queue<(int status, string body)> _answers;
            private readonly Dictionary<string, (int status, string body)> _routes;
            public readonly List<(string method, string path, string auth, string body, string mod)> Requests = new List<(string, string, string, string, string)>();
            public readonly List<string> Routed = new List<string>();
            public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

            public FakeSite(IEnumerable<(int, string)> answers, Dictionary<string, (int, string)> routes = null)
            {
                _answers = new Queue<(int, string)>(answers);
                _routes = routes ?? new Dictionary<string, (int, string)>();
                _listener.Start();
                new Thread(Loop) { IsBackground = true }.Start();
            }

            public int Count { get { lock (Requests) return Requests.Count; } }

            private void Loop()
            {
                try
                {
                    while (true)
                    {
                        using (var client = _listener.AcceptTcpClient())
                        using (var s = client.GetStream())
                        {
                            var head = new StringBuilder();
                            while (!head.ToString().EndsWith("\r\n\r\n")) { var b = s.ReadByte(); if (b < 0) break; head.Append((char)b); }
                            var lines = head.ToString().Split(new[] { "\r\n" }, StringSplitOptions.None);
                            var first = lines[0].Split(' ');
                            string Header(string name) => lines.Select(l => l.Split(new[] { ':' }, 2)).Where(p => p.Length == 2 && p[0].Trim().Equals(name, StringComparison.OrdinalIgnoreCase)).Select(p => p[1].Trim()).FirstOrDefault();
                            var len = int.TryParse(Header("Content-Length"), out var n) ? n : 0;
                            var body = new byte[len];
                            for (var read = 0; read < len;) { var r = s.Read(body, read, len - read); if (r <= 0) break; read += r; }
                            (int status, string json) a;
                            var path = first.Skip(1).FirstOrDefault() ?? string.Empty;
                            lock (Requests)
                            {
                                var route = _routes.Keys.FirstOrDefault(k => path.Contains(k));
                                if (route != null)
                                {
                                    Routed.Add(path);
                                    a = _routes[route];
                                }
                                else
                                {
                                    Requests.Add((first[0], path, Header("Authorization"), Encoding.UTF8.GetString(body), Header("X-Fouru-Mod")));
                                    a = _answers.Count > 0 ? _answers.Dequeue() : (500, "{}");
                                }
                            }
                            var bytes = Encoding.UTF8.GetBytes(a.json);
                            var resp = Encoding.ASCII.GetBytes($"HTTP/1.1 {a.status} X\r\nContent-Type: application/json\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n");
                            s.Write(resp, 0, resp.Length);
                            s.Write(bytes, 0, bytes.Length);
                        }
                    }
                }
                catch (Exception) { /* stopped */ }
            }

            public void Dispose() { try { _listener.Stop(); } catch (Exception) { } }
        }

        private const string NAME = "Upload Test Art";
        private const string LIBRARY_NAME = "Library Test Art";

        public Scenario Create()
        {
            return new Scenario { Id = "TG-10", Feature = "SkillForgeEvent", Title = "Art library: Upload and Download of drafts on the Fouru website" }
                .Step("a draft, a website of the test", c =>
                {
                    CloseAll(UIType.TextInfo, UIType.TextInfoLong);
                    var ev = SkillForgeEvent.Instance;
                    c.Assert(ev != null, "SkillForgeEvent loaded in the save");
                    c.Bag["drafts"] = ev.Drafts.ToList();
                    var effect = TestEffect();
                    c.Assert(effect != null, "a forgeable effect");
                    ev.Drafts = new List<ForgeDraft>
                    {
                        new ForgeDraft
                        {
                            MartialType = ForgeFormula.SKILL_RIGHT,
                            Stage = new ForgeStage { EffectPath = effect.Path, Pattern = ForgePatternEnum.Projectile, Count = 3 },
                            Name = NAME,
                            Desc = "Sent by the autotest",
                        },
                    };
                    var account = FouruWebsite.Account;
                    // one "fouru" account for the mods (Myriad Races may have declared it first): the address of the website
                    c.AssertEqual(FouruWebsite.API_BASE, account.ApiBase, "the account has the address of the website");
                    c.Bag["syncOn"] = account.SyncOn;
                    var libraryArt = ev.Drafts[0].Clone();
                    libraryArt.Name = LIBRARY_NAME;
                    var site = new FakeSite(new[]
                    {
                        (201, "{\"id\":42,\"info\":{\"kind\":\"skill\"}}"),
                        (409, "{\"error\":\"duplicate\",\"id\":42}"),
                        (403, "{\"error\":\"forbidden\",\"reason\":\"client_scope\",\"needs\":\"arts:upload\",\"client\":\"tol/dao-of-creation\"}"),
                        (200, new JObject { ["code"] = libraryArt.ToCode(), ["name"] = LIBRARY_NAME, ["author"] = "tester" }.ToString()),
                        (404, "{\"error\":\"not_found\"}"),
                    });
                    c.Bag["site"] = site;
                    account.SetSyncOn(true);
                    account.SetTestSession($"http://127.0.0.1:{site.Port}/api/integrate", "test-token");
                    c.Assert(account.CanSync, "the account of the test can call the website");
                    SkillForgeEvent.OpenWindow();
                }, 1500)
                .Step("the Upload button", c =>
                {
                    SkillForgeEvent.ShowTab(SkillForgeEvent.TAB_EFFECT);
                    SkillForgeEvent.ShowDrafts(true);
                    c.Assert(SkillForgeEvent.DraftsMode && SkillForgeEvent.SelectedDraft == 0, "page 1 lists the draft");
                    var btn = SkillForgeEvent.Window?.Items.OfType<ModLib.Object.UIItemButton>()
                        .FirstOrDefault(x => x.ButtonLabel?.text == GameTool.LS("doc_web_upload"));
                    c.Assert(btn != null && btn.Item != null && btn.Item.gameObject.activeSelf, "an Upload button on the drafts page");
                    c.Snap("upload-button");
                    c.Bag["before"] = SkillForgeEvent.LastUpload;
                    c.Assert(SkillForgeEvent.ClickUpload(), "the upload starts");
                    c.Assert(!SkillForgeEvent.Upload(SkillForgeEvent.Instance.Drafts[0]), "not twice at once");
                }, 500)
                .Wait("uploaded", c => !SkillForgeEvent.Uploading && !ReferenceEquals(SkillForgeEvent.LastUpload, c.Bag["before"]), 20000)
                .Step("the art in the library", c =>
                {
                    var site = (FakeSite)c.Bag["site"];
                    List<(string method, string path, string auth, string body, string mod)> reqs;
                    lock (site.Requests) reqs = site.Requests.ToList();
                    c.AssertEqual(1, reqs.Count, "one call");
                    var r = reqs[0];
                    c.AssertEqual("POST", r.method, "POST");
                    c.AssertEqual("/api/integrate/tol/v1/arts", r.path, "to /api/integrate/tol/v1/arts");
                    c.AssertEqual("Bearer test-token", r.auth, "the token in the header");
                    c.AssertEqual(ArtUpload.WEBSITE_CLIENT, r.mod, "as Dao of Creation (X-Fouru-Mod)");
                    var o = JObject.Parse(r.body);
                    var sent = ForgeDraft.FromCode((string)o["code"]);
                    c.Assert(sent != null && sent.Name == NAME && sent.Stage?.Count == 3, "the DOC1 code of the draft");
                    c.AssertEqual(NAME, (string)o["name"], "its name");
                    c.AssertEqual(ArtUploadAnswer.OK, SkillForgeEvent.LastUpload?.Result, "uploaded");
                    var page = $"http://127.0.0.1:{site.Port}/tol/arts/view?id=42";
                    c.Assert((SkillForgeEvent.LastLibraryText ?? "").Contains(page) && SkillForgeEvent.LastLibraryText.Contains(NAME), $"the player told its page: {SkillForgeEvent.LastLibraryText}");
                    c.Snap("uploaded");
                    g.ui.CloseUI(UIType.CheckPopup);
                    c.Bag["before"] = SkillForgeEvent.LastUpload;
                    c.Assert(SkillForgeEvent.ClickUpload(), "uploaded again");
                }, 800)
                .Wait("answered again", c => !SkillForgeEvent.Uploading && !ReferenceEquals(SkillForgeEvent.LastUpload, c.Bag["before"]), 20000)
                .Step("already uploaded", c =>
                {
                    var site = (FakeSite)c.Bag["site"];
                    c.AssertEqual(ArtUploadAnswer.DUPLICATE, SkillForgeEvent.LastUpload?.Result, "409 duplicate");
                    c.Assert((SkillForgeEvent.LastLibraryText ?? "").Contains("/tol/arts/view?id=42"), $"its page told: {SkillForgeEvent.LastLibraryText}");
                    g.ui.CloseUI(UIType.CheckPopup);
                    c.Bag["before"] = SkillForgeEvent.LastUpload;
                    c.Assert(SkillForgeEvent.ClickUpload(), "a third time");
                }, 500)
                .Wait("refused", c => !SkillForgeEvent.Uploading && !ReferenceEquals(SkillForgeEvent.LastUpload, c.Bag["before"]), 20000)
                .Step("no permission", c =>
                {
                    c.AssertEqual(ArtUploadAnswer.PERMISSION, SkillForgeEvent.LastUpload?.Result, "403 client_scope");
                    c.AssertEqual(GameTool.LS("doc_web_err_permission"), SkillForgeEvent.LastLibraryText, "the reason told");
                    c.Snap("refused");
                    g.ui.CloseUI(UIType.CheckPopup);
                }, 500)
                .Step("download", c =>
                {
                    var site = (FakeSite)c.Bag["site"];
                    var calls = site.Count;
                    var btn = SkillForgeEvent.Window?.Items.OfType<ModLib.Object.UIItemButton>()
                        .FirstOrDefault(x => x.ButtonLabel?.text == GameTool.LS("doc_web_library"));
                    c.Assert(btn != null && btn.Item != null && btn.Item.gameObject.activeSelf, "an Art library button on the drafts page");
                    c.Assert(!SkillForgeEvent.ClickDownload("DOC1:not an art"), "not the address of an art: nothing asked");
                    c.AssertEqual(GameTool.LS("doc_web_download_hint"), SkillForgeEvent.LastLibraryText, "the player told what to copy");
                    c.AssertEqual(calls, site.Count, "no call");
                    g.ui.CloseUI(UIType.CheckPopup);
                    c.Bag["before"] = SkillForgeEvent.LastDownload;
                    c.Assert(SkillForgeEvent.ClickDownload($"http://127.0.0.1:{site.Port}/tol/arts/view?id=77"), "the download starts (the page of the art)");
                    c.Assert(!SkillForgeEvent.Download(77), "not twice at once");
                }, 500)
                .Wait("downloaded", c => !SkillForgeEvent.Downloading && !ReferenceEquals(SkillForgeEvent.LastDownload, c.Bag["before"]), 20000)
                .Step("the art made a draft", c =>
                {
                    var site = (FakeSite)c.Bag["site"];
                    List<(string method, string path, string auth, string body, string mod)> reqs;
                    lock (site.Requests) reqs = site.Requests.ToList();
                    var r = reqs.Last();
                    c.AssertEqual("GET", r.method, "GET");
                    c.AssertEqual("/api/integrate/tol/v1/arts/77/code", r.path, "to /api/integrate/tol/v1/arts/77/code");
                    c.AssertEqual("Bearer test-token", r.auth, "the token in the header");
                    c.AssertEqual(ArtUpload.WEBSITE_CLIENT, r.mod, "as Dao of Creation (X-Fouru-Mod)");
                    c.AssertEqual(ArtDownloadAnswer.OK, SkillForgeEvent.LastDownload?.Result, "the code received");
                    var d = SkillForgeEvent.LastDownloadedDraft;
                    c.Assert(d != null && d.Name == LIBRARY_NAME && SkillForgeEvent.Instance.Drafts.Contains(d), "a draft of the art in the drafts");
                    c.AssertEqual(2, SkillForgeEvent.Instance.Drafts.Count, "two drafts");
                    c.Assert(d != null && d.Stage?.Count == 3, "its numbers");
                    c.Assert(d != null && SkillForgeEvent.DraftsMode && SkillForgeEvent.SelectedDraft == SkillForgeEvent.Instance.Drafts.IndexOf(d), "listed and selected");
                    c.Assert((SkillForgeEvent.LastLibraryText ?? "").Contains(LIBRARY_NAME) && SkillForgeEvent.LastLibraryText.Contains("tester"), $"the player told: {SkillForgeEvent.LastLibraryText}");
                    c.Snap("downloaded");
                    g.ui.CloseUI(UIType.CheckPopup);
                    c.Bag["before"] = SkillForgeEvent.LastDownload;
                    c.Assert(SkillForgeEvent.ClickDownload("78"), "an art that is not there (its number)");
                }, 800)
                .Wait("answered", c => !SkillForgeEvent.Downloading && !ReferenceEquals(SkillForgeEvent.LastDownload, c.Bag["before"]), 20000)
                .Step("not found", c =>
                {
                    c.AssertEqual(ArtDownloadAnswer.NOT_FOUND, SkillForgeEvent.LastDownload?.Result, "404");
                    c.AssertEqual(GameTool.LS("doc_web_err_not_found"), SkillForgeEvent.LastLibraryText, "the reason told");
                    c.AssertEqual(2, SkillForgeEvent.Instance.Drafts.Count, "no draft more");
                    c.Snap("not-found");
                    g.ui.CloseUI(UIType.CheckPopup);
                }, 500)
                .Step("sync off", c =>
                {
                    var site = (FakeSite)c.Bag["site"];
                    var account = FouruWebsite.Account;
                    var calls = site.Count;
                    account.SetSyncOn(false);
                    c.Assert(!SkillForgeEvent.ClickUpload(), "not sent");
                    c.Assert(!SkillForgeEvent.ClickDownload("5"), "not asked");
                    c.AssertEqual(string.Format(GameTool.LS("doc_web_err_sync_off"), account.DisplayName()), SkillForgeEvent.LastLibraryText, "the player told the sync is off");
                    c.AssertEqual(calls, site.Count, "no call");
                    account.SetSyncOn(true);
                    g.ui.CloseUI(UIType.CheckPopup);
                }, 500)
                .Step("the website without an address", c =>
                {
                    var account = FouruWebsite.Account;
                    account.ClearTestSession();
                    // the declared address taken away for this step (put back below and in "restore")
                    c.Bag["apiBase"] = account.ApiBase;
                    account.ApiBase = string.Empty;
                    if (account.IsOpen)
                    {
                        // a development server in FOURU_API_BASE: a click would link the real account in the browser
                        account.ApiBase = (string)c.Bag["apiBase"];
                        c.Info($"FOURU_API_BASE is set ({account.BaseUrl()}): the check without an address is skipped");
                        return;
                    }
                    SkillForgeEvent.ShowDrafts(true);
                    var btn = SkillForgeEvent.Window?.Items.OfType<ModLib.Object.UIItemButton>()
                        .FirstOrDefault(x => x.ButtonLabel?.text == GameTool.LS("doc_web_upload"));
                    c.Assert(btn == null || btn.Item == null || !btn.Item.gameObject.activeSelf, "no Upload button while the website has no address");
                    var down = SkillForgeEvent.Window?.Items.OfType<ModLib.Object.UIItemButton>()
                        .FirstOrDefault(x => x.ButtonLabel?.text == GameTool.LS("doc_web_library"));
                    c.Assert(down == null || down.Item == null || !down.Item.gameObject.activeSelf, "no Art library button either");
                    c.Assert(!SkillForgeEvent.ClickLibrary(), "no library window");
                    g.ui.CloseUI(UIType.CheckPopup);
                    c.Assert(!SkillForgeEvent.ClickDownload("5"), "nothing asked");
                    g.ui.CloseUI(UIType.CheckPopup);
                    c.Assert(!SkillForgeEvent.ClickUpload(), "nothing sent");
                    c.AssertEqual(WebAccount.LinkState.Idle, account.State, "no link started");
                    c.AssertEqual(string.Format(GameTool.LS(WebAccount.TXT_ERR_NOT_OPEN), account.DisplayName()), SkillForgeEvent.LastLibraryText, "the player told");
                    account.ApiBase = (string)c.Bag["apiBase"];
                    g.ui.CloseUI(UIType.CheckPopup);
                }, 500)
                .Step("restore", c =>
                {
                    if (c.Bag.TryGetValue("site", out var site)) ((FakeSite)site).Dispose();
                    var account = FouruWebsite.Account;
                    account.ClearTestSession();
                    if (c.Bag.TryGetValue("apiBase", out var apiBase)) account.ApiBase = (string)apiBase;
                    if (c.Bag.TryGetValue("syncOn", out var on)) account.SetSyncOn((bool)on);
                    if (c.Bag.TryGetValue("drafts", out var drafts)) SkillForgeEvent.Instance.Drafts = (List<ForgeDraft>)drafts;
                    SkillForgeEvent.CloseWindow();
                    g.ui.CloseUI(UIType.CheckPopup);
                    g.ui.CloseUI(UIType.TextInfo);
                });
        }
    }
}
