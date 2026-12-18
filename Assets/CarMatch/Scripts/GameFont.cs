using UnityEngine;

namespace CarMatch
{
    // IMGUI's built-in font has no Vietnamese glyphs on WebGL (no system font fallback there),
    // so every OnGUI starts by switching the skin to an embedded Roboto (Apache 2.0).
    public static class GameFont
    {
        private static Font font;

        public static void Apply()
        {
            if (font == null) font = Resources.Load<Font>("Fonts/Roboto-Regular");
            if (font != null && GUI.skin.font != font) GUI.skin.font = font;
        }
    }
}
