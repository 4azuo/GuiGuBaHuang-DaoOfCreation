using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_rLvJjS.Helper;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Linq;

namespace UnitTests.DaoOfCreation
{
    /// <summary>"Download" of an art of the library of the Fouru website as a draft (ArtDownload): the art named by what the
    /// player copied, the path of GET /tol/v1/arts/{id}/code, its answers read.</summary>
    [TestClass]
    public class ArtDownloadTests
    {
        [TestMethod, Description("The id of an art: its number, or the address of its page on the website")]
        public void ParseArtId_NumberOrPage()
        {
            Check.Eq(123L, ArtDownload.ParseArtId("123"), "a number");
            Check.Eq(123L, ArtDownload.ParseArtId("  #123 \n"), "#123, spaces");
            Check.Eq(42L, ArtDownload.ParseArtId("https://example.com/tol/arts/view?id=42"), "the page of the art");
            Check.Eq(42L, ArtDownload.ParseArtId("http://127.0.0.1:8787/tol/arts/view?lang=vi&id=42#code"), "id among other values");
            Check.Eq(7L, ArtDownload.ParseArtId("https://example.com/tol/arts/7"), "a path /tol/arts/<id>");
            Check.Eq(0L, ArtDownload.ParseArtId("DOC1:H4sIAAAA"), "a draft code is not an art");
            Check.Eq(0L, ArtDownload.ParseArtId("https://example.com/tol/arts"), "the library itself");
            Check.Eq(0L, ArtDownload.ParseArtId("0"), "no art 0");
            Check.Eq(0L, ArtDownload.ParseArtId(null), "nothing copied");
            Check.Eq(0L, ArtDownload.ParseArtId("the art 12 of the library"), "a sentence");
        }

        [TestMethod, Description("The path of the code of an art")]
        public void CodePath()
        {
            Check.Eq("tol/v1/arts/42/code", ArtDownload.CodePath(42), "path after /api/integrate");
        }

        [TestMethod, Description("The answers of GET /tol/v1/arts/{id}/code (FPage arts.controller.ts / arts.service.ts)")]
        public void Read_Answers()
        {
            var ok = ArtDownloadAnswer.Read(200, "{\"code\":\"DOC1:abc\",\"name\":\"Fire Rain\",\"author\":\"someone\"}");
            Check.Eq(ArtDownloadAnswer.OK, ok.Result, "200");
            Check.Eq("DOC1:abc", ok.Code, "the code");
            Check.Eq("Fire Rain", ok.Name, "name");
            Check.Eq("someone", ok.Author, "author");
            Check.Eq(ArtDownloadAnswer.ERROR, ArtDownloadAnswer.Read(200, "{}").Result, "200 without a code");
            Check.Eq(ArtDownloadAnswer.NOT_FOUND, ArtDownloadAnswer.Read(404, "{\"error\":\"not_found\"}").Result, "404");
            Check.Eq(ArtDownloadAnswer.SIGNED_OUT, ArtDownloadAnswer.Read(401, "{\"error\":\"unauthorized\"}").Result, "401");
            Check.Eq(ArtDownloadAnswer.PERMISSION, ArtDownloadAnswer.Read(403, "{\"error\":\"forbidden\",\"reason\":\"client_scope\",\"needs\":\"arts:code\"}").Result, "403 client_scope");
            Check.Eq(ArtDownloadAnswer.BANNED, ArtDownloadAnswer.Read(403, "{\"error\":\"banned\"}").Result, "403 banned");
            Check.Eq(ArtDownloadAnswer.QUOTA, ArtDownloadAnswer.Read(429, "{\"error\":\"quota_spent\"}").Result, "a quota of the month (if the website adds one)");
            Check.Eq(ArtDownloadAnswer.QUOTA, ArtDownloadAnswer.Read(402, "{}").Result, "402");
            Check.Eq(ArtDownloadAnswer.BUSY, ArtDownloadAnswer.Read(429, "{\"error\":\"rate_limited\"}").Result, "429 rate_limited");
            Check.Eq(ArtDownloadAnswer.OUTDATED, ArtDownloadAnswer.Read(426, "{\"error\":\"client_outdated\"}").Result, "426");
            Check.Eq(ArtDownloadAnswer.UNREACHABLE, ArtDownloadAnswer.Read(0, null).Result, "no answer");
            Check.Eq(ArtDownloadAnswer.ERROR, ArtDownloadAnswer.Read(500, "<html/>").Result, "500");
        }

        [TestMethod, Description("Every result has its text in website_localText.json")]
        public void TextKey_EveryResult()
        {
            var keys = JArray.Parse(File.ReadAllText(TestSetup.Repo("3844723387", "ModProject", "ModConf", "website_localText.json")))
                .Select(x => (string)x["key"]).ToList();
            foreach (var r in new[] { ArtDownloadAnswer.OK, ArtDownloadAnswer.NOT_FOUND, ArtDownloadAnswer.QUOTA, ArtDownloadAnswer.SIGNED_OUT,
                ArtDownloadAnswer.PERMISSION, ArtDownloadAnswer.BANNED, ArtDownloadAnswer.OUTDATED, ArtDownloadAnswer.BUSY,
                ArtDownloadAnswer.UNREACHABLE, ArtDownloadAnswer.ERROR })
                Check.True(keys.Contains(ArtDownload.TextKey(r)), "text of " + r, ArtDownload.TextKey(r));
        }
    }
}
