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
        /// <summary>The "Support" button of the title screen (ModLib SupportHelper; the arrays 2.4.8+, an older ModLib ignores them):
        /// the pages (Ko-fi, Patreon) side by side, their images (ModImg: QR code, banner) and the name of the mod in its window.</summary>
        public static readonly string[] SUPPORT_URLS = { "https://ko-fi.com/fouru", "https://www.patreon.com/Fouru" };
        public static readonly string[] SUPPORT_IMAGES = { "fouru-kofi-qr.png", "fouru-patreon.png" };
        public const string SUPPORT_NAME = "Dao of Creation";
        public const string SUPPORT_INFO = "doc_ui_support_info";

        /// <summary>Key source of the signed releases (ModLib ModSignatureHelper, docs/guide/10-Signing.md of ModLib): the
        /// public keys of the author, fetched again at each start; no key yet: not signed, no warning.</summary>
        public const string SIGNATURE_KEY_URL = "https://fpage.site/keys/rLvJjS.json";

        /// <summary>The mods trusted offline (ModLib ModSignatureHelper): the public key of ModLib's signed releases. A ModLib
        /// unsigned (2.4.7 or older) shows "ModLib !" on the overlay: released only with ModLib 2.4.8 signed.</summary>
        public const string SIGNATURE_TRUSTS = "flQrxq=key:prtuJXb-f6R53OvIMtdMV_aRWw6rsaWZGfLBlhDpJCTzhbAcUGwiUvabu9HcBJyFgCtluBaJ620Hs6-g18Qdemsabxu_SiHeqHvRbuyu7dluFJaP-nPqOpZ4T5TJyY3EPiOtITfYl4MBgclNbV6UpTrhITDrWY7Q8R5xuKgKouqAaPuVSb7UHh9A5gUT6U8WGOUpdYhIr_li7_ysHSAAsxVoEZMLU9dKlgXQOi3-zuUcVAWi7YEQs88SMuNSV4ZXjim9TUmkOMy8C1fuiXIf16D0eP0suRh-kOKakXbQl4gTseSlTnQg70MVJIE_2ADjhloPbaUravbS4GoGfdB3nQ";

        /// <summary>Settings of ModConf/mod_configs.json.</summary>
        public ModStts ModSettings { get; private set; }

        /// <summary>The loaded entry object (null before OnLoadClass).</summary>
        public static ModMain ModObj { get; private set; }

        /// <summary>Harmony patches of Dao of Creation (SkillForgePatches...), made once.</summary>
        public static HarmonyLib.Harmony Harmony { get; private set; }

        /// <summary>World lists (units, towns, schools): the store of the mod when set, else the one of ModLib.</summary>
        public static ModLib.Object.ParameterStore Store => ModObj?.ParameterStore ?? ModLib.Mod.ModMaster.ModObj?.ParameterStore;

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
            LoadSettings(ModId);
        }

        /// <summary>The achievements of Dao of Creation (ModLib 2.4.0 AchievementHelper): Helper/DocAchievements.</summary>
        public override System.Collections.Generic.IEnumerable<ModLib.Object.AchievementDef> DeclareAchievements() =>
            Helper.DocAchievements.Declare();

        public override void OnLoadClass(bool isNew, string modId, CacheAttribute attr)
        {
            base.OnLoadClass(isNew, modId, attr);
            ModObj = this;
            DebugHelper.WriteLine($"DaoOfCreation-Version: {ModConst.DAO_OF_CREATION_VERSION}");
            LoadSettings(modId);
            //version of the error reports of the mod
            CrashReportHelper.SetModVersion(modId, ModConst.DAO_OF_CREATION_VERSION);
            //the forged arts of a unit in the shared battle power (ModLib 2.4.0 BattlePowerHelper: duels decided by power...)
            BattlePowerHelper.RegisterContributor("DaoOfCreation", Helper.ForgeFormula.BattlePowerOf);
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
