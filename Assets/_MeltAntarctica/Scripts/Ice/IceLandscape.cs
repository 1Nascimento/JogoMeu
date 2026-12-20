using UnityEngine;
namespace MeltAntarctica
{
    public static class IceLandscape
    {
        // The grid starts 72 m in front of the old edge so the base yard is part of it. ShoreRows is that
        // extension; legacy saves (which started at Shore) are shifted by it on load.
        public const int Columns=64,LegacyRows=64,ShoreRows=24,Rows=112,CoastRows=56,Count=Columns*Rows;
        public const float MinX=-96,MaxX=96,Front=-78,Shore=-6,Border=90,Width=3,LegacyBack=Shore+LegacyRows*Width,Back=Front+Rows*Width;
        public const int FineColumns=Columns*8,FineRows=Rows*8,FineCount=FineColumns*FineRows;
        public const float FineWidth=(MaxX-MinX)/FineColumns;
        public static Vector3 FineCenter(int id)=>new Vector3(MinX+(id%FineColumns+.5f)*FineWidth,0,Front+(id/FineColumns+.5f)*FineWidth);
        public static int FineAt(float x,float z)=>CellAt(x,z)<0?-1:Mathf.Clamp(Mathf.FloorToInt((z-Front)/FineWidth),0,FineRows-1)*FineColumns+Mathf.Clamp(Mathf.FloorToInt((x-MinX)/FineWidth),0,FineColumns-1);
        public static int ParentCell(int fine)=>((fine/FineColumns)/8)*Columns+(fine%FineColumns)/8;
        public static float Fraction(float[] surface,float x,float z)
        {
            if(surface==null)return 1;
            float fx=Mathf.Clamp((x-MinX)/FineWidth-.5f,0,FineColumns-1),fz=Mathf.Clamp((z-Front)/FineWidth-.5f,0,FineRows-1);
            int ix=(int)fx,iz=(int)fz,bx=Mathf.Min(ix+1,FineColumns-1),bz=Mathf.Min(iz+1,FineRows-1);
            float tx=fx-ix,tz=fz-iz;
            float a=surface[iz*FineColumns+ix],b=surface[iz*FineColumns+bx],c=surface[bz*FineColumns+ix],d=surface[bz*FineColumns+bx];float lo=Mathf.Min(Mathf.Min(a,b),Mathf.Min(c,d)),hi=Mathf.Max(Mathf.Max(a,b),Mathf.Max(c,d));
            if(lo==hi)return lo;
            float r0=Row(surface,Mathf.Max(0,iz-1),ix,tx),r1=Row(surface,iz,ix,tx),r2=Row(surface,bz,ix,tx),r3=Row(surface,Mathf.Min(FineRows-1,iz+2),ix,tx);
            return Mathf.Clamp(Cubic(r0,r1,r2,r3,tz),Mathf.Min(r1,r2),Mathf.Max(r1,r2));
        }
        static float Row(float[] s,int z,int x,float t)
        {
            float b=s[z*FineColumns+x],c=s[z*FineColumns+Mathf.Min(FineColumns-1,x+1)];
            return Mathf.Clamp(Cubic(s[z*FineColumns+Mathf.Max(0,x-1)],b,c,s[z*FineColumns+Mathf.Min(FineColumns-1,x+2)],t),Mathf.Min(b,c),Mathf.Max(b,c));
        }
        static float Cubic(float a,float b,float c,float d,float t)=>.5f*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);
        public static void RefreshCell(ExpeditionState state,int id)
        {
            int sx=(id%Columns)*8,sz=(id/Columns)*8;float sum=0;
            for(int z=0;z<8;z++)for(int x=0;x<8;x++)sum+=state.surface[(sz+z)*FineColumns+sx+x];
            state.ice[id].remaining=sum/64;
        }
        public static float RowDepth(int row)=>Width;
        public static Vector3 Center(int id)=>new Vector3(MinX+(id%Columns+.5f)*Width,0,Front+(id/Columns+.5f)*Width);
        public static int CellAt(float x,float z)
        {
            if(x<MinX||x>=MaxX||z<Front||z>=Back)return -1;
            return Mathf.FloorToInt((z-Front)/Width)*Columns+Mathf.FloorToInt((x-MinX)/Width);
        }
        // The whole map is an oval: base yard and ice field sit inside one snow barrier that replaces the old
        // straight walls. The base is near its front end; the ice fills everything inside it from z=Shore on.
        public const float OvalCentre=99,OvalHalfLength=159,OvalHalfWidth=96,OvalPower=2.2f;
        public static float OvalEdge(float x,float z)
        {
            float u=Mathf.Abs(x)/OvalHalfWidth,w=Mathf.Abs(z-OvalCentre)/OvalHalfLength;
            return (Mathf.Pow(u,OvalPower)+Mathf.Pow(w,OvalPower))*(1+.08f*(Fbm(x/30+5,z/30,2)-.5f));
        }
        // Height of the snow barrier: it rises at the oval's edge and stays high beyond it.
        public static float Barrier(float x,float z)
        {
            float t=Mathf.Clamp01((z+60)/320);
            return (32+16*t)*(.9f+.2f*Fbm(x/25+3,z/25,3))*Band(1,1.1f,OvalEdge(x,z));
        }
        public static float Bedrock(float x,float z)=>.16f+.11f*Mathf.Sin(x*.09f)*Mathf.Sin(z*.12f)+Barrier(x,z);
        public static float Peak(float x,float z,float px,float pz,float sx,float sz,float h)
        {float dx=(x-px)/sx,dz=(z-pz)/sz;return h*Mathf.Exp(-(dx*dx+dz*dz));}
        // Deterministic value noise, so every machine (host and clients) builds the same terrain.
        static float Hash(int x,int z){unchecked{uint h=(uint)(x*374761393+z*668265263);h=(h^(h>>13))*1274126177u;h^=h>>16;return h/4294967295f;}}
        static float Smooth(float t)=>t*t*(3-2*t);
        static float Noise(float x,float z)
        {
            int ix=Mathf.FloorToInt(x),iz=Mathf.FloorToInt(z);float fx=Smooth(x-ix),fz=Smooth(z-iz);
            float a=Hash(ix,iz),b=Hash(ix+1,iz),c=Hash(ix,iz+1),d=Hash(ix+1,iz+1),top=a+(b-a)*fx;return top+(c+(d-c)*fx-top)*fz;
        }
        static float Fbm(float x,float z,int octaves)
        {
            float sum=0,amp=.5f,freq=1,norm=0;for(int i=0;i<octaves;i++){sum+=amp*Noise(x*freq+i*17.3f,z*freq-i*11.7f);norm+=amp;amp*=.5f;freq*=2.03f;}return sum/norm;
        }
        // Ridged noise: sharp-ish crests that join into ranges, with smaller ridges only where a big one is.
        static float Ridged(float x,float z,int octaves)
        {
            float sum=0,amp=.5f,freq=1,norm=0,weight=1;
            for(int i=0;i<octaves;i++){float v=2*Noise(x*freq+i*31.1f,z*freq+i*7.9f)-1,r=1-Mathf.Sqrt(v*v+.01f);r*=r;sum+=amp*r*weight;norm+=amp;weight=Mathf.Min(1,r*1.6f);amp*=.5f;freq*=2.1f;}
            return sum/norm;
        }
        static float Band(float a,float b,float v)=>Smooth(Mathf.Clamp01((v-a)/(b-a)));
        // A ramp from shallow ice by the base to deep ice from the middle on, rolling rather than straight.
        // Mountain ranges rise out of it from about a fifth of the way in, with a valley left over the buried
        // village at (0,212); low hills dot the shallow part near the base.
        public static float InitialDepth(float x,float z)
        {
            float t=Mathf.Clamp01((z-Shore)/(Back-Shore));
            float ramp=1.6f+24*Band(.2f,.85f,t)+2*t;
            float roll=(Fbm(x/38,z/38,3)-.5f)*(2.5f+5*t);
            float mask=Band(.18f,.45f,t)*(.3f+1.1f*Fbm(x/70+7,z/70,2));
            float mountains=mask*36*Ridged(x/50+7,z/50,4);
            float vx=x/34,vz=(z-212)/26,valley=vx*vx+vz*vz;mountains*=Mathf.Min(1,valley);
            float hills=(1-Band(.3f,.6f,t))*4.5f*Band(.45f,.8f,Fbm(x/22+9,z/22,2));
            float inside=1-Band(.93f,1,OvalEdge(x,z));
            float field=Mathf.Max(.12f,ramp+roll+mountains+hills);
            return Mathf.Lerp(YardSnow(x,z),field,Band(Shore-2,3,z))*inside;
        }
        // The base yard is covered by a layer of loose snow right up to the walls of the central building.
        static float YardSnow(float x,float z)
        {
            float outside=Mathf.Max(Band(13.5f,14.5f,Mathf.Abs(x)),Mathf.Max(Band(-34.5f,-35.5f,z),Band(-13.5f,-12.5f,z)));
            return .8f*outside*(1+.12f*(Fbm(x/12,z/12,2)-.5f));
        }
        // Snow is a thin layer near the base, so ice shows up right away, and reaches its full depth inland.
        public static float SnowCover(float z)=>Mathf.Lerp(1.2f,Mathf.Lerp(.3f,1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,140,z))),Band(Shore-3,Shore+3,z));
        // The barrier is part of Bedrock now; kept for callers that add it on top.
        public static float SnowWall(float x,float z)=>0;
        public static float RegionSnow(float x,float z)=>18*Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(z-Border)/7),.8f)*(1+.13f*Mathf.Sin(x*.22f));
        public static float OutsideHeight(float x,float z)
        {
            float height=z<Front?.22f:InitialDepth(x,z)+Bedrock(x,z);
            float far=Mathf.Clamp01(Mathf.Max(Mathf.Abs(x)-111,z-(Back+17))/25);
            float backdrop=Peak(x,z,-147,80,27,65,67)+Peak(x,z,145,117,32,65,76)+Peak(x,z,-25,Back+60,78,35,70)+Peak(x,z,-147,200,27,65,67)+Peak(x,z,145,215,32,65,76);
            return Mathf.Max(height+backdrop*far,Bedrock(x,z)+SnowWall(x,z));
        }
        public static float Volume(IceState c)=>Width*Width*c.size;
        public static float Thickness(ExpeditionState state,float x,float z)
        {
            if(state.volume!=null)return Mathf.Max(0,state.volume.SurfaceHeight(x,z)-Bedrock(x,z));
            int id=CellAt(x,z);return id<0?0:InitialDepth(x,z)*Fraction(state.surface,x,z);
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
            return id>=0&&Thickness(state,x,z)>.00001f&&(state.ice[id].region==0||state.secondRegion)&&(state.secondRegion||Mathf.Abs(z-Border)>7);
        }
        public static bool Trace(ExpeditionState state,Vector3 origin,Vector3 direction,float range,out Vector3 hit)
        {
            if(state.volume!=null)return state.volume.Trace(origin,direction,range,out hit,out _);
            for(float distance=0;distance<=range;distance+=.1f) {
                Vector3 p=origin+direction*distance;
                if(p.y<=Height(state,p.x,p.z)) {hit=p;return true;}
            }
            hit=default;return false;
        }
        public static float Influence(int id,float x,float z,float radius)
        {
            Vector3 p=FineCenter(id);float distance=Vector2.Distance(new Vector2(p.x,p.z),new Vector2(x,z));
            float t=distance/Mathf.Max(.01f,radius);return t>=1?0:Mathf.Pow(1-t*t,2);
        }
    }
}
