using System;
using UnityEngine;

namespace CarMatch
{
    // Presentation only. BoardView handles all actions and rules.
    public sealed class FleetHud : IDisposable
    {
        public enum Action { None, Levels, Close, Restart, Next, Select, Sound }
        public sealed class State
        {
            public int levelIndex, levelCount, occupied, pending, boardCount, queued, selected;
            public string title, message;
            public bool menu, ended, won, hasNext, merging, soundEnabled;
            public string[] names, descriptions;
            public Sprite[] dockIcons;
            public bool[] dockArrived, dockMatching;
            public float matchAge;
            public float zoom;
            // Portrait only: ships flying from the map edge (screen GUI pixels) into a tray slot.
            public Sprite[] flyIcons;
            public Vector2[] flyFrom;
            public int[] flySlot;
            public float[] flyProgress;
        }

        public static bool Portrait => Screen.height > Screen.width;
        public static Rect Safe => Screen.safeArea.width > 0 ? Screen.safeArea : new Rect(0,0,Screen.width,Screen.height);
        public static float TopInset => Portrait ? Screen.height-Safe.yMax : 0;
        public static float BottomInset => Portrait ? Safe.yMin : 0;
        public static float Scale => Portrait ? Safe.width/390f : Mathf.Clamp(Mathf.Min(Screen.width / 1000f, Screen.height / 720f), .65f, 1.5f);
        public static float HeaderPixels => TopInset + (Portrait ? 124 : 126) * Scale;
        public static float FooterPixels => BottomInset + (Portrait ? 110 : 30) * Scale;
        private readonly Color ink = new Color(.035f,.055f,.10f);
        public static readonly Color MapBackground = new Color(0.09f, 0.13f, 0.20f);
        private readonly Color panel = new Color(.075f,.115f,.19f);
        private readonly Color muted = new Color(.58f,.68f,.81f);
        private readonly Color cyan = new Color(.28f,.89f,.94f);
        private readonly Color violet = new Color(.62f,.50f,1);
        private readonly Color orange = new Color(1,.65f,.28f);
        private Texture2D rounded;
        private GUIStyle card, title, small, body, badge, button, big, fine, number;
        private Vector2 scroll;
        private float w,h;

        private void Prepare()
        {
            if (rounded != null) return;
            const int n=32;
            rounded=new Texture2D(n,n,TextureFormat.RGBA32,false);
            var pixels=new Color[n*n];
            for(int y=0;y<n;y++) for(int x=0;x<n;x++)
            {
                float dx=Mathf.Max(8-x, x-23), dy=Mathf.Max(8-y,y-23);
                float distance=Mathf.Sqrt(Mathf.Max(0,dx)*Mathf.Max(0,dx)+Mathf.Max(0,dy)*Mathf.Max(0,dy));
                pixels[y*n+x]=new Color(1,1,1,Mathf.Clamp01(8.5f-distance));
            }
            rounded.SetPixels(pixels); rounded.Apply();
            card=new GUIStyle { normal={background=rounded}, border=new RectOffset(10,10,10,10) };
            title=Text(21,Color.white,FontStyle.Bold);
            number=new GUIStyle(title){alignment=TextAnchor.MiddleCenter};
            small=Text(12,muted);
            fine=Text(12,muted);
            body=Text(14,Color.white);
            badge=Text(13,cyan,FontStyle.Bold);
            big=Text(32,Color.white,FontStyle.Bold);
            button=new GUIStyle(card) {
                alignment=TextAnchor.MiddleCenter, fontSize=14, fontStyle=FontStyle.Bold,
                normal={background=rounded,textColor=Color.white},
                hover={background=rounded,textColor=Color.white},
                active={background=rounded,textColor=Color.white},
                focused={background=rounded,textColor=Color.white}
            };
            button.hover.background=rounded;
        }

        private GUIStyle Text(int size,Color color,FontStyle weight=FontStyle.Normal) =>
            new GUIStyle(GUI.skin.label) { fontSize=size, fontStyle=weight, wordWrap=true,
                padding=new RectOffset(), normal={textColor=Ui(color)} };

        // WebGL draws IMGUI colours without the sRGB conversion the Editor/desktop apply in Linear
        // colour space, so panels came out lighter than the map behind them. Pre-convert there.
        private static readonly bool WebLinear =
            Application.platform == RuntimePlatform.WebGLPlayer && QualitySettings.activeColorSpace == ColorSpace.Linear;
        private static Color Ui(Color c) => WebLinear ? new Color(c.linear.r, c.linear.g, c.linear.b, c.a) : c;

