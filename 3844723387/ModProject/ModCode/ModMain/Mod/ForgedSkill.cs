using MOD_rLvJjS.Const;
using MOD_rLvJjS.Helper;
using ModLib.Attributes;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Collections.Generic;

namespace MOD_rLvJjS.Mod
{
    /// <summary>
    /// Forged steps (ModSkill of ModLib's ModSkillEvent, OnCast for every unit): the step keeps its movement and its first
    /// effect plays on the unit. Forged attacks do not come here: SkillForgePatches replaces their shot (ForgeBattle).
    /// </summary>
    [Skill(ModConst.FORGED_SKILL)]
    public class ForgedSkill : ModSkill
    {
        /// <summary>Effects of forged steps played since the game started (tests).</summary>
        public static int PlayedCount { get; private set; }
        /// <summary>soleID and effect of the last forged step used (tests).</summary>
        public static string LastSoleId { get; private set; }
        public static string LastEffectPath { get; private set; }
        /// <summary>Scale of the last step effect / its first scale (tests: the stage's Scale, not growing cast after cast).</summary>
        public static float LastEffectScale { get; private set; }
        /// <summary>What the last cast of the player was (tests: kind, game type, step in use, id).</summary>
        public static string LastPlayerCast { get; private set; }

        /// <summary>When the effect of a book was last played for a unit ("unit pointer:soleID").</summary>
        private static readonly Dictionary<string, DateTime> _lastPlayed = new Dictionary<string, DateTime>();

        /// <summary>A new battle: no effect played yet.</summary>
        public override void OnLoadBattleStart()
        {
            base.OnLoadBattleStart();
            _lastPlayed.Clear();
        }

        /// <summary>The effect of the forged step used, on the unit.</summary>
        public override void OnCast(UnitCtrlBase cunit, SkillBase skill, StepBase step, PropItemBase prop)
        {
            base.OnCast(cunit, skill, step, prop);
            if (cunit == null || SkillForgeEvent.Instance == null) return;
            // called for every cast of every unit, one skill after the other: an error must not stop the other skills
            try
            {
                // a step: the event may give no step data (or a skill of the step): the equipped step of the unit
                var usingStep = step != null || (cunit.step != null && cunit.step.isUseStep);
                if (step != null) SkillForgeEvent.NoteCast(step.data?.stepData);
                if (!usingStep) return;
                var soleId = step?.data?.stepData?.data?.soleID;
                if (string.IsNullOrEmpty(soleId))
                {
                    var wunit = cunit.IsPlayer() ? g.world.playerUnit : cunit.GetWorldUnit();
                    soleId = wunit?.data?.unitData?.step;
                }
                if (cunit.IsPlayer())
                    LastPlayerCast = $"{(skill != null ? "skill " + skill.GetIl2CppType().Name : "step " + step.GetIl2CppType().Name)}, step in use {cunit.step?.isUseStep}, id {soleId}";
                var book = SkillForgeEvent.GetBook(soleId);
                if (book == null || book.MartialType != ForgeFormula.STEP || string.IsNullOrEmpty(book.EffectPath)) return;
                // one use raises several casts (the skills while a step is used): played again once the previous is over
                var key = $"{cunit.Pointer}:{soleId}";
                if (_lastPlayed.TryGetValue(key, out var last) && (DateTime.Now - last).TotalSeconds < book.EffectSec)
                    return;
                _lastPlayed[key] = DateTime.Now;
                var st = book.Stages[0];
                var path = book.EffectPath;
                BattleEffectHelper.CreateEffect(path, cunit.transform.position, book.EffectSec, go =>
                {
                    ForgeBattle.Shape(go, path, st.Scale);
                    LastEffectScale = ForgeBattle.ScaleRatio(go, path);
                }, disarm: true);
                if (cunit.IsPlayer()) SkillForgeEvent.Instance.AddInsight();
                PlayedCount++;
                LastSoleId = soleId;
                LastEffectPath = book.EffectPath;
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine(ex);
            }
        }
    }
}
