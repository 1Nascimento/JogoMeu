using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    // Granular snow. Loose snow is simulated on the voxel grid itself, never as rigid bodies: a snow cell that lost
    // its support falls into the room below, and snow disturbed by a nearby removal slides down to a lower diagonal
    // cell where the drop is steeper than its repose angle, piling up on whatever stops it. A disturbance only
    // reaches a few cells (DisturbReach) so carving a hole loosens the snow around it, not the whole mountainside;
    // undisturbed snow never moves, so the untouched landscape keeps its shape. Only cells woken by a change are processed, in bounded passes, so a
    // quiet world costs nothing. Ice keeps its own support and fragment rules; moving snow never counts as removal.
    public sealed partial class VolumeWorld
    {
        public const float SnowStep=.05f,MinSnow=.002f,BindingIce=.02f,MinSlide=.25f;public const int DisturbReach=2;
        // Snow without anything under it always drops straight down so it never floats. Sliding down slopes is
        // off by default: the game wants clean cavities, not avalanches.
        public bool snowSliding=false;public int snowCellsPerPass=3000,maxSnowPasses=3;
        readonly HashSet<int> snowAwake=new HashSet<int>();
        // How far a disturbance still spreads from each awake cell: a removal starts at DisturbReach, each slide it
        // causes passes on one less, and snow that only fell keeps what it had. Zero means fall only, never slide.
        readonly Dictionary<int,int> snowReach=new Dictionary<int,int>();int wakeReach=DisturbReach;
        // Where snow fell this frame, for the powder effect; drained by the landscape view.
        public readonly List<Vector3> snowBursts=new List<Vector3>();readonly List<int> snowPass=new List<int>();float snowClock;
        public int SnowAwake=>snowAwake.Count;public int snowMovedCells;public double snowMovedVolume;
        static readonly int[] lateralX={1,0,-1,0},lateralZ={0,1,0,-1};

        // How much of a cell can hold material: cells that reach into the bedrock are partly solid rock.
        public float GroundHeight(int x,int z)=>emptyFixture?0:ground[Mathf.Clamp(z,0,NZ-1)*NX+Mathf.Clamp(x,0,NX-1)];
        public float Capacity(int x,int y,int z){if(!Valid(x,y,z))return 0;if(emptyFixture)return 1;float g=ground[z*NX+x];return Mathf.Clamp01(y+1-Mathf.Max(y,g));}
        float Room(int x,int y,int z){if(!Valid(x,y,z))return 0;return Mathf.Max(0,Capacity(x,y,z)-Get(x,y,z).Total);}

        // Snow saved mid-fall: nothing under it to rest on.
        bool HangingSnow(int id){var g=Grid(id);return g.y>0&&Get(id).ice<=BindingIce&&Room(g.x,g.y-1,g.z)>MinSnow;}
        // World building (demo yards, labs) places snow at rest: forget the disturbances its own clearing caused.
        public void RestAllSnow(){snowAwake.Clear();snowReach.Clear();snowBursts.Clear();}
        public void WakeSnow(int id)=>WakeSnow(id,DisturbReach);
        void WakeSnow(int id,int reach){if(id<0||id>=Count)return;if(Get(id).snow<=MinSnow)return;snowAwake.Add(id);if(reach>0&&(!snowReach.TryGetValue(id,out int r)||r<reach))snowReach[id]=reach;}
        // Neighbours that may move because a cell lost material: the snow above it and around it.
        void WakeAround(int id){var g=Grid(id);int reach=wakeReach;if(g.y<NY-1)WakeSnow(id+NX*NZ,reach);for(int i=0;i<4;i++){int x=g.x+lateralX[i],z=g.z+lateralZ[i];if(x<0||x>=NX||z<0||z>=NZ)continue;WakeSnow(Id(x,g.y,z),reach);if(g.y<NY-1)WakeSnow(Id(x,g.y+1,z),reach);}}
        // Only a loss disturbs snow; snow that is placed (world building, loading) rests until something moves near it.
        void SnowChanged(int id,FrozenMass before,FrozenMass after){if(after.Total<before.Total-.000001f)WakeAround(id);}

        public void ProcessSnow(float elapsed)
        {
            StepFalling(elapsed);StepDissolve(elapsed);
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
            snowReach.TryGetValue(id,out int reach);snowReach.Remove(id);
            var cell=Get(id);if(cell.snow<=MinSnow||cell.ice>BindingIce)return;var g=Grid(id);float snow=cell.snow,moved=0;
            // A fall leaves the same disturbance behind; a slide spreads one step less.
            wakeReach=reach;
            // Fall straight down into whatever room the cell below has.
            if(g.y>0){float room=Room(g.x,g.y-1,g.z);if(room>MinSnow){float m=Mathf.Min(snow,room);Transfer(id,Id(g.x,g.y-1,g.z),m,reach);snow-=m;moved+=m;}}
            // Disturbed and resting on something: slide off any side where the ground drops away steeply, that is an
            // empty cell beside and a mostly empty one below it. Partly filled surface cells on gentle natural slopes
            // do not pass this test, so they keep their shape.
            if(snowSliding&&reach>0&&snow>=MinSlide&&g.y>0){
                int start=(g.x*7+g.z*13+g.y)&3,open=0;float[] rooms=slideRooms;
                for(int k=0;k<4;k++){int i=(start+k)&3,x=g.x+lateralX[i],z=g.z+lateralZ[i];rooms[i]=0;if(!Valid(x,g.y,z))continue;if(Capacity(x,g.y,z)<.5f||Get(x,g.y,z).Total>.05f)continue;var below=Get(x,g.y-1,z);if(below.Total>.5f)continue;float r=Room(x,g.y-1,z);if(r>MinSnow){rooms[i]=r;open++;}}
                if(open>0){wakeReach=reach-1;float share=snow/open;for(int k=0;k<4&&snow>MinSnow;k++){int i=(start+k)&3;if(rooms[i]<=0)continue;float m=Mathf.Min(share,rooms[i]);Transfer(id,Id(g.x+lateralX[i],g.y-1,g.z+lateralZ[i]),m,reach);snow-=m;moved+=m;}}
            }
            wakeReach=DisturbReach;
            if(moved>0){snowMovedCells++;snowMovedVolume+=moved;if(snow>MinSnow){snowAwake.Add(id);if(reach>0)snowReach[id]=reach;}if(snowSliding&&moved>.15f&&snowBursts.Count<48)snowBursts.Add(Center(id));}
        }
        readonly float[] slideRooms=new float[4];
        // Moving snow carries its disturbance along, so a sliding clump keeps going until it finds a resting place.
        void Transfer(int from,int to,float amount,int reach)
        {
            var a=Get(from);var b=Get(to);float m=Mathf.Min(amount,a.snow);if(m<=0)return;
            float left=a.snow-m;Set(from,new FrozenMass(a.ice,left<MinSnow*.5f?0:left),false);
            if(left<MinSnow*.5f&&left>0)m+=left;Set(to,new FrozenMass(b.ice,b.snow+m),false);snowAwake.Add(to);if(reach>0&&(!snowReach.TryGetValue(to,out int r)||r<reach))snowReach[to]=reach;
        }
    }
}
