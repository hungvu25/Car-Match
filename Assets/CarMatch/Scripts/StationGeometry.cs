using System.Collections.Generic;
using UnityEngine;

namespace CarMatch
{
    // Reusable meshes and materials per board, released on restart along with generated visuals.
    public sealed class StationGeometry : MonoBehaviour
    {
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Material> materials = new List<Material>();
        private Material steel, dark, violet, amber, light;
        private Mesh disc, ring, octagon, bolt;
        private bool ready;

        private void Prepare()
        {
            if(ready) return;
            ready=true;
            steel=Paint(new Color(.38f,.49f,.63f));
            dark=Paint(new Color(.065f,.10f,.17f));
            violet=Paint(new Color(.51f,.35f,1f),.6f);
            amber=Paint(new Color(1f,.53f,.12f),.2f);
            light=Paint(new Color(.46f,.94f,1f),.7f);
            disc=Round(48,0); ring=Round(48,.77f); octagon=Round(8,0); bolt=Round(8,0);
        }

        private Material Paint(Color tint,float glow=0)
        {
            var mat=new Material(Resources.Load<Shader>("Station3D"));
            mat.SetColor("_Color",tint); mat.SetFloat("_Glow",glow);
            materials.Add(mat); return mat;
        }

        public Transform Pad(Transform parent, Vector2 point,float size)
        {
            Prepare();
            var root=Root("Landing pad 3D",parent,point,size);
            Part(root,"Foundation",disc,new Vector3(0,0,-.065f),new Vector3(.95f,.95f,.13f),steel);
            Part(root,"Recessed deck",disc,new Vector3(0,0,-.139f),new Vector3(.83f,.83f,.028f),dark);
            Part(root,"Illuminated rim",ring,new Vector3(0,0,-.162f),new Vector3(.91f,.91f,.025f),violet);
            Part(root,"Inner guide",ring,new Vector3(0,0,-.16f),new Vector3(.64f,.64f,.012f),steel);
            for(int i=0;i<4;i++)
            {
                float angle=i*Mathf.PI*.5f;
                var lamp=Part(root,"Beacon",octagon,new Vector3(Mathf.Cos(angle)*.41f,Mathf.Sin(angle)*.41f,-.19f),new Vector3(.07f,.07f,.035f),light);
                lamp.localRotation=Quaternion.Euler(0,0,45);
            }
            return root;
        }

        public Transform Hatch(Transform parent,float size)
        {
            Prepare();
            var root=Root("Hatch 3D",parent,Vector2.zero,size);
            Part(root,"Housing",octagon,new Vector3(0,0,-.075f),new Vector3(.91f,.91f,.15f),dark);
            Part(root,"Raised lid",octagon,new Vector3(0,0,-.16f),new Vector3(.82f,.82f,.08f),steel);
            Part(root,"Warning rim",ring,new Vector3(0,0,-.205f),new Vector3(.74f,.74f,.018f),amber);
            Part(root,"Question panel",disc,new Vector3(0,0,-.218f),new Vector3(.50f,.50f,.02f),dark);
            for(int side=-1;side<=1;side+=2)
            {
                Part(root,"Lock",octagon,new Vector3(side*.375f,0,-.21f),new Vector3(.11f,.21f,.07f),amber);
                for(int end=-1;end<=1;end+=2)
                    Part(root,"Fastener",bolt,new Vector3(side*.27f,end*.27f,-.21f),new Vector3(.055f,.055f,.03f),light);
            }
            return root;
        }

        private Transform Root(string name,Transform parent,Vector2 point,float size)
        {
            var root=new GameObject(name).transform;
            root.SetParent(parent,false); root.localPosition=point; root.localScale=Vector3.one*size;
            return root;
        }

        private Transform Part(Transform root,string name,Mesh mesh,Vector3 point,Vector3 scale,Material material)
        {
            var part=new GameObject(name).transform;
            part.SetParent(root,false); part.localPosition=point; part.localScale=scale;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.sortingOrder=4;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return part;
        }

        private Mesh Round(int sides,float hole)
        {
            var vertices=new List<Vector3>(); var triangles=new List<int>();
            for(int i=0;i<sides;i++)
            {
                float a=(i+.5f)*Mathf.PI*2/sides,b=(i+1.5f)*Mathf.PI*2/sides;
                Vector3 p=new Vector3(Mathf.Cos(a)*.5f,Mathf.Sin(a)*.5f,0);
                Vector3 q=new Vector3(Mathf.Cos(b)*.5f,Mathf.Sin(b)*.5f,0);
                Vector3 z=Vector3.forward*.5f;
                Quad(vertices,triangles,p-z,q-z,q*hole-z,p*hole-z);
                Quad(vertices,triangles,q+z,p+z,p*hole+z,q*hole+z);
                Quad(vertices,triangles,p+z,q+z,q-z,p-z);
                if(hole>0) Quad(vertices,triangles,p*hole-z,q*hole-z,q*hole+z,p*hole+z);
            }
            var mesh=new Mesh { name="Station ring",vertices=vertices.ToArray(),triangles=triangles.ToArray() };
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); meshes.Add(mesh); return mesh;
        }

        private static void Quad(List<Vector3> v,List<int> t,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int n=v.Count; v.AddRange(new[]{a,b,c,d});
            // Face clockwise when viewed from the camera on the negative-Z side.
            t.AddRange(new[]{n,n+2,n+1,n,n+3,n+2});
        }

        private void OnDestroy()
        {
            foreach(var mesh in meshes) if(mesh!=null) Destroy(mesh);
            foreach(var mat in materials) if(mat!=null) Destroy(mat);
        }
    }
}
