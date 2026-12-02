using EBattleTypeData;
using MOD_rLvJjS.Const;
using MOD_rLvJjS.Helper;
using ModLib.Attributes;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using System;

namespace MOD_rLvJjS.Mod
{
    /// <summary>
    /// The damage of the forged hits after every mod (its order is after the damage pipeline of Taoist, BattleModifyEvent
    /// 5030): cut to the cap of the cast (ForgeBattle.HitCapped).
    /// </summary>
    [Cache(ModConst.FORGE_HIT_EVENT, CacheType = CacheAttribute.CType.Local, WorkOn = CacheAttribute.WType.Local)]
    public class ForgeHitEvent : ModEvent
    {
        public static ForgeHitEvent Instance { get; set; }

        public override void OnBattleUnitHitDynIntHandler(UnitHitDynIntHandler e)
        {
            base.OnBattleUnitHitDynIntHandler(e);
            var t = ProfileHelper.Now();
            try { ForgeBattle.CapNow(e); } catch (Exception ex) { DebugHelper.WriteLine(ex); }
            ProfileHelper.Add("hook damage", t);
        }
    }
}
