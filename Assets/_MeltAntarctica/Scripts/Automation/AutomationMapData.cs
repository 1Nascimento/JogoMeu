using System;
using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed class AutomationMapData:IDisposable
    {
        public const int Width=VolumeWorld.NX,Height=VolumeWorld.NZ;public const float MinZ=IceLandscape.Front;
        public readonly Texture2D texture;public int Revision{get;private set;}public int Pending=>queue.Count;
        readonly VolumeWorld volume;readonly Queue<int> queue=new Queue<int>();readonly bool[] queued=new bool[Width*Height];readonly Color32[] pixels=new Color32[Width*Height];
        public readonly float[] tops=new float[Width*Height],snow=new float[Width*Height],ice=new float[Width*Height];float nextUpload;bool dirty;
        public AutomationMapData(VolumeWorld v){volume=v;texture=new Texture2D(Width,Height,TextureFormat.RGBA32,false,true){name="Live expedition survey",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};for(int i=0;i<pixels.Length;i++){pixels[i]=new Color(.08f,.13f,.17f);Enqueue(i);}volume.Changed+=Changed;texture.SetPixels32(pixels);texture.Apply(false);}
        public bool Uses(VolumeWorld v)=>ReferenceEquals(volume,v);
        void Enqueue(int i){if(i>=0&&i<queued.Length&&!queued[i]){queued[i]=true;queue.Enqueue(i);}}
        // The drawn surface is smoothed over two cells, so a change also shows on the columns around it.
        void Changed(int id){var g=VolumeWorld.Grid(id);for(int z=Mathf.Max(0,g.z-2);z<=Mathf.Min(Height-1,g.z+2);z++)for(int x=Mathf.Max(0,g.x-2);x<=Mathf.Min(Width-1,g.x+2);x++)Enqueue(z*Width+x);}
        public int Step(int budget=512,bool upload=true){int done=0;while(done<budget&&queue.Count>0){int i=queue.Dequeue();queued[i]=false;int x=i%Width,z=i/Width;float wx=IceLandscape.MinX+x+.5f,wz=MinZ+i/Width+.5f;float top=IceLandscape.Bedrock(wx,wz),s=0,c=0;int highest=-1;
                if(z>=0&&z<VolumeWorld.NZ)for(int y=0;y<VolumeWorld.NY;y++){var mass=volume.Get(x,y,z);s+=mass.snow;c+=mass.ice;if(mass.Total>.000001f)highest=y;}
                var visible=Drawn(x,z,highest,ref top);
                snow[i]=s;ice[i]=c;tops[i]=top;Color color=visible.Total<=.000001f?new Color(.29f,.3f,.25f):visible.snow>.000001f?new Color(.89f,.94f,.95f):new Color(.12f,.48f,.7f);
                float shade=.76f+.18f*Mathf.Clamp01(top/35);float contour=Mathf.Abs(Mathf.Repeat(top,3)-1.5f)<.12f?.88f:1;color*=shade*contour;pixels[i]=color;done++;}
            dirty|=done>0;if(upload&&dirty&&Time.unscaledTime>=nextUpload){texture.SetPixels32(pixels);texture.Apply(false);nextUpload=Time.unscaledTime+.1f;dirty=false;Revision++;}return done;}
        // What the player sees on a column, following the drawn surface instead of the mass that is left: ice too worn
        // to be drawn cannot be seen or hit, and it must not show up here as ice still to melt.
        FrozenMass Drawn(int x,int z,int highest,ref float top)
        {
            if(highest<0)return default;float ground=volume.GroundHeight(x,z),above=highest+1<VolumeWorld.NY?volume.NodeDensity(VolumeWorld.Id(x,highest+1,z)):0;
            for(int y=highest;y>=0;y--){
                float here=volume.NodeDensity(VolumeWorld.Id(x,y,z));if(here<.5f){above=here;continue;}
                // The surface crosses between this node and the one above; under the ground only bare rock is seen.
                float surface=y+.5f+(above<.5f?(here-.5f)/(here-above):.5f);if(surface<=ground+VolumeWorld.BareGround||surface<=ground+VolumeWorld.ThinRemainder&&!volume.ThinShown(x,z,highest))return default;
                top=Mathf.Max(top,surface);var upper=volume.Get(x,y+1,z);var own=volume.Get(x,y,z);return upper.Total>.000001f&&(surface>=y+1||own.Total<=.000001f)?upper:own;
            }
            return default;
        }
        public Color32 Pixel(int x,int z)=>pixels[z*Width+x];
        public void Dispose(){volume.Changed-=Changed;if(texture!=null){if(Application.isPlaying)UnityEngine.Object.Destroy(texture);else UnityEngine.Object.DestroyImmediate(texture);}}
    }
    public sealed class AutomationMapView
    {
        public Vector2 centre=new Vector2(0,(IceLandscape.Back+AutomationMapData.MinZ)/2);public float zoom=1,targetZoom=1;public static readonly Rect Bounds=new Rect(IceLandscape.MinX,AutomationMapData.MinZ,AutomationMapData.Width,AutomationMapData.Height);
        public float Scale(Rect view)=>Mathf.Min(view.width/Bounds.width,view.height/Bounds.height)*zoom;
        public Vector2 WorldToGui(Vector3 world,Rect view)=>view.center+new Vector2(world.x-centre.x,centre.y-world.z)*Scale(view);
        public Vector3 GuiToWorld(Vector2 gui,Rect view){var p=(gui-view.center)/Scale(view);return new Vector3(centre.x+p.x,0,centre.y-p.y);}
        public void Pan(Vector2 delta,Rect view){centre+=new Vector2(-delta.x,delta.y)/Scale(view);centre.x=Mathf.Clamp(centre.x,-96,96);centre.y=Mathf.Clamp(centre.y,AutomationMapData.MinZ,IceLandscape.Back);}
        public void Scroll(float delta){targetZoom=Mathf.Clamp(targetZoom*Mathf.Exp(-delta*.12f),1,18);}
        public void Animate(float dt){zoom=Mathf.Lerp(zoom,targetZoom,1-Mathf.Exp(-dt*12));}
    }
}
