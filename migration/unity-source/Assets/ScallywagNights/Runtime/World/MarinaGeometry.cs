using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScallywagNights.World
{
    internal sealed class MarinaGeometry : System.IDisposable
    {
        readonly List<Mesh> meshes = new();
        internal Mesh Round, Sphere, Cylinder;
        internal MarinaGeometry()
        {
            Round = Rounded();
            Sphere = Lathe(new[] { new Vector2(0,-.5f),new(.20f,-.46f),new(.36f,-.35f),new(.46f,-.19f),new(.5f,0),new(.46f,.19f),new(.36f,.35f),new(.20f,.46f),new(0,.5f) },32);
            Cylinder = Lathe(new[] { new Vector2(0,-.5f),new(.45f,-.5f),new(.5f,-.45f),new(.5f,.45f),new(.45f,.5f),new(0,.5f) },24);
        }

        internal Mesh Keep(Mesh mesh) { meshes.Add(mesh); return mesh; }
        Mesh Rounded()
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var triangles = new List<int>();
            const int segments=8;
            foreach(var normal in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back})
            {
                Vector3 u = Mathf.Abs(normal.y) > .5f ? Vector3.right : Vector3.up;
                Vector3 w = Vector3.Cross(normal,u);
                int start=v.Count;
                for(int y=0;y<=segments;y++) for(int x=0;x<=segments;x++)
                {
                    var point=normal*.5f+u*(x/(float)segments-.5f)+w*(y/(float)segments-.5f);
                    var centre=new Vector3(Mathf.Clamp(point.x,-.42f,.42f),Mathf.Clamp(point.y,-.42f,.42f),Mathf.Clamp(point.z,-.42f,.42f));
                    v.Add(centre+(point-centre).normalized*.08f); uv.Add(new Vector2(x/(float)segments,y/(float)segments));
                }
                for(int y=0;y<segments;y++) for(int x=0;x<segments;x++)
                {
                    int a=start+y*(segments+1)+x,b=a+1,c=a+segments+1,d=c+1;
                    triangles.Add(a);triangles.Add(b);triangles.Add(c);triangles.Add(b);triangles.Add(d);triangles.Add(c);
                }
            }
            return Finish("Marine joinery · rounded edges",v,triangles,uv);
        }

        internal Mesh Lathe(Vector2[] profile,int segments=32)
        {
            var v=new List<Vector3>(); var t=new List<int>();var uv=new List<Vector2>();
            for(int row=0;row<profile.Length;row++) for(int i=0;i<=segments;i++)
            {
                float a=i/(float)segments*Mathf.PI*2;
                v.Add(new Vector3(Mathf.Cos(a)*profile[row].x,profile[row].y,Mathf.Sin(a)*profile[row].x));
                uv.Add(new Vector2(i/(float)segments,row/(float)(profile.Length-1)));
                if(row==0||i==0)continue;
                int b=v.Count-1,a0=b-1,c=b-segments-1,d=c-1;
                t.Add(a0);t.Add(c);t.Add(d);t.Add(a0);t.Add(b);t.Add(c);
            }
            return Finish("Turned marine fitting",v,t,uv);
        }

        internal Mesh Finish(string name,List<Vector3> v,List<int> t,List<Vector2> uv)
        {
            var mesh=new Mesh { name=name,indexFormat=v.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16 };
            mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.SetUVs(0,uv);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return Keep(mesh);
        }

        internal Transform Part(Transform parent,string label,Mesh mesh,Vector3 at,Vector3 size,Material material,bool solid=false)
        {
            var part=new GameObject(label).transform;part.SetParent(parent,false);part.localPosition=at;part.localScale=size;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
            if(solid)part.gameObject.AddComponent<BoxCollider>();
            return part;
        }

        internal Transform Bar(Transform parent,string label,Vector3 a,Vector3 b,float width,Material material)
        {
            var part=Part(parent,label,Cylinder,(a+b)*.5f,new Vector3(width,(b-a).magnitude,width),material);
            part.rotation=parent.rotation*Quaternion.FromToRotation(Vector3.up,(b-a).normalized);return part;
        }

        public void Dispose() { foreach(var mesh in meshes)if(mesh)Object.Destroy(mesh); meshes.Clear(); }
    }
}
