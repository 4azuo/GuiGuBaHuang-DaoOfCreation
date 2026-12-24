using MOD_rLvJjS.Enum;
using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Object;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static MOD_rLvJjS.Helper.ForgeUIHelper;

namespace MOD_rLvJjS.Mod
{
    /// <summary>
    /// Mastery books (ForgeMastery): the levels the player studied, in order, each raising a limit of Dao Insight; sold in the
    /// cities (the first tiers) or left by bosses; their page in the window of the manuals.
    /// </summary>
    public partial class SkillForgeEvent
    {
        /// <summary>The level of each series the player studied.</summary>
        public Dictionary<string, int> Studied { get; set; } = new Dictionary<string, int>();
        /// <summary>A save of before the mastery books: the levels of the player's own arts were given.</summary>
        public bool MasteryReady { get; set; }

        /// <summary>Saves of before the mastery books keep the levels of the arts the player made.</summary>
        private void PrepareMastery()
        {
            if (MasteryReady) return;
            MasteryReady = true;
            foreach (var b in Books.Values.Where(x => x.CreatorId == PlayerId))
                foreach (var n in ForgeMastery.Needed(b.MartialType, b.Stages, b.Boosts, b.Trigger, b.TriggerCooldown))
                    if (!Studied.TryGetValue(n.Key, out var had) || had < n.Value) Studied[n.Key] = n.Value;
            if (Studied.Count > 0) DebugHelper.WriteLine($"Dao Insight: mastery of the arts of this save kept: {string.Join(", ", Studied.Select(x => $"{x.Key} {x.Value}"))}");
        }

        /// <summary>The level of the player in a series (the last one with UnlockAllForms).</summary>
        public int MasteryLevel(string series) => Cfg.UnlockAllForms ? ForgeMastery.Levels(series) : StudiedLevel(series);
        private int StudiedLevel(string series) => Studied.TryGetValue(series, out var level) ? level : 0;
        /// <summary>MasteryLevel of the player (0 out of a game).</summary>
        private static int LevelOf(string series) => Instance?.MasteryLevel(series) ?? 0;

        public static string SeriesName(string series) => GameTool.LS($"doc_mastery_{series.ToLowerInvariant()}");
        /// <summary>"Attack up II".</summary>
        public static string MasteryName(string series, int level) => $"{SeriesName(series)} {Roman(level)}";
        private static string Roman(int level) => new[] { "", "I", "II", "III", "IV", "V", "VI" }[Math.Max(0, Math.Min(6, level))];

        /// <summary>The limit of a level as text ("20%", "10 s").</summary>
        public static string LimitText(string series, int level)
        {
            var v = ForgeMastery.Shown(series, level);
            switch (series)
            {
                case ForgeMastery.STACK: return GameTool.LS(v > 0f ? "doc_skillforge_stance_stack" : "doc_skillforge_stance_renew");
                case ForgeMastery.DURATION:
                case ForgeMastery.COOLDOWN: return $"{v:0.#} s";
                case ForgeMastery.COUNT:
                case ForgeMastery.HITS: return v.ToString("0");
                case ForgeMastery.BOOSTS: return $"{v * 100f:0}%";
                default: return $"{v:0.#}%";
            }
        }

        /// <summary>Why the player's mastery does not allow this martial art (null: it does).</summary>
        public string MasteryError(int type, IEnumerable<ForgeStage> stages, ForgeBoosts boosts, ForgeTriggerEnum? trigger, float triggerCooldown)
        {
            var above = ForgeMastery.Needed(type, stages, boosts, trigger, triggerCooldown).Where(x => x.Value > MasteryLevel(x.Key)).ToList();
            return above.Count == 0 ? null : string.Join("\n", above.Select(x =>
                LocalTextHelper.LSF("doc_mastery_err", SeriesName(x.Key), LimitText(x.Key, MasteryLevel(x.Key)), MasteryName(x.Key, x.Value))));
        }

        // ------------------------------------------------------------------ study

        public static bool CanStudyMastery(string series, int level) => ForgeMastery.CanStudy(series, level, Talent(g.world.playerUnit), g.world.playerUnit?.GetGradeLvl() ?? 1);

