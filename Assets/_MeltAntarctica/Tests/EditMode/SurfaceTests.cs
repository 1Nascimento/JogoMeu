using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MeltAntarctica.Tests
{
    public class SurfaceTests
    {
        static string Key(Vector3 p)=>Mathf.RoundToInt(p.x*10000)+","+Mathf.RoundToInt(p.y*10000)+","+Mathf.RoundToInt(p.z*10000);
        static VolumeWorld Shape(){var v=new VolumeWorld(new ThermalRules(),true);for(int z=77;z<=83;z++)for(int x=5;x<=11;x++)for(int y=3;y<=9;y++){float r=Vector3.Distance(new Vector3(x,y,z),new Vector3(8,6,80));if(r<3.5f)v.Set(VolumeWorld.Id(x,y,z),new FrozenMass(Mathf.Clamp01(3.5f-r),0),false);}return v;}
        [Test] public void RoundedSurfaceIsClosedWithConsistentWinding()
        {
            var v=Shape();var mesh=VolumeMesher.Build(v,new Vector3Int(1,0,73),14,14,14);var p=mesh.vertices;var n=mesh.normals;var t=mesh.triangles;var edges=new Dictionary<string,int>();
            void Edge(int a,int b){string x=Key(p[a]),y=Key(p[b]),key=string.CompareOrdinal(x,y)<0?x+"|"+y:y+"|"+x;edges.TryGetValue(key,out int count);edges[key]=count+1;}
            for(int i=0;i<t.Length;i+=3){int a=t[i],b=t[i+1],c=t[i+2];Vector3 face=Vector3.Cross(p[b]-p[a],p[c]-p[a]);Assert.Greater(face.sqrMagnitude,1e-12f);Assert.Greater(Vector3.Dot(face,n[a]+n[b]+n[c]),0);Edge(a,b);Edge(b,c);Edge(c,a);}
            foreach(int count in edges.Values)Assert.AreEqual(2,count,"Open or duplicate surface edge");Object.DestroyImmediate(mesh);
        }
        [Test] public void NeighborChunksAgreeWithCombinedSurfaceAndNormals()
        {
            var v=Shape();var left=VolumeMesher.Build(v,new Vector3Int(0,0,72));var right=VolumeMesher.Build(v,new Vector3Int(8,0,72));var combined=VolumeMesher.Build(v,new Vector3Int(0,0,72),16,8,8);
            var reference=new Dictionary<string,Vector3>();var p=combined.vertices;var n=combined.normals;for(int i=0;i<p.Length;i++)reference[Key(p[i])]=n[i];
            foreach(var part in new[]{left,right}){p=part.vertices;n=part.normals;for(int i=0;i<p.Length;i++){Assert.IsTrue(reference.TryGetValue(Key(p[i]),out var expected),"Chunk vertex differs from continuous mesh");Assert.Less(Vector3.Distance(expected,n[i]),.0001f);}}
            Object.DestroyImmediate(left);Object.DestroyImmediate(right);Object.DestroyImmediate(combined);
        }
        [Test] public void IrregularDetachedPieceKeepsItsRefinedSurface()
        {
            var v=Shape();var piece=new FrozenFragment{pivot=VolumeWorld.Center(VolumeWorld.Id(8,6,80))};
            foreach(var cell in v.edits)piece.cells.Add(cell.Key,cell.Value);
            var start=new Vector3Int(1,0,73);var terrain=VolumeMesher.Build(v,start,14,14,14);
            foreach(int id in piece.cells.Keys)v.Set(id,default,false);
            var fragment=VolumeMesher.Build(v,start,14,14,14,piece.Get,piece.pivot);
            try{
                Assert.Greater(terrain.vertexCount,0);Assert.AreEqual(terrain.vertexCount,fragment.vertexCount);
                CollectionAssert.AreEqual(terrain.triangles,fragment.triangles);
                var expected=terrain.vertices;var actual=fragment.vertices;var en=terrain.normals;var an=fragment.normals;
                for(int i=0;i<expected.Length;i++){
                    Assert.Less(Vector3.Distance(expected[i],actual[i]+piece.pivot),.00001f,"Detaching must only change the coordinate origin");
                    Assert.Less(Vector3.Distance(en[i],an[i]),.00001f,"Detaching must preserve the smooth normals");
                }
            }finally{Object.DestroyImmediate(terrain);Object.DestroyImmediate(fragment);}
        }
        [Test] public void CubicReconstructionNeverOvershootsOrCreatesDensity()
        {
            for(int i=0;i<=100;i++){float t=i/100f;Assert.That(VolumeWorld.Cubic(0,0,1,0,t),Is.InRange(0f,1f));Assert.AreEqual(0,VolumeWorld.Cubic(1,0,0,1,t));Assert.AreEqual(.3f,VolumeWorld.Cubic(.3f,.3f,.3f,.3f,t),.00001f);}
        }
        [Test] public void RemovingSupportDoesNotInflateRemainingSurfaceSample()
        {
            var v=new VolumeWorld();int gx=96,gz=92,top=0;for(int y=0;y<VolumeWorld.NY;y++)if(v.Get(VolumeWorld.Id(gx,y,gz)).Total>0)top=y;
            int id=VolumeWorld.Id(gx,top,gz);float before=v.NodeDensity(id);v.Set(VolumeWorld.Id(gx,top-1,gz),default,false);Assert.AreEqual(before,v.NodeDensity(id));
            var original=v.Get(id);float last=before;for(int i=1;i<=100;i++){float keep=1-i/100f;v.Set(id,new FrozenMass(original.ice*keep,original.snow*keep),false);float current=v.NodeDensity(id);Assert.LessOrEqual(current,last+.000001f);last=current;}Assert.AreEqual(0,last);
        }
        [Test] public void DirtyHaloIncludesBothSidesOfCubicAndFairingDependencies()
        {
            var v=new VolumeWorld(new ThermalRules(),true);v.Set(VolumeWorld.Id(11,11,83),new FrozenMass(1,0),false);Assert.Contains(new Vector3Int(0,0,9),new List<Vector3Int>(v.dirty));Assert.Contains(new Vector3Int(1,1,10),new List<Vector3Int>(v.dirty));
        }
        [Test] public void MeltingMovesTheSurfaceThroughACellContinuously()
        {
            var v=new VolumeWorld();int id=VolumeWorld.Id(36,4,292);var m=v.Get(id);Assert.Greater(m.ice,0);Assert.Greater(v.NodeDensity(id),.5f);
            float last=v.NodeDensity(id);foreach(float left in new[]{.9f,.75f,.6f,.5f,.4f}){float d=v.NodeDensity(id,new FrozenMass(m.ice*left,0));Assert.LessOrEqual(d,last+1e-6f,"Density falls as mass is removed");Assert.Less(last-d,.2f,"No sudden jump");last=d;}
            Assert.Greater(v.NodeDensity(id,new FrozenMass(m.ice*.75f,0)),.5f,"A cell three quarters full is still solid");Assert.Less(v.NodeDensity(id,new FrozenMass(m.ice*.4f,0)),.5f,"A cell under half full is open");
            // The surface keeps moving through the cell to the end: a nearly empty cell is barely there, not a full lump.
            Assert.Less(v.NodeDensity(id,new FrozenMass(m.ice*.05f,0)),.15f,"A nearly empty cell is drawn as nearly gone");
            // Remains on solid ice stay as part of the surface until they melt; erasing them made the surface jump.
            float melted=v.MeltCell(id,m.ice*.75f*24);Assert.AreEqual(m.ice*.25f,v.Get(id).Total,1e-4,"The rest of the cell is still there");Assert.AreEqual(m.ice*.75f,melted,1e-4);
            melted=v.MeltCell(id,m.ice*24);Assert.AreEqual(0,v.Get(id).Total,1e-6);Assert.AreEqual(m.ice*.25f,melted,1e-4);
        }
    }
}
