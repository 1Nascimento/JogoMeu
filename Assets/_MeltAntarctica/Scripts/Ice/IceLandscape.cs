using UnityEngine;
namespace MeltAntarctica
{
    public static class IceLandscape
    {
        public const int Columns=64,Rows=64,CoastRows=32,Count=Columns*Rows;
        public const float MinX=-96,MaxX=96,Front=-6,Border=90,Back=186,Width=3;
        public static float RowDepth(int row)=>Width;
        public static Vector3 Center(int id)=>new Vector3(MinX+(id%Columns+.5f)*Width,0,Front+(id/Columns+.5f)*Width);
        public static int CellAt(float x,float z)
        {
            if(x<MinX||x>=MaxX||z<Front||z>=Back)return -1;
            return Mathf.FloorToInt((z-Front)/Width)*Columns+Mathf.FloorToInt((x-MinX)/Width);
        }
        public static float Bedrock(float x,float z)=>.16f+.11f*Mathf.Sin(x*.09f)*Mathf.Sin(z*.12f);
        public static float Peak(float x,float z,float px,float pz,float sx,float sz,float h)
        {float dx=(x-px)/sx,dz=(z-pz)/sz;return h*Mathf.Exp(-(dx*dx+dz*dz));}
        public static float InitialDepth(float x,float z)
        {
            float ridges=Peak(x,z,-62,39,21,34,25)+Peak(x,z,66,63,25,39,33)+Peak(x,z,-49,136,28,33,31)+Peak(x,z,64,155,25,37,28);
            float fracture=.76f+.24f*Mathf.Abs(Mathf.Sin(x*.16f+z*.097f))+.14f*Mathf.Sin(z*.32f+x*.23f);
            float dunes=.5f*Mathf.Sin(z*.14f+x*.04f)+.3f*Mathf.Cos(x*.18f-z*.06f);
            return Mathf.Max(.12f,(2.4f+ridges*fracture+dunes)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(Front,3,z)));
        }
        public static float SnowWall(float x,float z)
        {
            float irregular=1+.1f*Mathf.Sin(x*.17f+z*.11f)+.06f*Mathf.Cos(z*.29f-x*.13f);
            float side=48*Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(Mathf.Abs(x)-108)/10),.8f);
            float front=32*Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(z+36)/10),.8f),back=48*Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(z-198)/10),.8f);
            return Mathf.Max(side,Mathf.Max(front,back))*irregular;
        }
        public static float RegionSnow(float x,float z)=>18*Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(z-Border)/7),.8f)*(1+.13f*Mathf.Sin(x*.22f));
        public static float OutsideHeight(float x,float z)
        {
            float height=z<Front?.22f:InitialDepth(x,z)+Bedrock(x,z);
            float far=Mathf.Clamp01(Mathf.Max(Mathf.Abs(x)-111,z-203)/25);
            float backdrop=Peak(x,z,-147,80,27,65,67)+Peak(x,z,145,117,32,65,76)+Peak(x,z,-25,246,78,35,70);
            return Mathf.Max(height+backdrop*far,Bedrock(x,z)+SnowWall(x,z));
        }
        public static float Volume(IceState c)=>Width*Width*c.size;
        public static float Thickness(ExpeditionState state,float x,float z)
        {
            int id=CellAt(x,z);return id<0?0:InitialDepth(x,z)*state.ice[id].remaining;
        }
        public static float Height(ExpeditionState state,float x,float z)
        {
            int id=CellAt(x,z);if(id<0)return OutsideHeight(x,z);
            float height=Bedrock(x,z)+Thickness(state,x,z);
            return state.secondRegion?height:Mathf.Max(height,Bedrock(x,z)+RegionSnow(x,z));
        }
        public static bool MeltableAt(ExpeditionState state,float x,float z)
        {
            int id=CellAt(x,z);
            return id>=0&&state.ice[id].remaining>0&&(state.ice[id].region==0||state.secondRegion)&&(state.secondRegion||Mathf.Abs(z-Border)>7);
        }
        public static bool Trace(ExpeditionState state,Vector3 origin,Vector3 direction,float range,out Vector3 hit)
        {
            for(float distance=0;distance<=range;distance+=.1f) {
                Vector3 p=origin+direction*distance;
                if(p.y<=Height(state,p.x,p.z)) {hit=p;return true;}
            }
            hit=default;return false;
        }
        public static float Influence(int id,float x,float z,float radius)
        {
            if(CellAt(x,z)==id)return 1;
            Vector3 p=Center(id);
            float dx=Mathf.Max(0,Mathf.Abs(x-p.x)-Width*.5f),dz=Mathf.Max(0,Mathf.Abs(z-p.z)-Width*.5f);
            return Mathf.Clamp01(1-Mathf.Sqrt(dx*dx+dz*dz)/Mathf.Max(.01f,radius))*.5f;
        }
    }
}
