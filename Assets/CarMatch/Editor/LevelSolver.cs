using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CarMatch.EditorTools
{
    // Editor-only level checker. Answers: is the level data valid, can it be won, with how few tray slots,
    // and how many opening taps already lose. Movement uses the game's own BoardPathfinder; every solution
    // found is replayed with the real BoardPathfinder + TunnelState + TrayState before it is reported.
    //
    // Note on "minimum steps": every ship is tapped exactly once, so every winning run has the same number
    // of taps (ships on board + ships in tunnels). The meaningful minimum here is tray slots: the smallest
    // tray that still allows a win. 7 = the level is as tight as the real tray; lower = slack.
    public sealed class LevelSolver
    {
        public sealed class Report
        {
            public string levelName;
            public readonly List<string> errors = new List<string>();
            public readonly List<string> warnings = new List<string>();
            public bool? solvable;              // null = undecided (node limit reached)
            public int taps;                    // taps every winning run needs
            public int minTraySlots;            // 0 = not computed
            public int safeOpenings, openings;  // opening taps that keep the level winnable
            public List<Vector2Int> solution;
            public bool replayVerified;
            public long nodes;
            public double milliseconds;

            public string Verdict =>
                errors.Count > 0 ? "LỖI DỮ LIỆU" :
                solvable == true ? "GIẢI ĐƯỢC" :
                solvable == false ? "KHÔNG GIẢI ĐƯỢC" : "CHƯA KẾT LUẬN";

            public override string ToString()
            {
                var text = new StringBuilder();
                text.AppendLine(levelName + ": " + Verdict);
                foreach (string e in errors) text.AppendLine("  Lỗi: " + e);
                foreach (string w in warnings) text.AppendLine("  Cảnh báo: " + w);
                if (errors.Count > 0) return text.ToString();
                if (solvable == null)
                    text.AppendLine("  Vượt giới hạn " + nodes + " trạng thái mà chưa tìm được lời giải hay chứng minh vô nghiệm.");
                if (solvable == true)
                {
                    text.AppendLine("  Số lượt bấm: " + taps + " (mỗi tàu đúng một lượt, mọi lời giải đều bằng nhau)");
                    text.AppendLine("  Bãi đáp tối thiểu cần: " + minTraySlots + "/" + TrayState.Capacity + " chỗ");
                    text.AppendLine("  Lượt mở đầu còn thắng được: " + safeOpenings + "/" + openings);
                    text.AppendLine("  Phát lại bằng BoardPathfinder + TunnelState + TrayState: " + (replayVerified ? "thắng" : "KHÔNG KHỚP"));
                    text.AppendLine("  Lời giải (x,y): " + string.Join(" ", solution.Select(c => "(" + c.x + "," + c.y + ")")));
                }
                if (solvable == false)
                    text.AppendLine("  Đã thử hết mọi thứ tự bấm: bãi đáp luôn đầy hoặc tàu kẹt trước khi dọn xong.");
                text.AppendLine("  Đã duyệt " + nodes + " trạng thái trong " + milliseconds.ToString("0") + " ms");
                return text.ToString();
            }
        }

        private const int Colors = 5;
        private static readonly Vector2Int[] Dirs = { Vector2Int.down, Vector2Int.right, Vector2Int.up, Vector2Int.left };

        private readonly LevelData level;
        private readonly HashSet<Vector2Int> walls = new HashSet<Vector2Int>();
        private readonly CarPlacement[] cars;
        private readonly TunnelPlacement[] tunnels;
        private readonly Vector2Int[] exits;
        private long nodes;      // states in the current search (compared with nodeLimit)
        private long totalNodes; // states over every search, for the report
        private long nodeLimit;

        // One play-through position. Tray contents follow from which ships were taken, so the key is
        // (removed board ships, ships emitted and taken per tunnel).
        private sealed class State
        {
            public Dictionary<Vector2Int, int> ships;   // cell -> color
            public Dictionary<Vector2Int, int> boardIndex; // cell -> index in level.cars, or -1 for tunnel ships
            public bool[] removed;
            public int[] emitted, takenFromTunnel;
            public int[] tray;
            public int traySum;

            public State Clone()
            {
                return new State
                {
                    ships = new Dictionary<Vector2Int, int>(ships),
                    boardIndex = new Dictionary<Vector2Int, int>(boardIndex),
                    removed = (bool[])removed.Clone(),
                    emitted = (int[])emitted.Clone(),
                    takenFromTunnel = (int[])takenFromTunnel.Clone(),
                    tray = (int[])tray.Clone(),
                    traySum = traySum
                };
            }

            public string Key()
            {
                var key = new StringBuilder(removed.Length + emitted.Length * 6);
                foreach (bool r in removed) key.Append(r ? '1' : '0');
                for (int i = 0; i < emitted.Length; i++) key.Append('|').Append(emitted[i]).Append(',').Append(takenFromTunnel[i]);
                return key.ToString();
            }
        }

        private LevelSolver(LevelData level)
        {
            this.level = level;
            cars = level.cars ?? Array.Empty<CarPlacement>();
            tunnels = level.tunnels ?? Array.Empty<TunnelPlacement>();
            exits = level.exitCells ?? Array.Empty<Vector2Int>();
            foreach (Vector2Int c in level.voidCells ?? Array.Empty<Vector2Int>()) walls.Add(c);
            foreach (Vector2Int c in level.blockedCells ?? Array.Empty<Vector2Int>()) walls.Add(c);
            foreach (TunnelPlacement t in tunnels) walls.Add(t.cell);
        }

        public static Report Check(LevelData level, long nodeLimit = 300000)
        {
            var solver = new LevelSolver(level) { nodeLimit = nodeLimit };
            var report = new Report { levelName = level.name };
            var clock = Stopwatch.StartNew();
            solver.Validate(report);
            if (report.errors.Count == 0) solver.Solve(report);
            report.milliseconds = clock.Elapsed.TotalMilliseconds;
            report.nodes = solver.totalNodes;
            return report;
        }

        // ---------------- data validation ----------------
        private bool Inside(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < level.width && c.y < level.height;
        private bool OnEdge(Vector2Int c) => c.x == 0 || c.y == 0 || c.x == level.width - 1 || c.y == level.height - 1;

        private void Validate(Report report)
        {
            var used = new HashSet<Vector2Int>(walls);
            var voids = new HashSet<Vector2Int>(level.voidCells ?? Array.Empty<Vector2Int>());
            if (exits.Length == 0) report.errors.Add("Chưa có ô lối ra (Exit Cells).");
            foreach (Vector2Int e in exits)
            {
                if (!Inside(e) || !OnEdge(e)) report.errors.Add("Lối ra " + e + " không nằm trên mép khung, game sẽ bỏ qua.");
                else if (walls.Contains(e)) report.errors.Add("Lối ra " + e + " trùng tường, ô ngoài sàn hoặc trạm tiếp viện.");
            }
            foreach (TunnelPlacement t in tunnels)
            {
                if (!Inside(t.cell) || !Inside(t.spawnCell)) report.errors.Add("Trạm tiếp viện " + t.cell + " nằm ngoài khung.");
                if (Mathf.Abs(t.cell.x - t.spawnCell.x) + Mathf.Abs(t.cell.y - t.spawnCell.y) != 1)
                    report.errors.Add("Ô nhả tàu " + t.spawnCell + " không kề cạnh trạm tiếp viện " + t.cell + ".");
                if (walls.Contains(t.spawnCell)) report.errors.Add("Ô nhả tàu " + t.spawnCell + " bị tường hoặc bãi khác chiếm.");
                if ((level.blockedCells ?? Array.Empty<Vector2Int>()).Contains(t.cell) || voids.Contains(t.cell))
                    report.errors.Add("Trạm tiếp viện " + t.cell + " trùng tường hoặc ô ngoài sàn.");
                if (t.queuedCars == null || t.queuedCars.Length == 0) report.warnings.Add("Trạm tiếp viện " + t.cell + " không có tàu chờ.");
            }
            foreach (CarPlacement car in cars)
            {
                if (!Inside(car.cell)) report.errors.Add("Tàu " + car.cell + " nằm ngoài khung.");
                else if (!used.Add(car.cell)) report.errors.Add("Tàu " + car.cell + " trùng tường, trạm tiếp viện hoặc tàu khác.");
            }
            var counts = new int[Colors];
            foreach (CarPlacement car in cars) counts[(int)car.color]++;
            foreach (TunnelPlacement t in tunnels) foreach (CarColor c in t.queuedCars ?? Array.Empty<CarColor>()) counts[(int)c]++;
            for (int c = 0; c < Colors; c++)
                if (counts[c] % 3 != 0)
                    report.errors.Add("Màu " + (CarColor)c + " có " + counts[c] + " tàu, không chia hết cho 3 nên không thể dọn hết.");
            if (cars.Length == 0 && tunnels.Length == 0) report.errors.Add("Màn không có tàu nào.");
        }

        // ---------------- rules (mirror of BoardView.TrySelectCar / RefillTunnels) ----------------
        private State Start()
        {
            var s = new State
            {
                ships = new Dictionary<Vector2Int, int>(),
                boardIndex = new Dictionary<Vector2Int, int>(),
                removed = new bool[cars.Length],
                emitted = new int[tunnels.Length],
                takenFromTunnel = new int[tunnels.Length],
                tray = new int[Colors]
            };
            for (int i = 0; i < cars.Length; i++)
            {
                s.ships[cars[i].cell] = (int)cars[i].color;
                s.boardIndex[cars[i].cell] = i;
            }
            Refill(s);
            return s;
        }

        private HashSet<Vector2Int> Occupied(State s)
        {
            var occupied = new HashSet<Vector2Int>(walls);
            foreach (Vector2Int c in s.ships.Keys) occupied.Add(c);
            return occupied;
        }

        private void Refill(State s)
        {
            for (int t = 0; t < tunnels.Length; t++)
            {
                CarColor[] queue = tunnels[t].queuedCars ?? Array.Empty<CarColor>();
                if (s.emitted[t] >= queue.Length || s.ships.ContainsKey(tunnels[t].spawnCell)) continue;
                s.ships[tunnels[t].spawnCell] = (int)queue[s.emitted[t]];
                s.boardIndex[tunnels[t].spawnCell] = -1 - t;
                s.emitted[t]++;
            }
        }

        private List<Vector2Int> Movable(State s)
        {
            HashSet<Vector2Int> occupied = Occupied(s);
            var result = new List<Vector2Int>();
            foreach (Vector2Int cell in s.ships.Keys)
                if (BoardPathfinder.FindPath(level.width, level.height, cell, occupied, exits) != null) result.Add(cell);
            return result;
        }

        // false = this tap loses (tray reaches capacity without a triple).
        private bool Take(State s, Vector2Int cell, int capacity)
        {
            int color = s.ships[cell];
            int index = s.boardIndex[cell];
            s.ships.Remove(cell);
            s.boardIndex.Remove(cell);
            if (index >= 0) s.removed[index] = true;
            else s.takenFromTunnel[-1 - index]++;
            Refill(s);
            s.tray[color]++;
            s.traySum++;
            if (s.tray[color] == 3) { s.tray[color] = 0; s.traySum -= 3; }
            else if (s.traySum >= capacity) return false;
            return true;
        }

        private bool Finished(State s) => s.ships.Count == 0 && s.traySum == 0 &&
            Enumerable.Range(0, tunnels.Length).All(t => s.emitted[t] == (tunnels[t].queuedCars?.Length ?? 0));

        // ---------------- search ----------------
        private sealed class Limit : Exception { }

        private List<Vector2Int> Search(State s, int capacity, HashSet<string> dead)
        {
            if (Finished(s)) return new List<Vector2Int>();
            string key = s.Key();
            if (dead.Contains(key)) return null;
            totalNodes++;
            if (++nodes > nodeLimit) throw new Limit();
            List<Vector2Int> moves = Movable(s);
            // Try ships that complete or extend a tray pair first; found solutions come quickly that way.
            moves.Sort((a, b) => s.tray[s.ships[b]].CompareTo(s.tray[s.ships[a]]));
            foreach (Vector2Int cell in moves)
            {
                State next = s.Clone();
                if (!Take(next, cell, capacity)) continue;
                List<Vector2Int> rest = Search(next, capacity, dead);
                if (rest != null) { rest.Insert(0, cell); return rest; }
            }
            dead.Add(key);
            return null;
        }

        private void Solve(Report report)
        {
            report.taps = cars.Length + tunnels.Sum(t => t.queuedCars?.Length ?? 0);
            var deadAtFull = new HashSet<string>();
            try
            {
                nodes = 0;
                report.solution = Search(Start(), TrayState.Capacity, deadAtFull);
            }
            catch (Limit) { report.solvable = null; return; }
            report.solvable = report.solution != null;
            if (report.solution == null) return;
            report.replayVerified = Replay(report.solution);

            // Smallest tray that still wins.
            report.minTraySlots = TrayState.Capacity;
            for (int capacity = 3; capacity < TrayState.Capacity; capacity++)
            {
                try
                {
                    nodes = 0;
                    if (Search(Start(), capacity, new HashSet<string>()) != null) { report.minTraySlots = capacity; break; }
                }
                catch (Limit)
                {
                    report.warnings.Add("Chưa kết luận được bãi đáp " + capacity + " chỗ; số bãi đáp tối thiểu có thể nhỏ hơn con số báo cáo.");
                }
            }

            // Opening taps that keep a win possible (the rest are already lost, a sign of a punishing start).
            State start = Start();
            foreach (Vector2Int cell in Movable(start))
            {
                report.openings++;
                State next = start.Clone();
                if (!Take(next, cell, TrayState.Capacity)) continue;
                try
                {
                    nodes = 0;
                    if (Search(next, TrayState.Capacity, deadAtFull) != null) report.safeOpenings++;
                }
                catch (Limit) { report.safeOpenings++; report.warnings.Add("Lượt mở đầu " + cell + " chưa kết luận, tạm tính là còn thắng."); }
            }
        }

        // Independent check with the runtime classes, exactly as BoardView applies a tap.
        private bool Replay(List<Vector2Int> taps)
        {
            var occupied = new HashSet<Vector2Int>(walls);
            var colors = new Dictionary<Vector2Int, CarColor>();
            foreach (CarPlacement car in cars) { occupied.Add(car.cell); colors[car.cell] = car.color; }
            var states = tunnels.Select(t => new TunnelState(t)).ToList();
            void Spawn()
            {
                foreach (TunnelState t in states)
                    if (t.TrySpawn(occupied, out CarPlacement car)) colors[car.cell] = car.color;
            }
            Spawn();
            var tray = new TrayState();
            foreach (Vector2Int cell in taps)
            {
                if (!colors.TryGetValue(cell, out CarColor color)) return false;
                if (BoardPathfinder.FindPath(level.width, level.height, cell, occupied, exits) == null) return false;
                occupied.Remove(cell);
                colors.Remove(cell);
                Spawn();
                if (tray.IsFull) return false;
                tray.Add(color);
                if (tray.IsFull) return false;
            }
            return colors.Count == 0 && tray.Count == 0 && states.All(t => t.Remaining == 0);
        }
    }
}
