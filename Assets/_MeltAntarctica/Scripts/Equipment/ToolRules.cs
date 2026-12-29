using System.Globalization;
using UnityEngine;
namespace MeltAntarctica
{
    // What each upgrade does. Every melting tool has three, bought once: power, battery and radius. The simulation and the shop screen both read it from here.
    public static class ToolRules
    {
        public const int MaxLevel=1;
        // Places in Worker.upgrades (six per tool). 1, 3 and 5 were range, efficiency and recharge until Dec 2026: old
        // saves still hold them, and ToolUpgrades.Migrate turns them into the battery upgrade and money.
        public const int PowerUpgrade=0,RadiusUpgrade=2,BatteryUpgrade=4;
        public static readonly int[] Upgrades={PowerUpgrade,BatteryUpgrade,RadiusUpgrade};
        public static bool IsUpgrade(int category)=>System.Array.IndexOf(Upgrades,category)>=0;
        public const float ReloadRate=35,IdleRate=8;
        public static float PowerFactor(int level)=>level>0?2:1;
        // The bigger battery fills in the same time as the small one.
        public static float RechargeFactor(int battery)=>Capacity(battery)/Capacity(0);
        public static float Power(ToolSpec tool,int level)=>tool.power*PowerFactor(level);
        public static float Radius(ToolSpec tool,int level)=>tool.radius*(level>0?1.5f:1);
        public static float Capacity(int level)=>level>0?200:100;
        // Seconds of continuous melting on a full battery, and seconds to fill it holding R.
        public static float UseSeconds(ToolSpec tool,int battery)=>Capacity(battery)/Mathf.Max(.01f,tool.drain);
        public static float FillSeconds(int battery)=>Capacity(battery)/(ReloadRate*RechargeFactor(battery));
        // Heat per second, the scale of the tools: suits split it between both hands, vehicles and the saucer between
        // their emitters. The car's autopilot is an upgrade with no strength of its own. Breakers spend the same effort per m3 but without the faster pace heat has on ice.
        public static float Force(MachineSpec spec,MachineKind kind)=>spec==null||kind==MachineKind.AutomaticThermalVehicle?0:kind==MachineKind.Breaker||kind==MachineKind.AdvancedBreaker?spec.workPower/VolumeWorld.IceMeltPace:spec.workPower;

        // Value of one upgrade for a tool: heat, seconds of use or radius.
        public static float Value(ToolSpec tool,int category,int level)
        {
            return category==PowerUpgrade?Power(tool,level):category==BatteryUpgrade?UseSeconds(tool,level):Radius(tool,level);
        }
        static string Unit(int category)=>category==PowerUpgrade?"":category==BatteryUpgrade?" s":" m";
        public static string UpgradeText(ToolSpec tool,Worker w,int category,bool english)
        {
            int level=w.Level(category);string now=Number(Value(tool,category,level),english);
            return level>=MaxLevel?now+Unit(category):now+" → "+Number(Value(tool,category,level+1),english)+Unit(category);
        }
        // Short numbers: two decimals below 1, one below 100, none above.
        public static string Number(float value,bool english)
        {
            string s=value.ToString(value<.995f?"0.##":value<99.95f?"0.#":"0",CultureInfo.InvariantCulture);return english?s:s.Replace('.',',');
        }
    }
}
