using MOD_rLvJjS.Object;
using ModLib.Helper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// Tags of the skill icons of the game (ModConf/skillforge_icontags.json, made by 3844723387/scripts/update-icon-tags.py
    /// from GuiGuBaHuang-ModLib/docs/GameAssets/SkillIcons/tags.json): the elements / weapons each picture shows, in the
    /// words of the effect catalog. Page 4 of Dao Insight offers the icons suited to the effect of the martial art.
    /// </summary>
    public static class SkillIconHelper
    {
        public const string FILE = "skillforge_icontags.json";

        private static Dictionary<string, List<string>> _tags;

        public static Dictionary<string, List<string>> Tags
        {
            get
            {
                if (_tags == null)
                {
                    try { _tags = JsonConvert.DeserializeObject<Dictionary<string, List<string>>>(ConfHelper.ReadConfData(ModMain.ModObj.ModId, FILE)) ?? new Dictionary<string, List<string>>(); }
                    catch (Exception ex) { DebugHelper.WriteLine(ex); _tags = new Dictionary<string, List<string>>(); }
                }
                return _tags;
            }
            set => _tags = value;
        }

        /// <summary>Elements of an effect that an icon can show ("water" and "frost" are one look; "none" is no element).</summary>
        public static List<string> Wanted(EffectCatalogItem e)
        {
            var rs = (e?.Element ?? new List<string>()).Where(x => x != "none").ToList();
            if (rs.Contains("water") && !rs.Contains("frost")) rs.Add("frost");
            if (rs.Contains("frost") && !rs.Contains("water")) rs.Add("water");
            return rs;
        }

        /// <summary>How well an icon suits an effect: the tags they share (0: none).</summary>
        public static int Score(string icon, EffectCatalogItem e)
        {
            if (string.IsNullOrEmpty(icon) || !Tags.TryGetValue(icon, out var t)) return 0;
            var wanted = Wanted(e);
            return t.Count(wanted.Contains);
        }

        /// <summary>
        /// The bases whose icon suits the effect, the best first (<paramref name="iconOf"/>: base id -> icon name); all of them
        /// when none suits (an effect without element, or a kind without such icons).
        /// </summary>
        public static List<int> Suited(IList<int> bases, EffectCatalogItem e, Func<int, string> iconOf)
        {
            var scored = bases.Select(b => new { b, s = Score(iconOf(b), e) }).ToList();
            var best = scored.Where(x => x.s > 0).OrderByDescending(x => x.s).Select(x => x.b).ToList();
            return best.Count > 0 ? best : bases.ToList();
        }
    }
}
