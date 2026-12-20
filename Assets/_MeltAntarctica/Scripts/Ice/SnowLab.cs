using UnityEngine;

namespace MeltAntarctica
{
    // Test yard for granular snow, built in the demonstration world on cleared bedrock:
    //  pillar  - an ice pillar under a thick snow cap: melt the ice and the cap falls and spreads;
    //  ledge   - an ice overhang carrying snow: melt the ledge and the snow drops to the floor;
    //  steps   - an ice staircase under snow: undercut the top and loose snow slides down the steps;
    //  wall    - snow packed against an ice wall: remove the wall and the snow slumps into a pile;
    //  bridge  - a 12 m ice bridge on two pillars: melt one pillar and the end beyond 8 m breaks off and falls.
    public static class SnowLab
    {
        public const int MinX=28,MaxX=55,MinZ=80,MaxZ=98;
        public static Vector3 Centre=>VolumeWorld.Center(VolumeWorld.Id((MinX+MaxX)/2,0,(MinZ+MaxZ)/2));
        public static Vector3 Viewpoint{get{var c=Centre;return new Vector3(c.x,IceLandscape.Bedrock(c.x,MinZ+IceLandscape.Front-3)+1.02f,MinZ+IceLandscape.Front-3);}}
        static int Floor(VolumeWorld v,int x,int z)=>Mathf.Max(0,Mathf.CeilToInt(v.GroundHeight(x,z)));
        // Cells cut by the bedrock take only the room they have, so the floor has no gaps for snow to drain into.
        static void Fill(VolumeWorld v,int x,int y,int z,FrozenMass m){if(!VolumeWorld.Valid(x,y,z))return;float cap=v.Capacity(x,y,z);if(cap<=.001f)return;v.Set(VolumeWorld.Id(x,y,z),new FrozenMass(m.ice*cap,m.snow*cap),false);}
        public static void Build(VolumeWorld v)
        {
            var ice=new FrozenMass(1,0);var snow=new FrozenMass(0,1);
            for(int z=MinZ;z<=MaxZ;z++)for(int x=MinX;x<=MaxX;x++)for(int y=0;y<VolumeWorld.NY;y++){int id=VolumeWorld.Id(x,y,z);if(v.Get(id).Total>0)v.Set(id,default,false);}
            int f=Floor(v,(MinX+MaxX)/2,(MinZ+MaxZ)/2);
            // A level ice floor so every structure stands on the same base.
            for(int z=MinZ;z<=MaxZ;z++)for(int x=MinX;x<=MaxX;x++)for(int y=Mathf.Max(0,Floor(v,x,z)-1);y<f;y++)Fill(v,x,y,z,ice);
            // Pillar with a two-cell snow cap.
            for(int z=83;z<=85;z++)for(int x=31;x<=33;x++){for(int y=f;y<f+6;y++)Fill(v,x,y,z,ice);Fill(v,x,f+6,z,snow);Fill(v,x,f+7,z,snow);}
            // Ledge: a wall with a three-cell overhang, snow on top.
            for(int z=83;z<=87;z++){for(int y=f;y<f+7;y++)Fill(v,40,y,z,ice);for(int x=37;x<=40;x++){Fill(v,x,f+6,z,ice);Fill(v,x,f+7,z,snow);}}
            // Staircase: one cell down per cell, one snow cell on every step.
            for(int z=91;z<=94;z++)for(int s=0;s<7;s++){int x=30+s,h=7-s;for(int y=f;y<f+h;y++)Fill(v,x,y,z,ice);Fill(v,x,f+h,z,snow);}
            // Snow banked against an ice wall.
            for(int z=91;z<=95;z++){for(int y=f;y<f+6;y++)Fill(v,46,y,z,ice);for(int y=f;y<f+5;y++)Fill(v,45,y,z,snow);}
            // Ice bridge with a snow deck.
            for(int x=50;x<=52;x++){for(int z=81;z<=82;z++)for(int y=f;y<f+5;y++)Fill(v,x,y,z,ice);for(int z=95;z<=96;z++)for(int y=f;y<f+5;y++)Fill(v,x,y,z,ice);for(int z=81;z<=96;z++){Fill(v,x,f+5,z,ice);Fill(v,x,f+6,z,ice);Fill(v,x,f+7,z,snow);}}
            v.RestAllSnow();
        }
    }
}
