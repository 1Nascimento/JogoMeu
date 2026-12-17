using System;
using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    public static class VolumeMesher
    {
        static readonly Vector3Int[] Corners={new Vector3Int(0,0,0),new Vector3Int(1,0,0),new Vector3Int(1,0,1),new Vector3Int(0,0,1),new Vector3Int(0,1,0),new Vector3Int(1,1,0),new Vector3Int(1,1,1),new Vector3Int(0,1,1)};
        static readonly int[,] Tets={{0,5,1,6},{0,1,2,6},{0,2,3,6},{0,3,7,6},{0,7,4,6},{0,4,5,6}};
        struct V {public Vector3 p,n;public float snow,mass,snowMass;}
        public static Mesh Build(VolumeWorld world,Vector3Int start,int sx=8,int sy=8,int sz=8,Func<int,FrozenMass> fetch=null,Vector3 offset=default)
        {
            bool fragment=fetch!=null;fetch=fetch??world.Get;int nx=sx+3,ny=sy+3,nz=sz+3;var density=new float[nx*ny*nz];var snow=new float[density.Length];var massValues=new float[density.Length];
            int Index(int x,int y,int z)=>(z*ny+y)*nx+x;
            for(int z=0;z<nz;z++)for(int y=0;y<ny;y++)for(int x=0;x<nx;x++){var g=start+new Vector3Int(x-1,y-1,z-1);var mass=VolumeWorld.Valid(g.x,g.y,g.z)?fetch(VolumeWorld.Id(g.x,g.y,g.z)):default;int i=Index(x,y,z);density[i]=VolumeWorld.Valid(g.x,g.y,g.z)?(fragment?VolumeWorld.Density(mass):world.NodeDensity(VolumeWorld.Id(g.x,g.y,g.z))):0;snow[i]=mass.snow;massValues[i]=mass.Total;}
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var coordinates=new List<Vector3>();var colors=new List<Color>();var indices=new List<int>();var cube=new V[8];var d=new float[8];var inside=new int[4];var outside=new int[4];
            V Edge(int a,int b){float t=(.5f-d[a])/(d[b]-d[a]);Vector3 p=Vector3.Lerp(cube[a].p,cube[b].p,t);var material=world.SampleMass(p,fetch);return new V{p=p,n=Vector3.Lerp(cube[a].n,cube[b].n,t).normalized,snow=Mathf.Clamp01(material.snow/Mathf.Max(.00001f,material.Total))};}
            void Triangle(V a,V b,V c){if(Vector3.Cross(b.p-a.p,c.p-a.p).sqrMagnitude<.000000001f)return;if(Vector3.Dot(Vector3.Cross(b.p-a.p,c.p-a.p),a.n+b.n+c.n)<0){var swap=b;b=c;c=swap;}int i=vertices.Count;vertices.Add(a.p-offset);vertices.Add(b.p-offset);vertices.Add(c.p-offset);coordinates.Add(a.p);coordinates.Add(b.p);coordinates.Add(c.p);normals.Add(a.n);normals.Add(b.n);normals.Add(c.n);colors.Add(new Color(1,a.snow,0,1));colors.Add(new Color(1,b.snow,0,1));colors.Add(new Color(1,c.snow,0,1));indices.Add(i);indices.Add(i+1);indices.Add(i+2);}
            for(int z=0;z<sz;z++)for(int y=0;y<sy;y++)for(int x=0;x<sx;x++){
                bool solid=false,empty=false;
                for(int k=0;k<8;k++){var c=Corners[k];int ix=x+c.x+1,iy=y+c.y+1,iz=z+c.z+1,i=Index(ix,iy,iz);d[k]=density[i];solid|=d[k]>=.5f;empty|=d[k]<.5f;cube[k]=new V{p=new Vector3(IceLandscape.MinX+start.x+x+c.x+.5f,start.y+y+c.y+.5f,IceLandscape.Front+start.z+z+c.z+.5f),snowMass=snow[i],mass=massValues[i],n=new Vector3(density[Index(ix-1,iy,iz)]-density[Index(ix+1,iy,iz)],density[Index(ix,iy-1,iz)]-density[Index(ix,iy+1,iz)],density[Index(ix,iy,iz-1)]-density[Index(ix,iy,iz+1)]).normalized};}
                if(!solid||!empty)continue;
                for(int t=0;t<6;t++){int ni=0,no=0;for(int k=0;k<4;k++){int c=Tets[t,k];if(d[c]>=.5f)inside[ni++]=c;else outside[no++]=c;}
                    if(ni==0||ni==4)continue;
                    if(ni==1){Triangle(Edge(inside[0],outside[0]),Edge(inside[0],outside[1]),Edge(inside[0],outside[2]));}
                    else if(ni==3){Triangle(Edge(outside[0],inside[0]),Edge(outside[0],inside[1]),Edge(outside[0],inside[2]));}
                    else{var a=Edge(inside[0],outside[0]);var b=Edge(inside[0],outside[1]);var c=Edge(inside[1],outside[0]);var e=Edge(inside[1],outside[1]);Triangle(a,b,c);Triangle(b,e,c);}
                }
            }
            var mesh=new Mesh{name="Smooth frozen density surface",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,coordinates);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();return mesh;
        }
    }
}
