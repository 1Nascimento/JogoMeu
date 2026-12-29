using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed class MeltableVolume:MonoBehaviour{}
    public sealed class VolumetricLandscape:MonoBehaviour
    {
        sealed class Tile{public GameObject go;public Mesh mesh;public MeshCollider collider;public int revision;}
        sealed class Body{public GameObject go;public Mesh mesh;public Rigidbody rb;public int revision=-1;public bool waiting=true;public float restedAt=-1;public BoxCollider[] boxes;public readonly Dictionary<Vector3Int,int> requiredCollisions=new Dictionary<Vector3Int,int>();}
        readonly Dictionary<Vector3Int,Tile> tiles=new Dictionary<Vector3Int,Tile>();readonly Dictionary<int,Body> bodies=new Dictionary<int,Body>();
        readonly HashSet<int> aliveScratch=new HashSet<int>();readonly List<FrozenFragment> emptyScratch=new List<FrozenFragment>(),settled=new List<FrozenFragment>();readonly List<int> goneScratch=new List<int>();
        public float restSeconds=1.5f;public int EmbeddedFragments{get;private set;}
        VolumeWorld volume;Material frozen,groundMaterial;Mesh floor,gate,rockEdge;GameObject gateObject;bool unlocked;public bool authority=true;
        public int MeshRevision{get;private set;}public int CollisionRevision{get;private set;}
        public event System.Action<Bounds> CollisionChanged;
        [Header("Orçamento de reconstrução durante a partida")]
        [Range(1,8)] public int maxChunksPerFrame=2;
        [Range(1,12)] public float meshBudgetMilliseconds=4;
        // Debris that has just been written back to the grid stays on screen, frozen in place, until the terrain
        // chunks under it have been rebuilt through the normal budget (those chunks go first). Rebuilding them all
        // at once used to cost a visible hitch every time a block came to rest.
        sealed class Lingering{public Body body;public readonly HashSet<Vector3Int> chunks=new HashSet<Vector3Int>();public float since;}
        static readonly Unity.Profiling.ProfilerMarker mGroup=new("Melt.Terrain.Group"),mPrepare=new("Melt.Terrain.Prepare"),mSync=new("Melt.Terrain.SyncRebuild"),mBodies=new("Melt.Terrain.Bodies"),mMesh=new("Melt.Terrain.Mesh"),mCollider=new("Melt.Terrain.Collider");
        public static long BuildTicks,ColliderTicks;public static int RebuildCount;
        readonly List<Vector3Int> heatChunks=new List<Vector3Int>();readonly List<VolumeSurfaceNets.Job> group=new List<VolumeSurfaceNets.Job>();readonly HashSet<Vector3Int> pending=new HashSet<Vector3Int>();
        public bool IsPending(Vector3Int chunk)=>pending.Contains(chunk);
        bool GroupDone(){foreach(var j in group)if(!j.done)return false;return true;}
        static readonly System.Threading.Tasks.ParallelOptions BuildOptions=new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=Mathf.Max(2,System.Environment.ProcessorCount-4)};
        public static int GroupRefreshes;public static long PrepareTicks;const int GroupLimit=40;int lastHeat=-1000;
        void FinishGroup(){GroupRefreshes++;foreach(var j in group){while(!j.done)System.Threading.Thread.Yield();}pending.Clear();
            // A failed build never leaves a chunk stuck on an old surface: it goes back to the dirty set and is rebuilt.
            applied.Clear();foreach(var j in group){try{var tile=ApplyMesh(j);if(tile!=null)applied.Add((tile,j.chunk));}catch(System.Exception e){Debug.LogException(e);volume.dirty.Add(j.chunk);}}group.Clear();
            int count=0;foreach(var a in applied)if(a.tile.mesh.vertexCount>0)count++;
            if(count>1){mCollider.Begin();var ids=new Unity.Collections.NativeArray<EntityId>(count,Unity.Collections.Allocator.TempJob);int k=0;var options=MeshColliderCookingOptions.None;
                foreach(var a in applied)if(a.tile.mesh.vertexCount>0){ids[k++]=a.tile.mesh.GetEntityId();options=a.tile.collider.cookingOptions;}
                try{Unity.Jobs.IJobParallelForExtensions.Schedule(new BakeJob{meshes=ids,options=options},count,1).Complete();}finally{ids.Dispose();}mCollider.End();}
            foreach(var a in applied){try{ApplyCollider(a.tile,a.chunk);}catch(System.Exception e){Debug.LogException(e);volume.dirty.Add(a.chunk);}}applied.Clear();}

        readonly List<Lingering> lingering=new List<Lingering>();readonly List<Vector3Int> priorityChunks=new List<Vector3Int>();
        readonly Queue<Vector3Int> rebuildQueue=new Queue<Vector3Int>();readonly HashSet<Vector3Int> queuedChunks=new HashSet<Vector3Int>();
        public Mesh FirstMesh {get{foreach(var tile in tiles.Values)if(tile.mesh!=null&&tile.mesh.vertexCount>0)return tile.mesh;return null;}}
        public Material FrozenMaterial=>frozen;
        public void Generate(ExpeditionState state,Material shared)
        {
            EnsureNoiseTexture();volume=state.volume;groundMaterial=shared;var appearance=Resources.Load<Material>("FrozenSurface/FrozenLayers");frozen=appearance!=null?new Material(appearance):new Material(Shader.Find("Melt Antarctica/Volumetric Ice"));CreateGround(state.secondRegion);unlocked=state.secondRegion;
            var initial=new HashSet<Vector3Int>(volume.InitialChunks());foreach(var c in volume.dirty)initial.Add(c);foreach(var c in initial)Rebuild(c);volume.dirty.Clear();Sync(state,true);
        }
        void CreateGround(bool open)
        {
            const int n=VolumeWorld.NX/2+1,depth=VolumeWorld.NZ/2+1;var v=new Vector3[n*depth];var color=new Color[v.Length];var tris=new int[(n-1)*(depth-1)*6];int k=0;
            for(int z=0;z<depth;z++)for(int x=0;x<n;x++){float px=-96+x*2,pz=IceLandscape.Front+z*2;v[z*n+x]=new Vector3(px,IceLandscape.Bedrock(px,pz),pz);color[z*n+x]=IceLandscape.Barrier(px,pz)>.5f?Color.red:new Color(0,0,0,1);if(x<n-1&&z<depth-1){int a=z*n+x;tris[k++]=a;tris[k++]=a+n;tris[k++]=a+1;tris[k++]=a+1;tris[k++]=a+n;tris[k++]=a+n+1;}}
            floor=new Mesh{name="Permanent undissolvable bedrock",vertices=v,colors=color,triangles=tris};floor.RecalculateNormals();var rock=new GameObject(floor.name);rock.transform.SetParent(transform,false);rock.AddComponent<MeshFilter>().sharedMesh=floor;rock.AddComponent<MeshRenderer>().sharedMaterial=groundMaterial;rock.AddComponent<MeshCollider>().sharedMesh=floor;rock.AddComponent<FootstepMaterial>().surface=FootSurface.Ground;
            var edgePoints=new List<Vector3>();var edgeColors=new List<Color>();var edgeIndices=new List<int>();
            void RockSegment(Vector3 a,Vector3 b){int first=edgePoints.Count;edgePoints.Add(new Vector3(a.x,IceLandscape.Bedrock(a.x,a.z)-.15f,a.z));edgePoints.Add(new Vector3(b.x,IceLandscape.Bedrock(b.x,b.z)-.15f,b.z));edgePoints.Add(a);edgePoints.Add(b);for(int i=0;i<4;i++)edgeColors.Add(Color.black);edgeIndices.AddRange(new[]{first,first+2,first+1,first+1,first+2,first+3,first+1,first+2,first,first+3,first+2,first+1});}
            for(int i=0;i<n-1;i++){
                float x=IceLandscape.MinX+i*2;
                RockSegment(new Vector3(x,IceLandscape.OutsideHeight(x,IceLandscape.Front-.01f),IceLandscape.Front),new Vector3(x+2,IceLandscape.OutsideHeight(x+2,IceLandscape.Front-.01f),IceLandscape.Front));
                RockSegment(new Vector3(x,IceLandscape.OutsideHeight(x,IceLandscape.Back+.01f),IceLandscape.Back),new Vector3(x+2,IceLandscape.OutsideHeight(x+2,IceLandscape.Back+.01f),IceLandscape.Back));
            }
            for(int i=0;i<depth-1;i++){float z=IceLandscape.Front+i*2;
                RockSegment(new Vector3(-96,IceLandscape.OutsideHeight(-96.01f,z),z),new Vector3(-96,IceLandscape.OutsideHeight(-96.01f,z+2),z+2));
                RockSegment(new Vector3(96,IceLandscape.OutsideHeight(96.01f,z),z),new Vector3(96,IceLandscape.OutsideHeight(96.01f,z+2),z+2));
            }
            rockEdge=new Mesh{name="Permanent perimeter rock foundation"};rockEdge.SetVertices(edgePoints);rockEdge.SetColors(edgeColors);rockEdge.SetTriangles(edgeIndices,0);rockEdge.RecalculateNormals();var edgeObject=new GameObject(rockEdge.name);edgeObject.transform.SetParent(transform,false);edgeObject.AddComponent<MeshFilter>().sharedMesh=rockEdge;edgeObject.AddComponent<MeshRenderer>().sharedMaterial=groundMaterial;edgeObject.AddComponent<MeshCollider>().sharedMesh=rockEdge;
            const int rows=9;var gv=new Vector3[n*rows];var gc=new Color[gv.Length];var gt=new List<int>();for(int z=0;z<rows;z++)for(int x=0;x<n;x++){float px=-96+x*2,pz=82+z*2;gv[z*n+x]=new Vector3(px,IceLandscape.Bedrock(px,pz)+(open?0:IceLandscape.RegionSnow(px,pz)),pz);gc[z*n+x]=Color.red;if(z<rows-1&&x<n-1){int a=z*n+x;gt.AddRange(new[]{a,a+n,a+1,a+1,a+n,a+n+1});}}
            gate=new Mesh{name="Fixed regional snow pass",vertices=gv,colors=gc,triangles=gt.ToArray()};gate.RecalculateNormals();gateObject=new GameObject(gate.name);gateObject.transform.SetParent(transform,false);gateObject.AddComponent<MeshFilter>().sharedMesh=gate;gateObject.AddComponent<MeshRenderer>().sharedMaterial=groundMaterial;gateObject.AddComponent<MeshCollider>().sharedMesh=gate;gateObject.SetActive(!open);
        }
        void Rebuild(Vector3Int chunk)
        {
            if(!ValidChunk(chunk))return;
            long t0=System.Diagnostics.Stopwatch.GetTimestamp();var job=PrepareChunk(chunk);VolumeSurfaceNets.Compute(job);BuildTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-t0;ApplyChunk(job);
        }
        static bool ValidChunk(Vector3Int chunk)=>chunk.x>=0&&chunk.x<VolumeWorld.NX/VolumeWorld.Chunk&&chunk.z>=0&&chunk.z<VolumeWorld.NZ/VolumeWorld.Chunk&&chunk.y>=0&&chunk.y<VolumeWorld.NY/VolumeWorld.Chunk;
        static void ChunkBox(Vector3Int chunk,out Vector3Int start,out int sx,out int sy,out int sz){start=chunk*VolumeWorld.Chunk;sx=8;sy=8;sz=8;if(chunk.y==0){start.y--;sy++;}if(chunk.x==0){start.x--;sx++;}if(chunk.z==0){start.z--;sz++;}}
        VolumeSurfaceNets.Job PrepareChunk(Vector3Int chunk,bool fill=true){ChunkBox(chunk,out var start,out int sx,out int sy,out int sz);var job=VolumeSurfaceNets.Prepare(volume,start,sx,sy,sz,null,default,fill);job.chunk=chunk;return job;}
        void ApplyChunk(VolumeSurfaceNets.Job job){var tile=ApplyMesh(job);if(tile!=null)ApplyCollider(tile,job.chunk);}
        // Swaps the new surface in and returns its tile, with the collider still detached; null when nothing is there.
        Tile ApplyMesh(VolumeSurfaceNets.Job job)
        {
            var chunk=job.chunk;
            tiles.TryGetValue(chunk,out var tile);if(tile!=null)tile.collider.sharedMesh=null;
            mMesh.Begin();var mesh=VolumeSurfaceNets.Apply(job,tile?.mesh);mMesh.End();RebuildCount++;
            if(tile==null){
                if(mesh.vertexCount==0){Destroy(mesh);return null;}var go=new GameObject("Frozen volume chunk "+chunk);go.transform.SetParent(transform,false);go.AddComponent<MeltableVolume>();tile=new Tile{go=go,collider=go.AddComponent<MeshCollider>()};go.AddComponent<MeshFilter>();go.AddComponent<MeshRenderer>().sharedMaterial=frozen;tiles[chunk]=tile;
            }
            if(tile.mesh!=null&&tile.mesh!=mesh)Destroy(tile.mesh);tile.mesh=mesh;tile.go.GetComponent<MeshFilter>().sharedMesh=mesh;return tile;
        }
        void ApplyCollider(Tile tile,Vector3Int chunk)
        {
            ChunkBox(chunk,out var start,out int sx,out int sy,out int sz);var mesh=tile.mesh;
            long t1=System.Diagnostics.Stopwatch.GetTimestamp();mCollider.Begin();tile.collider.sharedMesh=mesh.vertexCount==0?null:mesh;mCollider.End();ColliderTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-t1;MeshRevision++;CollisionRevision=MeshRevision;
            tile.revision=MeshRevision;
            CollisionChanged?.Invoke(new Bounds(new Vector3(IceLandscape.MinX+start.x+sx*.5f,start.y+sy*.5f,IceLandscape.Front+start.z+sz*.5f),new Vector3(sx+1,sy+1,sz+1)));
        }
        // PhysX cooking of a whole group runs on the job workers at once; assigning the collider afterwards reuses
        // the cooked data instead of cooking again on the main thread.
        struct BakeJob:Unity.Jobs.IJobParallelFor{[Unity.Collections.ReadOnly] public Unity.Collections.NativeArray<EntityId> meshes;public MeshColliderCookingOptions options;public void Execute(int i)=>Physics.BakeMesh(meshes[i],false,options);}
        readonly List<(Tile tile,Vector3Int chunk)> applied=new List<(Tile,Vector3Int)>();
        static Texture2D noiseTexture;
        // Random values for the ice shader's value noise (see VolumetricIce.shader): G is R shifted by (37,17).
        public static void EnsureNoiseTexture()
        {
            if(noiseTexture!=null)return;const int N=256;var random=new System.Random(20871);var r=new byte[N*N];random.NextBytes(r);var data=new byte[N*N*2];
            for(int y=0;y<N;y++)for(int x=0;x<N;x++){int i=y*N+x;data[i*2]=r[i];data[i*2+1]=r[((y+17)%N)*N+(x+37)%N];}
            noiseTexture=new Texture2D(N,N,TextureFormat.RG16,false,true){name="Ice value noise",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear,anisoLevel=0};noiseTexture.SetPixelData(data,0);noiseTexture.Apply(false,true);
            Shader.SetGlobalTexture("_MeltNoise",noiseTexture);
        }
        ParticleSystem powder;
        // A puff of loose powder wherever the grid moved snow, so a fall reads as snow falling and not as the
        // surface simply reshaping. One pooled particle system; nothing is spawned per voxel.
        void EmitPowder()
        {
            var bursts=volume.snowBursts;if(bursts.Count==0)return;
            if(powder==null){
                var go=new GameObject("Falling snow powder");go.transform.SetParent(transform,false);powder=go.AddComponent<ParticleSystem>();powder.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=powder.main;main.loop=false;main.playOnAwake=false;main.startLifetime=new ParticleSystem.MinMaxCurve(.7f,1.4f);main.startSpeed=new ParticleSystem.MinMaxCurve(.2f,1.1f);main.startSize=new ParticleSystem.MinMaxCurve(.18f,.5f);
                main.startColor=new Color(.95f,.97f,1,.55f);main.gravityModifier=.35f;main.maxParticles=600;main.simulationSpace=ParticleSystemSimulationSpace.World;
                var emission=powder.emission;emission.rateOverTime=0;var shape=powder.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=Vector3.one*.9f;
                var renderer=powder.GetComponent<ParticleSystemRenderer>();var m=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));BetaWorld.ConfigureVapor(m);
                var round=new Texture2D(32,32,TextureFormat.RGBA32,false);var pixels=new Color[1024];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float a=Mathf.Clamp01(1-Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f))/15.5f);pixels[y*32+x]=new Color(1,1,1,a*a);}round.SetPixels(pixels);round.Apply();m.SetTexture("_BaseMap",round);renderer.sharedMaterial=m;
                powder.Play();
            }
            var p=new ParticleSystem.EmitParams();foreach(var at in bursts){p.position=at;p.applyShapeToPosition=true;powder.Emit(p,6);}bursts.Clear();
        }
        public void Sync(ExpeditionState state,bool force=false)
        {
            // Builds started for a world that was replaced (a load, a new expedition) are dropped, not shown.
            if(state.volume!=volume&&group.Count>0){foreach(var j in group)while(!j.done)System.Threading.Thread.Yield();group.Clear();pending.Clear();}
            volume=state.volume;EmitPowder();if(unlocked!=state.secondRegion){unlocked=state.secondRegion;gateObject.SetActive(!unlocked);}
            foreach(var c in volume.dirty)if(queuedChunks.Add(c))rebuildQueue.Enqueue(c);
            if(volume.heatSpots.Count>0)lastHeat=Time.frameCount;
            int budget=force?int.MaxValue:Mathf.Max(1,maxChunksPerFrame);long started=System.Diagnostics.Stopwatch.GetTimestamp();
            // The area being worked (every heated point: both exosuit palms, a flame, machines) and any small local
            // change are rebuilt on worker threads and swapped in together, normally on the next frame. The surface
            // follows the heat without delay, neighbouring chunks never disagree (which left gaps), and the cost
            // stays off the main thread.
            if(group.Count>0&&(force||GroupDone())){using(mGroup.Auto())FinishGroup();}
            if(!force&&group.Count==0)using(mPrepare.Auto()){
                // Every chunk the heat can have dirtied (the brush plus the 4-cell margin a change marks around it)
                // goes into the same group, all of them: leaving some to the slow queue showed an old surface
                // beside a new one, a see-through seam.
                var pick=heatChunks;pick.Clear();
                foreach(var c in volume.dirty){var min=new Vector3(IceLandscape.MinX+c.x*8,c.y*8,IceLandscape.Front+c.z*8);
                    foreach(var s in volume.heatSpots){float reach=s.w+.75f+5;float dx=Mathf.Max(0,Mathf.Max(min.x-s.x,s.x-min.x-8)),dy=Mathf.Max(0,Mathf.Max(min.y-s.y,s.y-min.y-8)),dz=Mathf.Max(0,Mathf.Max(min.z-s.z,s.z-min.z-8));if(dx*dx+dy*dy+dz*dz>reach*reach)continue;pick.Add(c);break;}}
                volume.heatSpots.Clear();
                // Other changes (a falling mass, sliding snow, edits from the host) join the same group, up to a
                // budget, so neighbouring chunks of one change are always shown together.
                // Chunks under debris that just came to rest go first.
                foreach(var c in priorityChunks){if(pick.Count>=GroupLimit)break;if(volume.dirty.Contains(c)&&!pick.Contains(c))pick.Add(c);}
                if(pick.Count<GroupLimit)foreach(var c in volume.dirty){if(pick.Count>=GroupLimit)break;if(!pick.Contains(c))pick.Add(c);}
                for(int i=0;i<pick.Count;i++){var c=pick[i];if(!ValidChunk(c)){volume.dirty.Remove(c);continue;}volume.dirty.Remove(c);queuedChunks.Remove(c);pending.Add(c);long p0=System.Diagnostics.Stopwatch.GetTimestamp();var job=PrepareChunk(c,false);PrepareTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-p0;group.Add(job);}
                // The world is read for every chunk at once across the worker threads (it does not change meanwhile), then
                // the surfaces are built in the background.
                if(group.Count>0){System.Threading.Tasks.Parallel.For(0,group.Count,i=>VolumeSurfaceNets.Fill(group[i]));
                    // One background task builds the whole group in parallel. Queuing one task per chunk cost the main
                    // thread several ms per group (each queue call wakes the thread pool). The jobs, their data and the
                    // resulting meshes are the same; FinishGroup still waits for every one of them.
                    // The build leaves four cores free, so Unity's own workers (physics, shadow culling, collider baking)
                    // are not starved by it: with every core taken they waited and frames reached 100 ms. Lower thread
                    // priority was tried instead and made other frames worse (the garbage collector waits for those threads).
                    // Chunks are handed out one at a time: the heated ones come first and cost the most, and the default
                    // ranges could queue several of them behind each other on one thread.
                    var batch=group.ToArray();System.Threading.Tasks.Task.Run(()=>System.Threading.Tasks.Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(0,batch.Length,1),BuildOptions,range=>{for(int i=range.Item1;i<range.Item2;i++)VolumeSurfaceNets.Compute(batch[i]);}));}
            }
            if(force)volume.heatSpots.Clear();
            // While something is melting, every chunk is built in the background groups: building even one smooth chunk
            // here on the main thread cost a visible hitch each frame. When nothing is heated (a mass falling on its
            // own), the old budget also builds here, so the chunks it crosses do not wait behind the groups.
            if(!force&&Time.frameCount-lastHeat<30){budget=0;priorityChunks.RemoveAll(c=>!volume.dirty.Contains(c));}
            mSync.Begin();for(int i=0;i<priorityChunks.Count&&budget>0;){var c=priorityChunks[i];if(pending.Contains(c)){i++;continue;}if(!volume.dirty.Remove(c)){priorityChunks.RemoveAt(i);continue;}queuedChunks.Remove(c);Rebuild(c);budget--;priorityChunks.RemoveAt(i);if(!force&&(System.Diagnostics.Stopwatch.GetTimestamp()-started)*1000.0/System.Diagnostics.Stopwatch.Frequency>=meshBudgetMilliseconds){budget=0;break;}}
            while(rebuildQueue.Count>0&&budget>0){var c=rebuildQueue.Dequeue();queuedChunks.Remove(c);if(pending.Contains(c))continue;if(!volume.dirty.Remove(c))continue;Rebuild(c);budget--;if(!force&&(System.Diagnostics.Stopwatch.GetTimestamp()-started)*1000.0/System.Diagnostics.Stopwatch.Frequency>=meshBudgetMilliseconds)break;}
            mSync.End();mBodies.Begin();var alive=aliveScratch;alive.Clear();var empty=emptyScratch;empty.Clear();
            foreach(var f in volume.fragments){if(f.cells.Count==0){empty.Add(f);continue;}alive.Add(f.id);if(!bodies.TryGetValue(f.id,out var b)){
                    var go=new GameObject("Detached frozen mass "+f.id);go.transform.SetParent(transform,false);go.transform.SetPositionAndRotation(f.position,f.rotation);go.AddComponent<MeltableVolume>();go.AddComponent<MeshFilter>();go.AddComponent<MeshRenderer>().sharedMaterial=frozen;var rb=go.AddComponent<Rigidbody>();rb.isKinematic=true;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.Discrete;rb.linearDamping=.15f;rb.angularDamping=.65f;rb.sleepThreshold=.05f;b=new Body{go=go,rb=rb};RememberLocalCollisions(b,f);bodies[f.id]=b;
                }
                if(b.revision!=f.revision)RebuildBody(b,f);
                if(authority){bool waiting=b.waiting&&WaitingForLocalCollision(b);if(b.waiting&&!waiting){b.rb.isKinematic=false;b.rb.linearVelocity=f.velocity;if(f.sleeping)b.rb.Sleep();b.waiting=false;b.requiredCollisions.Clear();}
                    f.position=b.go.transform.position;f.rotation=b.go.transform.rotation;if(!b.waiting)f.velocity=b.rb.linearVelocity;f.sleeping=!b.waiting&&b.rb.IsSleeping();
                    // Settled debris (or debris that left the map) returns to the grid after a short rest.
                    bool resting=!b.waiting&&(f.sleeping||b.rb.linearVelocity.sqrMagnitude<.0025f&&b.rb.angularVelocity.sqrMagnitude<.0025f);if(!resting)b.restedAt=-1;else if(b.restedAt<0)b.restedAt=Time.time;
                    if(resting&&Time.time-b.restedAt>=restSeconds||f.position.y<-20)settled.Add(f);
                }else{b.rb.isKinematic=true;b.go.transform.position=force?f.position:Vector3.Lerp(b.go.transform.position,f.position,1-Mathf.Exp(-Time.deltaTime*15));b.go.transform.rotation=Quaternion.Slerp(b.go.transform.rotation,f.rotation,1-Mathf.Exp(-Time.deltaTime*15));}
            }
            if(authority){foreach(var f in empty)volume.fragments.Remove(f);foreach(var f in settled){volume.Embed(f);alive.Remove(f.id);EmbeddedFragments++;
                    if(!bodies.TryGetValue(f.id,out var b))continue;bodies.Remove(f.id);b.rb.isKinematic=true;var l=new Lingering{body=b,since=Time.time};
                    var r=b.go.GetComponent<MeshRenderer>();var lo=r.bounds.min-Vector3.one*1.5f;var hi=r.bounds.max+Vector3.one*1.5f;int a=VolumeWorld.At(Vector3.Max(lo,new Vector3(IceLandscape.MinX,0,IceLandscape.Front))),z=VolumeWorld.At(Vector3.Min(hi,new Vector3(IceLandscape.MinX+VolumeWorld.NX-.01f,VolumeWorld.NY-.01f,IceLandscape.Front+VolumeWorld.NZ-.01f)));
                    if(a>=0&&z>=0){var p=VolumeWorld.Grid(a);var q=VolumeWorld.Grid(z);for(int cz=p.z/8;cz<=q.z/8;cz++)for(int cy=p.y/8;cy<=q.y/8;cy++)for(int cx=p.x/8;cx<=q.x/8;cx++){var c=new Vector3Int(cx,cy,cz);if(!volume.dirty.Contains(c))continue;l.chunks.Add(c);if(!priorityChunks.Contains(c))priorityChunks.Add(c);}}
                    lingering.Add(l);}}settled.Clear();
            for(int i=lingering.Count-1;i>=0;i--){var l=lingering[i];l.chunks.RemoveWhere(c=>!volume.dirty.Contains(c)&&!pending.Contains(c));if(l.chunks.Count>0&&Time.time-l.since<3&&!force)continue;Destroy(l.body.go);if(l.body.mesh!=null)Destroy(l.body.mesh);lingering.RemoveAt(i);}
            var gone=goneScratch;gone.Clear();foreach(var pair in bodies)if(!alive.Contains(pair.Key)){Destroy(pair.Value.go);if(pair.Value.mesh!=null)Destroy(pair.Value.mesh);gone.Add(pair.Key);}foreach(int id in gone)bodies.Remove(id);mBodies.End();
        }
        void RememberLocalCollisions(Body body,FrozenFragment fragment)
        {
            foreach(int id in fragment.cells.Keys){var p=VolumeWorld.Grid(id);for(int z=Mathf.Max(0,(p.z-4)/8);z<=Mathf.Min(VolumeWorld.NZ/VolumeWorld.Chunk-1,(p.z+4)/8);z++)for(int y=Mathf.Max(0,(p.y-4)/8);y<=Mathf.Min(8,(p.y+4)/8);y++)for(int x=Mathf.Max(0,(p.x-4)/8);x<=Mathf.Min(23,(p.x+4)/8);x++){var c=new Vector3Int(x,y,z);if(volume.dirty.Contains(c))body.requiredCollisions[c]=tiles.TryGetValue(c,out var tile)?tile.revision:-1;}}
        }
        bool WaitingForLocalCollision(Body body){foreach(var pair in body.requiredCollisions){if(tiles.TryGetValue(pair.Key,out var tile)){if(tile.revision<=pair.Value)return true;}else if(volume.dirty.Contains(pair.Key))return true;}return false;}
        void RebuildBody(Body b,FrozenFragment f)
        {
            var min=new Vector3Int(VolumeWorld.NX-1,VolumeWorld.NY-1,VolumeWorld.NZ-1);var max=Vector3Int.zero;foreach(int id in f.cells.Keys){var g=VolumeWorld.Grid(id);min=Vector3Int.Min(min,g);max=Vector3Int.Max(max,g);}min-=Vector3Int.one;
            var mesh=VolumeMesher.Build(volume,min,max.x-min.x+2,max.y-min.y+2,max.z-min.z+2,f.Get,f.pivot,b.mesh);b.mesh=mesh;b.go.GetComponent<MeshFilter>().sharedMesh=mesh;
            if(b.boxes!=null)foreach(var box in b.boxes)Destroy(box);var groups=new Dictionary<int,Bounds>();Vector3 midpoint=(VolumeWorld.Center(VolumeWorld.Id(Mathf.Max(0,min.x),Mathf.Max(0,min.y),Mathf.Max(0,min.z)))+VolumeWorld.Center(VolumeWorld.Id(max.x,max.y,max.z)))*.5f;
            foreach(int id in f.cells.Keys){var p=VolumeWorld.Center(id)-f.pivot;var absolute=p+f.pivot;int bin=(absolute.x>midpoint.x?1:0)|(absolute.y>midpoint.y?2:0)|(absolute.z>midpoint.z?4:0);if(!groups.TryGetValue(bin,out var bounds))bounds=new Bounds(p,Vector3.one);else bounds.Encapsulate(new Bounds(p,Vector3.one));groups[bin]=bounds;}
            var boxes=new List<BoxCollider>();foreach(var bounds in groups.Values){var box=b.go.AddComponent<BoxCollider>();box.center=bounds.center;box.size=Vector3.Max(bounds.size,Vector3.one*.1f);boxes.Add(box);}b.boxes=boxes.ToArray();b.rb.mass=Mathf.Max(.1f,f.Mass*900);b.revision=f.revision;
        }
        static readonly RaycastHit[] obstacleHits=new RaycastHit[64];
        public static float ObstacleDistance(Vector3 origin,Vector3 direction,float range)
        {
            // A shared buffer instead of a new array per beam; when it fills up, the full query still runs.
            int count=Physics.RaycastNonAlloc(origin,direction,obstacleHits,range,~0,QueryTriggerInteraction.Ignore);
            var hits=count<obstacleHits.Length?obstacleHits:Physics.RaycastAll(origin,direction,range,~0,QueryTriggerInteraction.Ignore);if(hits!=obstacleHits)count=hits.Length;
            float closest=range+1;for(int i=0;i<count;i++){var hit=hits[i];if(hit.collider.GetComponentInParent<MeltableVolume>()==null){var robot=hit.collider.GetComponentInParent<AutomationActor>();if(robot!=null&&hit.collider.bounds.Contains(origin))continue;closest=Mathf.Min(closest,hit.distance);}}return closest;
        }
        void OnDestroy(){foreach(var j in group)while(!j.done)System.Threading.Thread.Yield();group.Clear();pending.Clear();foreach(var t in tiles.Values)if(t.mesh!=null)Destroy(t.mesh);foreach(var b in bodies.Values)if(b.mesh!=null)Destroy(b.mesh);if(floor!=null)Destroy(floor);if(gate!=null)Destroy(gate);if(rockEdge!=null)Destroy(rockEdge);if(frozen!=null)Destroy(frozen);}
    }
}
