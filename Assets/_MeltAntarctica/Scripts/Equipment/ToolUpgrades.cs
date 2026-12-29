using System;
using UnityEngine;
namespace MeltAntarctica
{
    // Prices of the three single upgrades, and what happens to the 1-5 levels of older saves.
    public static class ToolUpgrades
    {
        // Power, battery, radius. Melt rates measured in the real voxel world, reloads included (Dec 2026): power adds
        // 55-85%, battery 0-10% and radius 1-30%, always more on the bigger tools. Each price is well under what the
        // upgrade saves on the way to the next tool: in robot playthroughs, a casual player who upgrades has the flame
        // thrower at 47-51 minutes, and one who only saves up for the next tool at 57-65.
        static readonly int[,] Prices={
            {30,10,10},
            {100,20,20},
            {250,50,60},
            {700,150,250},
            {5000,1500,2500}};
        public static int Price(int tool,int category)=>Prices[Mathf.Clamp(tool,0,4),Math.Max(0,Array.IndexOf(ToolRules.Upgrades,category))];

        public const int Version=1;
        static readonly int[] OldBase={30,60,120,250,900};
        static readonly float[,] OldWeight={
            {1,.08f,.08f,.08f,.08f,.08f},
            {1,.08f,.08f,.08f,.08f,.08f},
            {1,.08f,.10f,.08f,.08f,.08f},
            {1,.08f,.25f,.10f,.08f,.08f},
            {1,.08f,.31f,.14f,.08f,.11f}};
        static int OldSpent(int tool,int category,int levels)
        {
            int sum=0;for(int i=0;i<levels;i++)sum+=Math.Max(10,(int)Math.Round(OldBase[tool]*OldWeight[tool,category]*Math.Pow(1.55,i)/10)*10);return sum;
        }
        // Any old level of power or radius becomes that upgrade; battery, efficiency and recharge become the battery.
        // Whatever was paid beyond the new prices goes back to the player.
        public static void Migrate(ExpeditionState state)
        {
            if(state?.players==null||state.upgradeRules>=Version)return;
            foreach(var w in state.players){
                long back=0;
                for(int tool=0;tool<5;tool++){
                    int at=tool*6,spent=0;for(int c=0;c<6;c++)spent+=OldSpent(tool,c,w.upgrades[at+c]);if(spent==0)continue;
                    bool power=w.upgrades[at]>0,radius=w.upgrades[at+2]>0,battery=w.upgrades[at+3]+w.upgrades[at+4]+w.upgrades[at+5]>0;
                    for(int c=0;c<6;c++)w.upgrades[at+c]=0;
                    if(power){w.upgrades[at+ToolRules.PowerUpgrade]=1;spent-=Price(tool,ToolRules.PowerUpgrade);}
                    if(radius){w.upgrades[at+ToolRules.RadiusUpgrade]=1;spent-=Price(tool,ToolRules.RadiusUpgrade);}
                    if(battery){w.upgrades[at+ToolRules.BatteryUpgrade]=1;spent-=Price(tool,ToolRules.BatteryUpgrade);}
                    back+=Math.Max(0,spent);
                }
                w.money=(int)Math.Min(100000000L,w.money+back);w.energy=Mathf.Min(w.energy,ToolRules.Capacity(w.Level(ToolRules.BatteryUpgrade)));
            }
            state.upgradeRules=Version;
        }
    }
}
