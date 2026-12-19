using System;
using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    public delegate bool SurfaceProbe(Vector3 origin,Vector3 direction,float range,out Vector3 point,out Vector3 normal);
    public struct SurfacePose
    {
        public Vector3 centre,normal;public bool boost;
        public Vector3 Foot=>centre-normal*.95f;
        public SurfacePose(Vector3 foot,Vector3 n,bool thrust=false){normal=n;centre=foot+n*.95f;boost=thrust;}
    }
    // A surface graph: horizontal edges on gentle slopes, contact waypoints on
    // risers, and an assisted transition around a convex lip. Never edits mass.
    public sealed class SurfaceCrawler
    {
        public readonly VolumeWorld volume;public Func<Vector3,Vector3,float,int,bool> physicalClear;public Func<float,float,float> fragmentTop;public Func<Vector3,float,int,bool> bodyFree;public SurfaceProbe probe;
        const float Cell=1.5f;readonly Dictionary<Vector2Int,float> heights=new Dictionary<Vector2Int,float>();
        public SurfaceCrawler(VolumeWorld v){volume=v;}
        float SurfaceHeight(float x,float z)=>fragmentTop!=null?fragmentTop(x,z):volume.SurfaceHeight(x,z);
        public Vector3 Top(float x,float z)=>new Vector3(x,SurfaceHeight(x,z),z);
        float Height(Vector2Int key){if(!heights.TryGetValue(key,out float h)){h=SurfaceHeight(key.x*Cell,key.y*Cell);heights[key]=h;}return h;}
        Vector3 Point(Vector2Int key)=>new Vector3(key.x*Cell,Height(key),key.y*Cell);
        bool Solid(Vector3 p){if(volume.SampleDensity(p)>=.5f)return true;foreach(var f in volume.fragments)if(f.Contains(p)&&volume.SampleDensity(f.ToOriginal(p),f.Get)>=.5f)return true;return false;}
        bool Free(Vector3 p,float radius){
            if(p.y-radius<IceLandscape.Bedrock(p.x,p.z)-.02f)return false;
            if(Solid(p))return false;
            foreach(var d in directions)if(Solid(p+d*radius))return false;return true;
        }
        static readonly Vector3[] directions={Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back};
        bool Contact(Vector3 origin,Vector3 direction,float range,out Vector3 point,out Vector3 normal){
            if(probe!=null)return probe(origin,direction,range,out point,out normal);
            normal=Vector3.up;if(!volume.Trace(origin,direction,range,out point,out var fragment))return false;
            Vector3 local=fragment==null?point:fragment.ToOriginal(point);Func<int,FrozenMass> fetch=fragment==null?null:fragment.Get;const float e=.12f;
            float D(Vector3 p)=>volume.SampleDensity(p,fetch);
            normal=new Vector3(D(local-Vector3.right*e)-D(local+Vector3.right*e),D(local-Vector3.up*e)-D(local+Vector3.up*e),D(local-Vector3.forward*e)-D(local+Vector3.forward*e)).normalized;
            if(fragment!=null)normal=fragment.rotation*normal;if(normal.sqrMagnitude<.1f)normal=-direction;return true;
        }
        Vector3 FloorNormal(Vector3 point){if(probe!=null&&probe(point+Vector3.up*.8f,Vector3.down,1.8f,out _,out var normal))return normal;return Vector3.up;}
        public bool Sweep(Vector3 from,Vector3 to,float radius,int id){
            int steps=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(from,to)/.3f));
            for(int i=0;i<=steps;i++){var p=Vector3.Lerp(from,to,i/(float)steps);if(bodyFree!=null?!bodyFree(p,radius*.8f,id):!Free(p,radius*.8f))return false;}
            return physicalClear==null||physicalClear(from,to,radius*.8f,id);
        }
        public bool Link(Vector3 from,Vector3 to,float radius,int id,out List<SurfacePose> poses,Vector3? initialNormal=null){
            poses=new List<SurfacePose>();bool down=from.y>to.y;var low=down?to:from;var high=down?from:to;
            var flat=high-low;flat.y=0;float distance=flat.magnitude;
            if(high.y-low.y<=Mathf.Max(.45f,distance*.65f)){
                poses.Add(new SurfacePose(from,FloorNormal(from)));poses.Add(new SurfacePose(to,FloorNormal(to)));
            }else{
                if(distance<.1f)return false;var direction=flat/distance;var origin=low+Vector3.up*.95f;
                if(!Contact(origin,direction,distance+1.5f,out var hit,out var normal))return false;
                poses.Add(new SurfacePose(low,FloorNormal(low)));poses.Add(new SurfacePose(hit,normal,true));
                var last=hit;var lastNormal=normal;
                for(float y=origin.y+.5f;y<high.y-.1f;y+=.5f){
                    if(!Contact(new Vector3(low.x,y,low.z),direction,distance+1.5f,out var foot,out var surfaceNormal))return false;
                    poses.Add(new SurfacePose(foot,surfaceNormal,true));last=foot;lastNormal=surfaceNormal;
                }
                // A short powered movement around the lip, rather than a long
                // unsupported vertical line through the air beside a slope.
                poses.Add(new SurfacePose(new Vector3(last.x,high.y+.65f,last.z),lastNormal,true));
                poses.Add(new SurfacePose(high,FloorNormal(high),true));if(down)poses.Reverse();
            }
            if(initialNormal.HasValue&&poses.Count>0)poses[0]=new SurfacePose(from,initialNormal.Value);
            for(int i=1;i<poses.Count;i++)if(!Sweep(poses[i-1].centre,poses[i].centre,radius,id))return false;return true;
        }
        struct Open {public Vector2Int p;public float f;}
        static void Push(List<Open> heap,Vector2Int p,float f){var item=new Open{p=p,f=f};heap.Add(item);int i=heap.Count-1;while(i>0){int parent=(i-1)/2;if(heap[parent].f<=f)break;heap[i]=heap[parent];i=parent;}heap[i]=item;}
        static Vector2Int Pop(List<Open> heap){var p=heap[0].p;var last=heap[heap.Count-1];heap.RemoveAt(heap.Count-1);if(heap.Count==0)return p;int i=0;while(i*2+1<heap.Count){int n=i*2+1;if(n+1<heap.Count&&heap[n+1].f<heap[n].f)n++;if(last.f<=heap[n].f)break;heap[i]=heap[n];i=n;}heap[i]=last;return p;}
        public IEnumerable<List<SurfacePose>> Plan(Vector3 from,Vector3 to,float radius,int id,Vector3? initialNormal=null){
            heights.Clear();var start=new Vector2Int(Mathf.RoundToInt(from.x/Cell),Mathf.RoundToInt(from.z/Cell));var end=new Vector2Int(Mathf.RoundToInt(to.x/Cell),Mathf.RoundToInt(to.z/Cell));
            if(start==end){if(Link(from,to,radius,id,out var direct,initialNormal))yield return direct;yield break;}var points=new Dictionary<Vector2Int,Vector3>{{start,from},{end,to}};var cost=new Dictionary<Vector2Int,float>{{start,0}};var parents=new Dictionary<Vector2Int,Vector2Int>();var links=new Dictionary<Vector2Int,List<SurfacePose>>();var visited=new HashSet<Vector2Int>();var heap=new List<Open>();Push(heap,start,0);int budget=2600;
            while(heap.Count>0&&budget-->0){yield return null;var node=Pop(heap);if(!visited.Add(node))continue;var here=points[node];
                if(node==end){var chain=new List<List<SurfacePose>>();while(node!=start){chain.Add(links[node]);node=parents[node];}chain.Reverse();var path=new List<SurfacePose>();foreach(var part in chain)path.AddRange(part);if(path.Count==0)path.Add(new SurfacePose(to,Vector3.up));yield return path;yield break;}
                for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++){
                    if(x==0&&z==0)continue;var next=node+new Vector2Int(x,z);if(visited.Contains(next))continue;float wx=next.x*Cell,wz=next.y*Cell;
                    if(wx<-94||wx>94||wz<-5||wz>185||Mathf.Abs(wx-from.x)>Mathf.Abs(to.x-from.x)+12||Mathf.Abs(wz-from.z)>Mathf.Abs(to.z-from.z)+12)continue;
                    yield return null;var p=next==end?to:Point(next);if(!Link(here,p,radius,id,out var part,node==start?initialNormal:null))continue;
                    float g=cost[node]+Vector3.Distance(here,p)+Mathf.Abs(here.y-p.y)*.6f;if(cost.TryGetValue(next,out float old)&&g>=old)continue;
                    cost[next]=g;parents[next]=node;points[next]=p;links[next]=part;Push(heap,next,g+Vector3.Distance(p,to));
                }
            }
        }
    }
}
