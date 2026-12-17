using UnityEngine;
namespace MeltAntarctica
{
    public enum CentralStation { None,Shop,Upgrades,Sales,Reports,Collection,Progress,Energy }
    public static class CentralLayout
    {
        public static readonly Vector3 Spawn=new Vector3(0,1.25f,-18);
        public const double PayPerSquareMeter=25;
        public const double PayPerCubicMeter=25;
        public static bool Contains(Vector3 p)=>p.x>-13.5f&&p.x<13.5f&&p.z>-34.5f&&p.z<-13.5f&&p.y>.3f&&p.y<5.7f;
        public static Vector3 Position(CentralStation station)
        {
            switch(station) {
                case CentralStation.Shop:return new Vector3(-8,1.25f,-19);
                case CentralStation.Upgrades:return new Vector3(-8,1.25f,-30);
                case CentralStation.Sales:return new Vector3(8,1.25f,-30);
                case CentralStation.Reports:return new Vector3(0,1.25f,-31);
                case CentralStation.Collection:return new Vector3(8,1.25f,-19);
                case CentralStation.Progress:return new Vector3(8,1.25f,-24.5f);
                case CentralStation.Energy:return new Vector3(-8,1.25f,-24.5f);
                default:return new Vector3(0,-100,0);
            }
        }
        public static bool CanUse(Vector3 position,CentralStation station)=>station!=CentralStation.None&&Contains(position)&&Vector3.Distance(position,Position(station))<2.9f;
        public static CentralStation Nearby(Vector3 position)
        {
            if(!Contains(position))return CentralStation.None;
            CentralStation nearest=CentralStation.None;float distance=2.9f;
            for(int i=1;i<=7;i++){float d=Vector3.Distance(position,Position((CentralStation)i));if(d<distance){distance=d;nearest=(CentralStation)i;}}
            return nearest;
        }
        public static string Title(CentralStation station,bool english=false)
        {
            string[] pt={"","EQUIPAMENTOS","OFICINA / MELHORIAS","RECUPERAÇÃO / VENDA","RELATÓRIOS / COMANDO","ARQUIVO / COLEÇÃO","EXPEDIÇÃO / PROGRESSO","ENERGIA / REABASTECIMENTO"};
            string[] en={"","EQUIPMENT","WORKSHOP / UPGRADES","RECOVERY / SALES","REPORTS / COMMAND","ARCHIVE / COLLECTION","EXPEDITION / PROGRESS","ENERGY / RECHARGE"};
            return (english?en:pt)[(int)station];
        }
    }
}
