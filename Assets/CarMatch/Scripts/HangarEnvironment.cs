using System.Collections.Generic;
using UnityEngine;

namespace CarMatch
{
    // Visual environment only. All path blocking remains in LevelData and BoardView.
    public sealed class HangarEnvironment : MonoBehaviour
    {
        private readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
        private static readonly Quaternion ToBoard=Quaternion.LookRotation(Vector3.up,Vector3.back);
        private Material tint;
        private Transform dockRoot;
        public void SetDockVisible(bool value) { if(dockRoot!=null) dockRoot.gameObject.SetActive(value); }
        public bool Available => Resources.Load<GameObject>("QuaterniusHangar/Models/Platform_Metal")!=null;

        private Material Paint(string name)
        {
            if(materials.TryGetValue(name,out var mat)) return mat;
            mat=new Material(Resources.Load<Shader>("Hangar"));
            string texture=name.Contains("Trim_01")?"T_Trim_01_BaseColor":
                name.Contains("Trim_02")?"T_Trim_02_BaseColor_Blue":
                name.Contains("Trim_03")?"T_Trim_03_BaseColor":name.Contains("Decal")?"T_Decals":null;
            if(texture!=null) mat.mainTexture=Resources.Load<Texture2D>("QuaterniusHangar/"+texture);
            else mat.SetColor("_Color",name.Contains("Black")?new Color(.025f,.035f,.055f):new Color(.23f,.30f,.39f));
            materials.Add(name,mat);return mat;
        }

