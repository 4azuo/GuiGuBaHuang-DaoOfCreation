using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace MOD_rLvJjS.Mod
{
    /// <summary>
    /// The art library of the Fouru website from the drafts of Dao Insight (page 1): "Upload" sends the selected draft
    /// (ArtUpload, POST /tol/v1/arts), "Download" (the Art Library window's "Learn as draft" and "Open copied link",
    /// SkillForgeEvent.Browse.cs) makes a draft of an art of the library (ArtDownload, GET /tol/v1/arts/{id}/code, then
    /// ImportDraft), both as "tol/dao-of-creation". The account is needed
    /// only now: not linked, it is linked straight in the browser (WebAccount.RequireLink, next page /tol/arts; no window
    /// of the game describing the website, no "linked" notice), then the action goes on. The calls run on a thread; their
    /// answers are told on the main thread (OnMonoUpdate) in a message, as are a failed link and the player's sync off.
    /// </summary>
    public partial class SkillForgeEvent
    {
        private static volatile bool _uploading, _downloading;
        private static volatile ArtUploadAnswer _uploadArrived;
        private static volatile ArtDownloadAnswer _downloadArrived;

        /// <summary>An upload / a download waits for its answer.</summary>
        public static bool Uploading => _uploading;
        public static bool Downloading => _downloading;

        /// <summary>The buttons are shown: the website has an address (none until it has its domain).</summary>
        public static bool LibraryOffered => FouruWebsite.Account.IsOpen;

        /// <summary>The last answers, the draft name of the upload and the last text told (tests).</summary>
        public static ArtUploadAnswer LastUpload { get; private set; }
        public static ArtDownloadAnswer LastDownload { get; private set; }
        public static string LastLibraryText { get; private set; }
        /// <summary>The draft made by the last download (null: none).</summary>
        public static ForgeDraft LastDownloadedDraft { get; private set; }
        private static string _uploadName;

        // ------------------------------------------------------------------ upload

        /// <summary>"Upload" of page 1: the selected draft (<paramref name="draft"/>: that one instead, tests). True: sent now.</summary>
        public static bool ClickUpload(ForgeDraft draft = null)
        {
            var d = draft ?? (SelectedDraft >= 0 && SelectedDraft < (Instance?.Drafts.Count ?? 0) ? Instance.Drafts[SelectedDraft] : null);
            if (d == null) return false;
            var copy = d.Clone();
            return WithAccount(() => Upload(copy), "doc_web_err_link_stopped");
        }

        /// <summary>Sends a draft (a thread: the game is not held). False: not sent (one at a time, the player's sync off).</summary>
        public static bool Upload(ForgeDraft d)
        {
            if (d == null || _uploading || !CallsOn()) return false;
            var account = FouruWebsite.Account;
            var json = ArtUpload.Body(d);
            _uploadName = d.Name ?? string.Empty;
            _uploading = true;
            DebugHelper.WriteLine($"DaoOfCreation-Website: upload of \"{_uploadName}\" to {account.BaseUrl()}/{ArtUpload.PATH}");
            Task.Run(() =>
            {
                ArtUploadAnswer a;
                try
                {
                    var reply = account.PostJson(ArtUpload.PATH, json, ArtUpload.WEBSITE_CLIENT);
                    a = ArtUploadAnswer.Read(reply.Status, reply.Body);
                }
                catch (Exception ex)
                {
                    DebugHelper.WriteLine(ex);
                    a = ArtUploadAnswer.Read(0, null);
                }
                _uploadArrived = a;
            });
            return true;
        }

        /// <summary>An upload answer told to the player (public: the tests give one).</summary>
        public static void ApplyUpload(ArtUploadAnswer a)
        {
            _uploading = false;
            LastUpload = a;
            DebugHelper.WriteLine($"DaoOfCreation-Website: upload answer {a.Result} (HTTP {a.Status}{(a.Error == null ? "" : ", " + a.Error)}, id {a.Id})");
            var page = ArtUpload.ArtPage(FouruWebsite.Account.BaseUrl(), a.Id) ?? string.Empty;
            // {0} name of the draft, {1} its page, {2} upload slots, {3} rules broken
            TellLibrary(LocalTextHelper.LSF(ArtUpload.TextKey(a.Result), _uploadName ?? string.Empty, page, a.Max, string.Join(", ", a.Errors)));
        }

        // ------------------------------------------------------------------ download

        /// <summary>
        /// "Download" of page 1: the art whose page address or number is in the clipboard (<paramref name="text"/>: that
        /// text instead, tests) made a draft. True: asked now.
        /// </summary>
        public static bool ClickDownload(string text = null)
        {
            if (Instance == null) return false;
            if (text == null) try { text = GUIUtility.systemCopyBuffer; } catch (Exception ex) { DebugHelper.WriteLine(ex); }
            var id = ArtDownload.ParseArtId(text);
            if (id <= 0)
            {
                TellLibrary(GameTool.LS("doc_web_download_hint"));
                return false;
            }
            return WithAccount(() => Download(id), "doc_web_err_link_stopped_download");
        }

        /// <summary>Asks the website for the code of an art (a thread). False: not asked (one at a time, the player's sync off).</summary>
        public static bool Download(long id)
        {
            if (id <= 0 || _downloading || !CallsOn()) return false;
            var account = FouruWebsite.Account;
            var path = ArtDownload.CodePath(id);
            _downloading = true;
            DebugHelper.WriteLine($"DaoOfCreation-Website: download of art {id} from {account.BaseUrl()}/{path}");
            Task.Run(() =>
            {
                ArtDownloadAnswer a;
                try
                {
                    var reply = account.GetJson(path, ArtUpload.WEBSITE_CLIENT);
                    a = ArtDownloadAnswer.Read(reply.Status, reply.Body);
                }
                catch (Exception ex)
                {
                    DebugHelper.WriteLine(ex);
                    a = ArtDownloadAnswer.Read(0, null);
                }
                _downloadArrived = a;
            });
            return true;
        }

        /// <summary>A download answer: the code made a draft (ImportDraft: unknown kind / effect refused, renamed when the
        /// name exists), the player told (public: the tests give one).</summary>
        public static void ApplyDownload(ArtDownloadAnswer a)
        {
            _downloading = false;
            LastDownload = a;
            LastDownloadedDraft = null;
            DebugHelper.WriteLine($"DaoOfCreation-Website: download answer {a.Result} (HTTP {a.Status}{(a.Error == null ? "" : ", " + a.Error)})");
            if (a.Result != ArtDownloadAnswer.OK)
            {
                TellLibrary(GameTool.LS(ArtDownload.TextKey(a.Result)));
                return;
            }
            string error = null;
            var d = Instance?.ImportDraft(a.Code, out error);
            if (d == null)
            {
                TellLibrary(error ?? GameTool.LS("doc_skillforge_draft_bad_code"));
                return;
            }
            LastDownloadedDraft = d;
            TellLibrary(LocalTextHelper.LSF(ArtDownload.TextKey(a.Result), d.Name, a.Author ?? "?"));
            if (Window != null && Tab == TAB_EFFECT)
            {
                ShowDrafts(true);
                var i = Instance.Drafts.IndexOf(d);
                if (i >= 0) Select(i);
            }
        }

        // ------------------------------------------------------------------ shared

        //the account for an action of the player: linked, the action now; not linked, linked in the browser first
        private static bool WithAccount(Func<bool> action, string stoppedKey)
        {
            var account = FouruWebsite.Account;
            if (!account.IsOpen)
            {
                TellLibrary(string.Format(GameTool.LS(WebAccount.TXT_ERR_NOT_OPEN), account.DisplayName()));
                return false;
            }
            if (account.IsLinked) return action();
            account.RequireLink(new WebAccount.LinkRequest
            {
                Next = ArtUpload.ARTS_PAGE,
                TipWhenLinked = false,
                OnLinked = user => action(),
                OnFailed = reason => TellLibrary(reason == WebAccount.REASON_STOPPED
                    ? GameTool.LS(stoppedKey)
                    : string.Format(GameTool.LS(reason), account.DisplayName())),
            });
            return false;
        }

        //the player's sync on (ModLib's account page); off: told
        private static bool CallsOn()
        {
            var account = FouruWebsite.Account;
            if (account.SyncOn) return true;
            TellLibrary(string.Format(GameTool.LS("doc_web_err_sync_off"), account.DisplayName()));
            return false;
        }

        //every frame (OnMonoUpdate): the answers of the calls, on the main thread
        private static void CheckLibraryAnswers()
        {
            var u = _uploadArrived;
            if (u != null)
            {
                _uploadArrived = null;
                ApplyUpload(u);
            }
            var d = _downloadArrived;
            if (d != null)
            {
                _downloadArrived = null;
                ApplyDownload(d);
            }
            CheckBrowseAnswers();
        }

        private static void TellLibrary(string text)
        {
            // a text ending with the page of an art, no page known: no empty line left
            text = text?.TrimEnd();
            LastLibraryText = text;
            DebugHelper.WriteLine($"DaoOfCreation-Website: {text}");
            try { g.ui.MsgBox(GameTool.LS("doc_web_title"), text); }
            catch (Exception ex) { DebugHelper.WriteLine(ex); }
        }
    }
}
