using HarmonyLib;
using MOD_rLvJjS.Helper;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace MOD_rLvJjS.Mod
{
    /// <summary>
    /// Harmony patches of Dao Insight (applied by ModMain):
    /// - a forged attack replaces the shot of the game (SkillAttack.Create): its stages play instead (ForgeBattle);
    /// - effects shown in a battle may be comprehended (BattleEffectMgr.Create/CreateSync);
    /// - the name of a forged martial art (MartialInfoData.name);
    /// - copies of a forged martial art made by the game keep its book (learning, teaching).
    /// </summary>
    public static class SkillForgePatches
    {
        /// <summary>A forged attack: the shot of the game is replaced by the stages of the book.</summary>
        [HarmonyPatch(typeof(SkillAttack), nameof(SkillAttack.Create))]
        public static class SkillAttackCreatePatch
        {
            public static bool Prefix(SkillAttack __instance, Vector2 posi, Vector2 dire, Il2CppSystem.Action onOneShotCall)
            {
                try
                {
                    var book = SkillForgeEvent.GetBook(__instance?.skillData?.data?.soleID);
                    if (book == null || book.MartialType == ForgeFormula.STEP || book.Stages.Count == 0)
                    {
                        // a martial art of the game: the effects it shows next may be comprehended (by its realm, quality)
                        SkillForgeEvent.NoteCast(__instance?.skillData);
                        return true;
                    }
                    var unit = __instance.unit;
                    if (unit == null) return true;
                    // cooling down: no shot at all (the shot of the game is replaced, so is its cooldown)
                    if (ForgeBattle.IsCooling(unit, book)) { ForgeBattle.Cast(unit, book, posi, dire); return false; }
                    SkillForgeEvent.NoteCast(book.Grade, book.Level);
                    ForgeBattle.Cast(unit, book, posi, dire);
                    if (unit.IsPlayer()) SkillForgeEvent.Instance?.AddInsight();
                    try { onOneShotCall?.Invoke(); } catch (Exception ex) { DebugHelper.WriteLine(ex); }
                    return false;
                }
                catch (Exception ex)
                {
                    DebugHelper.WriteLine(ex);
                    return true;
                }
            }
        }

        /// <summary>Every effect made in a battle: a chance for the player to comprehend it.</summary>
        [HarmonyPatch]
        public static class EffectCreatePatch
        {
            public static IEnumerable<MethodBase> TargetMethods() =>
                typeof(BattleEffectMgr).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Where(m => (m.Name == "Create" || m.Name == "CreateSync") && m.GetParameters().Any(p => p.ParameterType == typeof(string)));

            public static void Postfix(object[] __args)
            {
                try
                {
                    if (SkillForgeEvent.Instance == null || !GameHelper.IsInBattlle()) return;
                    var path = __args?.OfType<string>().FirstOrDefault();
                    if (!string.IsNullOrEmpty(path)) SkillForgeEvent.Instance.SeeEffect(path);
                }
                catch (Exception ex)
                {
                    DebugHelper.WriteLine(ex);
                }
            }
        }

        /// <summary>The name of a forged martial art is the one given by its creator.</summary>
        [HarmonyPatch(typeof(MartialInfoData), nameof(MartialInfoData.name), MethodType.Getter)]
        public static class MartialNamePatch
        {
            public static void Postfix(MartialInfoData __instance, ref string __result)
            {
                try
                {
                    var name = SkillForgeEvent.GetBook(__instance?.martialData?.data?.soleID)?.Name;
                    if (!string.IsNullOrEmpty(name)) __result = name;
                }
                catch { }
            }
        }

        /// <summary>A unit learns a book (player or NPC).</summary>
        [HarmonyPatch(typeof(DataUnit.UnitInfoData), nameof(DataUnit.UnitInfoData.StudyActionMartialProp))]
        public static class StudyActionMartialPropPatch
        {
            public static void Postfix(DataProps.PropsData data, DataUnit.ActionMartialData __result)
            {
                Register(data?.soleID, __result?.data?.soleID, "learn");
            }
        }

        /// <summary>A unit teaches a martial art to another unit (the result is the copy of the learner).</summary>
        [HarmonyPatch(typeof(UnitActionRoleTeachSkill), nameof(UnitActionRoleTeachSkill.SkillTeach))]
        public static class SkillTeachPatch
        {
            public static void Postfix(DataUnit.ActionMartialData skill, DataUnit.ActionMartialData __result)
            {
                Register(skill?.data?.soleID, __result?.data?.soleID, "teach");
            }
        }

        /// <summary>The copy <paramref name="copyId"/> of a forged martial art <paramref name="sourceId"/> gets its book.</summary>
        public static void Register(string sourceId, string copyId, string how)
        {
            try
            {
                SkillForgeEvent.Instance?.RegisterCopy(sourceId, copyId, how);
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine(ex);
            }
        }
    }
}
