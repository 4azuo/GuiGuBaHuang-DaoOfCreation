using MOD_rLvJjS.Object;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// The art library of the Fouru website browsed in the game (FPage, under /api/integrate): a page of arts with the
    /// player's search and filters (GET /tol/v1/arts; liked=1: the arts the player liked), the number of arts of each
    /// filter value (GET /tol/v1/arts/facets), an art with its code (GET /tol/v1/arts/{id}), the author's changes (PATCH /
    /// DELETE /tol/v1/arts/{id}, permission arts:upload; PATCH with "code": a new design, the id, likes and copies kept)
    /// and the likes (POST / DELETE /tol/v1/arts/{id}/like, arts:like). The paths, bodies and the reading of the answers;
    /// pure (no game type): the unit tests read it. The calls and the window are SkillForgeEvent's (SkillForgeEvent.Browse.cs).
    /// </summary>
    public static class ArtLibrary
    {
        /// <summary>Arts of a page of the website (PAGE of arts.service.ts).</summary>
        public const int PAGE_SIZE = 24;
        /// <summary>The highest page the website gives; the longest search text.</summary>
        public const int MAX_PAGE = 500;
        public const int MAX_SEARCH = 60;

        /// <summary>The kinds of martial art of the website (KIND_NAMES of forge.ts) and their martial types.</summary>
        public static readonly string[] KINDS = { "attack", "spell", "step", "ultimate", "heart" };
        private static readonly int[] KIND_TYPES = { ForgeFormula.SKILL_LEFT, ForgeFormula.SKILL_RIGHT, ForgeFormula.STEP, ForgeFormula.ULTIMATE, ForgeFormula.ABILITY };
        /// <summary>The elements the website files an art under (NAME_ELEMENTS of forge.ts).</summary>
        public static readonly string[] ELEMENTS = { "fire", "frost", "earth", "thunder", "wood", "wind", "sword", "blade", "spear", "fist", "palm", "finger" };
        /// <summary>The patterns (ForgePatternEnum names, PATTERNS of forge.ts).</summary>
        public static readonly string[] PATTERNS = { "Projectile", "Strike", "Rain", "Area", "Summon", "Stance", "Trap", "Field", "Clone" };
        /// <summary>The statuses (ForgeStatusEnum names but None, STATUSES of forge.ts).</summary>
        public static readonly string[] STATUSES = { "Burn", "Poison", "Bleed", "Chill", "Freeze", "Paralyze", "Stun", "ArmorBreak", "Weaken", "Knockback", "Seal", "Root", "Blind" };
        /// <summary>The orders of the list: newest, most liked, most copied, most points.</summary>
        public static readonly string[] SORTS = { "new", "liked", "copied", "points" };
        public const int MAX_REALM = 10;

        /// <summary>The martial type (ForgeFormula.SKILL_LEFT..ULTIMATE) of a kind of the website; 0: unknown.</summary>
        public static int MartialTypeOf(string kind)
        {
            var i = Array.IndexOf(KINDS, kind);
            return i < 0 ? 0 : KIND_TYPES[i];
        }

        /// <summary>The kind of the website of a martial type; null: unknown.</summary>
        public static string KindOf(int martialType)
        {
            var i = Array.IndexOf(KIND_TYPES, martialType);
            return i < 0 ? null : KINDS[i];
        }

        /// <summary>The path of a page of the library with the filters (empty ones left out).</summary>
        public static string ListPath(ArtFilter f)
        {
            f = f ?? new ArtFilter();
            var q = Query(f);
            q.Add("sort=" + (SORTS.Contains(f.Sort) ? f.Sort : SORTS[0]));
            q.Add("page=" + Math.Max(1, Math.Min(MAX_PAGE, f.Page)));
            return "tol/v1/arts?" + string.Join("&", q);
        }

        /// <summary>The path of the numbers of arts of each filter value for the search (its order and page left out).</summary>
        public static string FacetsPath(ArtFilter f)
        {
            var q = Query(f ?? new ArtFilter());
            return "tol/v1/arts/facets" + (q.Count == 0 ? string.Empty : "?" + string.Join("&", q));
        }

        /// <summary>The search and filters of the query (empty ones left out).</summary>
        private static List<string> Query(ArtFilter f)
        {
            var q = new List<string>();
            void Add(string key, string value)
            {
                if (!string.IsNullOrWhiteSpace(value)) q.Add(key + "=" + Uri.EscapeDataString(value.Trim()));
            }
            var text = (f.Search ?? string.Empty).Trim();
            if (text.Length > MAX_SEARCH) text = text.Substring(0, MAX_SEARCH);
            Add("q", text);
            Add("kind", f.Kind);
            Add("element", f.Element);
            Add("pattern", f.Pattern);
            Add("status", f.Status);
            if (f.Realm >= 1 && f.Realm <= MAX_REALM) Add("realm", f.Realm.ToString());
            Add("author", f.Author);
            if (f.Liked) Add("liked", "1");
            return q;
        }

        /// <summary>The body of a new design of an art (PATCH /tol/v1/arts/{id}): the DOC1 code of the draft only (the
        /// website keeps the art's name and description); null: no draft.</summary>
        public static string DesignBody(ForgeDraft draft)
        {
            if (draft == null) return null;
            return new JObject { ["code"] = draft.ToCode() }.ToString(Formatting.None);
        }

        /// <summary>The path of an art (its page: GET, PATCH, DELETE).</summary>
        public static string ArtPath(long id) => "tol/v1/arts/" + id;

        /// <summary>The path of the like of an art (POST: like, DELETE: unlike).</summary>
        public static string LikePath(long id) => "tol/v1/arts/" + id + "/like";

        /// <summary>The body of an author's change (null values left out; an empty description removes it).</summary>
        public static string ChangeBody(string name, string description, bool? hidden)
        {
            var o = new JObject();
            if (name != null)
            {
                var n = name.Trim();
                if (n.Length > ArtUpload.MAX_NAME) n = n.Substring(0, ArtUpload.MAX_NAME).Trim();
                if (n.Length > 0) o["name"] = n;
            }
            if (description != null)
            {
                var d = description.Trim();
                if (d.Length > ArtUpload.MAX_DESC) d = d.Substring(0, ArtUpload.MAX_DESC).Trim();
                o["description"] = d.Length > 0 ? (JToken)d : JValue.CreateNull();
            }
            if (hidden.HasValue) o["hidden"] = hidden.Value;
            return o.ToString(Formatting.None);
        }

        /// <summary>The text key of a failed result (doc_lib_err_*).</summary>
        public static string TextKey(string result)
        {
            switch (result)
            {
                case ArtLibraryAnswer.NOT_FOUND: return "doc_lib_err_not_found";
                case ArtLibraryAnswer.SIGNED_OUT: return "doc_lib_err_signed_out";
                case ArtLibraryAnswer.PERMISSION: return "doc_lib_err_permission";
                case ArtLibraryAnswer.BANNED: return "doc_lib_err_banned";
                case ArtLibraryAnswer.OWN_ART: return "doc_lib_err_own_art";
                case ArtLibraryAnswer.INVALID: return "doc_lib_err_invalid";
                case ArtLibraryAnswer.INVALID_CODE: return "doc_web_err_invalid_code";
                case ArtLibraryAnswer.INVALID_DESIGN: return "doc_web_err_invalid_design";
                case ArtLibraryAnswer.DUPLICATE: return "doc_web_err_duplicate";
                case ArtLibraryAnswer.TAKEN: return "doc_web_err_taken";
                case ArtLibraryAnswer.UNSUPPORTED: return "doc_lib_err_unsupported";
                case ArtLibraryAnswer.OUTDATED: return "doc_web_err_outdated";
                case ArtLibraryAnswer.BUSY: return "doc_lib_err_busy";
                case ArtLibraryAnswer.MAINTENANCE: return "doc_lib_err_maintenance";
                case ArtLibraryAnswer.UNREACHABLE: return "doc_web_err_unreachable";
                default: return "doc_lib_err_error";
            }
        }
    }

    /// <summary>The player's search of the library (null / 0: no filter).</summary>
    public class ArtFilter
    {
        public string Search { get; set; }
        public string Kind { get; set; }
        public string Element { get; set; }
        public string Pattern { get; set; }
        public string Status { get; set; }
        public int Realm { get; set; }
        /// <summary>The arts of one author (the player's own: with the hidden ones).</summary>
        public string Author { get; set; }
        /// <summary>Only the arts the player liked (signed in).</summary>
        public bool Liked { get; set; }
        public string Sort { get; set; } = "new";
        /// <summary>The page, from 1.</summary>
        public int Page { get; set; } = 1;

        public ArtFilter Clone() => (ArtFilter)MemberwiseClone();
    }

    /// <summary>An art of the library (a row of the list; with its description and code when opened).</summary>
    public class ArtItem
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public string Author { get; set; }
        public string Kind { get; set; }
        public string EffectName { get; set; }
        public string EffectPath { get; set; }
        public string Element { get; set; }
        public string Pattern { get; set; }
        public string Status { get; set; }
        public int Realm { get; set; }
        public double Points { get; set; }
        public int Likes { get; set; }
        public int Copies { get; set; }
        public bool Hidden { get; set; }
        /// <summary>Upload time (ms since 1970; 0: unknown).</summary>
        public long CreatedAt { get; set; }
        /// <summary>Last change of the art (ms since 1970; 0: never changed, or a website without it).</summary>
        public long UpdatedAt { get; set; }
        /// <summary>Opened only: the description, the DOC1 code, the design still follows the rules of today.</summary>
        public string Description { get; set; }
        public string Code { get; set; }
        public bool StillValid { get; set; } = true;
        public bool Detailed { get; set; }

        public static ArtItem Read(JToken t)
        {
            if (!(t is JObject o)) return null;
            var id = (long?)o["id"] ?? 0;
            if (id <= 0) return null;
            return new ArtItem
            {
                Id = id,
                Name = (string)o["name"] ?? string.Empty,
                Author = (string)o["author"],
                Kind = (string)o["kind"],
                EffectName = (string)o["effectName"],
                EffectPath = (string)o["effectPath"],
                Element = (string)o["element"],
                Pattern = (string)o["pattern"],
                Status = (string)o["status"],
                Realm = (int?)o["realm"] ?? 0,
                Points = (double?)o["points"] ?? 0,
                Likes = (int?)o["likes"] ?? 0,
                Copies = (int?)o["copies"] ?? 0,
                Hidden = (bool?)o["hidden"] ?? false,
                CreatedAt = (long?)o["createdAt"] ?? 0,
                UpdatedAt = (long?)o["updatedAt"] ?? 0,
                Description = (string)o["description"],
                Code = (string)o["code"],
                StillValid = (bool?)o["stillValid"] ?? true,
                Detailed = o["code"] != null,
            };
        }
    }

    /// <summary>The answer of a call of the library, read from the HTTP status and the JSON of the website.</summary>
    public class ArtLibraryAnswer
    {
        public const string OK = "ok";
        public const string NOT_FOUND = "not_found";
        public const string SIGNED_OUT = "signed_out";
        public const string PERMISSION = "permission";
        public const string BANNED = "banned";
        public const string OWN_ART = "own_art";
        public const string INVALID = "invalid";
        /// <summary>A new design refused: not a DOC1 code / against the rules of the game / another art of the player has it
        /// (duplicate) / an art of another player has it (taken).</summary>
        public const string INVALID_CODE = "invalid_code";
        public const string INVALID_DESIGN = "invalid_design";
        public const string DUPLICATE = "duplicate";
        public const string TAKEN = "taken";
        /// <summary>The website answered without doing what was asked (older than the call: a new design not kept).</summary>
        public const string UNSUPPORTED = "unsupported";
        public const string OUTDATED = "outdated";
        public const string BUSY = "busy";
        public const string MAINTENANCE = "maintenance";
        public const string UNREACHABLE = "unreachable";
        public const string ERROR = "error";

        public string Result { get; set; }
        /// <summary>The HTTP status (0: no answer).</summary>
        public int Status { get; set; }
        /// <summary>The "error" of the website (null: none).</summary>
        public string Error { get; set; }
        /// <summary>A page: its arts, a next page exists.</summary>
        public List<ArtItem> Arts { get; set; } = new List<ArtItem>();
        public bool More { get; set; }
        /// <summary>An art opened: it, the player liked it, it is the player's.</summary>
        public ArtItem Art { get; set; }
        public bool Liked { get; set; }
        public bool Mine { get; set; }
        /// <summary>A like: the likes of the art now (-1: unknown).</summary>
        public int Likes { get; set; } = -1;
        /// <summary>A new design refused: the rules it breaks ("code" or "code field"); the art that has it (duplicate, taken; 0: a hidden one).</summary>
        public List<string> Errors { get; set; } = new List<string>();
        public long Id { get; set; }
        /// <summary>The numbers of arts of each filter value (GET /arts/facets); null: not in the answer.</summary>
        public ArtFacets Facets { get; set; }

        public bool Ok => Result == OK;

        public static ArtLibraryAnswer Read(int status, string body)
        {
            var a = new ArtLibraryAnswer { Status = status };
            JObject o = null;
            if (!string.IsNullOrWhiteSpace(body) && body.TrimStart().StartsWith("{"))
            {
                try { o = JObject.Parse(body); } catch (JsonException) { o = null; }
            }
            a.Error = (string)o?["error"];
            if (o?["arts"] is JArray arts)
                foreach (var t in arts)
                {
                    var art = ArtItem.Read(t);
                    if (art != null) a.Arts.Add(art);
                }
            a.More = (bool?)o?["more"] ?? false;
            a.Art = ArtItem.Read(o?["art"]);
            a.Liked = (bool?)o?["liked"] ?? false;
            a.Mine = (bool?)o?["mine"] ?? false;
            a.Likes = (int?)o?["likes"] ?? -1;
            a.Id = (long?)o?["id"] ?? 0;
            if (o?["errors"] is JArray errs)
                foreach (var e in errs)
                {
                    var code = (string)e["code"];
                    var field = (string)e["field"];
                    if (!string.IsNullOrEmpty(code)) a.Errors.Add(string.IsNullOrEmpty(field) ? code : code + " " + field);
                }
            a.Facets = ArtFacets.Read(o);
            a.Result = ResultOf(status, a.Error, (string)o?["reason"]);
            return a;
        }

        /// <summary>The answer of a new design (PATCH with "code"): a website that kept it answers the art with its time of
        /// change; one older than the call (a 2xx without it) did not keep it: UNSUPPORTED.</summary>
        public static ArtLibraryAnswer ReadDesign(int status, string body)
        {
            var a = Read(status, body);
            // a website older than the call: the change refused as one without name / description (400), or done without the code
            if (a.Result == INVALID || (a.Ok && (a.Art == null || a.Art.UpdatedAt <= 0 || !a.Art.Detailed))) a.Result = UNSUPPORTED;
            return a;
        }

        private static string ResultOf(int status, string error, string reason)
        {
            if (status == 0) return UNREACHABLE;
            if (status >= 200 && status < 300) return OK;
            switch (status)
            {
                case 400: return error == "own_art" ? OWN_ART : INVALID;
                case 409: return error == "duplicate" ? DUPLICATE : error == "taken" ? TAKEN : ERROR;
                case 422: return error == "invalid_design" ? INVALID_DESIGN : error == "invalid_code" ? INVALID_CODE : INVALID;
                case 401: return SIGNED_OUT;
                case 403:
                    if (error == "banned" || error == "muted") return BANNED;
                    return error == "forbidden" || error == "client_unknown" || reason == "client_scope" ? PERMISSION : ERROR;
                case 404: return NOT_FOUND;
                case 426: return OUTDATED;
                case 429: return BUSY;
                case 503: return MAINTENANCE;
                default: return ERROR;
            }
        }
    }
    /// <summary>
    /// The numbers of arts of each filter value for a search (GET /tol/v1/arts/facets): each group counted with the other
    /// filters, not its own (what choosing a value would give); values without art left out.
    /// </summary>
    public class ArtFacets
    {
        /// <summary>The groups read (kind, element, pattern, status, realm: the names of the filters of the list).</summary>
        public static readonly string[] GROUPS = { "kind", "element", "pattern", "status", "realm" };

        /// <summary>The arts of the search with every filter.</summary>
        public int Total { get; set; }
        public Dictionary<string, Dictionary<string, int>> Groups { get; } = new Dictionary<string, Dictionary<string, int>>();

        /// <summary>The arts of a value of a group (0: none, or not counted).</summary>
        public int Count(string group, string value)
        {
            if (value == null || !Groups.TryGetValue(group, out var g)) return 0;
            return g.TryGetValue(value, out var n) ? n : 0;
        }

        /// <summary>The numbers of an answer (objects of value: number; the lists [{v,n}] of the website's pages ignored);
        /// null: none in it.</summary>
        public static ArtFacets Read(JObject o)
        {
            if (o == null || o["total"] == null) return null;
            var f = new ArtFacets { Total = (int?)o["total"] ?? 0 };
            foreach (var name in GROUPS)
            {
                var g = new Dictionary<string, int>();
                if (o[name] is JObject values)
                    foreach (var p in values.Properties())
                        if (p.Value.Type == JTokenType.Integer || p.Value.Type == JTokenType.Float)
                            g[p.Name] = (int)p.Value;
                f.Groups[name] = g;
            }
            return f;
        }
    }
}
