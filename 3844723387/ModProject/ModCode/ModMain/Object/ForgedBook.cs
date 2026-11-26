using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;

namespace MOD_rLvJjS.Object
{
    /// <summary>
    /// A martial art made by Dao Insight or Arts Fusion (saved in SkillForgeEvent.Books, key = soleID of the martial art):
    /// its name and its stages. An attack (SkillLeft, SkillRight, Ultimate) is replaced by its stages in battle
    /// (ForgeSim); a step keeps its movement and plays its first effect.
    /// </summary>
    public class ForgedBook
    {
        /// <summary>soleID of the martial art (DataProps.PropsData.soleID).</summary>
        public string SoleId { get; set; }
        /// <summary>Name shown by the game for the martial art (MartialInfoData.name); empty: the game's name.</summary>
        public string Name { get; set; }
        public List<ForgeStage> Stages { get; set; } = new List<ForgeStage>();
        /// <summary>Description given by its creator (optional).</summary>
        public string Desc { get; set; }
        /// <summary>Power options (attacks).</summary>
        public ForgeBoosts Boosts { get; set; } = new ForgeBoosts();
        /// <summary>Flaws taken (page 3): drawbacks in battle for creation points, Dao Essence and quality.</summary>
        public List<Enum.ForgeFlawEnum> Flaws { get; set; } = new List<Enum.ForgeFlawEnum>();
        /// <summary>Heart art (passive): when it casts its stages by itself, chance (%), cooldown (s), value of the trigger.</summary>
        public Enum.ForgeTriggerEnum Trigger { get; set; }
        public int TriggerChance { get; set; } = 100;
        public float TriggerCooldown { get; set; } = 5f;
        public int TriggerValue { get; set; }
        /// <summary>MartialType of the book (SkillLeft, SkillRight, Step, Ultimate), as int.</summary>
        public int MartialType { get; set; }
        /// <summary>Realm grade of the book (1-10).</summary>
        public int Grade { get; set; }
        /// <summary>Quality of the book (1-6: level of its prefixes).</summary>
        public int Level { get; set; }
        /// <summary>Unit that created it (player or NPC id).</summary>
        public string CreatorId { get; set; }
        /// <summary>Arts Fusion: MP spent at each cast beyond the options (% of the max MP: both sources need theirs), cooldown (s, 0: by the stages).</summary>
        public int ExtraMpPercent { get; set; }
        public float FusedCooldown { get; set; }
        /// <summary>Years without an owner (creator dead, nobody has it): forgotten after ForgetBooksYears.</summary>
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        public int UnownedYears { get; set; }
        /// <summary>Made by Arts Fusion.</summary>
        public bool Fused { get; set; }
        /// <summary>The forged martial art this one was copied from (learnt, taught); null: made by the forge.</summary>
        public string SourceId { get; set; }

        /// <summary>The book has this flaw.</summary>
        public bool HasFlaw(Enum.ForgeFlawEnum f) => Flaws != null && Flaws.Contains(f);
        /// <summary>Effect of the first stage.</summary>
        [JsonIgnore]
        public string EffectPath => Stages.FirstOrDefault()?.EffectPath;

        /// <summary>How long the first effect stays (seconds): a step plays it.</summary>
        [JsonIgnore]
        public float EffectSec => (Stages.FirstOrDefault()?.LifeMs ?? 1500) / 1000f;

        /// <summary>Books of version 0.0.1 (one effect, no stage): read as one Strike stage.</summary>
        [JsonProperty("EffectPath", NullValueHandling = NullValueHandling.Ignore)]
        private string LegacyEffectPath
        {
            get => null;
            set { if (!string.IsNullOrEmpty(value) && Stages.Count == 0) Stages.Add(new ForgeStage { EffectPath = value, Pattern = Enum.ForgePatternEnum.Strike }); }
        }

        /// <summary>A copy with another soleID (copies made by the game).</summary>
        public ForgedBook CopyAs(string soleId, string sourceId)
        {
            var b = (ForgedBook)MemberwiseClone();
            b.SoleId = soleId;
            b.SourceId = sourceId;
            b.Stages = Stages.Select(x => x.Clone()).ToList();
            b.Boosts = (Boosts ?? new ForgeBoosts()).Clone();
            b.Flaws = (Flaws ?? new List<Enum.ForgeFlawEnum>()).ToList();
            return b;
        }
    }
}
