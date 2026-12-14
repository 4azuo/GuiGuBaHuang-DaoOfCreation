using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Text.RegularExpressions;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// An art of the library of the Fouru website downloaded as a draft of Dao Insight (FPage: GET /tol/v1/arts/{id}/code,
    /// permission arts:code of the client "tol/dao-of-creation"; free, it counts the copy for the art): the art named by
    /// the player (its id or the address of its page), the path of the call and the reading of its answer. Pure (no game
    /// type): the unit tests read it. The call itself (a thread, the link of the account) is SkillForgeEvent's "Download".
    /// </summary>
    public static class ArtDownload
    {
        /// <summary>The id of an art in what the player copied: "123", "#123", the address of its page
        /// (".../tol/arts/view?id=123", ".../tol/arts/123"); 0: none.</summary>
        public static long ParseArtId(string text)
        {
            var t = (text ?? string.Empty).Trim();
            if (t.Length == 0 || t.Length > 500) return 0;
            var m = Regex.Match(t, @"^#?\s*(\d{1,12})$");
            if (!m.Success) m = Regex.Match(t, @"[?&]id=(\d{1,12})(?:[&#]|$)");
            if (!m.Success) m = Regex.Match(t, @"/tol/arts/(\d{1,12})(?:[/?#]|$)");
            return m.Success && long.TryParse(m.Groups[1].Value, out var id) && id > 0 ? id : 0;
        }

        /// <summary>The path of the code of an art, after the address of the API (/api/integrate).</summary>
        public static string CodePath(long id) => "tol/v1/arts/" + id + "/code";

        /// <summary>The text key of a result (doc_web_*).</summary>
        public static string TextKey(string result)
        {
            switch (result)
            {
                case ArtDownloadAnswer.OK: return "doc_web_downloaded";
                case ArtDownloadAnswer.NOT_FOUND: return "doc_web_err_not_found";
                case ArtDownloadAnswer.QUOTA: return "doc_web_err_quota";
                case ArtDownloadAnswer.SIGNED_OUT: return "doc_web_err_signed_out_download";
                case ArtDownloadAnswer.PERMISSION: return "doc_web_err_permission_download";
                case ArtDownloadAnswer.BANNED: return "doc_web_err_banned_download";
                case ArtDownloadAnswer.OUTDATED: return "doc_web_err_outdated";
                case ArtDownloadAnswer.BUSY: return "doc_web_err_busy_download";
                case ArtDownloadAnswer.UNREACHABLE: return "doc_web_err_unreachable";
                default: return "doc_web_err_error_download";
            }
        }
    }

    /// <summary>The answer of GET /tol/v1/arts/{id}/code, read from the HTTP status and the JSON of the website.</summary>
    public class ArtDownloadAnswer
    {
        public const string OK = "ok";
        public const string NOT_FOUND = "not_found";
        public const string QUOTA = "quota";
        public const string SIGNED_OUT = "signed_out";
        public const string PERMISSION = "permission";
        public const string BANNED = "banned";
        public const string OUTDATED = "outdated";
        public const string BUSY = "busy";
        public const string UNREACHABLE = "unreachable";
        public const string ERROR = "error";

        /// <summary>One of the results above.</summary>
        public string Result { get; set; }
        /// <summary>The HTTP status (0: no answer).</summary>
        public int Status { get; set; }
        /// <summary>The DOC1 code, the name of the art and its author (OK).</summary>
        public string Code { get; set; }
        public string Name { get; set; }
        public string Author { get; set; }
        /// <summary>The "error" of the website (null: none).</summary>
        public string Error { get; set; }

        /// <summary>The answer (status 0: no answer, or no call).</summary>
        public static ArtDownloadAnswer Read(int status, string body)
        {
            var a = new ArtDownloadAnswer { Status = status };
            JObject o = null;
            if (!string.IsNullOrWhiteSpace(body) && body.TrimStart().StartsWith("{"))
            {
                try { o = JObject.Parse(body); } catch (JsonException) { o = null; }
            }
            a.Error = (string)o?["error"];
            a.Code = (string)o?["code"];
            a.Name = (string)o?["name"];
            a.Author = (string)o?["author"];
            a.Result = ResultOf(status, a.Error, (string)o?["reason"], a.Code);
            return a;
        }

        private static bool IsQuota(string error) =>
            !string.IsNullOrEmpty(error) && (error.Contains("quota") || error.Contains("codes") || error.Contains("supporter"));

        private static string ResultOf(int status, string error, string reason, string code)
        {
            if (status == 0) return UNREACHABLE;
            if (status == 200) return string.IsNullOrEmpty(code) ? ERROR : OK;
            if (IsQuota(error) || IsQuota(reason) || status == 402) return QUOTA;
            switch (status)
            {
                case 401: return SIGNED_OUT;
                case 403:
                    if (error == "banned") return BANNED;
                    return error == "forbidden" || error == "client_unknown" || reason == "client_scope" ? PERMISSION : ERROR;
                case 404: return NOT_FOUND;
                case 426: return OUTDATED;
                case 429: return BUSY;
                default: return ERROR;
            }
        }
    }
}
