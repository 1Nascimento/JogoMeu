using System;
using UnityEngine;
namespace MeltAntarctica
{
    // The named areas of the map ("Encosta Norte"). They only exist on the minimap and in the numbers: nothing on
    // the ice shows where one ends. Each 1 m column belongs to one zone or to none (the base, the barrier).
    // The names over the buried city say nothing about it: finding it is part of the story.
    public static partial class MapZones
    {
        static readonly string[] Pt={"Pátio da Base","Lateral da Base","Pátio Leste","Pátio Oeste","Fundos da Base","Primeira Encosta","Enseada Leste","Enseada Oeste","Colinas Baixas","Baixada Clara","Morro do Vigia","Ladeira Leste","Encosta Norte","Curva do Vento","Passo da Estação","Garganta Oeste","Garganta Leste","Ombro Leste","Ombro Oeste","Platô Azul","Serra Oeste","Serra Leste","Campo das Fendas","Campo Alto","Crista Oeste","Crista Leste","Paredão Oeste","Vale Branco","Paredão Leste","Geleira Oeste","Planalto Calmo","Geleira Leste","Dorso da Baleia","Última Geleira"};
        static readonly string[] En={"Base Yard","Base Side","East Yard","West Yard","Behind the Base","First Slope","East Cove","West Cove","Low Hills","Clear Flats","Lookout Hill","East Hillside","North Slope","Windy Bend","Station Pass","West Gorge","East Gorge","East Shoulder","West Shoulder","Blue Plateau","West Range","East Range","Crevasse Field","High Field","West Ridge","East Ridge","West Cliffs","White Valley","East Cliffs","West Glacier","Quiet Plateau","East Glacier","Whaleback","Last Glacier"};
        public const int Count=34;
        // What a cleared zone adds, as a share of what melting it pays.
        public const double BonusShare=.1;
        // Extra on top of it, capped: it makes the small zones around the base worth finishing and is loose change on the big ones.
        public const double StarterShare=.4,StarterCap=1500;
        static readonly sbyte[] columns=Decode();
        static sbyte[] Decode()
        {
            var map=new sbyte[VolumeWorld.NX*VolumeWorld.NZ];if(Rows.Length!=VolumeWorld.NZ)throw new InvalidOperationException("Zone map does not match the terrain");
            for(int z=0;z<Rows.Length;z++){
                string row=Rows[z];int x=0,i=0;
                while(i<row.Length){char c=row[i++];int run=0;while(i<row.Length&&row[i]>='0'&&row[i]<='9')run=run*10+row[i++]-'0';sbyte zone=(sbyte)(c=='.'?-1:c>='a'?c-'a'+26:c-'A');for(int k=0;k<run;k++)map[z*VolumeWorld.NX+x++]=zone;}
                if(x!=VolumeWorld.NX)throw new InvalidOperationException("Zone map row "+z);
            }
            return map;
        }
        public static int OfColumn(int column)=>columns[column];
        public static int At(float x,float z)
        {
            int gx=Mathf.FloorToInt(x-IceLandscape.MinX),gz=Mathf.FloorToInt(z-IceLandscape.Front);
            return gx<0||gz<0||gx>=VolumeWorld.NX||gz>=VolumeWorld.NZ?-1:columns[gz*VolumeWorld.NX+gx];
        }
        public static string Name(int zone,bool english)=>(english?En:Pt)[zone];
        public static bool Cleared(long mask,int zone)=>zone>=0&&(mask&(1L<<zone))!=0;
        public const long All=(1L<<Count)-1;
        // Rounded to a number that reads well on screen.
        public static int Bonus(double volume)
        {
            double pay=volume*CentralLayout.PayPerCubicMeter,value=pay*BonusShare+Math.Min(pay*StarterShare,StarterCap),step=value<100?5:value<1000?10:value<10000?100:1000;
            return (int)(Math.Round(value/step)*step);
        }
        // The crew splits it, so playing with friends does not multiply the money on the map.
        public static int Share(int bonus,int players)=>players<=0?0:(bonus+players-1)/players;
    }
}
