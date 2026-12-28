using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    // The short sweep of light over the ground of a zone that was just cleared.
    public sealed class ZoneGlow : MonoBehaviour
    {
        public const float Duration=2.2f;const float Step=1.5f,Lift=.09f;
        Mesh mesh;Material material;Color32[] colors;float[] phase,edge;float age;
        public static ZoneGlow Play(Transform parent,int zone,Vector3 from)
        {
            var g=new GameObject("Zone cleared glow");g.transform.SetParent(parent,false);var glow=g.AddComponent<ZoneGlow>();glow.Build(zone,from);return glow;
        }
        void Build(int zone,Vector3 from)
        {
            int nx=Mathf.CeilToInt((IceLandscape.MaxX-IceLandscape.MinX)/Step)+1,nz=Mathf.CeilToInt((IceLandscape.Back-IceLandscape.Front)/Step)+1;
            var index=new Dictionary<int,int>();var points=new List<Vector3>();var near=new List<float>();var soft=new List<float>();var triangles=new List<int>();float far=1;
            int Node(int x,int z)
            {
                int key=z*nx+x;if(index.TryGetValue(key,out int i))return i;
                float px=IceLandscape.MinX+x*Step,pz=IceLandscape.Front+z*Step;int inside=0;
                // Fades out over the last metres, so the light has no outline.
                for(int b=-2;b<=2;b++)for(int a=-2;a<=2;a++)if(MapZones.At(px+a*1.4f,pz+b*1.4f)==zone)inside++;
                i=index[key]=points.Count;points.Add(new Vector3(px,IceLandscape.Bedrock(px,pz)+Lift,pz));soft.Add(Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,24,inside)));
                float d=Vector2.Distance(new Vector2(px,pz),new Vector2(from.x,from.z));near.Add(d);far=Mathf.Max(far,d);return i;
            }
            for(int z=0;z<nz-1;z++)for(int x=0;x<nx-1;x++){
                if(MapZones.At(IceLandscape.MinX+(x+.5f)*Step,IceLandscape.Front+(z+.5f)*Step)!=zone)continue;
                int a=Node(x,z),b=Node(x+1,z),c=Node(x,z+1),d=Node(x+1,z+1);triangles.Add(a);triangles.Add(c);triangles.Add(b);triangles.Add(b);triangles.Add(c);triangles.Add(d);
            }
            phase=near.ToArray();for(int i=0;i<phase.Length;i++)phase[i]/=far;edge=soft.ToArray();colors=new Color32[points.Count];
            mesh=new Mesh{name="Zone cleared glow",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var r=gameObject.AddComponent<MeshRenderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
            // Same shader as the melt vapor, which the build already carries.
            material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));BetaWorld.ConfigureVapor(material);material.SetInt("_DstBlend",1);material.SetFloat("_Cull",0);material.SetColor("_BaseColor",new Color(1.9f,1.9f,1.9f,1));r.sharedMaterial=material;Paint(0);
        }
        public void Paint(float t)
        {
            // A ring runs outwards from the player and leaves a faint light that dies with it.
            float front=Mathf.Lerp(-.15f,1.25f,t),fade=1-Mathf.SmoothStep(.55f,1,t);
            for(int i=0;i<colors.Length;i++){
                float d=front-phase[i],ring=Mathf.Exp(-d*d/(d>0?.02f:.003f)),wake=d>0?.16f*Mathf.Exp(-d*1.6f):0,a=Mathf.Clamp01((ring*.8f+wake)*fade)*edge[i];
                colors[i]=new Color(Mathf.Lerp(.03f,.26f,ring*ring),Mathf.Lerp(.6f,1,ring),Mathf.Lerp(.55f,.95f,ring),a);
            }
            mesh.SetColors(colors);
        }
        void Update(){age+=Time.deltaTime;if(age>=Duration){Destroy(gameObject);return;}Paint(age/Duration);}
        void OnDestroy(){if(mesh!=null)Destroy(mesh);if(material!=null)Destroy(material);}
    }
}
