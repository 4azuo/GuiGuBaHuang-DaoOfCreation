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
            LoadSettings(ModId);
        }

        public override void OnLoadClass(bool isNew, string modId, CacheAttribute attr)
        {
            base.OnLoadClass(isNew, modId, attr);
            ModObj = this;
            LoadSettings(modId);
            DebugHelper.WriteLine($"DaoOfCreation-Version: {ModConst.DAO_OF_CREATION_VERSION}");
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
