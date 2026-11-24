using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using System.Linq;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// Look of the Dao Insight / Arts Fusion windows: text icons of the game (TextIconHelper: a sprite of the game's
    /// TextMeshPro asset, see GuiGuBaHuang-ModLib/docs/GameAssets/TextIcons) for kinds, elements, numbers; colours.
    /// </summary>
    public static class ForgeUIHelper
    {
        public const string TITLE = "#7a1f1f";
        public const string LABEL = "#5a3d22";
        public const string GOOD = "#2f6b2f";
        public const string BAD = "#a02020";
        public const string GOLD = "#9a6a12";

        /// <summary>An icon of the game in a text.</summary>
        public static string Icon(string name) => TextIconHelper.ToSprites($"[icon:{name}]");

        public static string Paint(string color, string text) => $"<color={color}>{text}</color>";

        /// <summary>A title line: icon + bold coloured text.</summary>
        public static string Title(string icon, string text) => $"{Icon(icon)} <b>{Paint(TITLE, text)}</b>";

        /// <summary>"icon label: value".</summary>
        public static string Line(string icon, string label, object value) => $"{Icon(icon)} {Paint(LABEL, label)} <b>{value}</b>";

        public static string TypeIcon(int type)
        {
            switch (type)
            {
                case ForgeFormula.SKILL_RIGHT: return "lingli";
                case ForgeFormula.STEP: return "yisu";
                case ForgeFormula.ULTIMATE: return "kuangcai";
                case ForgeFormula.ABILITY: return "huxin";
                default: return "gongji";
            }
        }

        public static string PatternIcon(ForgePatternEnum p)
        {
            switch (p)
            {
                case ForgePatternEnum.Projectile: return "dandaoshuliang";
                case ForgePatternEnum.Rain: return "mubiaogeshu";
                case ForgePatternEnum.Area: return "hudun";
                default: return "zhijieshanghai";
            }
        }

        /// <summary>Icon of a number of a stage (page 2).</summary>
        public static string ParamIcon(string key)
        {
            switch (key)
            {
                case "DelayMs": return "gongsu";
                case "Scale": return "fanwei";
                case "LifeMs": return "chixushijian";
                case "Count": return "dandaoshuliang";
                case "SpreadDeg": return "mubiaogeshu";
                case "Speed": return "dandaosudu";
                case "Range": return "jituijuli";
                case "Radius": return "fanwei";
                case "Hits": return "diejiacengshu";
                case "IntervalMs": return "jinenglengque";
                default: return "jineng";
            }
        }

        /// <summary>Icon of the element of an effect (spiritual roots, weapon arts), else spirit power.</summary>
        public static string ElementIcon(EffectCatalogItem e)
        {
            var el = e?.Element?.FirstOrDefault(x => x != "none") ?? "none";
            switch (el)
            {
                case "fire": return "huolinggen";
                case "frost": case "water": return "shuilinggen";
                case "thunder": return "leilinggen";
                case "wind": return "fenglinggen";
                case "earth": return "tulinggen";
                case "wood": return "mulinggen";
                case "sword": return "jianfa";
                case "blade": return "daofa";
                case "spear": return "qiangfa";
                case "fist": return "quanfa";
                case "palm": return "zhangfa";
                case "finger": return "zhifa";
                default: return "lingli";
            }
        }
    }
}