        private void Box(Rect r,Color color)
        {
            Color previous=GUI.backgroundColor;
            GUI.backgroundColor=Ui(color);
            GUI.Box(r,GUIContent.none,card);
            GUI.backgroundColor=previous;
        }

        private void Flat(Rect r,Color color)
        {
            Color previous=GUI.color;
            GUI.color=Ui(color);
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=previous;
        }

        private bool Button(Rect r,string text,Color color)
        {
            Color previous=GUI.backgroundColor;
            bool over=r.Contains(Event.current.mousePosition);
            GUI.backgroundColor=Ui(over?Color.Lerp(color,Color.white,.14f):color);
            bool result=GUI.Button(r,text,button);
            GUI.backgroundColor=previous;
            return result;
        }

        public Action Draw(State s)
        {
            GameFont.Apply();
            Prepare();
            float scale=Scale;
            bool mobile=Portrait;
            w=(mobile?Safe.width:Screen.width)/scale;
            h=(mobile?Safe.height:Screen.height)/scale;
            Matrix4x4 previous=GUI.matrix;
            if(mobile)
            {
                Flat(new Rect(0,0,Screen.width,TopInset),ink);
                Flat(new Rect(0,Screen.height-BottomInset,Screen.width,BottomInset),ink);
                Flat(new Rect(0,0,Safe.x,Screen.height),ink);
                Flat(new Rect(Safe.xMax,0,Screen.width-Safe.xMax,Screen.height),ink);
            }
            GUI.matrix=Matrix4x4.TRS(new Vector3(mobile?Safe.x:0,TopInset,0),Quaternion.identity,new Vector3(scale,scale,1));
            body.fontSize=mobile?16:14; small.fontSize=mobile?13:12;
            button.fontSize=mobile?15:14; big.fontSize=mobile?26:32;
            Action action=Action.None;
            try
            {
                if(mobile)
                {
                    action=Mobile(s);
                    if(s.menu) action=Menu(s,action);
                    else if(s.ended) action=Result(s,action);
                    return action;
                }
                Flat(new Rect(0,0,w,126),ink);
                Flat(new Rect(0,125,w,1),new Color(.17f,.26f,.36f));
                GUI.Label(new Rect(18,10,210,17),"CAR MATCH  /  HẠM ĐỘI",badge);
                float titleWidth=Mathf.Max(170,w-280);
                GUI.Label(new Rect(18,32,titleWidth,30),s.title,title);
                GUI.Label(new Rect(18,65,titleWidth,18),"MÀN "+(s.levelIndex+1)+" / "+s.levelCount+"     •     GHÉP 3 TÀU CÙNG LOẠI",small);
                if(Button(new Rect(w-246,18,112,38),"Chọn màn",new Color(.14f,.22f,.34f))) action=Action.Levels;
                if(Button(new Rect(w-124,18,106,38),"Chơi lại",new Color(.19f,.23f,.36f))) action=Action.Restart;

                if(Button(new Rect(w-246,63,228,24),s.soundEnabled ? "Âm thanh  •  BẬT" : "Âm thanh  •  TẮT",new Color(.10f,.16f,.25f)))
                    action=Action.Sound;

                // Actual reservations include both parked ships and ships on their way.
                GUI.Label(new Rect(18,98,80,18),"BÃI ĐÁP",badge);
                for(int i=0;i<7;i++)
                {
                    Color color=i<s.occupied?(s.occupied>=6?orange:cyan):new Color(.15f,.22f,.31f);
                    Box(new Rect(100+i*17,99,12,12),color);
                }
                GUI.Label(new Rect(233,95,170,22),s.occupied+" / 7 chỗ  •  "+s.pending+" đang bay",small);
                if(w>=660)
                    GUI.Label(new Rect(w-280,96,262,20),s.boardCount+" trên bàn  •  "+s.queued+" chờ tiếp viện",small);

                Flat(new Rect(0,h-30,w,30),ink);
                string status=s.message;
                if(status==null || status.StartsWith("Bãi đáp:") || status.StartsWith("Đưa 3"))
                    status="Đưa 3 tàu cùng loại vào bãi đáp để chúng hợp nhất và biến mất.";
                if(s.merging) status="Đang hợp nhất bộ ba — bạn có thể chọn tàu tiếp.";
                GUI.Label(new Rect(18,h-24,w-36,22),status,fine);

                if(s.menu) action=Menu(s,action);
                else if(s.ended) action=Result(s,action);
            }
            finally { GUI.matrix=previous; }
            return action;
        }

