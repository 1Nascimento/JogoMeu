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
        // Ice too worn to be drawn cannot be seen or hit, and on shallow ground it alone is more than 3% of the zone.
        // So both limits count only the ice that is still drawn: the share of the zone and the height of a column.
        public const float ZoneFinish=.97f,ThinRemainder=2f,SweepRate=.7f;const double ZoneEmpty=.02;
        const int SweepScan=160,SweepColumns=160;
        struct SweepColumn{public int column,y;}
        readonly List<SweepColumn> sweep=new List<SweepColumn>();readonly HashSet<int> sweeping=new HashSet<int>();
        readonly int[] sweepCursor=new int[MapZones.Count+1];static int[][] zoneColumns;
        readonly bool[] littleDrawn=new bool[MapZones.Count];int watched,watchedColumn;double watchedDrawn;
        public int Sweeping=>sweep.Count;
        public float ZoneProgress(int zone)=>zoneInitial[zone]<=0?0:Mathf.Clamp01((float)(1-zoneLeft[zone]/zoneInitial[zone]));
        void StartZones(int column,double volume){int zone=MapZones.OfColumn(column);if(zone<0)return;zoneInitial[zone]+=volume;zoneLeft[zone]+=volume;}
        void ZoneChanged(int id,float change){int zone=MapZones.OfColumn(id%(NX*NZ));if(zone>=0)zoneLeft[zone]+=change;}
        // The entry after the last zone holds the few columns that belong to none.
        static int[] ColumnsOf(int zone)
        {
            if(zoneColumns==null){var lists=new List<int>[MapZones.Count+1];for(int i=0;i<lists.Length;i++)lists[i]=new List<int>();for(int c=0;c<NX*NZ;c++){int z=MapZones.OfColumn(c);lists[z>=0?z:MapZones.Count].Add(c);}var built=new int[MapZones.Count+1][];for(int i=0;i<built.Length;i++)built[i]=lists[i].ToArray();zoneColumns=built;}
            return zoneColumns[zone];
        }
        // Metres of a column that the player can still see, and its highest cell with any ice, or -1.
        float Drawn(int column,out int top){float sum=0;top=-1;for(int y=0,id=column;y<NY;y++,id+=NX*NZ){var m=Get(id);if(m.Total<=0)continue;top=y;if(NodeDensity(id,m)>=.5f)sum+=m.Total;}return sum;}
        // Adds up the drawn ice of one zone at a time, a few columns per tick, and leaves a zone as soon as it has
        // too much: with the whole map to melt this is a handful of columns.
        void WatchDrawn(long cleared)
        {
            var list=ColumnsOf(watched);double limit=zoneInitial[watched]*(1-ZoneFinish);float progress=ZoneProgress(watched);
            bool open=!MapZones.Cleared(cleared,watched)&&zoneInitial[watched]>0&&progress>=.25f&&progress<ZoneFinish;
            for(int n=SweepScan;open&&n>0&&watchedColumn<list.Length&&watchedDrawn<=limit;n--)watchedDrawn+=Drawn(list[watchedColumn++],out _);
            if(open&&watchedColumn<list.Length&&watchedDrawn<=limit)return;
            littleDrawn[watched]=open&&watchedDrawn<=limit;watched=(watched+1)%MapZones.Count;watchedColumn=0;watchedDrawn=0;
        }
        // A few columns per tick: looking at a whole zone at once would be felt as a stutter.
        void SweepLeftovers(int zone)
        {
            var list=ColumnsOf(zone);
            for(int n=Mathf.Min(SweepScan,list.Length);n>0&&sweep.Count<SweepColumns;n--){
                int k=sweepCursor[zone]=(sweepCursor[zone]+1)%list.Length,column=list[k];if(sweeping.Contains(column))continue;
                if(Drawn(column,out int top)<=ThinRemainder&&top>=0){sweeping.Add(column);sweep.Add(new SweepColumn{column=column,y=top});}
            }
        }
        // Advances the leftovers of every nearly finished zone and lists the zones that are now empty.
        public void SweepZones(float elapsed,long cleared,List<int> finished)
        {
            finished.Clear();if(emptyFixture||elapsed<=0)return;WatchDrawn(cleared);
            for(int zone=0;zone<MapZones.Count;zone++){
                if(MapZones.Cleared(cleared,zone)||zoneInitial[zone]<=0)continue;
                if(zoneLeft[zone]<=ZoneEmpty){finished.Add(zone);continue;}
                if(ZoneProgress(zone)<ZoneFinish&&!littleDrawn[zone])continue;
                SweepLeftovers(zone);
            }
            // Scraps outside every zone have no name to look for, and they alone would hold the region under 100%.
            // So would snow that slid into a zone after it was paid; "watched" walks through them by itself.
            if(cleared==MapZones.All){SweepLeftovers(MapZones.Count);SweepLeftovers(watched);}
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
