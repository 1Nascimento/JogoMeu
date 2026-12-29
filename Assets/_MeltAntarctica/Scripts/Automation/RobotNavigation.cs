using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    public delegate bool MachineGround(Vector3 requested,out Vector3 point,out bool firm);
    public sealed class RobotNavigation
    {
        public MachineGround ground;
        public Func<Vector3,Vector3,float,int,bool> clear;
        public const float Cell=.8f;
        struct Open {public Vector2Int cell;public float score;}
        readonly List<Open> heap=new List<Open>();
        struct FloorSample {public bool valid;public Vector3 point;}
        readonly Dictionary<Vector3,FloorSample> floorCache=new Dictionary<Vector3,FloorSample>();
        bool SearchGround(Vector3 request,out Vector3 point){if(!floorCache.TryGetValue(request,out var result)){result.valid=Ground(request,out result.point);floorCache[request]=result;}point=result.point;return result.valid;}
        // A narrow ridge between two cells stops the wheels even when both ends are level.
        bool Level(Vector3 a,Vector3 b){float y=a.y;for(int i=1;i<4;i++){var p=Vector3.Lerp(a,b,i*.25f);p.y=y;if(!SearchGround(p,out var floor)||Mathf.Abs(floor.y-y)>.4f)return false;y=floor.y;}return Mathf.Abs(b.y-y)<=.4f;}
        void Push(Vector2Int cell,float score){heap.Add(new Open{cell=cell,score=score});int i=heap.Count-1;while(i>0){int p=(i-1)/2;if(heap[p].score<=score)break;heap[i]=heap[p];i=p;}heap[i]=new Open{cell=cell,score=score};}
        Vector2Int Pop(){var result=heap[0].cell;var last=heap[heap.Count-1];heap.RemoveAt(heap.Count-1);if(heap.Count==0)return result;int i=0;while(i*2+1<heap.Count){int c=i*2+1;if(c+1<heap.Count&&heap[c+1].score<heap[c].score)c++;if(last.score<=heap[c].score)break;heap[i]=heap[c];i=c;}heap[i]=last;return result;}
        public bool Ground(Vector3 request,out Vector3 point){point=request;return ground!=null&&ground(request,out point,out _);}
        public bool incremental;public bool Deferred{get;private set;}
        // Call before looking for work: with no route to ask for, the answer of an older search would still be standing,
        // and the robot would wait forever for a route nobody is computing.
        public void NewSearch()=>Deferred=false;
        sealed class Job{public IEnumerator<List<Vector3>> iterator;public List<Vector3> result;public bool done;public float expires;}
        readonly Dictionary<(int,Vector3,Vector3,float),Job> jobs=new Dictionary<(int,Vector3,Vector3,float),Job>();readonly Queue<Job> pending=new Queue<Job>();Job active;int advancedFrame=-1;
        public void Invalidate(int robotId){var stale=new List<(int,Vector3,Vector3,float)>();foreach(var entry in jobs)if(entry.Key.Item1==robotId&&entry.Value.done)stale.Add(entry.Key);foreach(var key in stale)jobs.Remove(key);}
        public List<Vector3> Find(Vector3 from,Vector3 to,float radius,int robotId)
        {
            Deferred=false;using(GamePerformance.Navigation.Auto()){
                if(!incremental){GamePerformance.NavigationSearches++;List<Vector3> answer=null;using(var run=FindRoute(from,to,radius,robotId).GetEnumerator())while(run.MoveNext())if(run.Current!=null)answer=run.Current;return answer;}
                var key=(robotId,from,to,radius);
                if(!jobs.TryGetValue(key,out var job)||job.done&&job.expires<Time.unscaledTime){job=new Job{iterator=FindRoute(from,to,radius,robotId).GetEnumerator()};jobs[key]=job;pending.Enqueue(job);GamePerformance.NavigationSearches++;}
                if(advancedFrame!=Time.frameCount){advancedFrame=Time.frameCount;long began=System.Diagnostics.Stopwatch.GetTimestamp();
                    do{if(active==null&&pending.Count>0)active=pending.Dequeue();if(active==null)break;if(!active.iterator.MoveNext()){active.iterator.Dispose();active.done=true;active.expires=Time.unscaledTime+2;active=null;}else if(active.iterator.Current!=null)active.result=active.iterator.Current;
                    }while((System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000.0/System.Diagnostics.Stopwatch.Frequency<1);
                }
                Deferred=!job.done;if(jobs.Count>128){var stale=new List<(int,Vector3,Vector3,float)>();foreach(var entry in jobs)if(entry.Value.done&&entry.Value.expires<Time.unscaledTime)stale.Add(entry.Key);foreach(var old in stale)jobs.Remove(old);}
                return job.done?job.result:null;
            }
        }
        // How often a route search returns control so the shared 1 ms budget in Find can stop it.
        // Each expansion probes the ground and sweeps a capsule for up to eight neighbours, so a
        // batch of 32 could take several milliseconds by itself. Smaller batches find exactly the
        // same route (same order, same limits); they only let the budget check run more often.
        const int YieldSteps=4,YieldExpansions=4,PocketCells=60;
        // Leaning towards the destination finds long routes across the glacier within the same number of steps.
        const float Haste=1.4f;
        IEnumerable<List<Vector3>> FindRoute(Vector3 from,Vector3 to,float radius,int robotId)
        {
            floorCache.Clear();if(!SearchGround(from,out var first)||!SearchGround(to,out var last))yield break;
            if(Vector3.Distance(first,last)<.3f){yield return new List<Vector3>{last};yield break;}
            // Most trips cross an open yard. Test the complete swept path first;
            // obstacles, slopes and missing support still fall back to A*.
            int directSteps=Mathf.CeilToInt(Vector3.Distance(first,last)/.4f);var direct=new List<Vector3>(Mathf.Min(directSteps,256));Vector3 previous=first;bool open=directSteps<=256;
            if(open)for(int i=1;i<=directSteps;i++){Vector3 request=Vector3.Lerp(first,last,i/(float)directSteps);request.y=previous.y;if(!SearchGround(request,out var next)||Mathf.Abs(next.y-previous.y)>.4f||clear!=null&&!clear(previous,next,radius,robotId)){open=false;break;}direct.Add(next);previous=next;if(i%YieldSteps==0)yield return null;}
            if(open){yield return direct;yield break;}
            var start=new Vector2Int(Mathf.RoundToInt(first.x/Cell),Mathf.RoundToInt(first.z/Cell));var end=new Vector2Int(Mathf.RoundToInt(last.x/Cell),Mathf.RoundToInt(last.z/Cell));
            // Most hopeless trips end in a small pocket walled in by ice. Look around the destination first: finding out
            // from the robot's side would search the whole yard, one millisecond a frame, before trying another place.
            var pocket=new Dictionary<Vector2Int,Vector3>{{end,last}};var edge=new Queue<Vector2Int>();edge.Enqueue(end);int looked=0;bool closed=true;
            while(edge.Count>0){if(++looked>PocketCells){closed=false;break;}if(looked%YieldExpansions==0)yield return null;var p=edge.Dequeue();var position=pocket[p];
                if(p==start||Vector3.Distance(position,first)<Cell*1.5f){closed=false;break;}
                for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++){var n=p+new Vector2Int(x,z);if(pocket.ContainsKey(n))continue;
                    if(!SearchGround(new Vector3(n.x*Cell,position.y,n.y*Cell),out var next)||Mathf.Abs(next.y-position.y)>.4f||!Level(next,position)||clear!=null&&!clear(next,position,radius,robotId))continue;pocket[n]=next;edge.Enqueue(n);}
            }
            if(closed)yield break;
            var cost=new Dictionary<Vector2Int,float>{{start,0}};var parents=new Dictionary<Vector2Int,Vector2Int>();var points=new Dictionary<Vector2Int,Vector3>{{start,first}};var visited=new HashSet<Vector2Int>();heap.Clear();Push(start,0);
            float margin=14;int budget=2400;
            while(heap.Count>0&&budget-->0){if(budget%YieldExpansions==0)yield return null;var p=Pop();if(!visited.Add(p))continue;var position=points[p];
                if(p==end||Vector3.Distance(position,last)<Cell*.85f){
                    if(Mathf.Abs(position.y-last.y)>.4f||!Level(position,last)||clear!=null&&!clear(position,last,radius,robotId))continue;
                    var path=new List<Vector3>{last};var node=p;while(node!=start){path.Add(points[node]);node=parents[node];}path.Reverse();yield return path;yield break;
                }
                for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++){
                    if(x==0&&z==0)continue;var n=p+new Vector2Int(x,z);if(visited.Contains(n))continue;
                    Vector3 request=new Vector3(n.x*Cell,position.y,n.y*Cell);
                    if(Mathf.Abs(request.x-first.x)>Mathf.Abs(last.x-first.x)+margin||Mathf.Abs(request.z-first.z)>Mathf.Abs(last.z-first.z)+margin)continue;
                    if(!SearchGround(request,out var next)||Mathf.Abs(next.y-position.y)>.4f||!Level(position,next)||clear!=null&&!clear(position,next,radius,robotId))continue;
                    float g=cost[p]+Vector3.Distance(position,next);if(cost.TryGetValue(n,out float old)&&g>=old)continue;
                    cost[n]=g;parents[n]=p;points[n]=next;Push(n,g+Vector3.Distance(next,last)*Haste);
                }
            }yield break;
        }
    }
}
