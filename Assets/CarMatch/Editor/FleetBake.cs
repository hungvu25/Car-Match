using UnityEngine;
using UnityEditor;
using System.IO;

namespace CarMatch.EditorChecks
{
    // Orthographic renders use the package's baked hulls, without its colliders or demo scene.
    internal static class FleetBake
    {
        const string Source = "Assets/StarSparrow/";
        const string Folder = "Assets/CarMatch/Resources/StarSparrow";
        static readonly int[] Models = { 16, 21, 17, 9, 40 };
        static readonly Color[] Accents = {
            new Color(1,.045f,.06f), new Color(.03f,.42f,1), new Color(.02f,.95f,.32f),
            new Color(1,.64f,.015f), new Color(.62f,.08f,1)
        };

        [MenuItem("Car Match/Bake Star Sparrow sprites")]
        static void Bake()
        {
            Directory.CreateDirectory(Folder);
            var material = new Material(Shader.Find("Hidden/CarMatch/FleetBake"));
            try
            {
                for (int i=0; i<Models.Length; i++)
                {
                    string path = Folder+"/"+(CarColor)i+".png";
                    var image = Render(material, Models[i], i, 256);
                    File.WriteAllBytes(path, image.EncodeToPNG());
                    Object.DestroyImmediate(image);
                    AssetDatabase.ImportAsset(path);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = true;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
                Debug.Log("Star Sparrow: five sprites ready.");
            }
            finally { Object.DestroyImmediate(material); }
        }

        [MenuItem("Car Match/Preview Star Sparrow models")]
        static void Preview()
        {
            var mat = new Material(Shader.Find("Hidden/CarMatch/FleetBake"));
            var sheet = new Texture2D(800,500);
            try
            {
                for (int i=0;i<40;i++)
                {
                    var tile=Render(mat,i+1,i%5,100);
                    sheet.SetPixels(i%8*100,(4-i/8)*100,100,100,tile.GetPixels());
                    Object.DestroyImmediate(tile);
                }
                File.WriteAllBytes("Library/FleetPreview.png",sheet.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(sheet); Object.DestroyImmediate(mat); }
        }

        static Texture2D Render(Material mat,int model,int paint,int size)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Source+"Prefabs/Examples/StarSparrow"+model+".prefab");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Source+"Legacy/Standard/Textures/StarSparrow_"+(CarColor)paint+".png");
            if (!prefab || !texture) throw new FileNotFoundException("Import Star Sparrow 6.0 first.");
            Mesh mesh = prefab.GetComponent<MeshFilter>().sharedMesh;
            Bounds bounds = mesh.bounds;
            var c = bounds.center;
            mat.SetVector("_Frame",new Vector4(c.x,c.y,c.z,.98f/Mathf.Max(bounds.extents.x,bounds.extents.z)));
            mat.SetVector("_Accent",Accents[paint]);
            mat.mainTexture = texture;
            var previous = RenderTexture.active;
            bool srgb = GL.sRGBWrite;
            var target = RenderTexture.GetTemporary(size,size,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
            try
            {
                RenderTexture.active = target;
                GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
                GL.Clear(true,true,Color.clear);
                if (!mat.SetPass(0)) throw new System.Exception("Fleet bake shader unavailable.");
                Graphics.DrawMeshNow(mesh,Matrix4x4.identity);
                var image = new Texture2D(size,size,TextureFormat.RGBA32,false);
                image.ReadPixels(new Rect(0,0,size,size),0,0);
                image.Apply();
                return image;
            }
            finally
            {
                GL.sRGBWrite = srgb;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}

