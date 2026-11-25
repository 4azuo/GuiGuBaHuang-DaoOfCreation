using ModLib.Helper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// Monsters a Summon stage can call (ModConf/skillforge_summons.json, made by 3844723387/scripts/update-summon-list.py
    /// from the configs of the game): id of BattleUnitAttr, name shown by the game.
    /// </summary>
    public static class SummonCatalogHelper
    {
        public const string FILE = "skillforge_summons.json";

        public class Summon
        {
            public int Id { get; set; }
            public int Base { get; set; }
            public string Model { get; set; }
            public int Hp { get; set; }
            public int Atk { get; set; }
            /// <summary>Move speed of the monster in the game (0: it stands still, a turret, a plant...).</summary>
            public int MoveSpeed { get; set; }
            /// <summary>It stands still in the game: its AI does not move it, whatever its speed (a turret, a plant...).</summary>
            [JsonIgnore]
            public bool StandsStill => MoveSpeed <= 0;
            /// <summary>English name (docs); the game's name: NameOf.</summary>
            public string Name { get; set; }
        }

        private static List<Summon> _all;

        public static List<Summon> All
        {
            get
            {
                if (_all == null)
                {
                    try { _all = JsonConvert.DeserializeObject<List<Summon>>(ConfHelper.ReadConfData(ModMain.ModObj.ModId, FILE)) ?? new List<Summon>(); }
                    catch (Exception ex) { DebugHelper.WriteLine(ex); _all = new List<Summon>(); }
                }
                return _all;
            }
        }

        /// <summary>Name of a monster in the language of the game (its config), else the English name of the list.</summary>
        public static string NameOf(int id)
        {
            try
            {
                var key = g.conf.battleUnitAttr.GetItem(id)?.name;
                if (!string.IsNullOrEmpty(key) && key != "0") return GameTool.LS(key);
            }
            catch { }
            return All.FirstOrDefault(x => x.Id == id)?.Name ?? id.ToString();
        }
    }
}
