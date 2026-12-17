using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace CarMatch.EditorChecks
{
    // Runs the real coroutines in the open scene. Never runs automatically or in a player build.
    public static class MovementSmokeTests
    {
        private static BoardView board;
        private static double deadline;
        private static double nextTap;
        private static double observeUntil;
        private static int stage;
        private static int move;
        private static int maxPending;
        private static int checks;
        private static int expectedBoardCars;
        private static bool running;
        private static string runtimeError;
        private static readonly List<string> results = new List<string>();
        private static readonly Vector2Int[] WinFive =
        {
            P(0,1), P(1,1), P(2,1), P(0,2), P(1,1), P(1,1), P(3,1), P(3,2),
            P(2,2), P(0,3), P(3,3), P(1,3), P(1,4), P(2,3), P(1,1), P(1,1), P(1,1), P(1,1)
        };
        private static readonly Vector2Int[] LoseFive = { P(3,1), P(1,1), P(3,2), P(0,1), P(2,1), P(3,3), P(1,1) };
        private static readonly Vector2Int[][] ExtraRoutes = {
            new[]{P(0,1),P(0,2),P(0,3),P(1,1),P(1,2),P(1,3),P(2,1),P(2,2),P(2,3)},
            new[]{P(1,2),P(0,1),P(2,1),P(1,2),P(0,2),P(1,2)},
            new[]{P(0,1),P(1,1),P(2,1),P(3,1),P(0,2),P(1,2),P(0,3),P(1,3),P(2,2),P(2,3),P(3,2),P(3,3)}
        };
        private static int route;
        private static bool sawMatch;
        private static BoardView campaign;
        private static LevelData sixth;
        private static Vector2Int P(int x,int y) => new Vector2Int(x,y);
        private static string OutputPath => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs", "MovementSmokeTests.log");

        [MenuItem("Car Match/Run movement smoke tests (Play mode)")]
        public static void Run()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("Enter Play mode first."); return; }
            if (running) return;
            board = UnityEngine.Object.FindAnyObjectByType<BoardView>();
            if (board == null) throw new InvalidOperationException("No BoardView in the open scene.");
            checks = 0; stage = 0; move = 0; maxPending = 0; runtimeError = null;
            results.Clear();
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            File.WriteAllText(OutputPath, "RUNNING\n");
            running = true;
            Application.logMessageReceived += OnLog;
            deadline = EditorApplication.timeSinceStartup + 15;
            EditorApplication.update += Tick;
        }

        private static T Field<T>(string name) => (T)typeof(BoardView).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(board);
        private static void Load(int index) => typeof(BoardView).GetMethod("LoadLevel", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(board,new object[]{index});
        private static bool Tap(Vector2Int cell) => (bool)typeof(BoardView).GetMethod("TrySelectCar", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(board,new object[]{cell});
        private static TransitTray Tray => Field<TransitTray>("tray");
        private static int BoardCount => Field<Dictionary<Vector2Int,Transform>>("carViews").Count;
        private static void Check(bool value,string message)
        {
            if (!value) throw new Exception(message);
            checks++;
        }

        private static void OnLog(string message,string stack,LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error) runtimeError = message;
        }

        private static void Tick()
        {
            if (!running) return;
            try
            {
                if (!EditorApplication.isPlaying) throw new Exception("Play mode ended before checks completed.");
                if (runtimeError != null) throw new Exception("Runtime error: " + runtimeError);
                double now=EditorApplication.timeSinceStartup;
                if (now>deadline) throw new Exception("Timed out in stage " + stage + ", step " + move);
                switch(stage)
                {
                    case 0:
                        Load(0);
                        var cars=new List<CarPlacement>(Field<LevelData>("level").cars);
                        cars.Sort((a,b)=>a.cell.y!=b.cell.y?a.cell.y.CompareTo(b.cell.y):a.cell.x.CompareTo(b.cell.x));
                        foreach(CarPlacement car in cars) Check(Tap(car.cell),"Tutorial burst selection was rejected.");
                        Check(Tray.PendingCount==cars.Count && Tray.Count==0,"Tutorial did not accept all taps before arrival.");
                        Check(!Field<bool>("won"),"Premature win before cars arrived.");
                        results.Add("Tutorial: all cars accepted in one frame before any arrival.");
                        stage=1; deadline=now+15;
                        break;
                    case 1:
                        if (!Field<bool>("gameOver")) return;
                        Check(Field<bool>("won") && Tray.IsEmpty,"Tutorial burst did not finish with a clean win.");
                        results.Add("Tutorial: concurrent travel and triple clearing finished with WIN.");
                        Load(4); move=0; maxPending=0; nextTap=now; stage=2; deadline=now+50;
                        break;
                    case 2:
                        maxPending=Math.Max(maxPending,Tray.PendingCount);
                        if(move<WinFive.Length && now>=nextTap)
                        {
                            if(Tap(WinFive[move])) move++;
                            nextTap=now+0.08;
                        }
                        if(!Field<bool>("gameOver")) return;
                        Check(move==WinFive.Length && Field<bool>("won") && Tray.IsEmpty,"Level 5 burst changed winning rules.");
                        Check(maxPending>=2,"No concurrent deliveries observed.");
                        Check(Field<List<TunnelState>>("tunnels")[0].Remaining==0,"Tunnel still contained cars at victory.");
                        Check(Field<HashSet<Vector2Int>>("hiddenCars").Count==0,"Mystery boxes left at victory.");
                        results.Add("Level 5: 18 rapid selections won; maximum pending="+maxPending+"; tunnel 0, boxes 0.");
                        Load(4); move=0; nextTap=now; stage=3; deadline=now+35;
                        break;
                    case 3:
                        if(move<LoseFive.Length && now>=nextTap)
                        {
                            if(Tap(LoseFive[move])) move++;
                            nextTap=now+0.08;
                        }
                        if(!Field<bool>("gameOver")) return;
                        Check(move==LoseFive.Length && !Field<bool>("won") && Tray.IsFull,"Level 5 losing burst did not lose at 7.");
                        Check(Tray.ReservedCount==7,"Losing burst exceeded capacity.");
                        results.Add("Level 5: losing burst stopped at exactly seven reserved/settled cars.");
                        Load(0);
                        var resetCars=Field<LevelData>("level").cars;
                        Check(Tap(resetCars[0].cell),"Could not start restart test.");
                        Load(0);
                        expectedBoardCars=resetCars.Length;
                        observeUntil=now+0.6; stage=4; deadline=now+10;
                        break;
                    case 4:
                        if(now<observeUntil) return;
                        Check(Tray.ReservedCount==0 && BoardCount==expectedBoardCars,"Restart left a pending delivery or lost a car.");
                        Check(Field<Dictionary<int,Transform>>("roadCars").Count==0,"Restart left road agents running.");
                        Check(!Field<bool>("gameOver"),"Restart retained game-over state.");
                        results.Add("Restart during travel: no ghost delivery, traffic or stale game-over state.");
                        Check(Tap(Field<LevelData>("level").cars[0].cell),"Could not start level-switch test.");
                        Load(1); expectedBoardCars=Field<LevelData>("level").cars.Length;
                        observeUntil=now+0.6; stage=5; deadline=now+10;
                        break;
                    case 5:
                        if(now<observeUntil) return;
                        Check(Tray.ReservedCount==0 && BoardCount==expectedBoardCars,"Level switch received a delivery from old level.");
                        Check(Field<Dictionary<int,Transform>>("roadCars").Count==0,"Level switch retained old road reservations.");
                        results.Add("Level switch during travel: old coroutines and reservations cancelled cleanly.");
                        Load(4);
                        Check(Field<HashSet<Vector2Int>>("hiddenCars").Count==8,"Restart did not restore eight boxes.");
                        Check(Field<List<TunnelState>>("tunnels")[0].Remaining==6,"Restart did not restore six tunnel cars.");
                        route=0; move=0; sawMatch=false;
                        Load(1); nextTap=now; stage=6; deadline=now+40;
                        break;
                    case 6:
                        var steps=ExtraRoutes[route];
                        if(route==2 && move==7)
                        {
                            if(Field<bool>("gameOver")) throw new Exception("Triple in slot seven caused a premature loss.");
                            if(Tray.MatchPending) sawMatch=true;
                            if(Tray.PendingCount>0 || Field<bool>("matchingTray")) return;
                            Check(sawMatch && Tray.Count==4 && Tray.ReservedCount==4,"Slot seven did not clear to four.");
                            results.Add("Slot seven: observed merge, four remaining, game still active.");
                            nextTap=now;
                        }
                        if(move<steps.Length && now>=nextTap)
                        {
                            if(Tap(steps[move]))
                            {
                                move++;
                                if(route==1)
                                    Check(Field<List<TunnelState>>("tunnels")[0].Remaining==(move<4?1:0),"Pad counted the parked ship.");
                                if(route==2 && move==1)
                                    Check(BoardCount==11 && Field<HashSet<Vector2Int>>("hiddenCars").Count==7 &&
                                        Field<Dictionary<Vector2Int,CarColor>>("carColors")[P(0,2)]==CarColor.Red,"Hatch reveal mismatch.");
                            }
                            nextTap=now+.08;
                        }
                        if(!Field<bool>("gameOver")) return;
                        Check(move==steps.Length && Field<bool>("won") && Tray.IsEmpty,"Failed level "+(route+2));
                        results.Add("Level "+(route+2)+": WIN after "+move+" taps.");
                        route++;
                        if(route<3)
                        {
                            Load(route+1); move=0; nextTap=now; deadline=now+40;
                            break;
                        }
                        // A detached board runs the normal Start path with six entries, without saving a scene.
                        campaign=board;
                        var data=new List<LevelData>(Field<LevelData[]>("levels"));
                        sixth=UnityEngine.Object.Instantiate(data[0]);
                        sixth.name="Level06_Test"; sixth.title="Test 6"; sixth.order=6;
                        for(int i=0;i<sixth.cars.Length;i++) sixth.cars[i].color=CarColor.Purple;
                        data.Add(sixth);
                        board=new GameObject("Temporary sixth level check").AddComponent<BoardView>();
                        typeof(BoardView).GetField("levels",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(board,data.ToArray());
                        stage=7; deadline=now+20;
                        break;
                    case 7:
                        if(Field<LevelNavigation>("navigation")==null) return;
                        Check(Field<LevelNavigation>("navigation").Count==6,"Sixth asset not listed.");
                        Load(5);
                        Check(Field<LevelData>("level")==sixth,"Sixth asset did not load.");
                        foreach(var ship in sixth.cars) Check(Tap(ship.cell),"Sixth ship rejected.");
                        stage=8;
                        break;
                    case 8:
                        if(!Field<bool>("gameOver")) return;
                        Check(Field<bool>("won") && Tray.IsEmpty,"Sixth level did not win.");
                        results.Add("Sixth data-only entry loaded and won with purple ships.");
                        Finish(true,null);
                        break;
                }
            }
            catch(Exception error) { Finish(false,error.ToString()); }
        }

        private static void Finish(bool success,string error)
        {
            if(campaign!=null)
            {
                if(board!=null && board!=campaign) UnityEngine.Object.Destroy(board.gameObject);
                UnityEngine.Object.Destroy(sixth);
                board=campaign; campaign=null; sixth=null;
                Load(4);
            }
            running=false;
            EditorApplication.update-=Tick;
            Application.logMessageReceived-=OnLog;
            string summary=(success?"PASS":"FAIL")+": "+checks+" actual Play-mode assertions\n"+string.Join("\n",results);
            if(error!=null) summary+="\n"+error;
            File.WriteAllText(OutputPath,summary);
            if(success) Debug.Log(summary); else Debug.LogError(summary);
        }
    }
}
