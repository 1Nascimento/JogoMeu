using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
namespace MeltAntarctica
{
    // Corner map: always on while playing, turned to where the player looks, with the name of the place and how much
    // of it is clear. It shares the live survey with the machines' map, so both always agree.
    public sealed partial class BetaGame
    {
        const float MiniMetres=36;static readonly Rect miniRect=new Rect(1012,28,240,224);
        static readonly Color[] crewColors={new Color(.3f,.72f,1),new Color(1,.42f,.75f),new Color(1,.87f,.25f),new Color(.6f,.42f,1)};
        public static Color CrewColor(int id)=>crewColors[Mathf.Clamp(id,0,crewColors.Length-1)];
        Material miniMaterial;RenderTexture miniTarget;Texture2D miniZones,miniArrow,miniCone;Task<Color32[]> miniBake;readonly float[] miniCleared=new float[40];
        GUIStyle miniName,miniPercent,miniNorth,miniRest,toastTitle,toastText;int miniZone=-1,frameDrawn=-1;
        long zonesSeen;readonly Queue<(string title,string text)> toasts=new Queue<(string,string)>();(string title,string text) toast;float toastUntil;
        const float ToastTime=5;const int ZoneArtScale=5;

        void ResetZones(ExpeditionState state){zonesSeen=state.zonesCleared;toasts.Clear();toastUntil=0;miniZone=-1;}
        void UpdateZones()
        {
            var state=session.snapshot;long fresh=state.zonesCleared&~zonesSeen;zonesSeen=state.zonesCleared;if(fresh==0||state.volume==null)return;
            int count=0,total=0,last=-1;
            for(int z=0;z<MapZones.Count;z++)if(MapZones.Cleared(fresh,z)){count++;last=z;total+=MapZones.Share(MapZones.Bonus(state.volume.zoneInitial[z]),state.players.Length);if(count<=3)ZoneGlow.Play(world.transform,z,view.transform.position);}
            string bonus=Text("Bônus de $ ","Bonus of $ ")+total.ToString("N0")+(state.players.Length>1?Text(" para cada um"," each"):"")+Text(" no próximo relatório"," in the next report");
            // A save from before the zones may finish several at once: one notice for all of them.
            MeltSounds.PlayZoneClear(stationAudio==null?.2f:stationAudio.confirmationVolume);
            toasts.Enqueue((count==1?MapZones.Name(last,settings.english):count+Text(" zonas"," zones"),bonus));
        }
        static Color32[] BakeZones()
        {
            // Zone borders are stored per metre; rounding them here keeps the grid from showing on the map.
            int w=VolumeWorld.NX*ZoneArtScale,h=VolumeWorld.NZ*ZoneArtScale;var pixels=new Color32[w*h];
            // Every pixel sits at one of a few offsets inside its metre, so the weights are worked out once.
            const int R=3,Span=2*R+1;var weight=new float[ZoneArtScale*Span];
            for(int k=0;k<ZoneArtScale;k++)for(int a=-R;a<=R;a++){float d=a+.5f-(k+.5f)/ZoneArtScale;weight[k*Span+a+R]=Mathf.Exp(-d*d*.2f);}
            // Hill shading, worked out per metre and blended in between.
            int nx=VolumeWorld.NX,nz=VolumeWorld.NZ;var height=new float[nx*nz];var shade=new float[nx*nz];
            Parallel.For(0,nz,z=>{for(int x=0;x<nx;x++){float px=IceLandscape.MinX+x+.5f,pz=IceLandscape.Front+z+.5f;height[z*nx+x]=IceLandscape.InitialDepth(px,pz)+IceLandscape.Barrier(px,pz);}});
            float At(float[] grid,int x,int z)=>grid[Mathf.Clamp(z,0,nz-1)*nx+Mathf.Clamp(x,0,nx-1)];
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++)shade[z*nx+x]=Mathf.Clamp01(.72f+.05f*(At(height,x-1,z)-At(height,x+1,z)+At(height,x,z+1)-At(height,x,z-1)));
            Parallel.For(0,h,y=>{
                var votes=new float[MapZones.Count+1];int cz=y/ZoneArtScale,wz=y%ZoneArtScale*Span;float fz=(y+.5f)/ZoneArtScale-.5f;int z0=Mathf.FloorToInt(fz);
                for(int x=0;x<w;x++){
                    int cx=x/ZoneArtScale,wx=x%ZoneArtScale*Span,best=0;System.Array.Clear(votes,0,votes.Length);
                    for(int b=0;b<Span;b++){int row=Mathf.Clamp(cz+b-R,0,nz-1)*nx;for(int a=0;a<Span;a++)votes[MapZones.OfColumn(row+Mathf.Clamp(cx+a-R,0,nx-1))+1]+=weight[wz+b]*weight[wx+a];}
                    for(int k=1;k<votes.Length;k++)if(votes[k]>votes[best])best=k;
                    float px=IceLandscape.MinX+(x+.5f)/ZoneArtScale,pz=IceLandscape.Front+(y+.5f)/ZoneArtScale,fx=(x+.5f)/ZoneArtScale-.5f;int x0=Mathf.FloorToInt(fx);
                    float light=Mathf.Lerp(Mathf.Lerp(At(shade,x0,z0),At(shade,x0+1,z0),fx-x0),Mathf.Lerp(At(shade,x0,z0+1),At(shade,x0+1,z0+1),fx-x0),fz-z0);
                    bool station=px>-13.5f&&px<13.5f&&pz>-34.5f&&pz<-13.5f;
                    pixels[y*w+x]=new Color32((byte)(station?0:best),(byte)(light*255),(byte)(station?255:0),255);
                }
            });
            return pixels;
        }
        void EnsureMinimap()
        {
            if(miniMaterial==null){var shader=Resources.Load<Shader>("Minimap");if(shader==null)return;miniMaterial=new Material(shader){hideFlags=HideFlags.HideAndDontSave};}
            if(miniBake==null)miniBake=Task.Run(BakeZones);
            if(miniZones==null&&miniBake.IsCompleted){
                miniZones=new Texture2D(VolumeWorld.NX*ZoneArtScale,VolumeWorld.NZ*ZoneArtScale,TextureFormat.RGBA32,false,true){name="Minimap zones",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                miniZones.SetPixels32(miniBake.Result);miniZones.Apply(false,true);
            }
            if(miniTarget==null)miniTarget=new RenderTexture(480,448,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){name="Minimap",filterMode=FilterMode.Bilinear};
            if(miniArrow==null){
                miniArrow=Mark(64,(u,v)=>{float side=(.85f-v)*.42f-Mathf.Abs(u),notch=v+.75f-Mathf.Max(0,.45f-Mathf.Abs(u)*.75f);return Mathf.Min(side,notch);});
                miniCone=new Texture2D(64,64,TextureFormat.RGBA32,false){name="Minimap view",wrapMode=TextureWrapMode.Clamp};var p=new Color[4096];
                for(int y=0;y<64;y++)for(int x=0;x<64;x++){float u=(x-31.5f)/32,v=(y+.5f)/64,r=Mathf.Sqrt(u*u+v*v);p[y*64+x]=new Color(1,1,1,Mathf.Clamp01((v*.62f-Mathf.Abs(u))*14)*Mathf.Clamp01((1-r)*1.4f)*.6f);}
                miniCone.SetPixels(p);miniCone.Apply();
            }
        }
        // White shape with a dark rim, from a signed distance (positive inside).
        static Texture2D Mark(int size,System.Func<float,float,float> inside)
        {
            var t=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Minimap mark",wrapMode=TextureWrapMode.Clamp};var p=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){float d=inside((x+.5f)/size*2-1,(y+.5f)/size*2-1)*size*.5f,white=Mathf.Clamp01(d-3.5f);p[y*size+x]=new Color(Mathf.Lerp(.03f,1,white),Mathf.Lerp(.08f,1,white),Mathf.Lerp(.12f,1,white),Mathf.Clamp01(d+.5f));}
            t.SetPixels(p);t.Apply();return t;
        }
        void ReleaseMinimap(){foreach(var o in new Object[]{miniMaterial,miniTarget,miniZones,miniArrow,miniCone})if(o!=null)Destroy(o);miniMaterial=null;miniTarget=null;miniZones=miniArrow=miniCone=null;}
        void MiniStyles()
        {
            if(miniName!=null)return;miniName=new GUIStyle(bodyStyle){fontStyle=FontStyle.Bold,wordWrap=false,clipping=TextClipping.Clip,normal={textColor=Color.white}};
            miniRest=new GUIStyle(miniName){fontSize=11,fontStyle=FontStyle.Normal,clipping=TextClipping.Overflow,normal={textColor=new Color(.82f,.91f,.96f,.55f)}};
            miniPercent=new GUIStyle(miniName){fontSize=22,alignment=TextAnchor.UpperRight,normal={textColor=new Color(.27f,.9f,.89f)}};miniNorth=new GUIStyle(miniName){fontSize=12,alignment=TextAnchor.MiddleCenter};
            toastTitle=new GUIStyle(miniName){fontSize=30,alignment=TextAnchor.MiddleCenter,richText=true};toastText=new GUIStyle(bodyStyle){fontSize=16,alignment=TextAnchor.MiddleCenter};
        }
        // Turns a drawing around a point of the 1280x720 layout.
        static void Turned(Texture2D texture,Rect rect,Vector2 pivot,float degrees,Color color)
        {
            var matrix=GUI.matrix;GUI.matrix=matrix*Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.Euler(0,0,degrees))*Matrix4x4.Translate(-pivot);
            GUI.color=color;GUI.DrawTexture(rect,texture);GUI.color=Color.white;GUI.matrix=matrix;
        }
        void DrawMinimap(Worker me)
        {
            MiniStyles();EnsureMinimap();MapArt();var state=session.snapshot;var volume=state.volume;var p=view.transform.position;float heading=view.transform.eulerAngles.y,turn=settings.minimapFixed?0:heading;
            int zone=MapZones.At(p.x,p.z);bool station=CentralLayout.Contains(body.transform.position)||Mathf.Abs(p.x)<13.5f&&p.z>-34.5f&&p.z<-13.5f;if(zone>=0||station)miniZone=station?-1:zone;zone=miniZone;
            bool clear=MapZones.Cleared(state.zonesCleared,zone);float progress=zone<0?0:clear?1:volume.ZoneProgress(zone);
            Box(new Rect(1008,24,248,332),new Color(.025f,.065f,.1f,.92f));
            if(Event.current.type==EventType.Repaint&&miniMaterial!=null&&miniZones!=null&&survey!=null&&frameDrawn!=Time.frameCount){
                frameDrawn=Time.frameCount;for(int i=0;i<MapZones.Count;i++)miniCleared[i]=MapZones.Cleared(state.zonesCleared,i)?1:0;
                float r=turn*Mathf.Deg2Rad;miniMaterial.SetTexture("_Zones",miniZones);miniMaterial.SetVector("_Centre",new Vector4(p.x,p.z,Mathf.Sin(r),Mathf.Cos(r)));
                miniMaterial.SetVector("_Extent",new Vector4(MiniMetres,MiniMetres*miniRect.height/miniRect.width));miniMaterial.SetVector("_Map",new Vector4(IceLandscape.MinX,IceLandscape.Front,VolumeWorld.NX,VolumeWorld.NZ));
                // The last bits blink, so nobody has to hunt for them.
                miniMaterial.SetVector("_State",new Vector4(zone,!clear&&progress>.9f?.6f+.3f*Mathf.Sin(Time.unscaledTime*5):0));miniMaterial.SetFloatArray("_Cleared",miniCleared);
                var active=RenderTexture.active;Graphics.Blit(survey.texture,miniTarget,miniMaterial);RenderTexture.active=active;
            }
            if(miniTarget!=null&&miniZones!=null)GUI.DrawTexture(miniRect,miniTarget);
            var centre=miniRect.center;float scale=miniRect.width/(2*MiniMetres),sin=Mathf.Sin(turn*Mathf.Deg2Rad),cos=Mathf.Cos(turn*Mathf.Deg2Rad);
            if(miniCone!=null)Turned(miniCone,new Rect(centre.x-46,centre.y-92,92,92),centre,heading-turn,new Color(1,.4f,.15f));
            foreach(var w in state.players){
                if(w.id==session.localId)continue;float dx=w.position.x-p.x,dz=w.position.z-p.z;var at=new Vector2(dx*cos-dz*sin,-(dx*sin+dz*cos))*scale;
                float halfX=miniRect.width/2-9,halfY=miniRect.height/2-9,over=Mathf.Max(Mathf.Abs(at.x)/halfX,Mathf.Abs(at.y)/halfY);
                if(over>1){var edge=centre+at/over;Turned(miniArrow,new Rect(edge.x-9,edge.y-9,18,18),edge,Mathf.Atan2(at.x,-at.y)*Mathf.Rad2Deg,CrewColor(w.id));}
                else{var dot=centre+at;GUI.color=new Color(.03f,.08f,.12f);GUI.DrawTexture(new Rect(dot.x-7,dot.y-7,14,14),mapCircle);GUI.color=CrewColor(w.id);GUI.DrawTexture(new Rect(dot.x-5,dot.y-5,10,10),mapCircle);GUI.color=Color.white;}
            }
            if(miniArrow!=null)Turned(miniArrow,new Rect(centre.x-13,centre.y-13,26,26),centre,heading-turn,new Color(1,.4f,.15f));
            {
                var north=new Vector2(-sin,-cos);float reach=Mathf.Min((miniRect.width/2-13)/Mathf.Max(.0001f,Mathf.Abs(north.x)),(miniRect.height/2-13)/Mathf.Max(.0001f,Mathf.Abs(north.y)));var at=centre+north*reach;
                GUI.color=new Color(.03f,.08f,.12f,.95f);GUI.DrawTexture(new Rect(at.x-9,at.y-9,18,18),mapCircle);GUI.color=Color.white;GUI.Label(new Rect(at.x-12,at.y-10,24,20),"N",miniNorth);
            }
            GUI.Label(new Rect(1022,262,175,26),zone<0?Text("Base","Base"):MapZones.Name(zone,settings.english),miniName);
            // 100% is only written once the zone is really empty.
            if(zone>=0){GUI.Label(new Rect(1172,257,70,32),(clear?100:Mathf.Min(99,Mathf.FloorToInt(progress*100)))+"%",miniPercent);Bar(1022,292,220,progress,new Color(.27f,.9f,.89f));}
            // The whole map barely moves in the first hours, so it stays small under the zone, which does.
            float coast=Progress(0),inland=Progress(1);
            GUI.Label(new Rect(1022,311,232,17),Text("Costa Aurora ","Aurora Coast ")+(coast*100).ToString("F1")+"%  ·  "+Text("Estação 02 ","Station 02 ")+(inland*100).ToString("F1")+"%",miniRest);
            GUI.Label(new Rect(1022,328,232,17),Text("Expedição ","Expedition ")+((coast+inland)*50).ToString("F1")+"%  ·  "+state.players.Length+"/4",miniRest);
        }
        void DrawZoneToast()
        {
            if(Time.unscaledTime>=toastUntil){if(toasts.Count==0)return;toast=toasts.Dequeue();toastUntil=Time.unscaledTime+ToastTime;}
            MiniStyles();float left=toastUntil-Time.unscaledTime,alpha=Mathf.Clamp01(Mathf.Min((ToastTime-left)*5,left*2)),y=92-8*(1-alpha);
            var old=GUI.color;Box(new Rect(410,y,460,104),new Color(.08f,.28f,.31f,.95f*alpha));Box(new Rect(410,y+101,460,3),new Color(.27f,.9f,.89f,alpha));
            GUI.color=new Color(1,1,1,alpha);GUI.Label(new Rect(410,y+12,460,44),toast.title+"  <color=#45E6E3>100%</color>",toastTitle);GUI.Label(new Rect(410,y+58,460,30),toast.text,toastText);GUI.color=old;
        }
    }
}
