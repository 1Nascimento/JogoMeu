using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    // How much snow and ice each named zone still holds, and the last remains melting by themselves.
    // It follows the mass itself, not what was melted where: snow that fell over a border counts where it lies.
    public sealed partial class VolumeWorld
    {
        public readonly double[] zoneInitial=new double[MapZones.Count],zoneLeft=new double[MapZones.Count];
        // From this share on, thin leftovers go on their own. Anything thicker stays for the players: 3% of a deep
        // zone is still a block several metres across, and it must not vanish in front of them.
        public const float ZoneFinish=.97f,ThinRemainder=2f,SweepRate=.7f;const double ZoneEmpty=.02;
        const int SweepScan=160,SweepColumns=160;
        struct SweepColumn{public int column,y;}
        readonly List<SweepColumn> sweep=new List<SweepColumn>();readonly HashSet<int> sweeping=new HashSet<int>();
        readonly int[] sweepCursor=new int[MapZones.Count];static int[][] zoneColumns;
        public int Sweeping=>sweep.Count;
        public float ZoneProgress(int zone)=>zoneInitial[zone]<=0?0:Mathf.Clamp01((float)(1-zoneLeft[zone]/zoneInitial[zone]));
        void StartZones(int column,double volume){int zone=MapZones.OfColumn(column);if(zone<0)return;zoneInitial[zone]+=volume;zoneLeft[zone]+=volume;}
        void ZoneChanged(int id,float change){int zone=MapZones.OfColumn(id%(NX*NZ));if(zone>=0)zoneLeft[zone]+=change;}
        static int[] ColumnsOf(int zone)
        {
            if(zoneColumns==null){var lists=new List<int>[MapZones.Count];for(int i=0;i<lists.Length;i++)lists[i]=new List<int>();for(int c=0;c<NX*NZ;c++){int z=MapZones.OfColumn(c);if(z>=0)lists[z].Add(c);}var built=new int[MapZones.Count][];for(int i=0;i<built.Length;i++)built[i]=lists[i].ToArray();zoneColumns=built;}
            return zoneColumns[zone];
        }
        // Advances the leftovers of every nearly finished zone and lists the zones that are now empty.
        public void SweepZones(float elapsed,long cleared,List<int> finished)
        {
            finished.Clear();if(emptyFixture||elapsed<=0)return;
            for(int zone=0;zone<MapZones.Count;zone++){
                if(MapZones.Cleared(cleared,zone)||zoneInitial[zone]<=0||ZoneProgress(zone)<ZoneFinish)continue;
                if(zoneLeft[zone]<=ZoneEmpty){finished.Add(zone);continue;}
                // A few columns per tick: looking at a whole zone at once would be felt as a stutter.
                var list=ColumnsOf(zone);
                for(int n=Mathf.Min(SweepScan,list.Length);n>0&&sweep.Count<SweepColumns;n--){
                    int k=sweepCursor[zone]=(sweepCursor[zone]+1)%list.Length,column=list[k];if(sweeping.Contains(column))continue;
                    float total=0;int top=-1;for(int y=0;y<NY&&total<=ThinRemainder;y++){float m=Get(y*NX*NZ+column).Total;if(m>0){total+=m;top=y;}}
                    if(top>=0&&total<=ThinRemainder){sweeping.Add(column);sweep.Add(new SweepColumn{column=column,y=top});}
                }
            }
            int operatorBefore=heatingPlayer;float take=SweepRate*elapsed;
            for(int i=sweep.Count-1;i>=0;i--){
                var s=sweep[i];int id=s.y*NX*NZ+s.column;while(s.y>=0&&Get(id).Total<=0){s.y--;id-=NX*NZ;}
                if(s.y<0){sweeping.Remove(s.column);sweep[i]=sweep[sweep.Count-1];sweep.RemoveAt(sweep.Count-1);continue;}
                // Whoever worked here last keeps the credit for anything buried in it.
                if(lastOperators.TryGetValue(Parent(id),out int last))heatingPlayer=last;
                if(Get(id).Total<=take+MinRemainder)MeltCell(id,float.MaxValue);else MeltCell(id,take*rules.iceResistance*rules.heatPerCubicMeter,null,true);
                sweep[i]=s;
            }
            heatingPlayer=operatorBefore;
        }
    }
}
