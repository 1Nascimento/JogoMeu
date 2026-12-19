using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    // Granular snow. Loose snow is simulated on the voxel grid itself, never as rigid bodies: a snow cell that lost
    // its support falls into the room below; snow that has already moved is loose and also slides down to a lower
    // diagonal cell on slopes steeper than its repose angle, piling up on whatever stops it. Packed snow that never
    // moved holds to cliff edges and only falls when what is under it goes away. Only cells woken by a change are processed, in bounded passes, so a
    // quiet world costs nothing. Ice keeps its own support and fragment rules; moving snow never counts as removal.
    public sealed partial class VolumeWorld
    {
        public const float SnowStep=.05f,MinSnow=.002f,BindingIce=.02f;public int snowCellsPerPass=3000,maxSnowPasses=3;
        readonly HashSet<int> snowAwake=new HashSet<int>(),looseSnow=new HashSet<int>();readonly List<int> snowPass=new List<int>();float snowClock;
        public int SnowAwake=>snowAwake.Count;public bool IsLooseSnow(int id)=>looseSnow.Contains(id);public int snowMovedCells;public double snowMovedVolume;
        static readonly int[] lateralX={1,0,-1,0},lateralZ={0,1,0,-1};

        // How much of a cell can hold material: cells that reach into the bedrock are partly solid rock.
        public float GroundHeight(int x,int z)=>emptyFixture?0:ground[Mathf.Clamp(z,0,NZ-1)*NX+Mathf.Clamp(x,0,NX-1)];
        public float Capacity(int x,int y,int z){if(!Valid(x,y,z))return 0;if(emptyFixture)return 1;float g=ground[z*NX+x];return Mathf.Clamp01(y+1-Mathf.Max(y,g));}
        float Room(int x,int y,int z){if(!Valid(x,y,z))return 0;return Mathf.Max(0,Capacity(x,y,z)-Get(x,y,z).Total);}

        public void WakeSnow(int id){if(id<0||id>=Count)return;if(Get(id).snow>MinSnow)snowAwake.Add(id);}
        // Neighbours that may move because a cell lost material: the snow above it and around it.
        void WakeAround(int id){var g=Grid(id);if(g.y<NY-1)WakeSnow(id+NX*NZ);for(int i=0;i<4;i++){int x=g.x+lateralX[i],z=g.z+lateralZ[i];if(x<0||x>=NX||z<0||z>=NZ)continue;WakeSnow(Id(x,g.y,z));if(g.y<NY-1)WakeSnow(Id(x,g.y+1,z));}}
        void SnowChanged(int id,FrozenMass before,FrozenMass after){if(after.Total<before.Total-.000001f)WakeAround(id);if(after.snow>before.snow+.000001f)WakeSnow(id);}

        public void ProcessSnow(float elapsed)
        {
            if(snowAwake.Count==0){snowClock=0;return;}
            snowClock=Mathf.Min(snowClock+elapsed,SnowStep*maxSnowPasses);
            while(snowClock>=SnowStep&&snowAwake.Count>0){snowClock-=SnowStep;SnowPass();}
        }
        // One pass moves each awake cell at most once; lower cells go first so a column falls as a block.
        public void SnowPass()
        {
            snowPass.Clear();foreach(int id in snowAwake){snowPass.Add(id);if(snowPass.Count>=snowCellsPerPass)break;}
            foreach(int id in snowPass)snowAwake.Remove(id);
            snowPass.Sort((a,b)=>a/(NX*NZ)-b/(NX*NZ));
            foreach(int id in snowPass)MoveSnow(id);
        }
        void MoveSnow(int id)
        {
            var cell=Get(id);if(cell.snow<=MinSnow||cell.ice>BindingIce)return;var g=Grid(id);float snow=cell.snow,moved=0;
            // Fall straight down into whatever room the cell below has.
            if(g.y>0){float room=Room(g.x,g.y-1,g.z);if(room>MinSnow){float m=Mathf.Min(snow,room);Transfer(id,Id(g.x,g.y-1,g.z),m);snow-=m;moved+=m;}}
            // Resting on something: slide down any side steeper than 45 degrees (open beside and open below that).
            if(snow>MinSnow&&g.y>0&&(moved>0||looseSnow.Contains(id))){
                int start=(g.x*7+g.z*13+g.y)&3,open=0;float[] rooms=slideRooms;
                for(int k=0;k<4;k++){int i=(start+k)&3,x=g.x+lateralX[i],z=g.z+lateralZ[i];rooms[i]=0;if(!Valid(x,g.y,z))continue;var side=Get(x,g.y,z);if(Capacity(x,g.y,z)<.5f||side.Total>.5f)continue;float r=Room(x,g.y-1,z);if(r>MinSnow){rooms[i]=r;open++;}}
                if(open>0){float share=snow/open;for(int k=0;k<4&&snow>MinSnow;k++){int i=(start+k)&3;if(rooms[i]<=0)continue;float m=Mathf.Min(share,rooms[i]);Transfer(id,Id(g.x+lateralX[i],g.y-1,g.z+lateralZ[i]),m);snow-=m;moved+=m;}}
            }
            if(moved>0){snowMovedCells++;snowMovedVolume+=moved;if(snow>MinSnow){snowAwake.Add(id);looseSnow.Add(id);}else looseSnow.Remove(id);}
        }
        readonly float[] slideRooms=new float[4];
        void Transfer(int from,int to,float amount)
        {
            var a=Get(from);var b=Get(to);float m=Mathf.Min(amount,a.snow);if(m<=0)return;
            float left=a.snow-m;Set(from,new FrozenMass(a.ice,left<MinSnow*.5f?0:left),false);
            if(left<MinSnow*.5f&&left>0)m+=left;looseSnow.Add(to);Set(to,new FrozenMass(b.ice,b.snow+m),false);
        }
    }
}
