using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    // Machined, hard-edged parts for equipment and machines: every face is flat-shaded, edges are chamfered instead
    // of rounded, and surfaces get planar UVs in metres so the panel artwork keeps one real-world size everywhere.
    // Meshes that only depend on their size are built once and shared.
    public static class HardSurface
    {
        // Machine artwork covers 2 m of surface per tile.
        public const float UV=.5f;
        static readonly Dictionary<Vector4,Mesh> boxes=new Dictionary<Vector4,Mesh>();
        static Mesh bolt;

        public sealed class Builder
        {
            readonly List<Vector3> v=new List<Vector3>();readonly List<Vector3> n=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int> t=new List<int>();
            readonly float scale;readonly float offset;
            public Builder(float uvPerMeter,float uvOffset=0){scale=uvPerMeter;offset=uvOffset;}
            // A flat polygon; the winding is fixed so its normal points away from 'inside'.
            public void Poly(Vector3 inside,params Vector3[] p)
            {
                Vector3 centroid=Vector3.zero;foreach(var q in p)centroid+=q;centroid/=p.Length;
                Vector3 normal=Vector3.zero;for(int i=1;i+1<p.Length;i++)normal+=Vector3.Cross(p[i]-p[0],p[i+1]-p[0]);
                if(normal.sqrMagnitude<1e-12f)return;normal.Normalize();
                if(Vector3.Dot(normal,centroid-inside)<0){System.Array.Reverse(p);normal=-normal;}
                Vector3 axisU,axisV;
                if(Mathf.Abs(normal.y)>.7f){axisU=Vector3.right;axisV=Vector3.forward;}
                else{axisU=Vector3.Cross(Vector3.up,normal).normalized;axisV=Vector3.up;}
                int start=v.Count;
                foreach(var q in p){v.Add(q);n.Add(normal);uv.Add(new Vector2(Vector3.Dot(q,axisU)*scale+offset,Vector3.Dot(q,axisV)*scale+offset));}
                for(int i=1;i+1<p.Length;i++)t.AddRange(new[]{start,start+i,start+i+1});
            }
            public Mesh Build(string name)
            {
                var mesh=new Mesh{name=name};if(v.Count>65000)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
            }
        }

        // Box with every edge cut at 45 degrees and corner facets: 26 flat faces, 44 triangles.
        public static Mesh ChamferBox(Vector3 size,float uvPerMeter=UV)
        {
            var key=new Vector4(size.x,size.y,size.z,uvPerMeter);
            if(boxes.TryGetValue(key,out var cached)&&cached!=null)return cached;
            Vector3 h=size*.5f;float c=Mathf.Min(.035f,Mathf.Min(h.x,Mathf.Min(h.y,h.z))*.3f);
            var b=new Builder(uvPerMeter);
            float H(int axis)=>h[axis];
            Vector3 P(int a,float va,int bb,float vb,int k,float vk){var p=Vector3.zero;p[a]=va;p[bb]=vb;p[k]=vk;return p;}
            for(int a=0;a<3;a++){int u=(a+1)%3,w=(a+2)%3;
                foreach(float s in new[]{-1f,1f}){
                    float fa=s*H(a),iu=H(u)-c,iw=H(w)-c;
                    b.Poly(Vector3.zero,P(a,fa,u,-iu,w,-iw),P(a,fa,u,iu,w,-iw),P(a,fa,u,iu,w,iw),P(a,fa,u,-iu,w,iw));
                    // Edge between face a and face u on the side s, su.
                    foreach(float su in new[]{-1f,1f}){float kw=H(w)-c;
                        b.Poly(Vector3.zero,P(a,s*H(a),u,su*(H(u)-c),w,-kw),P(a,s*H(a),u,su*(H(u)-c),w,kw),P(a,s*(H(a)-c),u,su*H(u),w,kw),P(a,s*(H(a)-c),u,su*H(u),w,-kw));}
                }}
            foreach(float sx in new[]{-1f,1f})foreach(float sy in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})
                b.Poly(Vector3.zero,new Vector3(sx*h.x,sy*(h.y-c),sz*(h.z-c)),new Vector3(sx*(h.x-c),sy*h.y,sz*(h.z-c)),new Vector3(sx*(h.x-c),sy*(h.y-c),sz*h.z));
            var mesh=b.Build("Chamfered plate "+size);boxes[key]=mesh;return mesh;
        }

        // Chamfered rectangular section, centred on x, lying in the x/y plane at depth z.
        public static Vector3[] Section(float width,float height,float z,float yOffset,float chamfer=.24f)
        {
            float w=Mathf.Max(.002f,width*.5f),hh=Mathf.Max(.002f,height*.5f),c=Mathf.Min(w,hh)*chamfer*2;
            return new[]{new Vector3(w,yOffset+hh-c,z),new Vector3(w-c,yOffset+hh,z),new Vector3(-w+c,yOffset+hh,z),new Vector3(-w,yOffset+hh-c,z),new Vector3(-w,yOffset-hh+c,z),new Vector3(-w+c,yOffset-hh,z),new Vector3(w-c,yOffset-hh,z),new Vector3(w,yOffset-hh+c,z)};
        }
        // Regular polygon section (flat facet on top), radius to the corners.
        public static Vector3[] Polygon(int sides,float radius,float z,Vector2 centre=default)
        {
            var p=new Vector3[sides];float start=Mathf.PI*.5f+Mathf.PI/sides;
            for(int i=0;i<sides;i++){float a=start+i*Mathf.PI*2/sides;p[i]=new Vector3(centre.x+Mathf.Cos(a)*radius,centre.y+Mathf.Sin(a)*radius,z);}
            return p;
        }
        // Lofts flat-shaded faces between sections that all have the same number of corners, and caps both ends.
        public static Mesh Loft(string name,IList<Vector3[]> sections,float uvPerMeter=UV,bool caps=true)
        {
            var b=new Builder(uvPerMeter);int count=sections[0].Length;
            for(int j=1;j<sections.Count;j++){
                Vector3 a0=Vector3.zero,a1=Vector3.zero;foreach(var p in sections[j-1])a0+=p;foreach(var p in sections[j])a1+=p;Vector3 axis=(a0+a1)/(2f*count);
                for(int i=0;i<count;i++){int k=(i+1)%count;var p0=sections[j-1][i];var p1=sections[j-1][k];var p2=sections[j][k];var p3=sections[j][i];
                    if((p0-p1).sqrMagnitude<1e-10f&&(p2-p3).sqrMagnitude<1e-10f)continue;
                    // Inside reference on the axis at the quad's depth keeps every facet facing out.
                    var mid=(p0+p1+p2+p3)*.25f;var inside=new Vector3(axis.x,axis.y,mid.z);
                    b.Poly(inside,p0,p1,p2,p3);}
            }
            if(caps)for(int end=0;end<2;end++){var s=sections[end==0?0:sections.Count-1];var o=sections[end==0?1:sections.Count-2];
                Vector3 c=Vector3.zero;foreach(var p in s)c+=p;c/=count;Vector3 oc=Vector3.zero;foreach(var p in o)oc+=p;oc/=count;
                var copy=(Vector3[])s.Clone();b.Poly(oc,copy);}
            return b.Build(name);
        }
        public static GameObject Part(string name,Transform parent,Vector3 pos,Mesh mesh,Material material,bool owned)
        {
            var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=pos;
            g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=material;if(owned)g.AddComponent<OwnedVisualMesh>();return g;
        }
        public static GameObject Box(string name,Transform parent,Vector3 pos,Vector3 size,Material material,float uvPerMeter=UV)
            =>Part(name,parent,pos,ChamferBox(size,uvPerMeter),material,false);
        // Hexagonal fastener head along +z, unit size: scale it to the bolt diameter.
        public static Mesh Bolt()
        {
            if(bolt!=null)return bolt;
            var b=new Builder(8);var back=Polygon(6,.5f,-.5f);var front=Polygon(6,.5f,.25f);var crown=Polygon(6,.38f,.5f);
            for(int i=0;i<6;i++){int k=(i+1)%6;b.Poly(Vector3.zero,back[i],back[k],front[k],front[i]);b.Poly(new Vector3(0,0,-.5f),front[i],front[k],crown[k],crown[i]);}
            b.Poly(new Vector3(0,0,-1),(Vector3[])crown.Clone());b.Poly(new Vector3(0,0,1),(Vector3[])back.Clone());
            bolt=b.Build("Hex fastener");return bolt;
        }
    }
}