        private Action Mobile(State s)
        {
            Action action=Action.None;
            Flat(new Rect(0,0,w,124),ink);
            GUI.Label(new Rect(14,8,w-28,17),"CAR MATCH  /  HẠM ĐỘI",badge);
            GUI.Label(new Rect(14,29,w-28,30),s.title,title);
            GUI.Label(new Rect(14,59,w-28,20),"Màn "+(s.levelIndex+1)+"/"+s.levelCount+"  •  "+s.boardCount+" tàu  •  "+s.queued+" chờ tiếp viện",small);
            float bw=(w-36)/3;
            if(Button(new Rect(12,79,bw,44),"Chọn màn",new Color(.14f,.22f,.34f)))action=Action.Levels;
            if(Button(new Rect(18+bw,79,bw,44),"Chơi lại",new Color(.19f,.23f,.36f)))action=Action.Restart;
            if(Button(new Rect(24+2*bw,79,bw,44),s.soundEnabled?"Âm BẬT":"Âm TẮT",new Color(.10f,.16f,.25f)))action=Action.Sound;

            float y=h-110;
            // Same colour as the map camera's background and no divider: landing pad and map read as one space.
            Flat(new Rect(0,y,w,110),MapBackground);
            GUI.Label(new Rect(12,y+5,160,22),"BÃI ĐÁP  "+s.occupied+" / 7",badge);
            var right=new GUIStyle(small){alignment=TextAnchor.MiddleRight};
            GUI.Label(new Rect(w-182,y+5,170,22),s.merging?"Đang hợp nhất":s.pending+" tàu đang bay",right);
            float gap=4, size=(w-24-6*gap)/7;
            for(int i=0;i<7;i++)
            {
                float visual=i, shrink=1;
                if(s.merging && s.dockMatching!=null)
                {
                    int first=-1, before=0;
                    for(int j=0;j<s.dockMatching.Length;j++)
                    {
                        if(s.dockMatching[j] && first<0)first=j;
                        if(j<i && s.dockMatching[j])before++;
                    }
                    if(first>=0 && i<s.dockMatching.Length)
                    {
                        float target=s.dockMatching[i]?first+before:(i>first?i-before+3:i);
                        visual=Mathf.Lerp(i,target,Mathf.SmoothStep(0,1,s.matchAge/.16f));
                        if(s.dockMatching[i])shrink=1-Mathf.Clamp01((s.matchAge-.22f)/.18f);
                    }
                }
                float x=12+visual*(size+gap);
                bool has=s.dockIcons!=null && i<s.dockIcons.Length;
                bool arrived=has && s.dockArrived[i];
                Color bg=has ? (s.occupied>=6 ? new Color(.36f,.22f,.12f):new Color(.12f,.24f,.33f)) : panel;
                Box(new Rect(x,y+30,size,size),bg);
                if(has && s.dockIcons[i]!=null)
                {
                    var sprite=s.dockIcons[i];
                    Rect uv=sprite.textureRect;
                    uv=new Rect(uv.x/sprite.texture.width,uv.y/sprite.texture.height,uv.width/sprite.texture.width,uv.height/sprite.texture.height);
                    Color old=GUI.color;
                    GUI.color=new Color(1,1,1,arrived?1:.40f);
                    float extent=(size-8)*shrink;
                    GUI.DrawTextureWithTexCoords(new Rect(x+size*.5f-extent*.5f,y+30+size*.5f-extent*.5f,extent,extent),sprite.texture,uv);
                    GUI.color=old;
                    if(!arrived) GUI.Label(new Rect(x,y+30,size,16),"…",small);
                }
            }
            DrawFlights(s,y,size,gap);
            // Map view is locked at 100%: no zoom buttons, no gesture hints, only game messages.
            string status=s.message;
            if(status!=null && !status.StartsWith("Bãi đáp:") && !status.StartsWith("Đưa 3"))
                GUI.Label(new Rect(12,y+88,w-24,14),status,fine);
            return action;
        }

        private void DrawFlights(State s,float trayY,float size,float gap)
        {
            if(s.flyIcons==null) return;
            float scale=Scale;
            for(int i=0;i<s.flyIcons.Length;i++)
            {
                Sprite sprite=s.flyIcons[i];
                if(sprite==null) continue;
                Vector2 from=new Vector2((s.flyFrom[i].x-Safe.x)/scale,(s.flyFrom[i].y-TopInset)/scale);
                Vector2 to=new Vector2(12+s.flySlot[i]*(size+gap)+size*.5f,trayY+30+size*.5f);
                float t=Mathf.Clamp01(s.flyProgress[i]);
                float eased=1-(1-t)*(1-t);
                // Swing slightly sideways so the ship visibly travels instead of sliding straight down.
                Vector2 control=new Vector2(Mathf.Lerp(from.x,to.x,.25f),from.y+(to.y-from.y)*.35f);
                Vector2 p=Vector2.Lerp(Vector2.Lerp(from,control,eased),Vector2.Lerp(control,to,eased),eased);
                float extent=Mathf.Lerp(size*1.15f,size-8,eased);
                Rect uv=sprite.textureRect;
                uv=new Rect(uv.x/sprite.texture.width,uv.y/sprite.texture.height,uv.width/sprite.texture.width,uv.height/sprite.texture.height);
                GUI.DrawTextureWithTexCoords(new Rect(p.x-extent*.5f,p.y-extent*.5f,extent,extent),sprite.texture,uv);
            }
        }

