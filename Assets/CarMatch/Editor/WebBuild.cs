using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CarMatch.EditorTools
{
    // One-click WebGL build for itch.io: portrait canvas, gzip with decompression fallback
    // (itch does not send Content-Encoding headers for Unity files), output in Builds/WebGL.
    public static class WebBuild
    {
        public const int Width = 432, Height = 768;
        private static string Root => Path.GetDirectoryName(Application.dataPath);
        public static string Output => Path.Combine(Root, "Builds", "WebGL");

        // Store-page screenshots straight from the Game view, at double resolution.
        [MenuItem("Car Match/Chụp ảnh cho trang itch (Play mode) %#k")]
        public static void Screenshot()
        {
            string folder = Path.Combine(Root, "Builds", "itch");
            Directory.CreateDirectory(folder);
            int index = Directory.GetFiles(folder, "shot-*.png").Length + 1;
            string path = Path.Combine(folder, "shot-" + index + ".png");
            ScreenCapture.CaptureScreenshot(path, 2);
            Debug.Log("Saved " + path);
        }

        [MenuItem("Car Match/Build WebGL cho itch.io")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Thoát Play mode trước khi build."); return; }
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = "APPLICATION:Minimal";
            PlayerSettings.defaultWebScreenWidth = Width;
            PlayerSettings.defaultWebScreenHeight = Height;
            PlayerSettings.runInBackground = true;

            if (Directory.Exists(Output)) Directory.Delete(Output, true);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = Output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            string log = Path.Combine(Root, "Logs", "WebBuild.log");
            Directory.CreateDirectory(Path.GetDirectoryName(log));
            string summary = report.summary.result + ": " + report.summary.totalSize / (1024 * 1024) + " MB, " +
                report.summary.totalTime + ", errors=" + report.summary.totalErrors + "\n" + Output;
            File.WriteAllText(log, summary);
            if (report.summary.result == BuildResult.Succeeded) Debug.Log(summary); else Debug.LogError(summary);
        }
    }
}
