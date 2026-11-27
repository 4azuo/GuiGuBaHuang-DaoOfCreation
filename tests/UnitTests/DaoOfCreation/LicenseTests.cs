using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_rLvJjS;
using MOD_rLvJjS.Helper;
using System;
using System.Text;

namespace UnitTests.DaoOfCreation
{
    /// <summary>
    /// DocLicense: the supporter key checked by Dao of Creation itself (its own public key), not only by ModLib. The keys
    /// below are signed with the real key pair of the mod but ended in 2020 (40 days from 2020-01-01): no use to play.
    /// </summary>
    [TestClass]
    public class LicenseTests
    {
        //mod rLvJjS, 40 days from 2020-01-01
        private const string KEY_2020 = "eyJtIjoickx2SmpTIiwibiI6IlRlc3QgKDIwMjApIiwiaSI6InRlc3QtMjAyMCIsInQiOiJ0ZXN0IiwiaWF0IjoxNTc3ODM2ODAwLCJleHAiOjE1ODEyOTI4MDB9.U0efQ638sidqOAz3a0JZHbPdIvr0t4rptq2GK51UXdy9uBFZInATrQ3V1G8hTv_aonp7v2lZoxe4mcrRaptXV9ffIODnfJhKKdgIn6Lcy4r6fn8rhlNoNT6OJj4XWGpIQyRhe8tOF2OHg6kqoTTup4cpVgAZ-TesfsKb0RNH2bUIVnWLX5BrovKhAB9uB8QZ8037pWO4Va1u2KfFRgM6ur9aQqf3cb64q5klNbExU6U3QI595_xscZUDt4Gk4RkohJgPapLRkty0DgjSjam9V3XJffbJ1i49-wAse0WLQnx0x7GP6vdRD6KLn_IaaXL_G_sm9qKdCUSU7SKG0w0ong";
        //mod othermd, same pair, same dates
        private const string KEY_OTHER = "eyJtIjoib3RoZXJtZCIsIm4iOiJUZXN0ICgyMDIwKSIsImkiOiJ0ZXN0LTIwMjBiIiwidCI6InRlc3QiLCJpYXQiOjE1Nzc4MzY4MDAsImV4cCI6MTU4MTI5MjgwMH0.inixwf74p4xXfkHVKn4fsBMjEIArrx1jsb99FUkIHsbYALE-EqG47J5in_Zk2OvNftwFxIV_6SRP4pt5R1kLj_T0Zk-4ToSc2uY7vzzrVUIzR9fBOscxG4MGMooSo5EC0rHeNlCeKmsJM_j4db93kqN1rK5J3jIVzEzeLn47AbWVeyb-ZkewlpS3dKQ9C7tDgY57Cph3LrOSS0KzlAQ0E4WB8pXDQNhtQaqEndOjWTslEcmmtmDA9H_FZFSFw9xFypay3iwC1pmkha5bgLDfjQdQrFW0ax457DX_I5MG-fdD1kouODpd1Qw-RUOzZQvsXPOr7PXNcZNrUQHJ64x4BA";

        private static readonly DateTime IN_2020 = new DateTime(2020, 1, 20, 0, 0, 0, DateTimeKind.Utc);

        [TestMethod, Description("DocLicense.IsValid: a key of the author, for the mod, before its end")]
        public void IsValid_KeyOfTheAuthor()
        {
            Check.True(DocLicense.IsValid(KEY_2020, "rLvJjS", ModMain.LICENSE_PUBLIC_KEY, IN_2020), "valid in 2020");
            Check.True(DocLicense.IsValid("  \"" + KEY_2020.Substring(0, 50) + "\r\n" + KEY_2020.Substring(50) + "\" ", "rLvJjS", ModMain.LICENSE_PUBLIC_KEY, IN_2020), "pasted with spaces");
            Check.False(DocLicense.IsValid(KEY_2020, "rLvJjS", ModMain.LICENSE_PUBLIC_KEY, DateTime.UtcNow), "ended now");
            Check.False(DocLicense.IsValid(KEY_OTHER, "rLvJjS", ModMain.LICENSE_PUBLIC_KEY, IN_2020), "a key of another mod");
        }

