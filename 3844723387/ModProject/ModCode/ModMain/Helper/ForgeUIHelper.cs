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

        /// <summary>
        /// Sets a block of text that starts at its top: a text with icons is shown by a TextMeshPro twin (TextIconHelper)
        /// cloned from a tooltip of the game, whose ContentSizeFitter shrinks it to its lines around the middle of the
        /// block; the fitter is turned off and the twin fills the block again (ModLib after 2.2.37 does it itself: see the backlog).
        /// </summary>
        public static void SetTop(ModLib.Object.UIItemText t, string text)
        {
            if (t == null) return;
            t.Set(text);
            try
            {
                var tw = TextIconHelper.GetTwin(t.Item);
                if (tw == null) return;
                foreach (var f in tw.GetComponents<UnityEngine.UI.ContentSizeFitter>()) f.enabled = false;
                var rt = tw.rectTransform;
                rt.anchorMin = UnityEngine.Vector2.zero;
                rt.anchorMax = UnityEngine.Vector2.one;
                rt.offsetMin = UnityEngine.Vector2.zero;
                rt.offsetMax = UnityEngine.Vector2.zero;
            }
            catch (System.Exception ex) { DebugHelper.WriteLine($"Dao Insight: text block: {ex.Message}"); }
        }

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
                case ForgePatternEnum.Trap: return "fengshui";
                case ForgePatternEnum.Field: return "fanwei";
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
        /// <summary>Name of a status / flaw / condition (texts of the mod).</summary>
        public static string StatusText(Enum.ForgeStatusEnum s) => GameTool.LS($"doc_skillforge_status_{s.ToString().ToLowerInvariant()}");
        public static string FlawText(Enum.ForgeFlawEnum f) => GameTool.LS($"doc_skillforge_flaw_{f.ToString().ToLowerInvariant()}");
        public static string ConditionText(Enum.ForgeConditionEnum c) => GameTool.LS($"doc_skillforge_cond_{c.ToString().ToLowerInvariant()}");

        /// <summary>Text icon of a status.</summary>
        public static string StatusIcon(Enum.ForgeStatusEnum s)
        {
            switch (s)
            {
                case Enum.ForgeStatusEnum.Burn: return "huolinggen";
                case Enum.ForgeStatusEnum.Poison: return "mulinggen";
                case Enum.ForgeStatusEnum.Bleed: return "jiankang";
                case Enum.ForgeStatusEnum.Chill:
                case Enum.ForgeStatusEnum.Freeze: return "shuilinggen";
                case Enum.ForgeStatusEnum.Paralyze: return "leilinggen";
                case Enum.ForgeStatusEnum.Knockback: return "fenglinggen";
                case Enum.ForgeStatusEnum.Stun:
                case Enum.ForgeStatusEnum.ArmorBreak: return "tulinggen";
                default: return "zhandouxiaoguo";
            }
        }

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
