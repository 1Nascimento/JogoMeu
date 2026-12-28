using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    // Body-hugging armour. A form is a smooth limb or torso described by a few cross-sections along its axis; the
    // undersuit is that surface itself and every plate is a patch of the same surface raised by a few millimetres,
    // so the armour follows the anatomy instead of boxing it in.
    // Angles run around the axis: 0 is the front, 90 the outer side, 180 the back. side=-1 mirrors a form or a plate.
    public sealed class ExosuitForm
    {
        public struct Ring{public float t,x,z,width,front,back,square;public Ring(float t,float x,float z,float width,float front,float back,float square=2.3f){this.t=t;this.x=x;this.z=z;this.width=width;this.front=front;this.back=back;this.square=square;}}
        readonly Ring[] rings;readonly Vector3 origin;readonly Quaternion turn;readonly float bulk;
        public float Bottom=>rings[0].t;
        public float Top=>rings[rings.Length-1].t;
        public ExosuitForm(Vector3 origin,Quaternion turn,float bulk,params Ring[] rings){this.origin=origin;this.turn=turn;this.bulk=bulk;this.rings=rings;}
        // A limb segment whose axis runs from the lower joint to the upper one; front says which way angle 0 faces.
        public static ExosuitForm Between(Vector3 lower,Vector3 upper,Vector3 front,float bulk,params Ring[] rings)
        {
            var up=(upper-lower).normalized;return new ExosuitForm(lower,Quaternion.LookRotation(Vector3.ProjectOnPlane(front,up).normalized,up),bulk,rings);
        }
        static float Hermite(float p0,float p1,float p2,float p3,float t0,float t1,float t2,float t3,float s)
        {
            float span=t2-t1,m1=(p2-p0)/Mathf.Max(1e-5f,t2-t0)*span,m2=(p3-p1)/Mathf.Max(1e-5f,t3-t1)*span,s2=s*s,s3=s2*s;
            return (2*s3-3*s2+1)*p1+(s3-2*s2+s)*m1+(-2*s3+3*s2)*p2+(s3-s2)*m2;
        }
        Ring At(float t)
        {
            t=Mathf.Clamp(t,Bottom,Top);int i=0;while(i<rings.Length-2&&t>rings[i+1].t)i++;
            var a=rings[Mathf.Max(0,i-1)];var b=rings[i];var c=rings[i+1];var d=rings[Mathf.Min(rings.Length-1,i+2)];float s=(t-b.t)/Mathf.Max(1e-5f,c.t-b.t);
            float H(float p0,float p1,float p2,float p3)=>Hermite(p0,p1,p2,p3,a.t,b.t,c.t,d.t,s);
            return new Ring(t,H(a.x,b.x,c.x,d.x),H(a.z,b.z,c.z,d.z),Mathf.Max(.002f,H(a.width,b.width,c.width,d.width))*bulk,Mathf.Max(.002f,H(a.front,b.front,c.front,d.front))*bulk,Mathf.Max(.002f,H(a.back,b.back,c.back,d.back))*bulk,Mathf.Lerp(b.square,c.square,s));
        }
        Vector3 Raw(float angle,float t)
        {
            var r=At(t);float a=angle*Mathf.Deg2Rad,sin=Mathf.Sin(a),cos=Mathf.Cos(a),power=2/r.square;
            return new Vector3(r.x+Mathf.Sign(sin)*Mathf.Pow(Mathf.Abs(sin),power)*r.width,r.t,r.z+Mathf.Sign(cos)*Mathf.Pow(Mathf.Abs(cos),power)*(cos>0?r.front:r.back));
        }
        Vector3 RawNormal(float angle,float t)
        {
            float t0=Mathf.Max(Bottom,t-.004f),t1=Mathf.Min(Top,t+.004f);var n=Vector3.Cross(Raw(angle,t1)-Raw(angle,t0),Raw(angle+2.5f,t)-Raw(angle-2.5f,t));
            var r=At(t);var outward=Raw(angle,t)-new Vector3(r.x,t,r.z);if(Vector3.Dot(n,outward)<0)n=-n;return n.sqrMagnitude<1e-16f?outward.normalized:n.normalized;
        }
        Vector3 Place(Vector3 p,float side){p.x*=side;return origin+turn*p;}
        Vector3 Direct(Vector3 n,float side){n.x*=side;return turn*n;}
        public Vector3 Point(float angle,float t,float lift=0,float side=1)=>Place(Raw(angle,t)+RawNormal(angle,t)*lift,side);
        public Vector3 Normal(float angle,float t,float side=1)=>Direct(RawNormal(angle,t),side);

        // Point and normal together: the normal is the costly part, so it is worked out once.
        Vector3 Surface(float angle,float t,float lift,float side,out Vector3 normal){var n=RawNormal(angle,t);normal=Direct(n,side);return Place(Raw(angle,t)+n*lift,side);}

        sealed class Sheet
        {
            readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int> tris=new List<int>();
            public int Add(Vector3 p,Vector3 normal,Vector2 u){v.Add(p);n.Add(normal);uv.Add(u);return v.Count-1;}
            public void Triangle(int a,int b,int c)
            {
                var face=Vector3.Cross(v[b]-v[a],v[c]-v[a]);if(face.sqrMagnitude<1e-16f)return;
                if(Vector3.Dot(face,n[a]+n[b]+n[c])<0)tris.AddRange(new[]{a,c,b});else tris.AddRange(new[]{a,b,c});
            }
            public void Quad(int a,int b,int c,int d){Triangle(a,b,c);Triangle(a,c,d);}
            public GameObject Build(string name,Transform parent,Material material)
            {
                var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateTangents();mesh.RecalculateBounds();
                return HardSurface.Part(name,parent,Vector3.zero,mesh,material,true);
            }
        }
        const float Weave=6;
        // The closed undersuit surface.
        public GameObject Skin(string name,Transform parent,Material material,float side=1,float lift=0,float step=.035f)
        {
            const int around=22;var sheet=new Sheet();
            var levels=new List<float>();for(int k=0;k<rings.Length;k++){levels.Add(rings[k].t);if(k==rings.Length-1)break;int parts=Mathf.CeilToInt((rings[k+1].t-rings[k].t)/step);for(int s=1;s<parts;s++)levels.Add(Mathf.Lerp(rings[k].t,rings[k+1].t,s/(float)parts));}int rows=levels.Count-1;
            for(int j=0;j<=rows;j++){float t=levels[j];for(int i=0;i<=around;i++){float a=i*360f/around;var at=Surface(a,t,lift,side,out var facing);sheet.Add(at,facing,new Vector2(i/(float)around*.3f,t)*Weave);}}
            for(int j=0;j<rows;j++)for(int i=0;i<around;i++){int k=j*(around+1)+i;sheet.Quad(k,k+1,k+around+2,k+around+1);}
            for(int end=0;end<2;end++){float t=end==0?Bottom:Top;var r=At(t);var normal=Direct(end==0?Vector3.down:Vector3.up,side);int centre=sheet.Add(Place(new Vector3(r.x,t,r.z),side),normal,Vector2.zero),first=-1;
                for(int i=0;i<=around;i++){int k=sheet.Add(Point(i*360f/around,t,lift,side),normal,Vector2.zero);if(i==0)first=k;else sheet.Triangle(centre,k-1,k);}}
            return sheet.Build(name,parent,material);
        }
        // An armour plate with a bevelled rim. Each outline entry is (t, angle from, angle to); entries run up the axis.
        public GameObject Plate(string name,Transform parent,Material material,float side,float lift,params Vector3[] outline)
        {
            const float bevel=.0035f;var rows=new List<Vector3>();float widest=0;
            for(int k=0;k<outline.Length;k++){widest=Mathf.Max(widest,outline[k].z-outline[k].y);if(k==0){rows.Add(outline[0]);continue;}int parts=Mathf.Max(1,Mathf.CeilToInt((outline[k].x-outline[k-1].x)/.032f));for(int s=1;s<=parts;s++)rows.Add(Vector3.Lerp(outline[k-1],outline[k],s/(float)parts));}
            int m=rows.Count-1,columns=Mathf.Max(2,Mathf.CeilToInt(widest/15));var sheet=new Sheet();var p=new Vector3[m+1,columns+1];var n=new Vector3[m+1,columns+1];
            for(int j=0;j<=m;j++)for(int i=0;i<=columns;i++){float a=Mathf.Lerp(rows[j].y,rows[j].z,i/(float)columns);p[j,i]=Surface(a,rows[j].x,lift,side,out n[j,i]);sheet.Add(p[j,i],n[j,i],new Vector2(i/(float)columns*.1f,rows[j].x)*Weave);}
            for(int j=0;j<m;j++)for(int i=0;i<columns;i++){int k=j*(columns+1)+i;sheet.Quad(k,k+1,k+columns+2,k+columns+1);}
            var border=new List<Vector2Int>();for(int i=0;i<columns;i++)border.Add(new Vector2Int(0,i));for(int j=0;j<m;j++)border.Add(new Vector2Int(j,columns));for(int i=columns;i>0;i--)border.Add(new Vector2Int(m,i));for(int j=m;j>0;j--)border.Add(new Vector2Int(j,0));
            float cut=Mathf.Min(bevel,lift*.6f);
            void Rim(Vector2Int at,out Vector3 top,out Vector3 mid,out Vector3 low,out Vector3 outward){
                int j=at.x,i=at.y;Vector3 normal=n[j,i];top=p[j,i];outward=Vector3.zero;
                if(j==0)outward+=(top-p[1,i]).normalized;if(j==m)outward+=(top-p[m-1,i]).normalized;if(i==0)outward+=(top-p[j,1]).normalized;if(i==columns)outward+=(top-p[j,columns-1]).normalized;
                outward=Vector3.ProjectOnPlane(outward,normal).normalized;mid=top+outward*cut-normal*cut;low=mid-normal*(lift-cut+.004f);
            }
            void Wall(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 facing){var normal=Vector3.Cross(b-a,c-a);if(normal.sqrMagnitude<1e-16f)normal=Vector3.Cross(c-a,d-a);normal.Normalize();if(Vector3.Dot(normal,facing)<0)normal=-normal;sheet.Quad(sheet.Add(a,normal,Vector2.zero),sheet.Add(b,normal,Vector2.right*.02f),sheet.Add(c,normal,Vector2.one*.02f),sheet.Add(d,normal,Vector2.up*.02f));}
            for(int k=0;k<border.Count;k++){Rim(border[k],out var a0,out var a1,out var a2,out var ao);Rim(border[(k+1)%border.Count],out var b0,out var b1,out var b2,out var bo);
                // The rim of an edge faces away from that edge, not from the corner it shares.
                Vector3 normal=n[border[k].x,border[k].y],facing=Vector3.ProjectOnPlane(ao+bo,b0-a0);Wall(a0,b0,b1,a1,facing+normal);Wall(a1,b1,b2,a2,facing);}
            return sheet.Build(name,parent,material);
        }
    }
    // Clean satin armour paint for the suits, separate from the worn finish of the machines. Built once and shared.
    public static class ExosuitFinish
    {
        static readonly Dictionary<string,Material> cache=new Dictionary<string,Material>();
        public static Material Get(string key)
        {
            if(cache.TryGetValue(key,out var m)&&m!=null)return m;
            if(key.EndsWith("Light")){
                // Unlit, so the cells read as powered in the dim base without an emissive shader variant.
                m=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="Exosuit "+key,color=key=="AmberLight"?new Color(1.3f,.56f,.1f):new Color(.38f,1.6f,2)};cache[key]=m;return m;
            }
            Color c;float metal,smooth;
            switch(key){
                case "Orange":c=new Color(.95f,.37f,.03f);metal=.45f;smooth=.8f;break;
                case "Graphite":c=new Color(.17f,.185f,.2f);metal=.7f;smooth=.66f;break;
                case "Pearl":c=new Color(.84f,.87f,.89f);metal=.25f;smooth=.78f;break;
                case "Petrol":c=new Color(.03f,.23f,.3f);metal=.55f;smooth=.74f;break;
                case "Titanium":c=new Color(.55f,.57f,.59f);metal=.85f;smooth=.6f;break;
                case "Visor":c=new Color(.014f,.02f,.028f);metal=1;smooth=.9f;break;
                default:c=new Color(.045f,.048f,.055f);metal=.1f;smooth=.34f;break;
            }
            m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Exosuit "+key,color=c,enableInstancing=true};m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);cache[key]=m;return m;
        }
    }
}
