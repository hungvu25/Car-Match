using UnityEngine;

namespace CarMatch
{
    // A visual child of the hull. It never participates in grid occupancy or input.
    public sealed class ShipExhaust : MonoBehaviour
    {
        private Transform jets;
        private Mesh mesh;
        private Material material;
        private float phase;
        private static int nextPhase;
        public bool IsBurning => jets != null && jets.gameObject.activeSelf;

        public void Build(Bounds bounds, bool reverse, CarColor type)
        {
            var shader = Resources.Load<Shader>("ShipExhaust");
            if (shader == null) throw new System.InvalidOperationException("Missing ShipExhaust shader.");
            material = new Material(shader);
            mesh = MakeFlame();
            jets = new GameObject("Engine flames").transform;
            jets.SetParent(transform, false);
            phase = (++nextPhase % 100) * .1f;
            bool twin = type == CarColor.Green;
            float width = bounds.size.x, length = bounds.size.z;
            for (int i=0; i<(twin?2:1); i++)
            {
                var jet = new GameObject("Jet").transform;
                jet.SetParent(jets, false);
                float x = bounds.center.x + (twin ? (i==0 ? -.27f : .27f)*width : 0);
                jet.localPosition = new Vector3(x, bounds.center.y, reverse ? bounds.max.z : bounds.min.z);
                jet.localRotation = reverse ? Quaternion.Euler(0,180,0) : Quaternion.identity;
                jet.localScale = new Vector3(width*(twin?.12f:.16f), width*.12f, length*.42f);
                jet.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = jet.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.sortingOrder = 4;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            SetBurning(false);
        }

        public void SetBurning(bool value)
        {
            if(jets != null) jets.gameObject.SetActive(value);
            enabled = value;
        }

        private void LateUpdate()
        {
            float wave = Mathf.Sin(Time.time*43 + phase)*.07f + Mathf.Sin(Time.time*71 + phase)*.04f;
            jets.localScale = new Vector3(1-wave*.4f,1-wave*.4f,1+wave);
        }

        private static Mesh MakeFlame()
        {
            // Two layered tapered plumes. White-blue core, cyan base and orange fading tip.
            const int sides=12, rings=4, layers=2;
            var points=new Vector3[sides*rings*layers];
            var colors=new Color[points.Length];
            var triangles=new int[layers*(rings-1)*sides*6];
            float[] z={.025f,-.18f,-.55f,-1f}, r={.45f,1f,.52f,0};
            Color[] shades={new Color(.25f,.8f,1,.8f),new Color(.25f,.65f,1,.75f),
                new Color(1,.36f,.06f,.5f),new Color(1,.12f,0,0)};
            int index=0;
            for(int layer=0;layer<layers;layer++)
            for(int ring=0;ring<rings;ring++)
            for(int side=0;side<sides;side++)
            {
                int v=layer*sides*rings+ring*sides+side;
                float angle=side*Mathf.PI*2/sides;
                float radius=r[ring]*(layer==0?1:.43f);
                points[v]=new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius,z[ring]*(layer==0?1:.65f));
                colors[v]=layer==0?shades[ring]:new Color(.72f,.92f,1,ring==3?0:.95f);
                if(ring==rings-1) continue;
                int n=layer*sides*rings+ring*sides+(side+1)%sides;
                triangles[index++]=v; triangles[index++]=n; triangles[index++]=v+sides;
                triangles[index++]=n; triangles[index++]=n+sides; triangles[index++]=v+sides;
            }
            var result=new Mesh { name="Procedural engine plume", vertices=points, colors=colors, triangles=triangles };
            result.RecalculateBounds();
            return result;
        }

        private void OnDestroy()
        {
            if(mesh!=null) Destroy(mesh);
            if(material!=null) Destroy(material);
        }
    }
}

