using MOD_rLvJjS.Const;
using MOD_rLvJjS.Object;
using ModLib.Attributes;
using ModLib.Helper;
using ModLib.Mod;
using Newtonsoft.Json;

namespace MOD_rLvJjS
{
    /// <summary>
    /// Dao of Creation entry class (ModChild, CacheId rLvJjS). Event order comes from _EventOrderIndex.json.
    /// </summary>
    [ModOrder("_EventOrderIndex.json")]
    [Cache("rLvJjS", CacheType = CacheAttribute.CType.Global, OrderIndex = 0)]
    public class ModMain : ModChild
    {
        /// <summary>
        /// Private mod: no Steam Workshop upload from the game's mod editor (ModLib PrivateModHelper); Dao of Creation is
        /// published from its repository (rebuild-and-deploy, release tag).
        /// </summary>
        public const bool PRIVATE_MOD = true;

        /// <summary>
        /// Supporter mod: ModLib (LicenseHelper, 2.3.05+) loads Dao of Creation only with a key signed by its author
        /// (Ko-fi supporters, Cloudflare Worker license-worker/ of this repository). The RSA-2048 public key (base64url modulus);
        /// its private key never goes into the repository (Worker secret LICENSE_PRIVATE_JWK).
        /// </summary>
        public const string LICENSE_PUBLIC_KEY = "psXtDbVXa58umWUKaZhBecgpyV9syPEHSepVfzz15Hl05_l6zs-V204FYdwOFtD6Ci_MI6PXij45I2__V2-tjEkKrXxyIoepDGAA-Ipz4U5u3HgkfXT9dhrVXt7tiVizOVRcFChes4AOH7LCs3nNj6H29lstQvmO8ecsqtH4J-Hckwb3WL245dVdTkf1f3uE5tDiZG5UXjw0fk8kscmArMd9jbNG2VofibtBWr-0hGTTLo90D69CAGDJ1kBlh4QStZa_ef5JvsRfNzw75yDvXdU87Coyex5juFL5O20GiDVrUUMGLuRptHVGpUgW7EiEvPgtHi_WenXrkzyzv6p8nw";
        /// <summary>Name of the mod on the key button of the title screen.</summary>
        public const string LICENSE_NAME = "Dao of Creation";
        /// <summary>"Get a key" of the key window: the claim page of Dao of Creation on the Worker (product "doc" of
        /// license-worker/wrangler.toml: only its membership tier gets its key; it links to the Ko-fi page).</summary>
        public const string LICENSE_URL = "https://doc-license.hiroshi-kaze1994.workers.dev/doc/claim";
        /// <summary>"Support" of the key window: the Ko-fi page.</summary>
        public const string LICENSE_SUPPORT_URL = "https://ko-fi.com/fouru";
        /// <summary>What support gets a key, in the key window (ui_localText.json; rules of license-worker/wrangler.toml).</summary>
        public const string LICENSE_INFO = "doc_ui_license_info";
        /// <summary>QR code of the Ko-fi page in the key window (ModImg).</summary>
        public const string LICENSE_QR = "fouru-kofi-qr.png";
        /// <summary>Renewal of the key by the Worker (product "doc"): 7 days before its end, when the membership is still paid.</summary>
        public const string LICENSE_RENEW_URL = "https://doc-license.hiroshi-kaze1994.workers.dev/doc/renew";

        /// <summary>Settings of ModConf/mod_configs.json.</summary>
        public ModStts ModSettings { get; private set; }

        /// <summary>The loaded entry object (null before OnLoadClass).</summary>
        public static ModMain ModObj { get; private set; }

        /// <summary>Harmony patches of Dao of Creation (SkillForgePatches...), made once.</summary>
        public static HarmonyLib.Harmony Harmony { get; private set; }

        /// <summary>World lists (units, towns, schools): the store of the mod when set, else the one of ModLib.</summary>
        public static ModLib.Object.ParameterStore Store => ModObj?.ParameterStore ?? ModLib.Mod.ModMaster.ModObj?.ParameterStore;

