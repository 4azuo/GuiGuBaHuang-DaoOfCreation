using MOD_rLvJjS.Enum;
using System.Collections.Generic;
using System.Linq;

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