        private Action Menu(State s,Action action)
        {
            Flat(new Rect(0,0,w,h),new Color(.015f,.025f,.05f,.91f));
            GUI.Box(new Rect(0,0,w,h),GUIContent.none,GUIStyle.none);
            float width=Mathf.Min(520,w-32), height=Mathf.Min(h-32,510);
            float x=(w-width)*.5f,y=(h-height)*.5f;
            Box(new Rect(x,y,width,height),panel);
            GUI.Label(new Rect(x+22,y+20,width-110,32),"Chọn hành trình",title);
            if(Button(new Rect(x+width-85,y+17,64,Portrait?44:32),"Đóng",new Color(.18f,.23f,.34f))) action=Action.Close;
            GUI.Label(new Rect(x+22,y+56,width-44,34),"Mỗi màn có cách sắp xếp và thử thách riêng.",small);
            scroll=GUI.BeginScrollView(new Rect(x+16,y+94,width-32,height-112),scroll,
                new Rect(0,0,width-52,s.names.Length*73),false,true);
            for(int i=0;i<s.names.Length;i++)
            {
                Rect row=new Rect(0,i*73,width-58,65);
                bool chosen=i==s.levelIndex;
                if(Button(row,"",chosen?new Color(.17f,.28f,.40f):new Color(.10f,.16f,.25f)))
                {s.selected=i;action=Action.Select;}
                Box(new Rect(10,i*73+12,40,40),chosen?violet:new Color(.17f,.25f,.36f));
                GUI.Label(new Rect(10,i*73+17,40,28),(i+1).ToString(),number);
                GUI.Label(new Rect(64,i*73+10,width-150,23),s.names[i],body);
                GUI.Label(new Rect(64,i*73+34,width-150,22),s.descriptions[i],small);
            }
            GUI.EndScrollView();
            return action;
        }

        private Action Result(State s,Action action)
        {
            Flat(new Rect(0,126,w,h-126),new Color(.015f,.025f,.05f,.78f));
            GUI.Box(new Rect(0,126,w,h-126),GUIContent.none,GUIStyle.none);
            float top=Portrait?124:126, bottom=Portrait?110:0;
            float width=Mathf.Min(430,w-32),height=Mathf.Min(292,h-top-bottom-12);
            float x=(w-width)*.5f, y=top+(h-top-bottom-height)*.5f;
            Box(new Rect(x,y,width,height),panel);
            Flat(new Rect(x+24,y+20,width-48,3),s.won?cyan:orange);
            GUI.Label(new Rect(x+24,y+38,width-48,23),s.won?"HÀNH TRÌNH HOÀN TẤT":"THỬ MỘT CÁCH KHÁC",badge);
            GUI.Label(new Rect(x+24,y+70,width-48,45),s.won?"Hợp nhất thành công!":"Bãi đáp đã hết chỗ",big);
            string detail=s.won?(s.hasNext?"Toàn bộ tàu đã được hợp nhất. Sẵn sàng cho màn tiếp theo?":"Bạn đã hoàn thành tất cả "+s.levelCount+" màn."):
                "Đổi thứ tự chọn để dành chỗ cho bộ ba tiếp theo.";
            if(!s.won && s.occupied<7) detail=s.message;
            GUI.Label(new Rect(x+24,y+123,width-48,54),detail,body);
            float by=y+height-64;
            if(Button(new Rect(x+24,by,(width-58)*.5f,42),s.won && s.hasNext?"Màn tiếp theo":"Chơi lại",new Color(.13f,.40f,.48f)))
                action=s.won && s.hasNext?Action.Next:Action.Restart;
            if(Button(new Rect(x+34+(width-58)*.5f,by,(width-58)*.5f,42),"Chọn màn",new Color(.22f,.22f,.39f))) action=Action.Levels;
            return action;
        }

        public void Dispose()
        {
            if(rounded!=null) UnityEngine.Object.Destroy(rounded);
            rounded=null;
        }
    }
}
