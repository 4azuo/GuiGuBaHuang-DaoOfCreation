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
        /// <summary>
        /// A forged attack: the shot of the game is replaced by the stages of the book. SkillAttack.Create and every
        /// Create of its subclasses (SkillSpecial, Skill7111... - 30+ classes of the game override it: a base martial art
        /// of such a class would shoot its own attack instead of the forged one).
        /// </summary>
        [HarmonyPatch]
        public static class SkillAttackCreatePatch
        {
            /// <summary>The methods patched (tests).</summary>
            public static List<MethodBase> Patched { get; } = new List<MethodBase>();

            public static IEnumerable<MethodBase> TargetMethods()
            {
                Patched.Clear();
                Type[] types;
                // some types of the game cannot be loaded (ReflectionTypeLoadException): the others are kept
                try { types = typeof(SkillAttack).Assembly.GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types.Where(x => x != null).ToArray(); }
                foreach (var t in types)
                {
                    try
                    {
                        if (t != typeof(SkillAttack) && !t.IsSubclassOf(typeof(SkillAttack))) continue;
                        var m = t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                            .FirstOrDefault(x => x.Name == "Create" && x.GetParameters().Length == 5 && x.GetParameters()[0].ParameterType == typeof(Vector2));
                        if (m != null) Patched.Add(m);
                    }
                    catch { }
                }
                if (!Patched.Contains(typeof(SkillAttack).GetMethod(nameof(SkillAttack.Create))))
                    Patched.Insert(0, AccessTools.Method(typeof(SkillAttack), nameof(SkillAttack.Create)));
                DebugHelper.WriteLine($"Dao Insight: {Patched.Count} Create methods of attacks patched");
                return Patched;
            }

            /// <summary>Shots seen by the patch, the last one: soleID of its martial art, cast by the player (tests: a cast not made).</summary>
            public static int Calls { get; private set; }
            public static string LastSoleId { get; private set; }
            public static bool LastByPlayer { get; private set; }

            public static bool Prefix(SkillAttack __instance, object[] __args)
            {
                try
                {
                    Calls++;
                    LastSoleId = __instance?.skillData?.data?.soleID;
                    LastByPlayer = __instance?.unit != null && __instance.unit.IsPlayer();
                    var posi = __args != null && __args.Length > 0 && __args[0] is Vector2 p0 ? p0 : Vector2.zero;
                    var dire = __args != null && __args.Length > 1 && __args[1] is Vector2 p1 ? p1 : Vector2.right;
                    var onOneShotCall = __args != null && __args.Length > 2 ? __args[2] as Il2CppSystem.Action : null;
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
                    if (ForgeBattle.IsCooling(unit, book)) { ForgeBattle.Cast(unit, book, posi, dire, __instance); return false; }
                    SkillForgeEvent.NoteCast(book.Grade, book.Level);
                    ForgeBattle.Cast(unit, book, posi, dire, __instance);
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
                    var t = ProfileHelper.Now();
                    try
                    {
                        var path = __args?.OfType<string>().FirstOrDefault();
                        if (!string.IsNullOrEmpty(path)) SkillForgeEvent.Instance.SeeEffect(path);
                    }
                    finally { ProfileHelper.Add("hook effect", t); }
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

        /// <summary>
        /// The description of a forged art in the game's windows ("Skill Info" of UIMartialInfo / UIMartialPropInfo...): its
        /// own description and stages (BookTooltip.GameDesc), not the attack of its base that it never casts.
        /// </summary>
        [HarmonyPatch(typeof(UIMartialInfoTool), nameof(UIMartialInfoTool.GetDesc))]
        public static class MartialDescPatch
        {
            public static void Postfix(DataProps.MartialData martialData, ref string __result)
            {
                try
                {
                    var book = SkillForgeEvent.GetBook(martialData?.data?.soleID);
                    if (book != null && ForgeFormula.Cfg.BookTooltip) __result = BookTooltip.GameDesc(book);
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

        /// <summary>
        /// The lotus sword seed copies a martial art of a unit to another (LotusSwordSeed1001.CopyMartial: the copy is a new
        /// martial art of the second unit): the martial arts it gets that have the base, kind and realm of a forged one
        /// the first unit has, and no book, get that book.
        /// </summary>
        [HarmonyPatch(typeof(LotusSwordSeed1001), nameof(LotusSwordSeed1001.CopyMartial))]
        public static class LotusCopyPatch
        {
            public static void Prefix(WorldUnitBase toUnit, out HashSet<string> __state) => __state = MartialsOf(toUnit);

            public static void Postfix(WorldUnitBase unit, WorldUnitBase toUnit, HashSet<string> __state)
            {
                try { RegisterNew(unit, toUnit, __state); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }

            /// <summary>soleIDs of the martial arts a unit has learnt or carries.</summary>
            public static HashSet<string> MartialsOf(WorldUnitBase w)
            {
                var rs = new HashSet<string>();
                try
                {
                    foreach (var id in w.GetAllMartialProps().Keys) rs.Add(id);
                }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
                return rs;
            }

            /// <summary>The new martial arts of <paramref name="to"/> that copy a forged one of <paramref name="from"/>. Returns how many.</summary>
            public static int RegisterNew(WorldUnitBase from, WorldUnitBase to, HashSet<string> before)
            {
                var ev = SkillForgeEvent.Instance;
                if (ev == null || from == null || to == null || before == null) return 0;
                var forged = from.GetAllMartialProps().Where(x => SkillForgeEvent.GetBook(x.Key) != null).ToList();
                if (forged.Count == 0) return 0;
                var n = 0;
                foreach (var x in to.GetAllMartialProps())
                {
                    if (before.Contains(x.Key) || SkillForgeEvent.GetBook(x.Key) != null) continue;
                    var src = forged.Where(f => SkillHelper.IsSameMartial(f.Value, x.Value)).Select(f => f.Key).FirstOrDefault();
                    if (src != null && ev.RegisterCopy(src, x.Key, "lotus seed")) n++;
                }
                return n;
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
