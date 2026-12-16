using UnityEngine;

namespace MeltAntarctica
{
    // Shared by simulation, collision and rendering: one height field, no individual ice props.
    public static class IceLandscape
    {
        public const int Columns=24, Rows=20, CoastRows=12, Count=Columns*Rows;
        public const float MinX=-54, MaxX=54, Front=-6, Border=30, Back=64;
        public const float Width=(MaxX-MinX)/Columns;
        public static float RowDepth(int row)=>row<CoastRows?3:4.25f;
        public static Vector3 Center(int id)
        {
            int row=id/Columns;
            return new Vector3(MinX+(id%Columns+.5f)*Width,0,row<CoastRows?Front+(row+.5f)*3:Border+(row-CoastRows+.5f)*4.25f);
        }
        public static float Bedrock(float x,float z)=>.08f+.12f*(Mathf.Sin(x*.12f)*Mathf.Sin(z*.17f)+1);
        static float Peak(float x,float z,float px,float pz,float sx,float sz,float h)
        {float dx=(x-px)/sx,dz=(z-pz)/sz;return h*Mathf.Exp(-(dx*dx+dz*dz));}
        public static float InitialDepth(float x,float z)
        {
            float mountains=Peak(x,z,-34,15,13,17,22)+Peak(x,z,34,24,15,20,27)+Peak(x,z,-23,51,16,15,24)+Peak(x,z,42,55,16,18,18);
            float folds=.65f*Mathf.Sin(x*.19f+z*.14f)+.4f*Mathf.Cos(x*.33f-z*.18f);
            return Mathf.Max(.8f,2.3f+mountains+folds);
        }
        public static float Volume(IceState c)=>Width*RowDepth(c.id/Columns)*c.size;
        public static void Weights(float x,float z,out int a,out int b,out int c,out int d,out float tx,out float tz)
        {
            float fx=Mathf.Clamp((x-MinX)/Width-.5f,0,Columns-1);
            // Interpolate between actual row centers, including the change in spacing at the station.
            float fz=z<28.5f?(z-(Front+1.5f))/3:z<32.125f?11+(z-28.5f)/3.625f:12+(z-32.125f)/4.25f;
            fz=Mathf.Clamp(fz,0,Rows-1);
            int ix=Mathf.FloorToInt(fx), iz=Mathf.FloorToInt(fz);tx=fx-ix;tz=fz-iz;
            a=iz*Columns+ix;b=iz*Columns+Mathf.Min(ix+1,Columns-1);
            c=Mathf.Min(iz+1,Rows-1)*Columns+ix;d=Mathf.Min(iz+1,Rows-1)*Columns+Mathf.Min(ix+1,Columns-1);
        }
        public static float Thickness(ExpeditionState state,float x,float z)
        {
            Weights(x,z,out int a,out int b,out int c,out int d,out float tx,out float tz);
            float low=Mathf.Lerp(state.ice[a].size*state.ice[a].remaining,state.ice[b].size*state.ice[b].remaining,tx);
            float high=Mathf.Lerp(state.ice[c].size*state.ice[c].remaining,state.ice[d].size*state.ice[d].remaining,tx);
            return Mathf.Lerp(low,high,tz)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-9,-3,z));
        }
        public static float Height(ExpeditionState state,float x,float z)=>Bedrock(x,z)+Thickness(state,x,z);
        public static bool Trace(ExpeditionState state,Vector3 origin,Vector3 direction,float range,out Vector3 hit)
        {
            for(float distance=0;distance<=range;distance+=.15f) {
                Vector3 p=origin+direction*distance;
                if(p.x<MinX||p.x>MaxX||p.z<-9||p.z>Back)continue;
                if(p.y<=Height(state,p.x,p.z)) {hit=p;return true;}
            }
            hit=default;return false;
        }
        public static float Influence(int id,float x,float z,float radius)
        {
            Weights(x,z,out int a,out int b,out int c,out int d,out float tx,out float tz);
            float weight=0;
            if(id==a)weight+=(1-tx)*(1-tz);if(id==b)weight+=tx*(1-tz);
            if(id==c)weight+=(1-tx)*tz;if(id==d)weight+=tx*tz;
            // Larger tools also affect adjacent height samples beyond the interpolation cell.
            Vector3 center=Center(id);float distance=Vector2.Distance(new Vector2(x,z),new Vector2(center.x,center.z));
            return Mathf.Max(weight,Mathf.Clamp01(1-distance/Mathf.Max(.01f,radius))* .65f);
        }
    }
}