        /// <summary>A mastery book of the bag studied: the level reached, the item used. False: not in the bag, known, the level
        /// before it not studied, not enough insight / realm.</summary>
        public bool StudyMastery(int itemId, bool tell = true)
        {
            var w = g.world.playerUnit;
            var of = ForgeMastery.Of(itemId);
            if (of == null || w == null || w.GetUnitPropCount(itemId) <= 0) return false;
            var book = of.Value;
            var name = MasteryName(book.Series, book.Level);
            var level = StudiedLevel(book.Series);
            var why = level >= book.Level ? LocalTextHelper.LSF("doc_form_known", name)
                : level < book.Level - 1 ? LocalTextHelper.LSF("doc_mastery_order", MasteryName(book.Series, level + 1))
                : !CanStudyMastery(book.Series, book.Level) ? LocalTextHelper.LSF("doc_form_cannot", name, LocalTextHelper.LSF("doc_form_needs", ForgeMastery.InsightFor(book.Series, book.Level), ForgeMastery.RealmFor(book.Series, book.Level)))
                : null;
            if (why != null)
            {
                if (tell) UITipItem.AddTip(why);
                return false;
            }
            w.RemoveUnitProp(itemId, 1);
            Studied[book.Series] = book.Level;
            if (tell) UITipItem.AddTip(LocalTextHelper.LSF("doc_form_learnt", name));
            DebugHelper.WriteLine($"Dao Insight: mastery {book.Series} {book.Level} learnt");
            return true;
        }

        /// <summary>The mastery books of the bag the player can study, studied in order; their names.</summary>
        private List<string> StudyMasteryOfBag()
        {
            var rs = new List<string>();
            foreach (var s in ForgeMastery.KEYS)
                while (StudyMastery(ForgeMastery.ItemOf(s, StudiedLevel(s) + 1), false)) rs.Add(MasteryName(s, StudiedLevel(s)));
            return rs;
        }

        // ------------------------------------------------------------------ where they come from

        /// <summary>The last mastery book a boss left (tests).</summary>
        public static (string Series, int Level)? LastMastery { get; private set; }

        /// <summary>A boss of a realm killed by the player's side: maybe the next book of a series (chance: MasteryBossChance when not given).</summary>
        public (string Series, int Level)? DropMastery(int bossGrade, float? chance = null)
        {
            if (Cfg.UnlockAllForms || _random.NextDouble() >= (chance ?? Cfg.MasteryBossChance)) return null;
            var w = g.world.playerUnit;
            var book = ForgeMastery.Draw(_random, bossGrade, StudiedLevel, (s, l) => w.GetUnitPropCount(ForgeMastery.ItemOf(s, l)) > 0);
            if (book == null) return null;
            w.AddUnitProp(ForgeMastery.ItemOf(book.Value.Series, book.Value.Level), 1);
            LastMastery = book;
            UITipItem.AddTip(LocalTextHelper.LSF("doc_form_dropped", MasteryName(book.Value.Series, book.Value.Level)));
            return book;
        }

        /// <summary>The mastery books the shop sells now (tests).</summary>
        public static List<(string Series, int Level)> ShopMastery { get; private set; } = new List<(string, int)>();

        public static bool CanBuyMastery(string series, int level) => Instance != null && !Cfg.UnlockAllForms && ForgeMastery.IsSold(series, level)
            && Instance.StudiedLevel(series) == level - 1 && ForgeMastery.ItemOf(series, level) > 0
            && g.world.playerUnit.GetUnitPropCount(ForgeMastery.ItemOf(series, level)) == 0 && g.world.playerUnit.GetUnitMoney() >= ForgeMastery.PriceOf(series, level);

        /// <summary>A mastery book bought: paid, in the bag.</summary>
        public static bool BuyMastery(string series, int level)
        {
            if (!CanBuyMastery(series, level)) return false;
            g.world.playerUnit.AddUnitMoney(-ForgeMastery.PriceOf(series, level));
            g.world.playerUnit.AddUnitProp(ForgeMastery.ItemOf(series, level), 1);
            UITipItem.AddTip(LocalTextHelper.LSF("doc_form_bought", MasteryName(series, level)));
            return true;
        }

