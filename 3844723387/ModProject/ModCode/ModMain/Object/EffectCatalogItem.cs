using System.Collections.Generic;

namespace MOD_rLvJjS.Object
{
    /// <summary>
    /// One visual effect of the game in the Skill Forge catalog (ModConf/skillforge_effectcatalog.json, made by
    /// 3844723387/scripts/update-effect-catalog.py from GuiGuBaHuang-ModLib/docs/Effects).
    /// </summary>
    public class EffectCatalogItem
    {
        /// <summary>Skill, Unit or Scenes (folder Effect\Battle\&lt;Kind&gt;).</summary>
        public string Kind { get; set; }
        public string Name { get; set; }
        /// <summary>Resource path of the prefab ("Effect\Battle\Skill\Aixin").</summary>
        public string Path { get; set; }
        /// <summary>What it shows (English, from the effect viewer labels).</summary>
        public string Note { get; set; }
        public List<string> Element { get; set; } = new List<string>();
        public List<string> Usage { get; set; } = new List<string>();
        public List<string> Tags { get; set; } = new List<string>();
        /// <summary>Ideas of skills using the effect.</summary>
        public List<string> Ideas { get; set; } = new List<string>();
        /// <summary>How long it shows (-1: unknown or looping).</summary>
        public int DurationMs { get; set; } = -1;
        public bool Loop { get; set; }
        /// <summary>small, medium, large, huge (empty: unknown).</summary>
        public string Size { get; set; }
        /// <summary>Visible size in world units (0: unknown).</summary>
        public float Width { get; set; }
        public float Height { get; set; }
        /// <summary>Share of the screen the effect covers (0-1; -1: unknown).</summary>
        public float Coverage { get; set; } = -1;
    }
}
