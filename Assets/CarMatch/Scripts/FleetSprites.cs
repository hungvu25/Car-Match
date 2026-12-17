using System;
using UnityEngine;

namespace CarMatch
{
    // Each slot may be replaced independently. Only generated art is owned by this class.
    [Serializable]
    public sealed class FleetSprites
    {
        public Sprite redRocket, blueSaucer, greenTwin, yellowDelta, purpleDiamond;
        public Sprite landingPad, hatch;
        [NonSerialized] private Sprite[] temporary;

        public Sprite Ship(CarColor color)
        {
            switch (color)
            {
                case CarColor.Red: return Resolve(redRocket, 0);
                case CarColor.Blue: return Resolve(blueSaucer, 1);
                case CarColor.Green: return Resolve(greenTwin, 2);
                case CarColor.Yellow: return Resolve(yellowDelta, 3);
                default: return Resolve(purpleDiamond, 4);
            }
        }

        public Sprite Pad => Resolve(landingPad, 5);
        public Sprite Lid => Resolve(hatch, 6);

        private Sprite Resolve(Sprite asset, int id)
        {
            if (asset != null) return asset;
            if (id < 5)
            {
                var ship = Resources.Load<Sprite>("StarSparrow/" + (CarColor)id);
                if (ship != null) return ship;
            }
            if (temporary == null) temporary = new Sprite[7];
            if (temporary[id] != null) return temporary[id];
            const int n = 96;
            var texture = new Texture2D(n,n,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[n*n];
            for (int i=0; i<pixels.Length; i++)
                pixels[i] = Pixel(id, Mathf.Abs((i%n + .5f)/48f-1), (i/n + .5f)/48f-1);
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return temporary[id] = Sprite.Create(texture,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
        }

        private static readonly Color32[] paints = {
            new Color32(255,86,97,255), new Color32(71,166,255,255), new Color32(57,227,161,255),
            new Color32(255,200,52,255), new Color32(193,137,255,255)
        };

        // Mirror each silhouette about the vertical axis. No text is baked into the artwork.
        private static Color Pixel(int id,float x,float y)
        {
            Color dark = new Color32(14,28,53,255), ice = new Color32(191,250,255,255);
            float a = Mathf.Abs(y), r = x*x+y*y;
            if (id == 5)
            {
                if (r > .96f) return Color.clear;
                if (r > .77f) return Mathf.Min(a,x)<.10f ? Color.white : (Color)new Color32(151,128,255,255);
                if (r > .58f && r < .65f) return ice;
                return dark;
            }
            if (id == 6)
            {
                if (x+a>1.58f || x>.96f || a>.96f) return Color.clear;
                if (x>.80f || a>.80f || x+a>1.36f)
                    return x>.28f && x<.56f && a>.77f ? dark : (Color)new Color32(255,173,78,255);
                if (x<.05f || r<.36f) return dark;
                return a<.12f && x>.62f ? ice : (Color)new Color32(103,121,148,255);
            }
            bool hull;
            switch (id)
            {
                case 0: hull = x<.39f && y>-.72f && y<.99f-3.4f*x*x ||
                               x<.74f && y<.4f-x && y>-.5f-.53f*x; break;
                case 1: hull = x*x + 9*y*y<.98f || x*x+1.3f*y*y<.49f && y>0; break;
                case 2: hull = x>.39f && x<.86f && y>-.84f && y<.94f-2*Mathf.Abs(x-.625f)
                               || x<.6f && a<.29f; break;
                case 3: hull = y<.98f-1.87f*x && y>-.32f-.65f*x; break;
                default: hull = x+.85f*a<.85f; break;
            }
            if (!hull) return Color.clear;
            if (id==1 && y<-.09f) return Mathf.Abs(x-.51f)<.09f || x<.09f ? ice : dark;
            if (id==2 && x>.46f && x<.79f && a>.48f) return y>0 ? ice : dark;
            if (id==4 && r<.27f) return r<.08f ? ice : dark;
            float window = x*x+(y-.19f)*(y-.19f);
            if (window<.098f) return window<.046f ? ice : dark;
            if (id==0 && y<-.52f && x<.30f) return dark;
            return paints[id];
        }

        public void Release()
        {
            if (temporary == null) return;
            foreach (Sprite sprite in temporary)
            {
                if (sprite == null) continue;
                UnityEngine.Object.Destroy(sprite.texture);
                UnityEngine.Object.Destroy(sprite);
            }
            temporary = null;
        }
    }
}


