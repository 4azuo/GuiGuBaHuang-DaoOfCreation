using MOD_rLvJjS.Enum;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace MOD_rLvJjS.Object
{
    /// <summary>
    /// A martial art saved before it is created (Dao Insight, page 4 "Save draft"; most SkillForge.MaxDrafts), loaded
    /// back on page 2 with all its settings. Also the structure of an NPC's forged art noted when it hit the player
    /// (FromNpc): its effect may still be unknown to the player.
    /// </summary>
    public class ForgeDraft
    {
        /// <summary>Kind (MartialType value), the stage (effect, pattern, numbers, status), the options.</summary>
        public int MartialType { get; set; }
        public ForgeStage Stage { get; set; }
        public ForgeBoosts Boosts { get; set; } = new ForgeBoosts();
        public List<ForgeFlawEnum> Flaws { get; set; } = new List<ForgeFlawEnum>();
        public ForgeTriggerEnum Trigger { get; set; }
        public int TriggerChance { get; set; } = 100;
        public float TriggerCooldown { get; set; } = 5f;
        public int TriggerValue { get; set; }
        /// <summary>Base martial art chosen for the icon (0: random), name, description.</summary>
        public int BaseId { get; set; }
        public string Name { get; set; }
        public string Desc { get; set; }
        /// <summary>Noted from an NPC's forged art (its creator's name).</summary>
        public bool FromNpc { get; set; }
        public string Source { get; set; }
        /// <summary>When it was saved (game date text).</summary>
        public string SavedAt { get; set; }

        public ForgeDraft Clone()
        {
            var d = (ForgeDraft)MemberwiseClone();
            d.Stage = Stage?.Clone();
            d.Boosts = (Boosts ?? new ForgeBoosts()).Clone();
            d.Flaws = (Flaws ?? new List<ForgeFlawEnum>()).ToList();
            return d;
        }

        /// <summary>Prefix of a draft code (version of its format).</summary>
        public const string CODE_PREFIX = "DOC1:";

        /// <summary>
        /// The draft as a text a player can share (Dao Insight, page 1: "Copy code"): CODE_PREFIX + base64 of the gzip of
        /// its JSON, without where it comes from (FromNpc, Source, SavedAt).
        /// </summary>
        public string ToCode()
        {
            var d = Clone();
            d.FromNpc = false;
            d.Source = null;
            d.SavedAt = null;
            var json = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(d, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }));
            using (var ms = new MemoryStream())
            {
                using (var gz = new GZipStream(ms, CompressionLevel.Optimal, true)) gz.Write(json, 0, json.Length);
                return CODE_PREFIX + Convert.ToBase64String(ms.ToArray());
            }
        }

        /// <summary>A draft read from a code of ToCode (spaces and line breaks ignored); null: not a draft code.</summary>
        public static ForgeDraft FromCode(string code)
        {
            try
            {
                var s = new string((code ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray());
                var at = s.IndexOf(CODE_PREFIX, StringComparison.Ordinal);
                if (at < 0) return null;
                var bytes = Convert.FromBase64String(s.Substring(at + CODE_PREFIX.Length));
                using (var gz = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress))
                using (var r = new StreamReader(gz, Encoding.UTF8))
                {
                    var d = JsonConvert.DeserializeObject<ForgeDraft>(r.ReadToEnd());
                    if (d?.Stage == null || string.IsNullOrEmpty(d.Stage.EffectPath)) return null;
                    d.FromNpc = false;
                    d.Source = null;
                    d.Boosts = d.Boosts ?? new ForgeBoosts();
                    d.Flaws = d.Flaws ?? new List<ForgeFlawEnum>();
                    return d;
                }
            }
            catch { return null; }
        }

        /// <summary>The code of the design of a forged book; null: none, or fused (several stages are no single design).</summary>
        public static string CodeOf(ForgedBook b) => b == null || b.Fused || b.Stages.Count != 1 ? null : Of(b).ToCode();

        /// <summary>The structure of a forged book (its first stage) as a draft.</summary>
        public static ForgeDraft Of(ForgedBook b) => b == null || b.Stages.Count == 0 ? null : new ForgeDraft
        {
            MartialType = b.MartialType,
            Stage = b.Stages[0].Clone(),
            Boosts = (b.Boosts ?? new ForgeBoosts()).Clone(),
            Flaws = (b.Flaws ?? new List<ForgeFlawEnum>()).ToList(),
            Trigger = b.Trigger,
            TriggerChance = b.TriggerChance,
            TriggerCooldown = b.TriggerCooldown,
            TriggerValue = b.TriggerValue,
            Name = b.Name,
            Desc = b.Desc,
        };
    }
}
