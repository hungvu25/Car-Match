using System;
using UnityEngine;

namespace CarMatch
{
    // Optional 3D hulls for the 2.5D view. Empty slots fall back to the flat FleetSprites art,
    // so the public project still runs without the Star Sparrow package.
    [Serializable]
    public sealed class FleetModels
    {
        [Tooltip("Hull meshes in CarColor order: Red, Blue, Green, Yellow, Purple. Nose along +Z, top along +Y.")]
        public Mesh[] hulls = new Mesh[5];
        [Tooltip("Paint textures in the same order.")]
        public Texture2D[] paints = new Texture2D[5];
        [Tooltip("CarMatch/Fleet3D. Referenced here so it is included in builds.")]
        public Shader shader;
        [Tooltip("Tick if the hulls appear to fly backwards.")]
        public bool noseAlongNegativeZ;

        private static readonly Color[] Accents = {
            new Color(1,.045f,.06f), new Color(.03f,.42f,1), new Color(.02f,.95f,.32f),
            new Color(1,.64f,.015f), new Color(.62f,.08f,1)
        };
        [NonSerialized] private Material[] materials;

        public bool Has(CarColor color)
        {
            int i = (int)color;
            return hulls != null && i < hulls.Length && hulls[i] != null && ResolveShader() != null;
        }

        public Mesh Hull(CarColor color) => hulls[(int)color];

        public Material Material(CarColor color)
        {
            int i = (int)color;
            if (materials == null) materials = new Material[5];
            if (materials[i] != null) return materials[i];
            var material = new Material(ResolveShader()) { name = "Fleet3D " + color };
            if (paints != null && i < paints.Length && paints[i] != null) material.mainTexture = paints[i];
            material.SetColor("_Accent", Accents[i]);
            return materials[i] = material;
        }

        // Rotation from mesh space (nose +Z, top +Y) to board space (forward +Y, top toward camera -Z).
        public Quaternion MeshToBoard =>
            Quaternion.LookRotation(noseAlongNegativeZ ? Vector3.down : Vector3.up, Vector3.back);

        private Shader ResolveShader()
        {
            if (shader == null) shader = Shader.Find("CarMatch/Fleet3D");
            return shader;
        }

        public void Release()
        {
            if (materials == null) return;
            foreach (Material material in materials)
                if (material != null) UnityEngine.Object.Destroy(material);
            materials = null;
        }
    }
}