        private Transform Model(string name,Vector3 at,float width,float angle=0,float heightScale=1)
        {
            var source=Resources.Load<GameObject>("QuaterniusHangar/Models/"+name);
            if(source==null) return null;
            var wrapper=new GameObject(name).transform;
            wrapper.SetParent(dockRoot!=null?dockRoot:transform,false);wrapper.localPosition=at;
            wrapper.localRotation=Quaternion.Euler(0,0,angle);
            var model=Instantiate(source,wrapper,false);
            model.transform.localRotation=Quaternion.identity;model.transform.localPosition=Vector3.zero;
            var renderers=model.GetComponentsInChildren<MeshRenderer>();
            if(renderers.Length==0) {Destroy(wrapper.gameObject);return null;}
            // The wrapper currently has only a Z rotation and translation. Convert the actual vertices'
            // bounds using the model meshes so sizing never depends on the board transform.
            Bounds local=new Bounds(); bool first=true;
            foreach(var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                if(filter.sharedMesh==null) continue;
                Bounds b=filter.sharedMesh.bounds;
                for(int i=0;i<8;i++)
                {
                    Vector3 corner=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    Vector3 p=model.transform.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    if(first){local=new Bounds(p,Vector3.zero);first=false;}else local.Encapsulate(p);
                }
            }
            float scale=width/Mathf.Max(.001f,local.size.x,local.size.z);
            model.transform.localRotation=ToBoard;
            model.transform.localScale=new Vector3(scale,scale*heightScale,scale);
            Vector3 baseCenter=new Vector3(local.center.x,local.min.y,local.center.z);
            model.transform.localPosition=-(ToBoard*Vector3.Scale(baseCenter,model.transform.localScale));
            foreach(var collider in model.GetComponentsInChildren<Collider>())
            {collider.enabled=false;Destroy(collider);}
            foreach(var renderer in renderers)
            {
                var original=renderer.sharedMaterials;
                var mapped=new Material[original.Length];
                for(int i=0;i<mapped.Length;i++) mapped[i]=Paint(original[i]!=null?original[i].name:"Dark");
                renderer.sharedMaterials=mapped;renderer.sortingOrder=1;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return wrapper;
        }

        private void Beam(string name,Vector3 at,Vector3 size,Color color)
        {
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name=name;part.transform.SetParent(dockRoot!=null?dockRoot:transform,false);
            part.transform.localPosition=at;part.transform.localScale=size;
            var collider=part.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
            if(tint==null)tint=Paint("Structural metal");
            var renderer=part.GetComponent<MeshRenderer>();renderer.sharedMaterial=tint;
            var values=new MaterialPropertyBlock();values.SetColor("_Color",color);renderer.SetPropertyBlock(values);
            renderer.sortingOrder=1;
        }

        public void Build(LevelData level,float size)
        {
            float left=-level.width*.5f*size, bottom=-level.height*.5f*size;
            Color metal=new Color(.12f,.18f,.26f), cyan=new Color(.19f,.62f,.70f);
            var outside=new HashSet<Vector2Int>(level.voidCells ?? System.Array.Empty<Vector2Int>());
            var walls=new HashSet<Vector2Int>(level.blockedCells);
            var exits=new HashSet<Vector2Int>(level.exitCells);
            System.Func<int,int,bool> floor=(x,y)=>x>=0 && x<level.width && y>=0 && y<level.height && !outside.Contains(new Vector2Int(x,y));
            for(int y=0;y<level.height;y++)
            {
                // Merge foundation strips along each row, so cut-outs really remove the platform.
                int start=-1;
                for(int x=0;x<=level.width;x++)
                {
                    bool present=x<level.width && floor(x,y);
                    if(present && start<0) start=x;
                    if(!present && start>=0)
                    {
                        Beam("Hangar foundation",new Vector3(left+(start+x)*.5f*size,bottom+(y+.5f)*size,.15f*size),
                            new Vector3((x-start)*size,size,.28f*size),metal);
                        start=-1;
                    }
                }
                for(int x=0;x<level.width;x++)
                {
                    if(!floor(x,y))continue;
                    Vector3 p=new Vector3(left+(x+.5f)*size,bottom+(y+.5f)*size,-.01f*size);
                    Model((x+y)%3==0?"Platform_CenterPlate":"Platform_Metal",p,size);
                    if(walls.Contains(new Vector2Int(x,y)))
                    {
                        Beam("Interior wall block",p+Vector3.back*(.09f*size),new Vector3(.94f,.94f,.18f)*size,metal);
                        if(!walls.Contains(new Vector2Int(x-1,y))) Model("ShortWall_MetalPlates_Straight",p+Vector3.left*(.47f*size),size,0,.70f);
                        if(!walls.Contains(new Vector2Int(x+1,y))) Model("ShortWall_MetalPlates_Straight",p+Vector3.right*(.47f*size),size,0,.70f);
                        if(!walls.Contains(new Vector2Int(x,y+1))) Model("ShortWall_MetalPlates_Straight",p+Vector3.up*(.47f*size),size,90,.70f);
                        if(!walls.Contains(new Vector2Int(x,y-1))) Model("ShortWall_MetalPlates_Straight",p+Vector3.down*(.47f*size),size,90,.70f);
                        continue;
                    }
                    if(exits.Contains(new Vector2Int(x,y)))continue;
                    if(!floor(x-1,y)) Model("ShortWall_MetalPlates_Straight",p+Vector3.left*(.51f*size),size,0,.55f);
                    if(!floor(x+1,y)) Model("ShortWall_MetalPlates_Straight",p+Vector3.right*(.51f*size),size,0,.55f);
                    if(!floor(x,y+1)) Model("ShortWall_MetalPlates_Straight",p+Vector3.up*(.51f*size),size,90,.55f);
                    if(!floor(x,y-1)) Model("ShortWall_MetalPlates_Straight",p+Vector3.down*(.51f*size),size,90,.28f);
                }
            }
            foreach(var exit in level.exitCells)
            {
                Vector3 p=new Vector3(left+(exit.x+.5f)*size,bottom+(exit.y+.5f)*size,-.025f*size);
                // Floor arrows mark the passage. Keep its centre completely open.
                Beam("Exit stripe",p,new Vector3(.64f,.12f,.012f)*size,cyan);
                Beam("Exit stripe",p+Vector3.down*(.24f*size),new Vector3(.64f,.06f,.012f)*size,cyan);
            }
            foreach(var pad in level.tunnels ?? System.Array.Empty<TunnelPlacement>())
            {
                Vector3 p=new Vector3(left+(pad.cell.x+.5f)*size,bottom+(pad.cell.y+.5f)*size,-.015f*size);
                Model("Platform_Round1",p,.96f*size);
            }
            dockRoot=new GameObject("Dock 3D").transform;
            dockRoot.SetParent(transform,false);
            float trayY=bottom-1.5f*size;
            Beam("Dock foundation",new Vector3(0,trayY,.16f*size),new Vector3(6.65f,1.22f,.27f)*size,metal);
            for(int i=0;i<7;i++)
            {
                Vector3 p=new Vector3((i-3)*.9f*size,trayY,-.005f*size);
                Model("Platform_CenterPlate",p,.9f*size);
                Beam("Dock guide",p+Vector3.up*(.43f*size),new Vector3(.56f,.045f,.025f)*size,cyan);
                if(i>0) Beam("Dock separator",p+Vector3.left*(.45f*size),new Vector3(.025f,.88f,.025f)*size,metal);
            }
            Beam("Dock rear rail",new Vector3(0,trayY+.57f*size,-.06f*size),new Vector3(6.6f,.06f,.1f)*size,metal);
        }

        private void OnDestroy()
        {
            foreach(var material in materials.Values) if(material!=null) Destroy(material);
        }
    }
}
