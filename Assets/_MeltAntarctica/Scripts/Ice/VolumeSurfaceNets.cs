using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    // Shared surface vertices; simulation/save keep their 1 m cells.
    public static class VolumeSurfaceNets
    {
        const int Detail=2,Halo=5,FairingPasses=3;const float FairingLimit=.3f;
        const float Step=1f/Detail,Iso=.5f;
        static readonly Vector3Int[] Corners={new Vector3Int(0,0,0),new Vector3Int(1,0,0),new Vector3Int(1,0,1),new Vector3Int(0,0,1),new Vector3Int(0,1,0),new Vector3Int(1,1,0),new Vector3Int(1,1,1),new Vector3Int(0,1,1)};
        static readonly int[,] Edges={{0,1},{1,2},{2,3},{3,0},{4,5},{5,6},{6,7},{7,4},{0,4},{1,5},{2,6},{3,7}};
        internal struct Quad {public int a,b,c,d;public bool owned;}
        internal sealed class Workspace
        {
            public FrozenMass[] masses;public float[] raw,passX,passY,density;public int[] cellVertex,remap;public Vector3[] next,normals;public readonly float[] cornerDensity=new float[8];
            public readonly List<Vector3> positions=new List<Vector3>(),original=new List<Vector3>(),vertices=new List<Vector3>(),outputNormals=new List<Vector3>(),coordinates=new List<Vector3>();
            public readonly List<Vector2> coverage=new List<Vector2>(),layer=new List<Vector2>();public readonly List<Quad> quads=new List<Quad>();public readonly List<List<int>> neighbors=new List<List<int>>();public readonly List<Color> colors=new List<Color>();public readonly List<int> indices=new List<int>();
            public void Clear(){positions.Clear();original.Clear();vertices.Clear();outputNormals.Clear();coordinates.Clear();quads.Clear();coverage.Clear();layer.Clear();colors.Clear();indices.Clear();}
        }
        // A chunk mesh is built in three steps: Prepare reads every mass it needs on the main thread, Compute does
        // all the surface work on any thread (it touches only that copy and the world's read-only terrain arrays),
        // and Apply uploads the result to a Mesh on the main thread. The landscape runs Compute on worker threads
        // so the area being melted is refreshed every frame without stalling the game.
        public sealed class Job
        {
            internal Workspace work;internal VolumeWorld world;internal Vector3Int start,origin,low,cacheLow;internal int sx,sy,sz,cx,cy,cz,nx,ny,nz,rx,ry,rz,mx,my,mz;internal bool fragment;internal Vector3 offset;
            public Vector3Int chunk;public volatile bool done;public Exception error;
        }
        static readonly Stack<Workspace> pool=new Stack<Workspace>();
        static T[] Buffer<T>(ref T[] data,int count){if(data==null||data.Length<count){int capacity=256;while(capacity<count)capacity*=2;data=new T[capacity];}return data;}

        public static Mesh Build(VolumeWorld world,Vector3Int start,int sx,int sy,int sz,Func<int,FrozenMass> fetch,Vector3 offset,Mesh destination=null)
        {
            var job=Prepare(world,start,sx,sy,sz,fetch,offset);Compute(job);return Apply(job,destination);
        }
        public static Job Prepare(VolumeWorld world,Vector3Int start,int sx,int sy,int sz,Func<int,FrozenMass> fetch,Vector3 offset,bool fill=true)
        {
            var job=new Job{work=pool.Count>0?pool.Pop():new Workspace(),world=world,start=start,sx=sx,sy=sy,sz=sz,fragment=fetch!=null,offset=offset};job.work.Clear();
            fetch=fetch??world.Get;
            job.origin=start*Detail-Vector3Int.one*Halo;
            job.cx=sx*Detail+Halo*2;job.cy=sy*Detail+Halo*2;job.cz=sz*Detail+Halo*2;job.nx=job.cx+1;job.ny=job.cy+1;job.nz=job.cz+1;
            // Separable monotone cubic reconstruction, without ringing. A halo
            // contains the same global samples on either side of a chunk seam.
            var origin=job.origin;job.low=new Vector3Int(Mathf.FloorToInt(origin.x*Step)-1,Mathf.FloorToInt(origin.y*Step)-1,Mathf.FloorToInt(origin.z*Step)-1);
            job.rx=Mathf.FloorToInt((origin.x+job.cx)*Step)-job.low.x+3;job.ry=Mathf.FloorToInt((origin.y+job.cy)*Step)-job.low.y+3;job.rz=Mathf.FloorToInt((origin.z+job.cz)*Step)-job.low.z+3;
            // Every mass the chunk needs, read once, with a margin for the per-vertex material lookups.
            job.cacheLow=job.low-Vector3Int.one*Margin;job.mx=job.rx+2*Margin;job.my=job.ry+2*Margin;job.mz=job.rz+2*Margin;
            var masses=Buffer(ref job.work.masses,job.mx*job.my*job.mz);var c=job.cacheLow;
            if(!job.fragment){if(fill)world.FillMasses(c,job.mx,job.my,job.mz,masses);}
            else for(int z=0;z<job.mz;z++)for(int y=0;y<job.my;y++)for(int x=0;x<job.mx;x++){int gx=c.x+x,gy=c.y+y,gz=c.z+z;masses[(z*job.my+y)*job.mx+x]=VolumeWorld.Valid(gx,gy,gz)?fetch(VolumeWorld.Id(gx,gy,gz)):default;}
            return job;
        }
        // Reads the world into a job prepared with fill=false. Safe to run for many jobs in parallel while the world
        // is not being changed.
        public static void Fill(Job job){if(!job.fragment)job.world.FillMasses(job.cacheLow,job.mx,job.my,job.mz,job.work.masses);}
        const int Margin=3;
        public static Job Compute(Job job)
        {
            try{
            var work=job.work;var world=job.world;bool fragment=job.fragment;Vector3 offset=job.offset;int sx=job.sx,sy=job.sy,sz=job.sz;
            Vector3Int origin=job.origin,low=job.low,cacheLow=job.cacheLow;int cx=job.cx,cy=job.cy,cz=job.cz,nx=job.nx,ny=job.ny,nz=job.nz,rx=job.rx,ry=job.ry,rz=job.rz,mx=job.mx,my=job.my,mz=job.mz;
            int Node(int x,int y,int z)=>(z*ny+y)*nx+x;
            int Cell(int x,int y,int z)=>(z*cy+y)*cx+x;
            Vector3 Position(int x,int y,int z)=>new Vector3(IceLandscape.MinX+.5f+(origin.x+x)*Step,.5f+(origin.y+y)*Step,IceLandscape.Front+.5f+(origin.z+z)*Step);
            var masses=work.masses;
            FrozenMass Cached(int id){var g=VolumeWorld.Grid(id);int x=g.x-cacheLow.x,y=g.y-cacheLow.y,z=g.z-cacheLow.z;return x>=0&&y>=0&&z>=0&&x<mx&&y<my&&z<mz?masses[(z*my+y)*mx+x]:default;}
            Func<int,FrozenMass> fetch=Cached;
            var raw=Buffer(ref work.raw,rx*ry*rz);
            for(int z=0;z<rz;z++)for(int y=0;y<ry;y++)for(int x=0;x<rx;x++){
                var p=low+new Vector3Int(x,y,z);
                var m=masses[((z+Margin)*my+y+Margin)*mx+x+Margin];
                raw[(z*ry+y)*rx+x]=VolumeWorld.Valid(p.x,p.y,p.z)?(fragment?VolumeWorld.Density(m):world.NodeDensity(VolumeWorld.Id(p.x,p.y,p.z),m)):0;
            }
            var passX=Buffer(ref work.passX,nx*ry*rz);
            for(int x=0;x<nx;x++){
                float q=(origin.x+x)*Step-low.x;int b=Mathf.FloorToInt(q);float t=q-b;
                for(int z=0;z<rz;z++)for(int y=0;y<ry;y++){int i=(z*ry+y)*rx+b;passX[(z*ry+y)*nx+x]=VolumeWorld.Cubic(raw[i-1],raw[i],raw[i+1],raw[i+2],t);}
            }
            var passY=Buffer(ref work.passY,nx*ny*rz);
            for(int y=0;y<ny;y++){
                float q=(origin.y+y)*Step-low.y;int b=Mathf.FloorToInt(q);float t=q-b;
                for(int z=0;z<rz;z++)for(int x=0;x<nx;x++){int i=(z*ry+b)*nx+x;passY[(z*ny+y)*nx+x]=VolumeWorld.Cubic(passX[i-nx],passX[i],passX[i+nx],passX[i+2*nx],t);}
            }
            var density=Buffer(ref work.density,nx*ny*nz);
            for(int z=0;z<nz;z++){
                float q=(origin.z+z)*Step-low.z;int b=Mathf.FloorToInt(q);float t=q-b;
                for(int y=0;y<ny;y++)for(int x=0;x<nx;x++){int i=(b*ny+y)*nx+x,stride=nx*ny;density[Node(x,y,z)]=VolumeWorld.Cubic(passY[i-stride],passY[i],passY[i+stride],passY[i+2*stride],t);}
            }
            var positions=work.positions;var original=work.original;
            var cellVertex=Buffer(ref work.cellVertex,cx*cy*cz);Array.Fill(cellVertex,-1,0,cx*cy*cz);var cornerDensity=work.cornerDensity;
            int sy1=nx,sz1=nx*ny;int[] cornerOffset={0,1,1+sz1,sz1,sy1,1+sy1,1+sy1+sz1,sy1+sz1};
            for(int z=0;z<cz;z++)for(int y=0;y<cy;y++){int row=Node(0,y,z);for(int x=0;x<cx;x++){
                int baseNode=row+x;bool solid=false,empty=false;
                for(int k=0;k<8;k++){float d=density[baseNode+cornerOffset[k]];cornerDensity[k]=d;if(d>=Iso)solid=true;else empty=true;}
                if(!solid||!empty)continue;
                Vector3 sum=Vector3.zero;int count=0;
                for(int e=0;e<12;e++){int a=Edges[e,0],b=Edges[e,1];float da=cornerDensity[a],db=cornerDensity[b];if((da>=Iso)==(db>=Iso))continue;sum+=Vector3.Lerp((Vector3)Corners[a],(Vector3)Corners[b],(Iso-da)/(db-da));count++;}
                Vector3 p=Position(x,y,z)+sum*(Step/count);cellVertex[Cell(x,y,z)]=positions.Count;positions.Add(p);original.Add(p);
            }}
            var quads=work.quads;var neighbors=work.neighbors;
            for(int i=0;i<positions.Count;i++){if(i>=neighbors.Count)neighbors.Add(new List<int>(6));else neighbors[i].Clear();}
            void Link(int a,int b){if(!neighbors[a].Contains(b))neighbors[a].Add(b);if(!neighbors[b].Contains(a))neighbors[b].Add(a);}
            void Face(int a,int b,int c,int d,bool positive,bool owned){
                if(a<0||b<0||c<0||d<0)return;if(!positive){int swap=b;b=d;d=swap;}
                quads.Add(new Quad{a=a,b=b,c=c,d=d,owned=owned});Link(a,b);Link(b,c);Link(c,d);Link(d,a);
            }
            for(int z=1;z<cz;z++)for(int y=1;y<cy;y++)for(int x=1;x<cx;x++){
                bool positive=density[Node(x,y,z)]>=Iso;
                bool owned=x>=Halo&&x<Halo+sx*Detail&&y>=Halo&&y<Halo+sy*Detail&&z>=Halo&&z<Halo+sz*Detail;
                if(positive!=(density[Node(x+1,y,z)]>=Iso))Face(cellVertex[Cell(x,y-1,z-1)],cellVertex[Cell(x,y,z-1)],cellVertex[Cell(x,y,z)],cellVertex[Cell(x,y-1,z)],positive,owned);
                if(positive!=(density[Node(x,y+1,z)]>=Iso))Face(cellVertex[Cell(x-1,y,z-1)],cellVertex[Cell(x-1,y,z)],cellVertex[Cell(x,y,z)],cellVertex[Cell(x,y,z-1)],positive,owned);
                if(positive!=(density[Node(x,y,z+1)]>=Iso))Face(cellVertex[Cell(x-1,y-1,z)],cellVertex[Cell(x,y-1,z)],cellVertex[Cell(x,y,z)],cellVertex[Cell(x-1,y,z)],positive,owned);
            }
            // Bounded fairing rounds cuts without moving a vertex more than 30 cm: three passes so a melted bowl
            // reads as worn snow and ice, not the half-metre steps and corners of the grid.
            // Halo includes all dependencies, including normal accumulation.
            for(int pass=0;pass<FairingPasses;pass++){
                var next=Buffer(ref work.next,positions.Count);
                for(int i=0;i<positions.Count;i++){
                    Vector3 average=Vector3.zero;foreach(int n in neighbors[i])average+=positions[n];
                    Vector3 p=neighbors[i].Count==0?positions[i]:Vector3.Lerp(positions[i],average/neighbors[i].Count,.5f);
                    next[i]=original[i]+Vector3.ClampMagnitude(p-original[i],FairingLimit);
                }
                for(int i=0;i<positions.Count;i++)positions[i]=next[i];
            }
            var normals=Buffer(ref work.normals,positions.Count);Array.Clear(normals,0,positions.Count);
            void Accumulate(int a,int b,int c){Vector3 n=Vector3.Cross(positions[b]-positions[a],positions[c]-positions[a]);normals[a]+=n;normals[b]+=n;normals[c]+=n;}
            foreach(var q in quads){Accumulate(q.a,q.b,q.c);Accumulate(q.a,q.c,q.d);}
            // Shade from the smooth density field rather than from the faceted triangles: face normals of a
            // surface-nets mesh pick up every half-cell kink and showed as ripples and dark creases in the light.
            Vector3 basis=Position(0,0,0);
            float D(int x,int y,int z)=>density[Node(Mathf.Clamp(x,0,nx-1),Mathf.Clamp(y,0,ny-1),Mathf.Clamp(z,0,nz-1))];
            Vector3 NodeGradient(int x,int y,int z)=>new Vector3(D(x+1,y,z)-D(x-1,y,z),D(x,y+1,z)-D(x,y-1,z),D(x,y,z+1)-D(x,y,z-1));
            for(int i=0;i<positions.Count;i++){
                Vector3 g=(positions[i]-basis)/Step;int x=Mathf.Clamp(Mathf.FloorToInt(g.x),0,nx-2),y=Mathf.Clamp(Mathf.FloorToInt(g.y),0,ny-2),z=Mathf.Clamp(Mathf.FloorToInt(g.z),0,nz-2);
                float tx=Mathf.Clamp01(g.x-x),ty=Mathf.Clamp01(g.y-y),tz=Mathf.Clamp01(g.z-z);Vector3 sum=Vector3.zero;
                for(int k=0;k<8;k++){var c=Corners[k];float w=(c.x==0?1-tx:tx)*(c.y==0?1-ty:ty)*(c.z==0?1-tz:tz);sum+=NodeGradient(x+c.x,y+c.y,z+c.z)*w;}
                Vector3 face=normals[i].normalized,smooth=-sum;
                // Keep the field normal where it agrees with the geometry; fall back to the face normal on thin edges.
                if(smooth.sqrMagnitude>1e-8f&&Vector3.Dot(smooth.normalized,face)>.2f)normals[i]=Vector3.Slerp(face,smooth.normalized,.8f);
            }
            var vertices=work.vertices;var outputNormals=work.outputNormals;var coordinates=work.coordinates;var colors=work.colors;var indices=work.indices;
            var remap=Buffer(ref work.remap,positions.Count);Array.Fill(remap,-1,0,positions.Count);
            Func<int,FrozenMass> materialFetch=fetch;
            int Vertex(int i){
                if(remap[i]>=0)return remap[i];Vector3 p=positions[i];int output=vertices.Count;remap[i]=output;
                vertices.Add(p-offset);coordinates.Add(p);outputNormals.Add(normals[i].normalized);
                var mass=world.SampleMass(p,materialFetch);colors.Add(new Color(1,Mathf.Clamp01(mass.snow/Mathf.Max(.00001f,mass.Total)),0,1));var n=normals[i].normalized;work.coverage.Add(new Vector2(Mathf.Max(world.SurfaceSnowFraction(p,n,materialFetch),world.SurfaceSnowCoverage(p,n,materialFetch)),1));work.layer.Add(new Vector2(world.SnowLine(p),1));return output;
            }
            void Triangle(int a,int b,int c){if(Vector3.Cross(positions[b]-positions[a],positions[c]-positions[a]).sqrMagnitude<1e-12f)return;indices.Add(Vertex(a));indices.Add(Vertex(b));indices.Add(Vertex(c));}
            foreach(var q in quads)if(q.owned){Triangle(q.a,q.b,q.c);Triangle(q.a,q.c,q.d);}
            }catch(Exception e){job.error=e;}
            job.done=true;return job;
        }
        public static Mesh Apply(Job job,Mesh destination=null)
        {
            var work=job.work;
            try{
                if(job.error!=null)throw new Exception("Surface mesh build failed",job.error);
                var mesh=destination??new Mesh{name="Rounded continuous frozen surface",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};if(destination!=null)mesh.Clear();
                mesh.SetVertices(work.vertices);mesh.SetNormals(work.outputNormals);mesh.SetUVs(0,work.coordinates);mesh.SetUVs(1,work.coverage);mesh.SetUVs(2,work.layer);mesh.SetColors(work.colors);mesh.SetTriangles(work.indices,0);mesh.RecalculateBounds();return mesh;
            }finally{work.Clear();job.work=null;pool.Push(work);}
        }
    }
}