        /// <summary>The rows of the mastery books in the shop of a city; returns the y under them.</summary>
        private static float AddMasteryRows(UICustom1 ui, MapBuildTown town, float left, float y)
        {
            ShopMastery = Cfg.UnlockAllForms ? new List<(string, int)>() : ForgeMastery.Stock(town.buildData.id, Year, Cfg.MasteryStock, Instance.StudiedLevel);
            foreach (var book in ShopMastery)
            {
                var (s, l) = book;
                var name = ui.AddText(left + 170f, y, MasteryName(s, l));
                name.Align(TextAnchor.MiddleLeft).Format(Color.black, 16, FontStyle.Bold);
                name.Item.Size(340f, 34f);
                var desc = ui.AddText(left + 560f, y, $"{LocalTextHelper.LSF("doc_mastery_next", l, LimitText(s, l))} ({LocalTextHelper.LSF("doc_form_needs", ForgeMastery.InsightFor(s, l), ForgeMastery.RealmFor(s, l))})");
                desc.Align(TextAnchor.MiddleLeft).Format(new Color(0.35f, 0.24f, 0.13f), 14);
                desc.Item.Size(420f, 44f);
                var buy = ui.AddButton(left + 900f, y, () => BuyMastery(s, l), "").Size(200f, 38f).Align(TextAnchor.MiddleCenter);
                buy.SetWork(new UIItemWork
                {
                    UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => ((UIItemButton)x).Set(Instance.StudiedLevel(s) >= l ? GameTool.LS("doc_form_shop_known") : $"{ForgeMastery.PriceOf(s, l):#,##0}")),
                    EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => CanBuyMastery(s, l)),
                });
                _shopButtons.Add(buy);
                y -= 52f;
            }
            return y;
        }

        // ------------------------------------------------------------------ page of the window of the manuals

        /// <summary>The mastery books studied from the bag when the window opened (names).</summary>
        public static List<string> MasteryLearntNow { get; private set; } = new List<string>();
        /// <summary>The text of each card (series -> lines, tests).</summary>
        public static Dictionary<string, string> MasteryCards { get; } = new Dictionary<string, string>();

        /// <summary>A card each series: its level and limit, what the next book gives, what its study needs, where it is found.</summary>
        private static void FillMasteryPage(UICustom1 ui)
        {
            var w = g.world.playerUnit;
            var dy = PanelKit.Dy(ui);
            var left = PanelKit.Left(ui) + 20f;
            var width = PanelKit.Right(ui) - PanelKit.Left(ui) - 40f;
            var y = PanelKit.Top(ui) - dy * 0.55f;
            PanelKit.Center(ui, left + width / 2f, y, GameTool.LS("doc_mastery_src"), PanelKit.GOLD, 13, FontStyle.Bold);
            y -= dy * 0.8f;
            if (MasteryLearntNow.Count > 0)
            {
                PanelKit.Center(ui, left + width / 2f, y, LocalTextHelper.LSF("doc_manuals_learnt_now", string.Join(", ", MasteryLearntNow)), PanelKit.GOOD, 13, FontStyle.Bold);
                y -= dy * 0.8f;
            }
            var step = dy * 0.72f;
            var ch = step * 4.9f;
            const int cols = 3;
            var pos = UIPanelHelper.Grid(ForgeMastery.KEYS.Length, cols, left, y, width, ch, 8f, out var cw);
            for (var i = 0; i < ForgeMastery.KEYS.Length; i++)
            {
                var s = ForgeMastery.KEYS[i];
                var level = LevelOf(s);
                var top = ForgeMastery.Levels(s);
                var next = level + 1;
                var done = level >= top;
                var inBag = !done && w != null && w.GetUnitPropCount(ForgeMastery.ItemOf(s, next)) > 0;
                var cx = pos[i].x;
                var ly = pos[i].y - step * 0.6f;
                var textW = cw - 16f;
                PanelKit.Box(ui, cx, pos[i].y, cw, ch, done ? PanelKit.CARD_ON : level > 0 || inBag ? PanelKit.CARD : PanelKit.CARD_OFF);
                var title = $"{PanelKit.I(SeriesIcon(s))}{SeriesName(s)}";
                var state = done ? GameTool.LS("doc_mastery_done") : inBag ? GameTool.LS("doc_manuals_state_bag") : $"{level}/{top}";
                Fit(PanelKit.Text(ui, cx + 8f, ly, title, done ? PanelKit.TITLE : PanelKit.TEXT, 14, FontStyle.Bold), textW * 0.68f);
                PanelKit.RightText(ui, cx + cw - 8f, ly, state, done ? PanelKit.GOOD : inBag ? PanelKit.GOLD : PanelKit.GREY, 12, FontStyle.Bold);
                var lines = new List<string> { title, state };
                void Add(string text, Color color, FontStyle style = FontStyle.Normal)
                {
                    ly -= step;
                    Fit(PanelKit.Text(ui, cx + 8f, ly, text, color, 12, style), textW);
                    lines.Add(text);
                }
                Add(LocalTextHelper.LSF("doc_mastery_level", level, top, LimitText(s, level)), PanelKit.TEXT);
                if (!done)
                {
                    Add(LocalTextHelper.LSF("doc_mastery_next", next, LimitText(s, next)), PanelKit.TITLE);
                    Add(StudyNeedsText(ForgeMastery.InsightFor(s, next), ForgeMastery.RealmFor(s, next), w), PanelKit.TEXT);
                    Add(LocalTextHelper.LSF(ForgeMastery.IsSold(s, next) ? "doc_manuals_where_city" : "doc_manuals_where_boss", ForgeMastery.RealmFor(s, next), MAX_GRADE), PanelKit.NOTE, FontStyle.Italic);
                }
                MasteryCards[s] = string.Join(" | ", lines.Select(x => System.Text.RegularExpressions.Regex.Replace(x, "<[^>]+>", "").Trim()));
            }
        }

        private static string SeriesIcon(string series)
        {
            switch (series)
            {
                case ForgeMastery.ATTACK: return ParamIcon("AttackPercent");
                case ForgeMastery.DEFENSE: return ParamIcon("DefensePercent");
                case ForgeMastery.RESIST: return ParamIcon("ResistPercent");
                case ForgeMastery.HEAL: return ParamIcon("HealPercent");
                case ForgeMastery.DURATION: return ParamIcon("LifeMs");
                case ForgeMastery.STACK: return "diejiacengshu";
                case ForgeMastery.COOLDOWN: return "jinenglengque";
                case ForgeMastery.COUNT: return ParamIcon("Count");
                case ForgeMastery.HITS: return ParamIcon("Hits");
                case ForgeMastery.STATUS: return "gailv";
                default: return "shanghaiweili";
            }
        }

        // ------------------------------------------------------------------ limits of the window of Dao Insight

        /// <summary>The most of a number of the draft the player's mastery allows.</summary>
        private static float ParamMost(string key) => ForgeMastery.ParamLimit(key, Draft.Pattern, LevelOf);
        private static float BoostMost(string key) => ForgeMastery.BoostLimit(key, LevelOf(ForgeMastery.BOOSTS));
        private static int StatusChanceMost => (int)Math.Min(100f, ForgeMastery.Limit(ForgeMastery.STATUS, LevelOf(ForgeMastery.STATUS)));
        private static float CooldownLeast => Math.Max(1f, ForgeMastery.Limit(ForgeMastery.COOLDOWN, LevelOf(ForgeMastery.COOLDOWN)));

        /// <summary>The end of a slider: the limit of the mastery, or the value of a draft made above it (told by DraftError).</summary>
        private static void LimitSlider(ParamRow row, float max, float most, float value) => row.Slider.SetMax(Math.Min(max, Math.Max(most, value)));

        /// <summary>" (max)" after a number at the limit of the mastery (a book raises it).</summary>
        private static string MostMark(float value, float most, float max) => most < max - 0.005f && value >= most - 0.005f ? $" {GameTool.LS("doc_mastery_max")}" : "";
    }
}
