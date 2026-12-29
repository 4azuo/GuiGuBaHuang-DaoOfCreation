using MOD_rLvJjS.Const;
using MOD_rLvJjS.Object;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// A draft of Dao Insight uploaded to the art library of the Fouru website (FPage: POST /tol/v1/arts, permission
    /// arts:upload of the client "tol/dao-of-creation"): the body of the call and the reading of its answer. Pure (no game
    /// type): the unit tests read it. The call itself (a thread, the link of the account) is SkillForgeEvent's "Upload".
    /// </summary>
    public static class ArtUpload
    {
        /// <summary>The path of the upload, after the address of the API (/api/integrate).</summary>
        public const string PATH = "tol/v1/arts";

        /// <summary>Dao of Creation on the website (header X-Fouru-Mod: the website checks its permissions).</summary>
        public const string WEBSITE_CLIENT = "tol/dao-of-creation@" + ModConst.DAO_OF_CREATION_VERSION;

        /// <summary>The page of the website shown once the account is linked from "Upload": the art library.</summary>
        public const string ARTS_PAGE = "/tol/arts";

        /// <summary>Limits of the website (name 1-60, description 2000 at most).</summary>
        public const int MAX_NAME = 60;
        public const int MAX_DESC = 2000;

        /// <summary>The JSON body of an upload: the DOC1 code of the draft, its name and description (trimmed to the
        /// limits of the website; left out when empty: the website takes the name of the code or of its effect).</summary>
        public static string Body(ForgeDraft draft)
        {
            if (draft == null) return null;
            var o = new JObject { ["code"] = draft.ToCode() };
            var name = Cut(draft.Name, MAX_NAME);
            if (name.Length > 0) o["name"] = name;
            var desc = Cut(draft.Desc, MAX_DESC);
            if (desc.Length > 0) o["description"] = desc;
            return o.ToString(Formatting.None);
        }

        private static string Cut(string text, int max)
        {
            var t = (text ?? string.Empty).Trim();
            return t.Length > max ? t.Substring(0, max).Trim() : t;
        }

        /// <summary>The page of an art on the website from the address of its API (".../api/integrate"); null: unknown.</summary>
        public static string ArtPage(string apiBase, long id)
        {
            if (string.IsNullOrWhiteSpace(apiBase) || id <= 0) return null;
            var b = apiBase.Trim().TrimEnd('/');
            var i = b.IndexOf("/api/", StringComparison.OrdinalIgnoreCase);
            if (i >= 0) b = b.Substring(0, i);
            else if (b.EndsWith("/api", StringComparison.OrdinalIgnoreCase)) b = b.Substring(0, b.Length - 4);
            return b + "/tol/arts/view?id=" + id;
        }

        /// <summary>The text key of a result (doc_web_*).</summary>
        public static string TextKey(string result)
        {
            switch (result)
            {
                case ArtUploadAnswer.OK: return "doc_web_uploaded";
                case ArtUploadAnswer.DUPLICATE: return "doc_web_err_duplicate";
                case ArtUploadAnswer.TAKEN: return "doc_web_err_taken";
                case ArtUploadAnswer.NO_SLOT: return "doc_web_err_no_slot";
                case ArtUploadAnswer.INVALID_CODE: return "doc_web_err_invalid_code";
                case ArtUploadAnswer.INVALID_DESIGN: return "doc_web_err_invalid_design";
                case ArtUploadAnswer.SIGNED_OUT: return "doc_web_err_signed_out";
                case ArtUploadAnswer.PERMISSION: return "doc_web_err_permission";
                case ArtUploadAnswer.BANNED: return "doc_web_err_banned";
                case ArtUploadAnswer.OUTDATED: return "doc_web_err_outdated";
                case ArtUploadAnswer.BUSY: return "doc_web_err_busy";
                case ArtUploadAnswer.UNREACHABLE: return "doc_web_err_unreachable";
                default: return "doc_web_err_error";
            }
        }
    }

    /// <summary>The answer of an upload, read from the HTTP status and the JSON of the website.</summary>
    public class ArtUploadAnswer
    {
        public const string OK = "ok";
        public const string DUPLICATE = "duplicate";
        /// <summary>The same design is in the library, uploaded by another account.</summary>
        public const string TAKEN = "taken";
        public const string NO_SLOT = "no_slot";
        public const string INVALID_CODE = "invalid_code";
        public const string INVALID_DESIGN = "invalid_design";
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
        /// <summary>The id of the art (uploaded, the one uploaded before: duplicate, or the one of another player: taken); 0: none (taken by a hidden art).</summary>
        public long Id { get; set; }
        /// <summary>The upload slots of the account (no_slot); 0: unknown.</summary>
        public int Max { get; set; }
        /// <summary>The rules of the game the design breaks (invalid_design: "code" or "code field").</summary>
        public List<string> Errors { get; set; } = new List<string>();
        /// <summary>The "error" of the website (null: none).</summary>
        public string Error { get; set; }

        /// <summary>The answer of POST /tol/v1/arts (status 0: no answer, or no call).</summary>
        public static ArtUploadAnswer Read(int status, string body)
        {
            var a = new ArtUploadAnswer { Status = status };
            JObject o = null;
            if (!string.IsNullOrWhiteSpace(body) && body.TrimStart().StartsWith("{"))
            {
                try { o = JObject.Parse(body); } catch (JsonException) { o = null; }
            }
            a.Error = (string)o?["error"];
            a.Id = (long?)o?["id"] ?? 0;
            a.Max = (int?)o?["max"] ?? 0;
            if (o?["errors"] is JArray errs)
            {
                foreach (var e in errs)
                {
                    var code = (string)e["code"];
                    var field = (string)e["field"];
                    if (!string.IsNullOrEmpty(code)) a.Errors.Add(string.IsNullOrEmpty(field) ? code : code + " " + field);
                }
            }
            a.Result = ResultOf(status, a.Error, (string)o?["reason"], a.Id);
            return a;
        }

        private static string ResultOf(int status, string error, string reason, long id)
        {
            if (status == 0) return UNREACHABLE;
            if (status == 200 || status == 201) return id > 0 ? OK : ERROR;
            switch (status)
            {
                case 401: return SIGNED_OUT;
                case 403:
                    if (error == "banned") return BANNED;
                    if (reason == "client_scope" || error == "client_unknown") return PERMISSION;
                    return error == "forbidden" ? PERMISSION : ERROR;
                case 409:
                    if (error == "duplicate") return DUPLICATE;
                    if (error == "taken") return TAKEN;
                    if (error == "no_slot") return NO_SLOT;
                    return ERROR;
                case 422: return error == "invalid_design" ? INVALID_DESIGN : INVALID_CODE;
                case 426: return OUTDATED;
                case 429: return BUSY;
                default: return ERROR;
            }
        }
    }
}
