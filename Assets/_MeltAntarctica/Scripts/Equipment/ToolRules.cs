using System.Globalization;
using UnityEngine;
namespace MeltAntarctica
{
    // What each upgrade level does. The simulation and the shop screen both read it from here.
    public static class ToolRules
    {
        public const int MaxLevel=5;
        public const float ReloadRate=35,IdleRate=8;
        public static float PowerFactor(int level)=>1+level*.35f;
        public static float EfficiencyFactor(int level)=>1+level*.3f;
        public static float RechargeFactor(int level)=>1+level*.25f;
        public static float Power(ToolSpec tool,int level)=>tool.power*PowerFactor(level);
        public static float Range(ToolSpec tool,int level)=>tool.range+level*1.5f;
        public static float Radius(ToolSpec tool,int level)=>tool.radius*(1+level*.22f);
        public static float Capacity(int level)=>100+25*level;
        // Seconds of continuous melting on a full battery, and seconds to fill it holding R.
        public static float UseSeconds(ToolSpec tool,int efficiency,int battery)=>Capacity(battery)*EfficiencyFactor(efficiency)/Mathf.Max(.01f,tool.drain);
        public static float FillSeconds(int recharge,int battery)=>Capacity(battery)/(ReloadRate*RechargeFactor(recharge));
        // Heat per second, the scale of the tools: suits split it between both hands, vehicles and the saucer between
        // their emitters. The car's autopilot is an upgrade with no strength of its own. Breakers spend the same effort per m3 but without the faster pace heat has on ice.
        public static float Force(MachineSpec spec,MachineKind kind)=>spec==null||kind==MachineKind.AutomaticThermalVehicle?0:kind==MachineKind.Breaker||kind==MachineKind.AdvancedBreaker?spec.workPower/VolumeWorld.IceMeltPace:spec.workPower;

        // Value of one upgrade category (power, range, radius, efficiency, battery, recharge) for the tool in use.
        public static float Value(ToolSpec tool,Worker w,int category,int level)
        {
            switch(category){
                case 0:return Power(tool,level);
                case 1:return Range(tool,level);
                case 2:return Radius(tool,level);
                case 3:return UseSeconds(tool,level,w.Level(4));
                case 4:return Capacity(level)/Capacity(0)*100;
                default:return FillSeconds(level,w.Level(4));
            }
        }
        static readonly string[] Units={""," m"," m"," s","%"," s"};
        public static string UpgradeText(ToolSpec tool,Worker w,int category,bool english)
        {
            int level=w.Level(category);string now=Number(Value(tool,w,category,level),english);
            return level>=MaxLevel?now+Units[category]:now+" → "+Number(Value(tool,w,category,level+1),english)+Units[category];
        }
        // Short numbers: two decimals below 1, one below 100, none above.
        public static string Number(float value,bool english)
        {
            string s=value.ToString(value<.995f?"0.##":value<99.95f?"0.#":"0",CultureInfo.InvariantCulture);return english?s:s.Replace('.',',');
        }
    }
}
