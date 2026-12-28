using UnityEngine;
namespace MeltAntarctica
{
    public enum CentralStation { None,Shop,Reports }
    public static class CentralLayout
    {
        public static readonly CentralStation[] Stations={CentralStation.Shop,CentralStation.Reports};
        public static readonly Vector3 Spawn=new Vector3(0,1.25f,-18);
        public const double PayPerSquareMeter=8;
        public const double PayPerCubicMeter=8;
        public static bool Contains(Vector3 p)=>p.x>-13.5f&&p.x<13.5f&&p.z>-34.5f&&p.z<-13.5f&&p.y>.3f&&p.y<5.7f;
        // Reports are used on every trip, so they are by the door; equipment is at the back, past what is on show.
        public static Vector3 Position(CentralStation station)
        {
            switch(station) {
                case CentralStation.Shop:return new Vector3(0,1.25f,-31);
                case CentralStation.Reports:return new Vector3(8,1.25f,-19);
                default:return new Vector3(0,-100,0);
            }
        }
        public static bool CanUse(Vector3 position,CentralStation station)=>station!=CentralStation.None&&Contains(position)&&Vector3.Distance(position,Position(station))<2.9f;
        public static CentralStation Nearby(Vector3 position)
        {
            if(!Contains(position))return CentralStation.None;
            CentralStation nearest=CentralStation.None;float distance=2.9f;
            foreach(var station in Stations){float d=Vector3.Distance(position,Position(station));if(d<distance){distance=d;nearest=station;}}
            return nearest;
        }
        public static string Title(CentralStation station,bool english=false)
        {
            if(station==CentralStation.Shop)return english?"EQUIPMENT":"EQUIPAMENTOS";
            return station==CentralStation.Reports?english?"REPORTS":"RELATÓRIOS":"";
        }
    }
}