        /// <summary>
        /// Loads mod_configs.json into ModSettings.
        /// </summary>
        /// <summary>
        /// mod_configs.json, then the options the player chose (ModConf/doc_options.json: Taoist S&amp;M Configs, or the
        /// values file of the global cache folder: ModOptionsHelper.ValuesFilePath). Again at every world load: the
        /// options may have been changed on the title screen.
        /// </summary>
        public void LoadSettings(string modId)
        {
            ModSettings = JsonConvert.DeserializeObject<ModStts>(ConfHelper.ReadConfData(modId, "mod_configs.json")) ?? new ModStts();
            // a ModLib without ModOptionsHelper (an older one loaded by another mod): the options are left out, the mod runs
            try { DebugHelper.WriteLine($"DaoOfCreation-Options: {ApplyOptions(modId)}"); }
            catch (System.Exception ex) { DebugHelper.WriteLine($"DaoOfCreation-Options: not applied ({ex.GetType().Name}: {ex.Message})"); }
            // balance numbers of the play (option SkillForge.BalanceStats; nothing kept with an older ModLib)
            Helper.DocStats.Init(modId, ModConst.DAO_OF_CREATION_VERSION, ModSettings.SkillForge.BalanceStats);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private string ApplyOptions(string modId)
        {
            var values = ModOptionsHelper.Load(modId, ModSettings);
            return $"{values.Count} ({ModOptionsHelper.ValuesFilePath(modId)})";
        }

        public override void OnLoadGame()
        {
            base.OnLoadGame();
            if (Licensed)
                LoadSettings(ModId);
        }

        /// <summary>
        /// A valid supporter key (CheckLicense). False: the events of the mod are not loaded (their OnCacheHandler), no
        /// Harmony patch; only the title screen event, to say why.
        /// </summary>
        public static bool Licensed { get; private set; }

        /// <summary>
        /// The key of the mod, checked by the mod itself: ModLib 2.3.05+ already loads nothing of a licensed mod without a
        /// valid key, but an older ModLib (no LicenseHelper) would load all of it. LicenseHelper is called by reflection:
        /// a direct call would fail to compile the method on an older ModLib. No LicenseHelper, or an error: not licensed.
        /// Then the key file is checked again by Dao of Creation with its own public key (DocLicense): ModLib is open
        /// source, a rebuilt ModLib saying yes to every key would not be enough.
        /// </summary>
        public static bool CheckLicense(string modId)
        {
            try
            {
                var t = typeof(ModMaster).Assembly.GetType("ModLib.Helper.LicenseHelper", false);
                var m = t?.GetMethod("IsUnlocked", new[] { typeof(string), typeof(System.Type) });
                if (m == null)
                {
                    DebugHelper.WriteLine($"DaoOfCreation-License: ModLib {ModMaster.ModObj?.Version} has no key check (2.3.05+): the mod is not active");
                    return false;
                }
                var ok = (bool)m.Invoke(null, new object[] { modId, typeof(ModMain) });
                // the key file as ModLib left it (an ended key may have been renewed in IsUnlocked)
                var folder = CacheHelper.GetGlobalCacheFolderName(modId);
                var file = System.IO.Path.Combine(folder, "license.key");
                var timeFile = System.IO.Path.Combine(folder, "license.time");
                var now = Helper.DocLicense.EffectiveNow(System.DateTime.UtcNow, System.IO.File.Exists(timeFile) ? System.IO.File.ReadAllText(timeFile) : null);
                var own = System.IO.File.Exists(file) && Helper.DocLicense.IsValid(System.IO.File.ReadAllText(file), modId, LICENSE_PUBLIC_KEY, now);
                DebugHelper.WriteLine($"DaoOfCreation-License: {(ok && own ? "valid key" : "no valid key: the mod is not active")}" +
                    (ok != own ? $" (ModLib {ok}, Dao of Creation {own})" : string.Empty));
                return ok && own;
            }
            catch (System.Exception ex)
            {
                DebugHelper.WriteLine($"DaoOfCreation-License: not checked ({ex.GetType().Name}: {ex.Message}): the mod is not active");
                return false;
            }
        }

        public override void OnLoadClass(bool isNew, string modId, CacheAttribute attr)
        {
            base.OnLoadClass(isNew, modId, attr);
            ModObj = this;
            DebugHelper.WriteLine($"DaoOfCreation-Version: {ModConst.DAO_OF_CREATION_VERSION}");
            //the ModChild is loaded before the events of the mod: their OnCacheHandler read Licensed
            Licensed = CheckLicense(modId);
            if (!Licensed)
                return;
            LoadSettings(modId);
            //version of the error reports of the mod
            CrashReportHelper.SetModVersion(modId, ModConst.DAO_OF_CREATION_VERSION);
            //patches of the mod (ModLib patches only its own assembly)
            if (Harmony == null)
            {
                Harmony = new HarmonyLib.Harmony("DaoOfCreation." + modId);
                Harmony.PatchAll(typeof(ModMain).Assembly);
                DebugHelper.WriteLine($"DaoOfCreation-Patches: {string.Join(", ", Harmony.GetPatchedMethods())}");
            }
        }
    }
}
