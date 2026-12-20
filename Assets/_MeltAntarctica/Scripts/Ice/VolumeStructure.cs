using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    // Structural strength of ice. The support flood fill only knows "connected to the ground or not", so a thin
    // neck could hold a whole bridge or a tunnel roof of any width. Here every ice cell near a change gets its
    // distance to real support: through ice resting on rock or the floor, climbing up a column is free and every
    // sideways or hanging step costs one. Ice that ends up further than MaxOverhang from support breaks off and
    // falls through the normal fragment path, so it stays meltable in the air and after it lands.
    // Only a box around each removal is examined, one box per tick, so cost is flat however much is melted.
    public sealed partial class VolumeWorld
    {
        public const int MaxOverhang=8,StructureReach=MaxOverhang+3;public const float LoadBearingIce=.3f;
        readonly Queue<int> structureQueue=new Queue<int>();readonly HashSet<int> structureKeys=new HashSet<int>();
        // Lab mode: unsupported ice breaks off as rigid fragments (see Detach). Off in normal play.
        public bool structuralCollapse=false;
        // Normal play: ice more than MaxOverhang cells from a support (the end of a bridge that lost a pillar, the
        // middle of a wide roof) breaks off too, but falls through the grid a cell at a time like any other piece
        // cut free and lands as terrain, so no rigid slab is created.
        public bool overhangCollapse=true;
        public int PendingStructure=>structureQueue.Count;public int structureCollapses,structureChecks;public double structureWorstMs;readonly System.Diagnostics.Stopwatch structureWatch=new System.Diagnostics.Stopwatch();
        const int Side=StructureReach*2+1;
        readonly int[] structureDistance=new int[Side*Side*NY];readonly bool[] structureBearing=new bool[Side*Side*NY];int structureTop,highestEdit;readonly List<int> deque=new List<int>(),dequeNext=new List<int>();
        static int Key(int id){var g=Grid(id);return ((g.y/6)*(NZ/4)+g.z/4)*(NX/4)+g.x/4;}
        void QueueStructure(int id){if((structuralCollapse||overhangCollapse)&&structureKeys.Add(Key(id)))structureQueue.Enqueue(id);}
        // Ice sitting on rock (a mountain's bedrock core) is held by it, not only ice that reaches the map floor.
        bool OnRock(int x,int y,int z)=>y==0||(!emptyFixture&&ground[z*NX+x]>=y-.05f);

        public void ProcessStructure()
        {
            if(structureQueue.Count==0||fragments.Count>=rules.maxFragments)return;
            structureWatch.Restart();try{CheckStructure();}finally{structureWorstMs=System.Math.Max(structureWorstMs,structureWatch.Elapsed.TotalMilliseconds);}
        }
        void CheckStructure()
        {
            int centre=structureQueue.Dequeue();structureKeys.Remove(Key(centre));structureChecks++;var c=Grid(centre);
            int x0=c.x-StructureReach,z0=c.z-StructureReach,y0=Mathf.Max(0,c.y-StructureReach);
            int Index(int x,int y,int z)=>((y*Side)+(z-z0))*Side+(x-x0);
            bool Inside(int x,int y,int z)=>x>=x0&&x<x0+Side&&z>=z0&&z<z0+Side&&y>=y0&&y<=structureTop&&Valid(x,y,z);
            // A mass already falling is moved by StepFalling: it neither holds nor breaks anything here.
            // Read each cell once into a flat array, only up to the highest material the box can hold: the tallest
            // original column in it or the highest cell ever written.
            int top=highestEdit;if(!emptyFixture)for(int z=Mathf.Max(0,z0);z<Mathf.Min(NZ,z0+Side);z++)for(int x=Mathf.Max(0,x0);x<Mathf.Min(NX,x0+Side);x++)top=Mathf.Max(top,Mathf.CeilToInt(tops[z*NX+x]));
            structureTop=Mathf.Min(NY-1,top);
            for(int y=y0;y<=structureTop;y++)for(int z=z0;z<z0+Side;z++)for(int x=x0;x<x0+Side;x++){int i=Index(x,y,z);structureBearing[i]=Valid(x,y,z)&&Get(Id(x,y,z)).ice>LoadBearingIce&&!fallingCells.Contains(Id(x,y,z));structureDistance[i]=int.MaxValue;}
            bool Bearing(int x,int y,int z)=>structureBearing[Index(x,y,z)];
            deque.Clear();
            // Roots: load-bearing ice on rock or the floor, and ice on the edge of the box (its support lies outside
            // what we look at, so it is trusted).
            bool any=false;
            for(int y=y0;y<=structureTop;y++)for(int z=z0;z<z0+Side;z++)for(int x=x0;x<x0+Side;x++){
                if(!Valid(x,y,z)||!Bearing(x,y,z))continue;any=true;
                bool edge=x==x0||x==x0+Side-1||z==z0||z==z0+Side-1||x==0||z==0||x==NX-1||z==NZ-1||(y==y0&&y0>0);
                if(edge||OnRock(x,y,z)){structureDistance[Index(x,y,z)]=0;deque.Add(Id(x,y,z));}
            }
            if(!any)return;
            // 0-1 breadth-first search by levels: upward moves stay on the level, other moves go to the next one.
            for(int level=0;deque.Count>0&&level<=MaxOverhang;level++){
                dequeNext.Clear();
                for(int k=0;k<deque.Count;k++){
                    int id=deque[k];var g=Grid(id);if(structureDistance[Index(g.x,g.y,g.z)]!=level)continue;
                    if(g.y+1<NY&&Inside(g.x,g.y+1,g.z)&&Bearing(g.x,g.y+1,g.z)){int i=Index(g.x,g.y+1,g.z);if(structureDistance[i]>level){structureDistance[i]=level;deque.Add(id+NX*NZ);}}
                    for(int n=0;n<5;n++){
                        int x=g.x,y=g.y,z=g.z;if(n<4){x+=lateralX[n];z+=lateralZ[n];}else y--;
                        if(!Inside(x,y,z)||!Bearing(x,y,z))continue;int i=Index(x,y,z);if(structureDistance[i]>level+1){structureDistance[i]=level+1;dequeNext.Add(Id(x,y,z));}
                    }
                }
                deque.Clear();deque.AddRange(dequeNext);
            }
            // Everything load-bearing still beyond reach is unsupported; split it into connected pieces.
            var broken=new HashSet<int>();
            for(int y=y0;y<=structureTop;y++)for(int z=z0;z<z0+Side;z++)for(int x=x0;x<x0+Side;x++)if(Valid(x,y,z)&&structureDistance[Index(x,y,z)]>MaxOverhang&&Bearing(x,y,z))broken.Add(Id(x,y,z));
            if(broken.Count==0)return;
            structureCollapses++;
            while(broken.Count>0){
                var piece=new HashSet<int>();var stack=new Stack<int>();foreach(int first in broken){stack.Push(first);break;}
                while(stack.Count>0){int id=stack.Pop();if(!broken.Remove(id))continue;piece.Add(id);foreach(int n in Neighbors(id))if(broken.Contains(n))stack.Push(n);}
                // Carry the loose material (thin ice, snow) resting on top of the piece with it.
                var withLoad=new HashSet<int>(piece);foreach(int id in piece){var q=Grid(id);for(int y=q.y+1;y<NY;y++){int n=Id(q.x,y,q.z);var m=Get(n);if(m.Total<=0||m.ice>LoadBearingIce||withLoad.Contains(n))break;withLoad.Add(n);}}
                Detach(withLoad);
            }
        }
    }
}
