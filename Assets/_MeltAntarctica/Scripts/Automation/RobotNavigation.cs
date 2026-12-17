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
        void Push(Vector2Int cell,float score){heap.Add(new Open{cell=cell,score=score});int i=heap.Count-1;while(i>0){int p=(i-1)/2;if(heap[p].score<=score)break;heap[i]=heap[p];i=p;}heap[i]=new Open{cell=cell,score=score};}
        Vector2Int Pop(){var result=heap[0].cell;var last=heap[heap.Count-1];heap.RemoveAt(heap.Count-1);if(heap.Count==0)return result;int i=0;while(i*2+1<heap.Count){int c=i*2+1;if(c+1<heap.Count&&heap[c+1].score<heap[c].score)c++;if(last.score<=heap[c].score)break;heap[i]=heap[c];i=c;}heap[i]=last;return result;}
        public bool Ground(Vector3 request,out Vector3 point){point=request;return ground!=null&&ground(request,out point,out _);}
        public List<Vector3> Find(Vector3 from,Vector3 to,float radius,int robotId)
        {
            if(!Ground(from,out var first)||!Ground(to,out var last))return null;
            if(Vector3.Distance(first,last)<.3f)return new List<Vector3>{last};
            var start=new Vector2Int(Mathf.RoundToInt(first.x/Cell),Mathf.RoundToInt(first.z/Cell));var end=new Vector2Int(Mathf.RoundToInt(last.x/Cell),Mathf.RoundToInt(last.z/Cell));
            var cost=new Dictionary<Vector2Int,float>{{start,0}};var parents=new Dictionary<Vector2Int,Vector2Int>();var points=new Dictionary<Vector2Int,Vector3>{{start,first}};var visited=new HashSet<Vector2Int>();heap.Clear();Push(start,0);
            float margin=14;int budget=2400;
            while(heap.Count>0&&budget-->0){var p=Pop();if(!visited.Add(p))continue;var position=points[p];
                if(p==end||Vector3.Distance(position,last)<Cell*.85f){
                    if(Mathf.Abs(position.y-last.y)>.4f||clear!=null&&!clear(position,last,radius,robotId))continue;
                    var path=new List<Vector3>{last};var node=p;while(node!=start){path.Add(points[node]);node=parents[node];}path.Reverse();return path;
                }
                for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++){
                    if(x==0&&z==0)continue;var n=p+new Vector2Int(x,z);if(visited.Contains(n))continue;
                    Vector3 request=new Vector3(n.x*Cell,position.y,n.y*Cell);
                    if(Mathf.Abs(request.x-first.x)>Mathf.Abs(last.x-first.x)+margin||Mathf.Abs(request.z-first.z)>Mathf.Abs(last.z-first.z)+margin)continue;
                    if(!Ground(request,out var next)||Mathf.Abs(next.y-position.y)>.4f||clear!=null&&!clear(position,next,radius,robotId))continue;
                    float g=cost[p]+Vector3.Distance(position,next);if(cost.TryGetValue(n,out float old)&&g>=old)continue;
                    cost[n]=g;parents[n]=p;points[n]=next;Push(n,g+Vector3.Distance(next,last));
                }
            }return null;
        }
    }
}