        [TestMethod, Description("DocLicense.IsValid: a changed payload or signature, garbage, no key: refused, never throws")]
        public void IsValid_Refused()
        {
            var parts = KEY_2020.Split('.');
            var payload = Encoding.UTF8.GetString(DocLicense.FromBase64Url(parts[0])).Replace("1581292800", "4102444800");
            var body = Convert.ToBase64String(Encoding.UTF8.GetBytes(payload)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            Check.False(DocLicense.IsValid(body + "." + parts[1], "rLvJjS", ModMain.LICENSE_PUBLIC_KEY, IN_2020), "end changed to 2100");
            var sig = DocLicense.FromBase64Url(parts[1]);
            sig[5] ^= 1;
            Check.False(DocLicense.IsValid(parts[0] + "." + Convert.ToBase64String(sig).TrimEnd('=').Replace('+', '-').Replace('/', '_'), "rLvJjS", ModMain.LICENSE_PUBLIC_KEY, IN_2020), "signature changed");
            Check.False(DocLicense.IsValid("abc", "rLvJjS", ModMain.LICENSE_PUBLIC_KEY, IN_2020), "no dot");
            Check.False(DocLicense.IsValid("!!!.???", "rLvJjS", ModMain.LICENSE_PUBLIC_KEY, IN_2020), "not base64");
            Check.False(DocLicense.IsValid(null, "rLvJjS", ModMain.LICENSE_PUBLIC_KEY, IN_2020), "no key");
            Check.False(DocLicense.IsValid(KEY_2020, "rLvJjS", "abc", IN_2020), "bad public key");
        }

        [TestMethod, Description("DocLicense: the time file of ModLib and the issue time: a clock set back does not bring an ended key back")]
        public void Clock_NeverGoesBack()
        {
            // time seen 2020-03-01 (after the end, 2020-02-10), clock set back to 2020-01-20: ended
            var now = DocLicense.EffectiveNow(IN_2020, "1583020800");
            Check.True(now == new DateTime(2020, 3, 1, 0, 0, 0, DateTimeKind.Utc), $"the time seen ({now:O})");
            Check.False(DocLicense.IsValid(KEY_2020, "rLvJjS", ModMain.LICENSE_PUBLIC_KEY, now), "ended key stays ended");
            Check.True(DocLicense.EffectiveNow(IN_2020, null) == IN_2020, "no file: the clock");
            Check.True(DocLicense.EffectiveNow(IN_2020, "abc") == IN_2020, "unreadable file: the clock");
            Check.True(DocLicense.EffectiveNow(IN_2020, "1500000000") == IN_2020, "time seen earlier: the clock");
            // a clock before the issue of the key (2020-01-01) is checked at the issue time: still valid, not "earlier = valid forever"
            Check.True(DocLicense.IsValid(KEY_2020, "rLvJjS", ModMain.LICENSE_PUBLIC_KEY, new DateTime(2010, 1, 1, 0, 0, 0, DateTimeKind.Utc)), "clock before the issue: checked at the issue");
        }

        [TestMethod, Description("DocLicense agrees with ModLib LicenseHelper on the keys of the mod")]
        public void SameAsModLib()
        {
            var r = ModLib.Helper.LicenseHelper.Verify(KEY_2020, "rLvJjS", ModMain.LICENSE_PUBLIC_KEY, IN_2020);
            Check.True(r.Status == ModLib.Helper.LicenseHelper.Status.Valid, $"ModLib: valid in 2020 ({r.Status})");
            Check.True(ModLib.Helper.LicenseHelper.Verify(KEY_2020, "rLvJjS", ModMain.LICENSE_PUBLIC_KEY, DateTime.UtcNow).Status == ModLib.Helper.LicenseHelper.Status.Expired, "ModLib: ended now");
        }
    }
}
