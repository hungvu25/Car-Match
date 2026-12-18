using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CarMatch.EditorTools
{
    // Batch entry points: check every LevelData asset, or self-test the solver on known cases.
    public static class LevelSolverMenu
    {
        private static string LogPath => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs", "LevelSolver.log");

        [MenuItem("Car Match/Kiểm tra lời giải mọi màn")]
        public static void CheckAll()
        {
            var levels = AssetDatabase.FindAssets("t:LevelData")
                .Select(guid => AssetDatabase.LoadAssetAtPath<LevelData>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(level => level != null).OrderBy(level => level.order).ThenBy(level => level.name).ToList();
            var text = new StringBuilder();
            int ok = 0;
            for (int i = 0; i < levels.Count; i++)
            {
                if (EditorUtility.DisplayCancelableProgressBar("Kiểm tra lời giải", levels[i].name, (float)i / levels.Count)) break;
                LevelSolver.Report report = LevelSolver.Check(levels[i]);
                if (report.solvable == true && report.errors.Count == 0 && report.replayVerified) ok++;
                text.AppendLine(report.ToString());
            }
            EditorUtility.ClearProgressBar();
            string summary = (ok == levels.Count ? "PASS" : "FAIL") + ": " + ok + "/" + levels.Count + " màn giải được\n\n" + text;
            Write(summary, ok == levels.Count);
        }

        [MenuItem("Car Match/Tự kiểm bộ giải")]
        public static void SelfTest()
        {
            var results = new List<string>();
            var made = new List<LevelData>();
            LevelData Make(string name, int w, int h, Vector2Int exit, params (int x, int y, CarColor c)[] ships)
            {
                var level = ScriptableObject.CreateInstance<LevelData>();
                level.name = name; level.width = w; level.height = h;
                level.exitCells = new[] { exit };
                level.cars = ships.Select(s => new CarPlacement { cell = new Vector2Int(s.x, s.y), color = s.c }).ToArray();
                made.Add(level);
                return level;
            }
            void Expect(bool condition, string message)
            {
                if (!condition) throw new Exception(message);
                results.Add("OK  " + message);
            }

            try
            {
                // 1. Three in a column: trivially solvable, 3 taps, tray of 3 is enough.
                var easy = LevelSolver.Check(Make("easy", 1, 4, new Vector2Int(0, 0),
                    (0, 1, CarColor.Red), (0, 2, CarColor.Red), (0, 3, CarColor.Red)));
                Expect(easy.solvable == true && easy.taps == 3 && easy.minTraySlots == 3 && easy.replayVerified,
                    "Ba tàu đỏ một cột: giải được, 3 lượt, bãi đáp tối thiểu 3.");

                // 2. A single lane forces R B G Y P R B ...: the 7th tap fills the tray without a triple.
                CarColor[] order = { CarColor.Red, CarColor.Blue, CarColor.Green, CarColor.Yellow, CarColor.Purple };
                var lane = Enumerable.Range(0, 15).Select(i => (0, i + 1, order[i % 5])).ToArray();
                var forced = LevelSolver.Check(Make("forced", 1, 16, new Vector2Int(0, 0), lane));
                Expect(forced.solvable == false, "Một làn buộc thứ tự R B G Y P R B: báo không giải được.");

                // 3. Same ships in five side-by-side lanes: now the order is free, so it is solvable.
                var lanes = new List<(int, int, CarColor)>();
                for (int c = 0; c < 5; c++) for (int k = 0; k < 3; k++) lanes.Add((c, k + 1, order[c]));
                var free = LevelSolver.Check(Make("free", 5, 4, new Vector2Int(2, 0), lanes.ToArray()));
                Expect(free.solvable == true && free.taps == 15 && free.replayVerified, "Năm làn mỗi màu một làn: giải được và phát lại khớp.");

                // 4. Data errors are caught before searching.
                var bad = LevelSolver.Check(Make("bad", 1, 3, new Vector2Int(0, 0), (0, 1, CarColor.Red), (0, 2, CarColor.Red)));
                Expect(bad.errors.Count > 0 && bad.solvable == null, "Màu đỏ chỉ có 2 tàu: báo lỗi dữ liệu.");
                var noExit = Make("no-exit", 3, 3, new Vector2Int(1, 1), (0, 0, CarColor.Red), (1, 0, CarColor.Red), (2, 0, CarColor.Red));
                Expect(LevelSolver.Check(noExit).errors.Count > 0, "Lối ra không nằm trên mép khung: báo lỗi dữ liệu.");

                // 5. Tunnel queue counts toward colours and blocks the lane until drained.
                var tunnel = Make("tunnel", 1, 5, new Vector2Int(0, 0), (0, 1, CarColor.Blue));
                tunnel.tunnels = new[] { new TunnelPlacement { cell = new Vector2Int(0, 3), spawnCell = new Vector2Int(0, 2),
                    queuedCars = new[] { CarColor.Blue, CarColor.Blue } } };
                tunnel.cars = tunnel.cars.Concat(new[] { new CarPlacement { cell = new Vector2Int(0, 4), color = CarColor.Red } }).ToArray();
                var tunnelReport = LevelSolver.Check(tunnel);
                Expect(tunnelReport.errors.Any(e => e.Contains("Red")), "Tàu đỏ sau trạm tiếp viện chỉ có 1: báo lỗi chia hết cho 3.");
                tunnel.cars = tunnel.cars.Take(1).ToArray();
                tunnelReport = LevelSolver.Check(tunnel);
                Expect(tunnelReport.solvable == true && tunnelReport.taps == 3 && tunnelReport.replayVerified, "Trạm tiếp viện nhả 2 tàu xanh: giải được 3 lượt.");

                Write("PASS: " + results.Count + " kiểm tra bộ giải\n" + string.Join("\n", results), true);
            }
            catch (Exception error)
            {
                Write("FAIL: " + error.Message + "\n" + string.Join("\n", results), false);
            }
            finally
            {
                foreach (LevelData level in made) UnityEngine.Object.DestroyImmediate(level);
            }
        }

        private static void Write(string text, bool success)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            File.WriteAllText(LogPath, text);
            if (success) Debug.Log(text); else Debug.LogError(text);
        }
    }

    // A "Kiểm tra lời giải" button on every LevelData asset in the Inspector.
    [CustomEditor(typeof(LevelData))]
    public sealed class LevelDataSolverInspector : Editor
    {
        private string lastReport;
        private MessageType lastType;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            if (GUILayout.Button("Kiểm tra lời giải", GUILayout.Height(28)))
            {
                LevelSolver.Report report = LevelSolver.Check((LevelData)target);
                lastReport = report.ToString();
                lastType = report.errors.Count > 0 || report.solvable == false ? MessageType.Error :
                    report.solvable == null ? MessageType.Warning : MessageType.Info;
                Debug.Log(lastReport);
            }
            if (!string.IsNullOrEmpty(lastReport)) EditorGUILayout.HelpBox(lastReport, lastType);
        }
    }
}
