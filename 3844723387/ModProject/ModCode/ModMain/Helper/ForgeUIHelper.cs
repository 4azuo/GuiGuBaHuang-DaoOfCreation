using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using ModLib.Object;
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

        /// <summary>An icon of the game in a text (ModLib TextIconHelper).</summary>
        public static string Icon(string name) => TextIconHelper.Icon(name);

        public static string Paint(string color, string text) => TextIconHelper.Paint(color, text);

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
                case ForgePatternEnum.Clone: return "zhaohuanwu";
                default: return "zhijieshanghai";
            }
        }

        /// <summary>A "?" button: the explanation of a subject (texts doc_help_xxx; the title: the subject's label).</summary>
        public static UIItemButton AddHelp(UICustomBase ui, string subject, float x, float y) =>
            ui.AddHelpButton(x, y, () => GameTool.LS($"doc_help_{subject.ToLowerInvariant()}_t"), () => GameTool.LS($"doc_help_{subject.ToLowerInvariant()}"));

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
                case "AngleDeg": return "mubiaogeshu";
                case "Speed": return "dandaosudu";
                case "Range": return "jituijuli";
                case "HomingDeg": return "qianyin";
                case "Scatter": return "mubiaogeshu";
                case "FuseMs": return "chixushijian";
                case "Pierce": return "jituiqiangdu";
                case "Radius": return "fanwei";
                case "Hits": return "diejiacengshu";
                case "IntervalMs": return "jinenglengque";
                default: return "jineng";
            }
        }

        /// <summary>Icon of the element of an effect (spiritual roots, weapon arts), else spirit power.</summary>
        /// <summary>Name of a status / flaw / condition (texts of the mod).</summary>
        public static string StatusText(Enum.ForgeStatusEnum s) => GameTool.LS($"doc_skillforge_status_{s.ToString().ToLowerInvariant()}");

        /// <summary>The status of a stage: its name, and what a Seal seals when it is not every art.</summary>
        public static string StatusText(Object.ForgeStage s) =>
            s == null ? "" : StatusText(s.Status) + (s.Status == Enum.ForgeStatusEnum.Seal && s.SealKind != Enum.ForgeSealEnum.All ? $" ({SealText(s.SealKind)})" : "");

        /// <summary>What a seal seals.</summary>
        public static string SealText(Enum.ForgeSealEnum k) => GameTool.LS($"doc_skillforge_seal_{k.ToString().ToLowerInvariant()}");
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
                case Enum.ForgeStatusEnum.Stun: return "tulinggen";
                case Enum.ForgeStatusEnum.ArmorBreak: return "fangyu";
                case Enum.ForgeStatusEnum.Weaken: return "gongji";
                case Enum.ForgeStatusEnum.Seal: return "jineng";
                case Enum.ForgeStatusEnum.Root: return "qianyin";
                default: return "zhandouxiaoguo";
            }
        }

        public static string ElementIcon(EffectCatalogItem e) => TextIconHelper.AttributeIcon(e?.Element?.FirstOrDefault(x => x != "none"));
    }
}
