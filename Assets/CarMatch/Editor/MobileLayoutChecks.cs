using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace CarMatch.EditorChecks
{
    // Exercises fixed player resolutions and the same gesture handlers used at runtime.
    internal static class MobileLayoutChecks
    {
        static readonly Vector2Int[] Sizes={new Vector2Int(360,800),new Vector2Int(390,844),new Vector2Int(430,932),new Vector2Int(768,1024),new Vector2Int(1280,720)};
        static BoardView board;
        static int index,checks,stage;
        static double due,deadline;
        static bool running;
        static readonly List<string> notes=new List<string>();
        static string PathLog=>Path.Combine(Path.GetDirectoryName(Application.dataPath),"Logs","MobileLayoutChecks.log");

        [MenuItem("Car Match/Run mobile layout checks (Play mode) %#m")]
        static void Run()
        {
            if(!EditorApplication.isPlaying){Debug.LogWarning("Enter Play mode first.");return;}
            if(running)return;
            board=UnityEngine.Object.FindAnyObjectByType<BoardView>();
            index=checks=stage=0;notes.Clear();running=true;
            File.WriteAllText(PathLog,"RUNNING");
            EditorApplication.update+=Tick;
            try{Resolution(Sizes[0]);due=EditorApplication.timeSinceStartup+.8;deadline=due+15;}
            catch(Exception e){Finish(e);}
        }

        static T Field<T>(string name)=>(T)typeof(BoardView).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(board);
        static void Check(bool okay,string message){if(!okay)throw new Exception(message);checks++;}
        static void Resolution(Vector2Int size)
        {
            var assembly=typeof(EditorWindow).Assembly;
            Type sizesType=assembly.GetType("UnityEditor.GameViewSizes");
            Type singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            object sizes=singleton.GetProperty("instance",BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null);
            var groupType=assembly.GetType("UnityEditor.GameViewSizeGroupType");
            object group=sizesType.GetMethod("GetGroup").Invoke(sizes,new[]{Enum.Parse(groupType,"Standalone")});
            Type sizeType=assembly.GetType("UnityEditor.GameViewSize");
            Type kind=assembly.GetType("UnityEditor.GameViewSizeType");
            object entry=Activator.CreateInstance(sizeType,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,
                new object[]{Enum.Parse(kind,"FixedResolution"),size.x,size.y,"Car Match QA "+size.x+"x"+size.y},null);
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{entry});
            int count=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);
            var game=EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
            game.GetType().GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(game,count-1);
            game.Show();game.Repaint();
        }

        static bool Pointer(MobileMapView map,Vector2 point,bool down,bool held,bool up)
        {
            object[] args={point,down,held,up,default(Vector2)};
            return (bool)typeof(MobileMapView).GetMethod("Pointer",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(map,args);
        }

        static void Tick()
        {
            if(!running)return;
            try
            {
                if(!EditorApplication.isPlaying)throw new Exception("Play mode ended.");
                double now=EditorApplication.timeSinceStartup;
                if(now>deadline)throw new Exception("Resolution failed to settle at "+Sizes[index]);
                if(now<due)return;
                if(stage==0)
                {
                    if(Screen.width!=Sizes[index].x || Screen.height!=Sizes[index].y)return;
                    typeof(BoardView).GetMethod("LoadLevel",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(board,new object[]{4});
                    stage=1;due=now+.5;return;
                }
                FitPreview();
                Camera camera=Camera.main;
                bool portrait=Sizes[index].y>Sizes[index].x;
                Check(FleetHud.Portrait==portrait,"Orientation detection failed.");
                Check(camera.pixelRect.yMin>=FleetHud.FooterPixels-2 && camera.pixelRect.yMax<=Screen.height-FleetHud.HeaderPixels+2,"Board overlaps HUD.");
                if(portrait)
                {
                    var map=Field<MobileMapView>("mobileMap");
                    Check(camera.orthographic,"Mobile view is not orthographic.");
                    Check(Mathf.Abs(map.Zoom-1f)<.001f,"Map is not locked at 100%.");
                    var data=Field<LevelData>("level");
                    for(int i=0;i<8;i++)
                    {
                        Vector3 corner=board.transform.TransformPoint(new Vector3(((i&1)==0?-1:1)*data.width*.5f,((i&2)==0?-1:1)*data.height*.5f,(i&4)==0?0:-.6f));
                        var p=camera.WorldToViewportPoint(corner);
                        Check(p.z>0 && p.x>=-.01f && p.x<=1.01f && p.y>=-.01f && p.y<=1.01f,"Locked view cropped a map edge.");
                    }
                    map.ChangeZoom(2);
                    Check(Mathf.Abs(map.Zoom-1f)<.001f,"Zoom changed although it is locked.");
                    Vector2 centre=camera.pixelRect.center;
                    Pointer(map,centre,true,true,false);
                    Pointer(map,centre+Vector2.right*60,false,true,false);
                    Check(!Pointer(map,centre+Vector2.right*60,false,false,true),"Drag submitted a ship tap.");
                    Pointer(map,centre,true,true,false);
                    Check(Pointer(map,centre,false,false,true),"Stationary release did not submit a tap.");
                    Pointer(map,new Vector2(10,10),true,true,false);
                    Check(!Pointer(map,new Vector2(10,10),false,false,true),"HUD touch submitted a map tap.");
                    map.Reset();
                    map.Configure(camera,board.transform,data.width,data.height,1);
                }
                notes.Add(Screen.width+"x"+Screen.height+": HUD reserved, "+(portrait?"locked 100% view and tap/drag separation passed.":"desktop perspective preserved."));
                index++;stage=0;
                if(index==Sizes.Length){
                    Resolution(new Vector2Int(390,844));
                    EditorApplication.delayCall+=CapturePreview;
                    Finish(null);return;
                }
                Resolution(Sizes[index]);due=now+.8;deadline=due+15;
            }
            catch(Exception e){Finish(e);}
        }

        static void FitPreview()
        {
            var assembly=typeof(EditorWindow).Assembly;
            var game=EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
            var flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
            var minimum=game.GetType().GetProperty("minScale",flags);
            var snap=game.GetType().GetMethod("SnapZoom",flags);
            if(minimum!=null && snap!=null) snap.Invoke(game,new object[]{minimum.GetValue(game)});
            game.Repaint();
        }

        static void CapturePreview()
        {
            FitPreview();
            ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(Application.dataPath),"Logs","mobile-preview.png"));
        }

        static void Finish(Exception e)
        {
            running=false;EditorApplication.update-=Tick;
            string text=(e==null?"PASS":"FAIL")+": "+checks+" mobile layout assertions\n"+string.Join("\n",notes);
            if(e!=null)text+="\n"+e;
            File.WriteAllText(PathLog,text);
            if(e==null)Debug.Log(text);else Debug.LogError(text);
        }
    }
}

