using UnityEngine;
namespace MeltAntarctica
{
    public static class IceLandscape
    {
        public const int Columns=64,LegacyRows=64,Rows=88,CoastRows=32,Count=Columns*Rows;
        public const float MinX=-96,MaxX=96,Front=-6,Border=90,Width=3,LegacyBack=Front+LegacyRows*Width,Back=Front+Rows*Width;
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
        public static float Bedrock(float x,float z)=>.16f+.11f*Mathf.Sin(x*.09f)*Mathf.Sin(z*.12f);
        public static float Peak(float x,float z,float px,float pz,float sx,float sz,float h)
        {float dx=(x-px)/sx,dz=(z-pz)/sz;return h*Mathf.Exp(-(dx*dx+dz*dz));}
        // A peak of radius (rx,rz) turned by `angle` degrees; `shape` below 1 gives a rounded massif, above 1 a sharp horn.
        public static float Mount(float x,float z,float px,float pz,float rx,float rz,float angle,float h,float shape)
        {
            float a=angle*Mathf.Deg2Rad,c=Mathf.Cos(a),s=Mathf.Sin(a),u=((x-px)*c+(z-pz)*s)/rx,w=(-(x-px)*s+(z-pz)*c)/rz;
            float d=Mathf.Sqrt(u*u+w*w);if(d>=1)return 0;float edge=Mathf.SmoothStep(0,1,Mathf.Min(1,(1-d)*4));return h*Mathf.Pow(1-d,shape)*edge;
        }
        // Shallow ground near the base with scattered snow mounds, an uneven ice sheet that thickens inland,
        // medium mountains from the middle of the map and the tallest ones at the back.
        public static float InitialDepth(float x,float z)
        {
            float dunes=.5f*Mathf.Sin(z*.14f+x*.04f)+.3f*Mathf.Cos(x*.18f-z*.06f);
            float n=Mathf.Sin(x*.045f+1.3f)*Mathf.Cos(z*.038f)+.5f*Mathf.Sin(x*.09f-z*.07f+2);
            float ground=.6f+.1f*dunes;
            float sheet=Mathf.SmoothStep(0,1,Mathf.InverseLerp(20,190,z+25*n))*(8+3*n+1.2f*dunes);
            float mounds=Mount(x,z,-70,30,12,10,0,5,1.6f)+Mount(x,z,62,40,10,14,30,6,1.5f)+Mount(x,z,-40,55,9,9,0,4,1.8f)+Mount(x,z,25,62,14,9,-20,5,1.6f)
                +Mount(x,z,80,12,10,12,0,4.5f,1.5f)+Mount(x,z,-12,46,8,7,0,3,2)+Mount(x,z,0,80,11,8,0,3.5f,1.8f)+Mount(x,z,-86,8,8,12,0,4,1.6f);
            float peaks=Mount(x,z,-62,88,24,20,25,22,1.1f)+Mount(x,z,66,104,22,26,-15,28,1.3f)+Mount(x,z,-18,130,16,14,0,15,1.4f)+Mount(x,z,30,152,18,14,40,18,1.2f)
                +Mount(x,z,-60,214,40,32,15,40,.8f)+Mount(x,z,58,222,26,26,0,46,1.25f)+Mount(x,z,-4,250,78,13,4,34,.9f)+Mount(x,z,-26,182,16,12,30,16,1.5f)+Mount(x,z,84,196,14,22,0,22,1.2f);
            float crag=.8f+.2f*Mathf.Abs(Mathf.Sin(x*.16f+z*.097f))+.12f*Mathf.Sin(z*.32f+x*.23f);
            return Mathf.Max(.12f,(ground+sheet+mounds+peaks*crag)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(Front,3,z)));
        }
        public static float SnowWall(float x,float z)
        {
            float irregular=1+.1f*Mathf.Sin(x*.17f+z*.11f)+.06f*Mathf.Cos(z*.29f-x*.13f);
            float side=48*Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(Mathf.Abs(x)-108)/10),.8f);
            float front=32*Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(z+60)/10),.8f),back=48*Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(z-(Back+12))/10),.8f);
            return Mathf.Max(side,Mathf.Max(front,back))*irregular;
        }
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
