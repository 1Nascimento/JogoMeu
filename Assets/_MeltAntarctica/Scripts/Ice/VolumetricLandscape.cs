using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed class MeltableVolume:MonoBehaviour{}
    public sealed class VolumetricLandscape:MonoBehaviour
    {
        sealed class Tile{public GameObject go;public Mesh mesh;public MeshCollider collider;}
        sealed class Body{public GameObject go;public Mesh mesh;public Rigidbody rb;public int revision=-1;public bool waiting=true;public BoxCollider[] boxes;}
        readonly Dictionary<Vector3Int,Tile> tiles=new Dictionary<Vector3Int,Tile>();readonly Dictionary<int,Body> bodies=new Dictionary<int,Body>();
        VolumeWorld volume;Material frozen,groundMaterial;Mesh floor,gate,rockEdge;GameObject gateObject;bool unlocked;public bool authority=true;
        public int MeshRevision{get;private set;}public int CollisionRevision{get;private set;}
        public Mesh FirstMesh {get{foreach(var tile in tiles.Values)if(tile.mesh!=null&&tile.mesh.vertexCount>0)return tile.mesh;return null;}}
        public Material FrozenMaterial=>frozen;
        public void Generate(ExpeditionState state,Material shared)
        {
            volume=state.volume;groundMaterial=shared;var appearance=Resources.Load<Material>("FrozenSurface/FrozenLayers");frozen=appearance!=null?new Material(appearance):new Material(Shader.Find("Melt Antarctica/Volumetric Ice"));CreateGround(state.secondRegion);unlocked=state.secondRegion;
            var initial=new HashSet<Vector3Int>(volume.InitialChunks());foreach(var c in volume.dirty)initial.Add(c);foreach(var c in initial)Rebuild(c);volume.dirty.Clear();Sync(state,true);
        }
        void CreateGround(bool open)
        {
            const int n=97;var v=new Vector3[n*n];var color=new Color[v.Length];var tris=new int[96*96*6];int k=0;
            for(int z=0;z<n;z++)for(int x=0;x<n;x++){float px=-96+x*2,pz=-6+z*2;v[z*n+x]=new Vector3(px,IceLandscape.Bedrock(px,pz),pz);color[z*n+x]=new Color(0,0,0,1);if(x<96&&z<96){int a=z*n+x;tris[k++]=a;tris[k++]=a+n;tris[k++]=a+1;tris[k++]=a+1;tris[k++]=a+n;tris[k++]=a+n+1;}}
            floor=new Mesh{name="Permanent undissolvable bedrock",vertices=v,colors=color,triangles=tris};floor.RecalculateNormals();var rock=new GameObject(floor.name);rock.transform.SetParent(transform,false);rock.AddComponent<MeshFilter>().sharedMesh=floor;rock.AddComponent<MeshRenderer>().sharedMaterial=groundMaterial;rock.AddComponent<MeshCollider>().sharedMesh=floor;rock.AddComponent<FootstepMaterial>().surface=FootSurface.Ground;
            var edgePoints=new List<Vector3>();var edgeColors=new List<Color>();var edgeIndices=new List<int>();
            void RockSegment(Vector3 a,Vector3 b){int first=edgePoints.Count;edgePoints.Add(new Vector3(a.x,IceLandscape.Bedrock(a.x,a.z)-.15f,a.z));edgePoints.Add(new Vector3(b.x,IceLandscape.Bedrock(b.x,b.z)-.15f,b.z));edgePoints.Add(a);edgePoints.Add(b);for(int i=0;i<4;i++)edgeColors.Add(Color.black);edgeIndices.AddRange(new[]{first,first+2,first+1,first+1,first+2,first+3,first+1,first+2,first,first+3,first+2,first+1});}
            for(int i=0;i<96;i++){
                float x=-96+i*2,z=-6+i*2;
                RockSegment(new Vector3(x,IceLandscape.OutsideHeight(x,-6.01f),-6),new Vector3(x+2,IceLandscape.OutsideHeight(x+2,-6.01f),-6));
                RockSegment(new Vector3(x,IceLandscape.OutsideHeight(x,186.01f),186),new Vector3(x+2,IceLandscape.OutsideHeight(x+2,186.01f),186));
                RockSegment(new Vector3(-96,IceLandscape.OutsideHeight(-96.01f,z),z),new Vector3(-96,IceLandscape.OutsideHeight(-96.01f,z+2),z+2));
                RockSegment(new Vector3(96,IceLandscape.OutsideHeight(96.01f,z),z),new Vector3(96,IceLandscape.OutsideHeight(96.01f,z+2),z+2));
            }
            rockEdge=new Mesh{name="Permanent perimeter rock foundation"};rockEdge.SetVertices(edgePoints);rockEdge.SetColors(edgeColors);rockEdge.SetTriangles(edgeIndices,0);rockEdge.RecalculateNormals();var edgeObject=new GameObject(rockEdge.name);edgeObject.transform.SetParent(transform,false);edgeObject.AddComponent<MeshFilter>().sharedMesh=rockEdge;edgeObject.AddComponent<MeshRenderer>().sharedMaterial=groundMaterial;edgeObject.AddComponent<MeshCollider>().sharedMesh=rockEdge;
            const int rows=9;var gv=new Vector3[n*rows];var gc=new Color[gv.Length];var gt=new List<int>();for(int z=0;z<rows;z++)for(int x=0;x<n;x++){float px=-96+x*2,pz=82+z*2;gv[z*n+x]=new Vector3(px,IceLandscape.Bedrock(px,pz)+(open?0:IceLandscape.RegionSnow(px,pz)),pz);gc[z*n+x]=Color.red;if(z<rows-1&&x<n-1){int a=z*n+x;gt.AddRange(new[]{a,a+n,a+1,a+1,a+n,a+n+1});}}
            gate=new Mesh{name="Fixed regional snow pass",vertices=gv,colors=gc,triangles=gt.ToArray()};gate.RecalculateNormals();gateObject=new GameObject(gate.name);gateObject.transform.SetParent(transform,false);gateObject.AddComponent<MeshFilter>().sharedMesh=gate;gateObject.AddComponent<MeshRenderer>().sharedMaterial=groundMaterial;gateObject.AddComponent<MeshCollider>().sharedMesh=gate;gateObject.SetActive(!open);
        }
        void Rebuild(Vector3Int chunk)
        {
            if(chunk.x<0||chunk.x>=24||chunk.z<0||chunk.z>=24||chunk.y<0||chunk.y>=9)return;
            var start=chunk*VolumeWorld.Chunk;int sx=8,sy=8,sz=8;if(chunk.y==0){start.y--;sy++;}if(chunk.x==0){start.x--;sx++;}if(chunk.z==0){start.z--;sz++;}
            var mesh=VolumeMesher.Build(volume,start,sx,sy,sz);
            if(!tiles.TryGetValue(chunk,out var tile)){
                if(mesh.vertexCount==0){Destroy(mesh);return;}var go=new GameObject("Frozen volume chunk "+chunk);go.transform.SetParent(transform,false);go.AddComponent<MeltableVolume>();tile=new Tile{go=go,collider=go.AddComponent<MeshCollider>()};go.AddComponent<MeshFilter>();go.AddComponent<MeshRenderer>().sharedMaterial=frozen;tiles[chunk]=tile;
            }
            tile.collider.sharedMesh=null;if(tile.mesh!=null)Destroy(tile.mesh);tile.mesh=mesh;tile.go.GetComponent<MeshFilter>().sharedMesh=mesh;tile.collider.sharedMesh=mesh.vertexCount==0?null:mesh;MeshRevision++;CollisionRevision=MeshRevision;
        }
        public void Sync(ExpeditionState state,bool force=false)
        {
            volume=state.volume;if(unlocked!=state.secondRegion){unlocked=state.secondRegion;gateObject.SetActive(!unlocked);}
            int budget=force?int.MaxValue:6;var done=new List<Vector3Int>();foreach(var c in volume.dirty){Rebuild(c);done.Add(c);if(--budget<=0)break;}foreach(var c in done)volume.dirty.Remove(c);
            var alive=new HashSet<int>();var empty=new List<FrozenFragment>();
            foreach(var f in volume.fragments){if(f.cells.Count==0){empty.Add(f);continue;}alive.Add(f.id);if(!bodies.TryGetValue(f.id,out var b)){
                    var go=new GameObject("Detached frozen mass "+f.id);go.transform.SetParent(transform,false);go.transform.SetPositionAndRotation(f.position,f.rotation);go.AddComponent<MeltableVolume>();go.AddComponent<MeshFilter>();go.AddComponent<MeshRenderer>().sharedMaterial=frozen;var rb=go.AddComponent<Rigidbody>();rb.isKinematic=true;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.Discrete;rb.linearDamping=.15f;rb.angularDamping=.65f;rb.sleepThreshold=.05f;b=new Body{go=go,rb=rb};bodies[f.id]=b;
                }
                if(b.revision!=f.revision)RebuildBody(b,f);
                if(authority){bool waiting=b.waiting&&volume.dirty.Count>0;if(b.waiting&&!waiting){b.rb.isKinematic=false;b.rb.linearVelocity=f.velocity;if(f.sleeping)b.rb.Sleep();b.waiting=false;}
                    f.position=b.go.transform.position;f.rotation=b.go.transform.rotation;if(!b.waiting)f.velocity=b.rb.linearVelocity;f.sleeping=!b.waiting&&b.rb.IsSleeping();
                }else{b.rb.isKinematic=true;b.go.transform.position=force?f.position:Vector3.Lerp(b.go.transform.position,f.position,1-Mathf.Exp(-Time.deltaTime*15));b.go.transform.rotation=Quaternion.Slerp(b.go.transform.rotation,f.rotation,1-Mathf.Exp(-Time.deltaTime*15));}
            }
            if(authority)foreach(var f in empty)volume.fragments.Remove(f);
            var gone=new List<int>();foreach(var pair in bodies)if(!alive.Contains(pair.Key)){Destroy(pair.Value.go);if(pair.Value.mesh!=null)Destroy(pair.Value.mesh);gone.Add(pair.Key);}foreach(int id in gone)bodies.Remove(id);
        }
        void RebuildBody(Body b,FrozenFragment f)
        {
            var min=new Vector3Int(191,71,191);var max=Vector3Int.zero;foreach(int id in f.cells.Keys){var g=VolumeWorld.Grid(id);min=Vector3Int.Min(min,g);max=Vector3Int.Max(max,g);}min-=Vector3Int.one;
            var mesh=VolumeMesher.Build(volume,min,max.x-min.x+2,max.y-min.y+2,max.z-min.z+2,f.Get,f.pivot);if(b.mesh!=null)Destroy(b.mesh);b.mesh=mesh;b.go.GetComponent<MeshFilter>().sharedMesh=mesh;
            if(b.boxes!=null)foreach(var box in b.boxes)Destroy(box);var groups=new Dictionary<int,Bounds>();Vector3 midpoint=(VolumeWorld.Center(VolumeWorld.Id(Mathf.Max(0,min.x),Mathf.Max(0,min.y),Mathf.Max(0,min.z)))+VolumeWorld.Center(VolumeWorld.Id(max.x,max.y,max.z)))*.5f;
            foreach(int id in f.cells.Keys){var p=VolumeWorld.Center(id)-f.pivot;var absolute=p+f.pivot;int bin=(absolute.x>midpoint.x?1:0)|(absolute.y>midpoint.y?2:0)|(absolute.z>midpoint.z?4:0);if(!groups.TryGetValue(bin,out var bounds))bounds=new Bounds(p,Vector3.one);else bounds.Encapsulate(new Bounds(p,Vector3.one));groups[bin]=bounds;}
            var boxes=new List<BoxCollider>();foreach(var bounds in groups.Values){var box=b.go.AddComponent<BoxCollider>();box.center=bounds.center;box.size=Vector3.Max(bounds.size,Vector3.one*.1f);boxes.Add(box);}b.boxes=boxes.ToArray();b.rb.mass=Mathf.Max(.1f,f.Mass*900);b.revision=f.revision;
        }
        public static float ObstacleDistance(Vector3 origin,Vector3 direction,float range)
        {
            float closest=range+1;foreach(var hit in Physics.RaycastAll(origin,direction,range,~0,QueryTriggerInteraction.Ignore))if(hit.collider.GetComponentInParent<MeltableVolume>()==null){var robot=hit.collider.GetComponentInParent<AutomationActor>();if(robot!=null&&hit.collider.bounds.Contains(origin))continue;closest=Mathf.Min(closest,hit.distance);}return closest;
        }
        void OnDestroy(){foreach(var t in tiles.Values)if(t.mesh!=null)Destroy(t.mesh);foreach(var b in bodies.Values)if(b.mesh!=null)Destroy(b.mesh);if(floor!=null)Destroy(floor);if(gate!=null)Destroy(gate);if(rockEdge!=null)Destroy(rockEdge);if(frozen!=null)Destroy(frozen);}
    }
}
