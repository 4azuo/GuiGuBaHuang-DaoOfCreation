using MOD_rLvJjS.Object;
using ModLib.Helper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// The visual effects of the game for the Skill Forge: ModConf/skillforge_effectcatalog.json (names, notes, tags of the
    /// effect viewer), read once; search by kind and words.
    /// </summary>
    public static class EffectCatalogHelper
    {
        public const string CATALOG_FILE = "skillforge_effectcatalog.json";
        public static readonly string[] KINDS = { "Skill", "Unit", "Scenes" };

        private static List<EffectCatalogItem> _all;

        /// <summary>Every effect of the catalog (empty when the file is missing or broken: logged).</summary>
        public static List<EffectCatalogItem> All
        {
            get
            {
                if (_all == null)
                {
                    try
                    {
                        _all = JsonConvert.DeserializeObject<List<EffectCatalogItem>>(ConfHelper.ReadConfData(ModMain.ModObj.ModId, CATALOG_FILE))
                            ?? new List<EffectCatalogItem>();
                    }
                    catch (Exception ex)
                    {
                        DebugHelper.WriteLine($"Skill Forge: cannot read {CATALOG_FILE}");
                        DebugHelper.WriteLine(ex);
                        _all = new List<EffectCatalogItem>();
                    }
                }
                return _all;
            }
        }

        private static Dictionary<string, EffectCatalogItem> _byPath;

        /// <summary>The effect of a path ('/' or '\', any case); null when not in the catalog.</summary>
        public static EffectCatalogItem Find(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (_byPath == null)
            {
                _byPath = new Dictionary<string, EffectCatalogItem>(StringComparer.OrdinalIgnoreCase);
                foreach (var e in All) _byPath[e.Path.Replace('/', '\\')] = e;
            }
            return _byPath.TryGetValue(path.Replace('/', '\\').Trim(), out var r) ? r : null;
        }

        /// <summary>
        /// Effects of a kind (null or empty: all) whose name, note, tags, elements, usages or skill ideas hold every word.
        /// </summary>
        public static List<EffectCatalogItem> Search(string kind, string text)
        {
            var words = (text ?? "").ToLowerInvariant().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            return All.Where(x => string.IsNullOrEmpty(kind) || x.Kind == kind)
                .Where(x => words.Length == 0 || words.All(w => Haystack(x).Contains(w)))
                .ToList();
        }

        private static string Haystack(EffectCatalogItem e)
        {
            return string.Join(" ", new[] { e.Name, e.Note }.Concat(e.Element).Concat(e.Usage).Concat(e.Tags).Concat(e.Ideas)).ToLowerInvariant();
        }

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
        public static float GetEffectSec(EffectCatalogItem e)
        {
            if (e == null || e.Loop || e.DurationMs <= 0) return 2f;
            return Math.Min(6f, Math.Max(0.5f, e.DurationMs / 1000f));
        }
    }
}
