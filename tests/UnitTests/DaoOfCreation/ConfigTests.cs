using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_rLvJjS;
using MOD_rLvJjS.AutoTest;
using ModLib.AutoTest;
using MOD_rLvJjS.Object;
using ModLib.Attributes;
using ModLib.Helper;
using ModLib.Mod;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace UnitTests.DaoOfCreation
{
    /// <summary>
    /// Static checks of the Dao of Creation configs and code/config consistency (catch broken JSON, unknown event ids,
    /// missing LocalText keys and scenario id mismatches before starting the game).
    /// </summary>
    [TestClass]
    public class ConfigTests
    {
        private static string ModConf => TestSetup.Repo("3844723387", "ModProject", "ModConf");
        private static string ModCode => TestSetup.Repo("3844723387", "ModProject", "ModCode", "ModMain");
        /// <summary>
        /// The ModLib mod (ModConf, SampleConfs) as installed from the Steam Workshop (3385996759):
        /// &lt;steamapps&gt;/workshop/content/1468810/3385996759, found from &lt;steamapps&gt;/common/&lt;game&gt;/MelonLoader/Managed.
        /// </summary>
        private static string ModLibProject(params string[] parts)
        {
            var steamApps = Path.GetFullPath(Path.Combine(TestSetup.GameManaged, "..", "..", "..", ".."));
            return Path.Combine(new[] { steamApps, "workshop", "content", "1468810", "3385996759" }.Concat(parts).ToArray());
        }
        private static Assembly Mod => typeof(ModMain).Assembly;

        private static List<(Type Type, CacheAttribute Attr)> CacheTypes() =>
            Mod.GetLoadableTypes().Where(t => t.IsClass && typeof(ModEvent).IsAssignableFrom(t))
                .Select(t => (t, t.GetCustomAttribute<CacheAttribute>())).Where(x => x.Item2 != null).ToList();

        [TestMethod, Description("Every JSON file under 3844723387/ModProject/ModConf parses")]
        public void AllModConfJson_AreValid()
        {
            var files = Directory.GetFiles(ModConf, "*.json", SearchOption.AllDirectories);
            var errors = new List<string>();
            foreach (var f in files)
            {
                try { JToken.Parse(File.ReadAllText(f)); }
                catch (Exception ex) { errors.Add($"{f.Substring(ModConf.Length + 1)}: {ex.Message}"); }
            }
            Check.None(errors, "invalid JSON files", files.Length);
        }

        [TestMethod, Description("mod_configs.json sections/keys = ModStts properties (no typo, nothing missing)")]
        public void ModConfigs_SectionsMatchModStts()
        {
            var json = JObject.Parse(File.ReadAllText(Path.Combine(ModConf, "mod_configs.json")));
            var props = typeof(ModStts).GetProperties().ToDictionary(p => p.Name, p => p);
            var unknown = json.Properties().Select(p => p.Name).Where(n => !n.StartsWith("__") && !props.ContainsKey(n)).ToList();   // "__xxx" = editor metadata
            var missing = props.Keys.Where(n => json[n] == null).ToList();
            Check.Info($"{json.Properties().Count()} sections in mod_configs.json, {props.Count} properties in ModStts");
            Check.None(unknown, "sections not in ModStts");
            Check.None(missing, "ModStts sections missing in mod_configs.json");
            var errors = new List<string>();
            foreach (var section in json.Properties().Where(p => p.Value is JObject && props.ContainsKey(p.Name)))
            {
                var names = props[section.Name].PropertyType.GetProperties().Select(p => p.Name).ToList();
                errors.AddRange(((JObject)section.Value).Properties().Where(p => !p.Name.StartsWith("__") && !names.Contains(p.Name)).Select(p => $"{section.Name}.{p.Name}"));
            }
            Check.None(errors, "keys ignored by ModStts (typo?)");
        }

        [TestMethod, Description("Every [Cache] id of the Dao of Creation events is unique and prefixed DOC_ (the cache ids are shared by all mods: Taoist has its own AutoTestEvent, UITitleScreenEvent...)")]
        public void CacheIds_AreUniqueAndPrefixed()
        {
            var types = CacheTypes();
            var dups = types.GroupBy(x => x.Attr.CacheId).Where(g => g.Count() > 1).Select(g => $"{g.Key}: {string.Join(", ", g.Select(x => x.Type.Name))}").ToList();
            Check.None(dups, "duplicated cache ids", types.Count);
            var notPrefixed = types.Where(x => !typeof(ModChild).IsAssignableFrom(x.Type) && !x.Attr.CacheId.StartsWith("DOC_")).Select(x => $"{x.Type.Name}: {x.Attr.CacheId}").ToList();
            Check.None(notPrefixed, "event cache ids without the DOC_ prefix");
        }

        [TestMethod, Description("_EventOrderIndex.json: every id is an event, every event has an order, orders > 0")]
        public void EventOrderIndex_MatchesEvents()
        {
            var order = JsonConvert.DeserializeObject<Dictionary<string, int>>(File.ReadAllText(Path.Combine(ModConf, "_EventOrderIndex.json")));
            var ids = CacheTypes().Where(x => !typeof(ModChild).IsAssignableFrom(x.Type)).Select(x => x.Attr.CacheId).ToList();
            var knownNotOrdered = KnownIssues.EventsWithoutOrder;
            Check.Info($"{order.Count} ids in _EventOrderIndex.json, {ids.Count} events");
            Check.None(order.Keys.Where(k => !ids.Contains(k)).ToList(), "ids in _EventOrderIndex.json without event");
            Check.None(ids.Where(i => !order.ContainsKey(i) && !knownNotOrdered.Contains(i)).ToList(), "events without order (get 9000+)");
            Check.True(order.Values.All(v => v > 0), "order index > 0", $"min {order.Values.Min()}, max {order.Values.Max()}");
        }

        [TestMethod, Description("Every GameTool.LS(\"key\") / ModTextHelper.LSF(\"key\") literal in the code exists in *localText.json (mod, ModLib or game)")]
        public void LocalTextKeys_UsedInCode_Exist()
        {
            var keys = new HashSet<string>();
            var libConf = ModLibProject("ModProject", "ModConf");
            var gameTexts = ModLibProject("SampleConfs", "LocalText.json");
            Check.True(Directory.Exists(libConf) && File.Exists(gameTexts), "ModLib (Workshop 3385996759) installed: its texts and the game's texts are checked too", libConf);
            foreach (var f in Directory.GetFiles(ModConf, "*localText.json", SearchOption.TopDirectoryOnly)
                         .Concat(Directory.Exists(libConf) ? Directory.GetFiles(libConf, "*localText.json", SearchOption.TopDirectoryOnly) : new string[0]))
                foreach (var t in JArray.Parse(File.ReadAllText(f)))
                    keys.Add((string)t["key"]);
            // the game's own texts (e.g. common_queding "OK"): SampleConfs/LocalText.json of the ModLib mod
            if (File.Exists(gameTexts))
                foreach (var t in JArray.Parse(File.ReadAllText(gameTexts)))
                    keys.Add((string)t["key"]);
            var used = Directory.GetFiles(ModCode, "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
                .SelectMany(f => File.ReadAllLines(f).Where(l => !l.TrimStart().StartsWith("//"))
                    .SelectMany(l => Regex.Matches(l, @"(?:GameTool\.LS|ModTextHelper\.LSF)\(""([^""{}]+)""").Cast<Match>().Select(m => (File: Path.GetFileName(f), Key: m.Groups[1].Value))))
                .ToList();
            Check.Info($"{keys.Count} LocalText keys, {used.Select(x => x.Key).Distinct().Count()} distinct keys used in code");
            var missing = used.Where(x => !keys.Contains(x.Key)).Select(x => $"{x.File}: {x.Key}").Distinct()
                .Where(x => !KnownIssues.MissingLocalTextKeys.Contains(x)).ToList();
            Check.None(missing, "keys missing in *localText.json");
        }

        [TestMethod, Description("LocalText ids and keys are unique across all *localText.json files; every locale file has the ids/keys of the main files")]
        public void LocalTextIds_AreUnique()
        {
            var all = Directory.GetFiles(ModConf, "*localText.json", SearchOption.TopDirectoryOnly)
                .SelectMany(f => JArray.Parse(File.ReadAllText(f)).Select(t => (File: Path.GetFileName(f), Id: (string)t["id"], Key: (string)t["key"])))
                .ToList();
            var dupIds = all.GroupBy(x => x.Id).Where(g => g.Count() > 1).Select(g => $"id {g.Key}: {string.Join(", ", g.Select(x => $"{x.File}/{x.Key}"))}").ToList();
            var dupKeys = all.GroupBy(x => x.Key).Where(g => g.Count() > 1).Select(g => $"key {g.Key}: {string.Join(", ", g.Select(x => x.File))}").ToList();
            Check.None(dupIds.Concat(dupKeys).ToList(), "duplicated LocalText ids/keys", all.Count);
            var main = new HashSet<string>(all.Select(x => $"{x.Id}|{x.Key}"));
            var unknown = Directory.GetDirectories(ModConf)
                .SelectMany(d => Directory.GetFiles(d, "*localText.json").SelectMany(f => JArray.Parse(File.ReadAllText(f))
                    .Select(t => $"{(string)t["id"]}|{(string)t["key"]}").Where(k => !main.Contains(k)).Select(k => $"{Path.GetFileName(d)}/{Path.GetFileName(f)}: {k}")))
                .ToList();
            Check.None(unknown, "locale texts whose id/key is not in the main files");
        }

        [TestMethod, Description("tests/scenarios.json auto/watch ids = scenario classes (AutoTest/Scenarios); kinds and triggers match")]
        public void Scenarios_JsonMatchesScenarioClasses()
        {
            var defs = JObject.Parse(File.ReadAllText(TestSetup.Repo("3844723387", "tests", "scenarios.json")))["scenarios"]
                .Select(x => (Id: (string)x["id"], Kind: (string)x["kind"])).ToList();
            Check.Eq(defs.Count, defs.Select(x => x.Id).Distinct().Count(), "scenario ids are unique (distinct count = count)");
            // Create() of every definition must not touch game (Il2Cpp) types: it runs before the steps
            var failed = new List<string>();
            foreach (var t in typeof(AutoTestScenarios).Assembly.GetLoadableTypes().Where(t => t.IsClass && !t.IsAbstract && typeof(IScenarioDefinition).IsAssignableFrom(t)))
            {
                try { ((IScenarioDefinition)Activator.CreateInstance(t)).Create(); }
                catch (Exception ex) { failed.Add($"{t.Name}.Create(): {ex.GetType().Name}: {ex.Message}"); }
            }
            Check.None(failed, "scenario definitions whose Create() fails outside the game");
            var scenarios = AutoTestScenarios.Create();   // also checks class Id == scenario Id and no duplicates
            var codeIds = scenarios.Select(x => x.Id).ToList();
            var jsonAuto = defs.Where(x => x.Kind != "manual").Select(x => x.Id).ToList();
            Check.Info($"scenarios.json: {defs.Count} ids ({jsonAuto.Count} auto/watch, {defs.Count - jsonAuto.Count} manual); classes: {codeIds.Count}; run order: {string.Join(" ", codeIds)}");
            Check.SetEq(jsonAuto, codeIds, "auto/watch ids in scenarios.json = scenario classes");
            foreach (var s in scenarios)
            {
                Assert.IsTrue(s.Steps.Count > 0, $"{s.Id} has steps");
                var kind = defs.First(x => x.Id == s.Id).Kind;
                Assert.AreEqual(kind == "watch", s.Kind == ScenarioKind.Watch, $"{s.Id} kind");
                Assert.AreEqual(kind == "tool", s.Kind == ScenarioKind.Tool, $"{s.Id} kind (tool)");
                Assert.AreEqual(kind == "watch", s.Trigger != null, $"{s.Id} trigger");
            }
        }

        [TestMethod, Description("The effects and the skill icons have only the 12 attributes of the game (blade, spear, sword, fist, palm, finger, fire, frost, thunder, wind, earth, wood); each attribute has its statuses")]
        public void Effects_OnlyGameAttributes()
        {
            var game = new HashSet<string> { "blade", "spear", "sword", "fist", "palm", "finger", "fire", "frost", "thunder", "wind", "earth", "wood" };
            var problems = new List<string>();
            var effects = JArray.Parse(File.ReadAllText(Path.Combine(ModConf, "skillforge_effectcatalog.json")));
            foreach (var e in effects)
                foreach (var el in e["Element"] ?? new JArray())
                    if (!game.Contains((string)el)) problems.Add($"{e["Path"]}: {el}");
            var icons = JObject.Parse(File.ReadAllText(Path.Combine(ModConf, "skillforge_icontags.json")));
            foreach (var p in icons.Properties())
                foreach (var t in p.Value)
                    if (!game.Contains((string)t)) problems.Add($"icon {p.Name}: {t}");
            foreach (var g in game)
                if (!MOD_rLvJjS.Helper.ForgeFormula.STATUS_OF.ContainsKey(g)) problems.Add($"{g}: no status");
            Check.None(problems, "attributes of the effects and icons", effects.Count);
        }

        [TestMethod, Description("doc_options.json (options of the player, Taoist S&M Configs): every Key a property of ModStts, its default within its bounds, its texts in localText; ModOptionsHelper applies the values within the bounds")]
        public void Options_SchemaMatchesSettings()
        {
            var schema = ModOptionsHelper.ParseSchema(File.ReadAllText(Path.Combine(ModConf, "doc_options.json")));
            Check.True(schema != null && schema.Options.Count > 0, "options listed");
            var texts = new HashSet<string>(Directory.GetFiles(ModConf, "*localText.json").SelectMany(f => JArray.Parse(File.ReadAllText(f)).Select(x => (string)x["key"])));
            var problems = new List<string>();
            var settings = new ModStts();
            var current = ModOptionsHelper.Current(settings, schema);
            foreach (var o in schema.Options)
            {
                if (!current.TryGetValue(o.Key, out var v) || v == null) { problems.Add($"{o.Key}: not a setting"); continue; }
                var d = Convert.ToDouble(typeof(ModStts).GetProperty("SkillForge").GetValue(settings).GetType().GetProperty(o.Key.Split('.')[1])?.GetValue(settings.SkillForge) ?? double.NaN);
                if (d < o.Min || d > o.Max) problems.Add($"{o.Key}: default {d} out of {o.Min}..{o.Max}");
                foreach (var k in new[] { o.Label, o.Desc, o.Group }.Where(x => x != null))
                    if (!texts.Contains(k)) problems.Add($"{o.Key}: text {k} missing");
            }
            foreach (var k in new[] { schema.Title, schema.Note })
                if (!texts.Contains(k)) problems.Add($"text {k} missing");
            Check.None(problems, "options of doc_options.json", schema.Options.Count);

            // applied within the bounds; a value not set keeps the setting; unknown keys ignored
            var values = ModOptionsHelper.ParseValues("{ \"SkillForge.DamageSkillRight\": 9.0, \"SkillForge.MaxDrafts\": 3.4, \"Unknown.Key\": 1 }");
            var s2 = new ModStts();
            var keep = s2.SkillForge.DamageUltimate;
            Check.Eq(2, ModOptionsHelper.Apply(s2, schema, values), 0, "two options set");
            var max = schema.Options.First(x => x.Key == "SkillForge.DamageSkillRight").Max;
            Check.Eq(max, s2.SkillForge.DamageSkillRight, 0.0001, "a value above the bound: the bound");
            Check.Eq(3, s2.SkillForge.MaxDrafts, 0, "an int rounded");
            Check.Eq(keep, s2.SkillForge.DamageUltimate, 0.0001, "not in the values: unchanged");
        }
    }
}
