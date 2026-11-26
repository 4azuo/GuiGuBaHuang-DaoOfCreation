using ModLib.Helper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using ModLib.Object;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// The visual effects of the game for the Skill Forge: ModConf/skillforge_effectcatalog.json (ModLib EffectCatalog: names,
    /// notes, tags of the effect viewer), the tags of the skill icons; the effects a martial art can be made of.
    /// </summary>
    public static class EffectCatalogHelper
    {
        public const string CATALOG_FILE = "skillforge_effectcatalog.json";
        public const string ICON_TAGS_FILE = "skillforge_icontags.json";
        public static readonly string[] KINDS = EffectCatalog.KINDS;

        private static EffectCatalog _catalog;
        private static SkillIconTags _icons;

        /// <summary>The catalog of the mod (ModLib EffectCatalog, read at the first use).</summary>
        public static EffectCatalog Catalog => _catalog ?? (_catalog = new EffectCatalog(ModMain.ModObj.ModId, CATALOG_FILE));

        /// <summary>
        /// Tags of the skill icons (ModConf/skillforge_icontags.json, made by 3844723387/scripts/update-icon-tags.py from
        /// GuiGuBaHuang-ModLib/docs/GameAssets/SkillIcons/tags.json): page 4 of Dao Insight offers the icons suited to the effect.
        /// </summary>
        public static SkillIconTags Icons
        {
            get => _icons ?? (_icons = new SkillIconTags(ModMain.ModObj.ModId, ICON_TAGS_FILE));
            set => _icons = value;
        }

        /// <summary>Every effect of the catalog (empty when the file is missing or broken: logged).</summary>
        public static List<EffectCatalogItem> All => Catalog.All;

        /// <summary>The effect of a path ('/' or '\', any case); null when not in the catalog.</summary>
        public static EffectCatalogItem Find(string path) => Catalog.Find(path);

        /// <summary>Effects of a kind (null or empty: all) whose name, note, tags, elements, usages or skill ideas hold every word.</summary>
        public static List<EffectCatalogItem> Search(string kind, string text) => Catalog.Search(kind, text);

        /// <summary>Most share of the screen a forgeable effect covers.</summary>
        public const float MAX_COVERAGE = 0.35f;

        /// <summary>
        /// An effect a martial art can be made of: not a whole scene (Scenes), not a "huge" one, not one that covers more than
        /// MAX_COVERAGE of the screen (they would hide the battle).
        /// </summary>
        public static bool IsForgeable(EffectCatalogItem e) =>
            e != null && e.Kind != "Scenes" && e.Size != "huge" && e.Coverage <= MAX_COVERAGE && !IsBanned(e.Path);

        /// <summary>Effects found to be a unit of a skill when shown (this session, ModLib BattleEffectHelper): taken out of Dao Insight at once.</summary>
        public static HashSet<string> UnitEffects => ModLib.Helper.BattleEffectHelper.UnitEffects;

        /// <summary>An effect never offered: banned in the settings (SkillForge.BannedEffects) or found to be a unit of a skill.</summary>
        public static bool IsBanned(string path) =>
            !string.IsNullOrEmpty(path) && (UnitEffects.Contains(path) || (ForgeFormula.Cfg.BannedEffects?.Any(x => string.Equals(x, path, StringComparison.OrdinalIgnoreCase)) ?? false));

        /// <summary>How long the effect is shown in a battle (seconds): its measured duration, 2 s when looping/unknown.</summary>
        public static float GetEffectSec(EffectCatalogItem e) => e?.ShowSec() ?? 2f;
    }
}
