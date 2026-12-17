using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    // Shared surface vertices; simulation/save keep their 1 m cells.
    public static class VolumeSurfaceNets
    {
        const int Detail=2,Halo=5;
        const float Step=1f/Detail,Iso=.5f;
        static readonly Vector3Int[] Corners={new Vector3Int(0,0,0),new Vector3Int(1,0,0),new Vector3Int(1,0,1),new Vector3Int(0,0,1),new Vector3Int(0,1,0),new Vector3Int(1,1,0),new Vector3Int(1,1,1),new Vector3Int(0,1,1)};
        static readonly int[,] Edges={{0,1},{1,2},{2,3},{3,0},{4,5},{5,6},{6,7},{7,4},{0,4},{1,5},{2,6},{3,7}};
        struct Quad {public int a,b,c,d;public bool owned;}

        public static Mesh Build(VolumeWorld world,Vector3Int start,int sx,int sy,int sz,Func<int,FrozenMass> fetch,Vector3 offset)
        {
            bool fragment=fetch!=null;fetch=fetch??world.Get;
            Vector3Int origin=start*Detail-Vector3Int.one*Halo;
            int cx=sx*Detail+Halo*2,cy=sy*Detail+Halo*2,cz=sz*Detail+Halo*2;
            int nx=cx+1,ny=cy+1,nz=cz+1;
            int Node(int x,int y,int z)=>(z*ny+y)*nx+x;
            int Cell(int x,int y,int z)=>(z*cy+y)*cx+x;
            Vector3 Position(int x,int y,int z)=>new Vector3(IceLandscape.MinX+.5f+(origin.x+x)*Step,.5f+(origin.y+y)*Step,IceLandscape.Front+.5f+(origin.z+z)*Step);

            // Separable monotone cubic reconstruction, without ringing. A halo
            // contains the same global samples on either side of a chunk seam.
            Vector3Int low=new Vector3Int(Mathf.FloorToInt(origin.x*Step)-1,Mathf.FloorToInt(origin.y*Step)-1,Mathf.FloorToInt(origin.z*Step)-1);
            int rx=Mathf.FloorToInt((origin.x+cx)*Step)-low.x+3,ry=Mathf.FloorToInt((origin.y+cy)*Step)-low.y+3,rz=Mathf.FloorToInt((origin.z+cz)*Step)-low.z+3;
            var raw=new float[rx*ry*rz];
            for(int z=0;z<rz;z++)for(int y=0;y<ry;y++)for(int x=0;x<rx;x++){
                var p=low+new Vector3Int(x,y,z);
                raw[(z*ry+y)*rx+x]=VolumeWorld.Valid(p.x,p.y,p.z)?(fragment?VolumeWorld.Density(fetch(VolumeWorld.Id(p.x,p.y,p.z))):world.NodeDensity(VolumeWorld.Id(p.x,p.y,p.z))):0;
            }
            var passX=new float[nx*ry*rz];
            for(int x=0;x<nx;x++){
                float q=(origin.x+x)*Step-low.x;int b=Mathf.FloorToInt(q);float t=q-b;
                for(int z=0;z<rz;z++)for(int y=0;y<ry;y++){int i=(z*ry+y)*rx+b;passX[(z*ry+y)*nx+x]=VolumeWorld.Cubic(raw[i-1],raw[i],raw[i+1],raw[i+2],t);}
            }
            var passY=new float[nx*ny*rz];
            for(int y=0;y<ny;y++){
                float q=(origin.y+y)*Step-low.y;int b=Mathf.FloorToInt(q);float t=q-b;
                for(int z=0;z<rz;z++)for(int x=0;x<nx;x++){int i=(z*ry+b)*nx+x;passY[(z*ny+y)*nx+x]=VolumeWorld.Cubic(passX[i-nx],passX[i],passX[i+nx],passX[i+2*nx],t);}
            }
            var density=new float[nx*ny*nz];
            for(int z=0;z<nz;z++){
                float q=(origin.z+z)*Step-low.z;int b=Mathf.FloorToInt(q);float t=q-b;
                for(int y=0;y<ny;y++)for(int x=0;x<nx;x++){int i=(b*ny+y)*nx+x,stride=nx*ny;density[Node(x,y,z)]=VolumeWorld.Cubic(passY[i-stride],passY[i],passY[i+stride],passY[i+2*stride],t);}
            }
            var positions=new List<Vector3>();var original=new List<Vector3>();
            var cellVertex=new int[cx*cy*cz];Array.Fill(cellVertex,-1);var cornerDensity=new float[8];
            for(int z=0;z<cz;z++)for(int y=0;y<cy;y++)for(int x=0;x<cx;x++){
                bool solid=false,empty=false;
                for(int k=0;k<8;k++){var c=Corners[k];float d=density[Node(x+c.x,y+c.y,z+c.z)];cornerDensity[k]=d;solid|=d>=Iso;empty|=d<Iso;}
                if(!solid||!empty)continue;
                Vector3 sum=Vector3.zero;int count=0;
                for(int e=0;e<12;e++){int a=Edges[e,0],b=Edges[e,1];float da=cornerDensity[a],db=cornerDensity[b];if((da>=Iso)==(db>=Iso))continue;sum+=Vector3.Lerp((Vector3)Corners[a],(Vector3)Corners[b],(Iso-da)/(db-da));count++;}
                Vector3 p=Position(x,y,z)+sum*(Step/count);cellVertex[Cell(x,y,z)]=positions.Count;positions.Add(p);original.Add(p);
            }
            var quads=new List<Quad>();var neighbors=new List<int>[positions.Count];
            for(int i=0;i<neighbors.Length;i++)neighbors[i]=new List<int>(6);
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
            // Bounded fairing rounds cuts without moving a vertex more than 22 cm.
            // Halo includes all dependencies, including normal accumulation.
            for(int pass=0;pass<2;pass++){
                var next=new Vector3[positions.Count];
                for(int i=0;i<positions.Count;i++){
                    Vector3 average=Vector3.zero;foreach(int n in neighbors[i])average+=positions[n];
                    Vector3 p=neighbors[i].Count==0?positions[i]:Vector3.Lerp(positions[i],average/neighbors[i].Count,.42f);
                    next[i]=original[i]+Vector3.ClampMagnitude(p-original[i],.22f);
                }
                for(int i=0;i<next.Length;i++)positions[i]=next[i];
            }
            var normals=new Vector3[positions.Count];
            void Accumulate(int a,int b,int c){Vector3 n=Vector3.Cross(positions[b]-positions[a],positions[c]-positions[a]);normals[a]+=n;normals[b]+=n;normals[c]+=n;}
            foreach(var q in quads){Accumulate(q.a,q.b,q.c);Accumulate(q.a,q.c,q.d);}
            var vertices=new List<Vector3>();var outputNormals=new List<Vector3>();var coordinates=new List<Vector3>();var colors=new List<Color>();var indices=new List<int>();
            var remap=new int[positions.Count];Array.Fill(remap,-1);
            int Vertex(int i){
                if(remap[i]>=0)return remap[i];Vector3 p=positions[i];int output=vertices.Count;remap[i]=output;
                vertices.Add(p-offset);coordinates.Add(p);outputNormals.Add(normals[i].normalized);
                var mass=world.SampleMass(p,fetch);colors.Add(new Color(1,Mathf.Clamp01(mass.snow/Mathf.Max(.00001f,mass.Total)),0,1));return output;
            }
            void Triangle(int a,int b,int c){if(Vector3.Cross(positions[b]-positions[a],positions[c]-positions[a]).sqrMagnitude<1e-12f)return;indices.Add(Vertex(a));indices.Add(Vertex(b));indices.Add(Vertex(c));}
            foreach(var q in quads)if(q.owned){Triangle(q.a,q.b,q.c);Triangle(q.a,q.c,q.d);}
            var mesh=new Mesh{name="Rounded continuous frozen surface",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.SetVertices(vertices);mesh.SetNormals(outputNormals);mesh.SetUVs(0,coordinates);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();return mesh;
        }
    }
}
