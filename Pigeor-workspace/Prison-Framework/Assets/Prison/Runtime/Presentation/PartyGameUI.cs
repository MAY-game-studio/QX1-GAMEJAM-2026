using Prison.Core;
using UnityEngine;
namespace Prison.Runtime
{
    public sealed class PartyGameUI : MonoBehaviour
    {
        private GameBootstrap game;
        private Texture2D pixel;
        private Font font;
        private int selection = -1;
        private int shopRevision=-1;
        private string notice = "";
        private readonly Color panel = new Color(.065f,.09f,.14f,.97f), muted = new Color(.58f,.66f,.76f), accent = new Color(.45f,.88f,.92f);
        private const float Width = 1280, Height = 720;
        private void Awake() { game = GetComponent<GameBootstrap>(); pixel = Texture2D.whiteTexture; font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 18); }
        private void Box(Rect r, Color color) { GUI.color = color; GUI.DrawTexture(r, pixel); GUI.color = Color.white; }
        private void Text(Rect r, string text, int size = 18, Color? color = null)
        { GUI.Label(r, text, new GUIStyle(GUI.skin.label) { font = font, fontSize = size, wordWrap = true, normal = { textColor = color ?? Color.white } }); }
        private bool Button(Rect r, string text, bool primary = false)
        {
            Color before = GUI.backgroundColor; GUI.backgroundColor = primary ? new Color(.3f,.8f,.85f) : new Color(.2f,.28f,.4f);
            bool pressed = GUI.Button(r, text); GUI.backgroundColor = before; return pressed;
        }
        private string Keys(int player) => player == 1 ? "W 跳跃 · A / D 移动 · S 蹲下" : "↑ 跳跃 · ← / → 移动 · ↓ 蹲下";
        private void OnGUI()
        {
            if (game.Session == null) return;
            Matrix4x4 old = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / Width, Screen.height / Height, 1));
            GUI.skin.font = font; GUI.skin.button.fontSize = 18;
            // Space belongs to neither player in this version; prevent UI keyboard activation from consuming gameplay keys.
            if (game.Session.IsRunning && Event.current.isKey && (Event.current.keyCode == KeyCode.Space || Event.current.keyCode == KeyCode.Return)) Event.current.Use();
            if (game.Session.Phase == RoundPhase.MainMenu) MainMenu();
            else
            {
                Header();
                switch (game.Session.Phase)
                {
                    case RoundPhase.Build: BuildBar(); break;
                    case RoundPhase.Ready: ReadyOverlay(); break;
                    case RoundPhase.Run: RunBar(); break;
                    case RoundPhase.Result: ResultOverlay(); break;
                    case RoundPhase.Pause: PauseOverlay(); break;
                }
            }
            if (game.Scenes.IsLoading) { Box(new Rect(0,0,Width,Height), new Color(.025f,.04f,.07f,.98f)); Text(new Rect(450,320,600,80), "正在载入试验场…", 28, accent); }
            if (!string.IsNullOrEmpty(game.Error)) Text(new Rect(30,675,1200,40), game.Error, 16, Color.red);
            GUI.matrix = old;
        }
        private void MainMenu()
        {
            Box(new Rect(0,0,Width,Height), new Color(.035f,.055f,.09f));
            for (int i = 0; i < 10; i++) Box(new Rect(750 + i * 35, 160 + (i % 3) * 90, 25, 300 - (i % 3) * 50), new Color(.08f,.15f,.2f));
            Text(new Rect(110,115,850,85), "画地为牢", 64);
            Text(new Rect(114,207,700,40), "本地双人  /  游戏流程验证版", 24, accent);
            Text(new Rect(114,285,850,90), "布置，然后交锋。每回合结束交换角色方与陷阱方。\n地图从 Config/map.json 读取", 21, muted);
            if (Button(new Rect(114,400,300,64), "开始游戏", true)) { selection = -1; notice = ""; game.OpenSandbox(); }
            Text(new Rect(114,495,1000,36), "玩家 1   WASD                 玩家 2   方向键", 21);
            Text(new Rect(114,540,1000,70), "上键短按跳低，长按跳高；落地按下键蹲下刹车。\n铅笔与橡皮落石由陷阱方上键激活，黑洞持续牵引。", 18, muted);
            Text(new Rect(114,650,1050,30), "到达终点 +" + game.Config.goalScore + " 分 · 初始 " + game.Config.startingCoins + " 金币 · 每回合双方 +" + game.Config.roundIncome + " 金币", 16, muted);
        }
        private void Header()
        {
            Box(new Rect(0,0,Width,88), panel);
            Text(new Rect(28,14,420,38), "画地为牢  /  第 " + game.Match.RoundNumber + " 回合", 23);
            Text(new Rect(28,50,470,28), "角色方 P" + game.Session.Runner + "   ·   陷阱方 P" + game.Session.Trapper, 17, muted);
            PlayerPanel(1,650); PlayerPanel(2,955);
        }
        private void PlayerPanel(int player, float x)
        {
            var p = game.Match.Player(player); Color color = player == 1 ? accent : new Color(1,.69f,.43f);
            Box(new Rect(x,14,3,58), color); Text(new Rect(x+14,12,290,30), "P" + player + "  " + (game.Session.Runner == player ? "角色方" : "陷阱方"), 19, color);
            Text(new Rect(x+14,45,280,28), p.Score + " 分     " + p.Coins + " 金币", 18);
        }
        private string ManualKey()=>game.Session.Trapper==1?"W":"↑";
        private void BuildBar()
        {
            if(shopRevision!=game.Shop.Revision){selection=-1;shopRevision=game.Shop.Revision;}
            var definitions=game.Shop.Offers;
            Box(new Rect(0,574,Width,146),panel);
            Text(new Rect(28,585,920,34),"布置阶段 / P"+game.Session.Trapper+" · 左键布置，右键取消选择",22,accent);
            Text(new Rect(28,620,920,28),selection>=0&&selection<definitions.Count?definitions[selection].description:"可付费刷新 3 个选项（允许重复）；场上陷阱保留到后续回合。",16,muted);
            for(int i=0;i<Mathf.Min(definitions.Count,3);i++)
            {
                var d=definitions[i];var card=new Rect(28+i*286,652,272,54);
                GUI.enabled=game.Match.CanBuy(game.Session.Trapper,d.cost);
                if(Button(card,"",selection==i))selection=i;GUI.enabled=true;
                if(d.icon!=null)DrawSprite(d.icon,new Rect(card.x+6,card.y+5,44,44),Color.white,true);
                Text(new Rect(card.x+60,card.y+3,205,28),d.displayName+" · "+d.cost+" 金币",18,selection==i?accent:Color.white);
                Text(new Rect(card.x+60,card.y+30,205,24),d.category==TrapCategory.Manual?"手操 / 最近目标激活":"固定 / 持续生效",14,muted);
            }
            GUI.enabled=game.CanBuild&&game.Shop.HasPool&&game.Match.CanBuy(game.Session.Trapper,game.Config.refreshCost);
            if(Button(new Rect(1000,585,248,48),"刷新选项 · "+game.Config.refreshCost+" 金币"))
            {if(game.TryRefreshShop(out notice)){selection=-1;shopRevision=game.Shop.Revision;notice="已刷新陷阱选项";}}
            GUI.enabled=true;
            if(Button(new Rect(1000,647,248,58),"结束布置",true)){selection=-1;notice="";game.Session.Ready();}
            if(selection>=0)Placement();
            if(!string.IsNullOrEmpty(notice))Text(new Rect(28,96,1220,32),notice,18,accent);
        }
        private void RunBar()
        {
            Box(new Rect(0,628,Width,92),panel);
            Text(new Rect(28,640,950,33),"P"+game.Session.Runner+"  "+Keys(game.Session.Runner),21,accent);
            Text(new Rect(28,680,1190,30),"P"+game.Session.Trapper+" 陷阱方："+ManualKey()+" 激活最近手操陷阱 · 冷却时不能操作更远目标 · ESC 暂停",16,muted);
            DrawTrapHints();
            Text(new Rect(1050,640,210,34),game.Arena.Seconds.ToString("0.0")+" 秒",23);
        }
        private void Overlay(string title,string body)
        {
            Box(new Rect(0,88,Width,Height-88),new Color(0,0,0,.65f)); Box(new Rect(300,220,680,310),panel);
            Text(new Rect(338,248,610,55),title,32,accent); Text(new Rect(338,320,610,95),body,21);
        }
        private void ReadyOverlay()
        {
            Overlay("双方准备", "P"+game.Session.Runner+" 角色方："+Keys(game.Session.Runner)+"\nP"+game.Session.Trapper+" 陷阱方："+ManualKey()+" 激活最近手操陷阱");
            if(Button(new Rect(338,438,290,58),"开始对局",true))game.Session.StartAttempt();
            if(Button(new Rect(650,438,290,58),"返回布置"))game.Session.CancelReady();
        }
        private void ResultOverlay()
        {
            var result=game.Session.LastResult.Value; bool arrived=result.Outcome==AttemptOutcome.Arrived;
            Overlay(arrived?"P"+result.Runner+" 到达终点！":"P"+result.Runner+" 本回合未通过",(arrived?"获得 "+game.Config.goalScore+" 分":"本回合不计分")+"   /   用时 "+result.Seconds.ToString("0.0")+" 秒\n下一回合：P"+game.Session.Trapper+" 角色方 · P"+game.Session.Runner+" 陷阱方");
            if(Button(new Rect(338,438,290,58),"交换身份 · 下一回合",true)){notice="";game.Match.NextRound();}
            if(Button(new Rect(650,438,290,58),"返回主菜单"))game.Session.ReturnToMenu();
        }
        private void PauseOverlay()
        {
            Overlay("已暂停", "继续游戏或返回主菜单。暂停不会推进计时或结算回合。");
            if(Button(new Rect(338,438,290,58),"继续游戏",true))game.Session.TogglePause();
            if(Button(new Rect(650,438,290,58),"返回主菜单"))game.Session.ReturnToMenu();
        }
        private Rect WorldRect(Rect r)
        {
            var a=Camera.main.WorldToScreenPoint(new Vector3(r.xMin,r.yMax,0));var b=Camera.main.WorldToScreenPoint(new Vector3(r.xMax,r.yMin,0));
            return new Rect(a.x/Screen.width*Width,(1-a.y/Screen.height)*Height,(b.x-a.x)/Screen.width*Width,(a.y-b.y)/Screen.height*Height);
        }
        private void Outline(Rect world,Color color,bool fill=true)
        {
            Rect r=WorldRect(world);if(fill)Box(r,new Color(color.r,color.g,color.b,.10f));
            Box(new Rect(r.x,r.y,r.width,2),color);Box(new Rect(r.x,r.yMax-2,r.width,2),color);Box(new Rect(r.x,r.y,2,r.height),color);Box(new Rect(r.xMax-2,r.y,2,r.height),color);
        }
        private void DrawSprite(Sprite sprite,Rect rectangle,Color color,bool fit=false)
        {
            if(sprite==null)return;var texture=sprite.texture;var r=sprite.rect;if(fit){float ratio=Mathf.Min(rectangle.width/r.width,rectangle.height/r.height);var size=new Vector2(r.width,r.height)*ratio;rectangle=new Rect(rectangle.center-size*.5f,size);}GUI.color=color;
            GUI.DrawTextureWithTexCoords(rectangle,texture,new Rect(r.x/texture.width,r.y/texture.height,r.width/texture.width,r.height/texture.height),true);GUI.color=Color.white;
        }
        private void DrawTrapHints()
        {
            if(Camera.main==null||game.Arena==null)return;
            foreach(var actor in game.Arena.Traps.Actors)if(actor!=null&&actor is BlackHoleTrap)
                Outline(new Rect(TrapPlacementService.CollisionBounds(actor.Definition,actor.transform.position).center-actor.Definition.influenceSize*.5f,actor.Definition.influenceSize),new Color(.65f,.35f,.9f,.28f),false);
            var nearest=game.Arena.Traps.NearestManual(game.Arena.Runner.Center);if(nearest==null)return;
            Outline(TrapPlacementService.BoundsFor(nearest.Definition,nearest.transform.position,false),accent,false);
            var p=WorldRect(new Rect(nearest.ControlPoint+Vector2.up*2,Vector2.zero));
            Text(new Rect(p.x-95,p.y-28,280,55),nearest.name+" / "+ManualKey()+"\n"+nearest.ControlStatus,14,accent);
        }
        private void Placement()
        {
            if(selection<0||selection>=game.Shop.Offers.Count||Camera.main==null)return;
            Vector2 mouse=Event.current.mousePosition;if(mouse.y<100||mouse.y>570)return;
            if(Event.current.type==EventType.MouseDown&&Event.current.button==1){selection=-1;notice="已取消选择";Event.current.Use();return;}
            var definition=game.Shop.Offers[selection];
            Vector3 cursor=Camera.main.ScreenToWorldPoint(new Vector3(UnityEngine.Input.mousePosition.x,UnityEngine.Input.mousePosition.y,10));
            bool valid=game.Arena.Traps.TryGetAnchor(definition,cursor,out var anchor,out var reason);
            if(valid)valid=game.Arena.Traps.CanPlace(definition,anchor,game.Config.placementSpacing,game.Config.manualSpacing,out reason);
            if(valid&&!game.Match.CanBuy(game.Session.Trapper,definition.cost)){valid=false;reason="金币不足";}
            Color color=valid?new Color(.35f,1,.6f):new Color(1,.3f,.3f);
            var rest=TrapPlacementService.BoundsFor(definition,anchor,false);
            foreach(var actor in game.Arena.Traps.Actors)
                if(actor!=null)Outline(TrapPlacementService.FootprintBounds(actor.Definition,actor.transform.position),new Color(.25f,.7f,1,.6f),false);
            Outline(TrapPlacementService.BoundsFor(definition,anchor,true),color);
            Outline(rest,new Color(.25f,.7f,1,.8f),false);
            Outline(TrapPlacementService.CollisionBounds(definition,anchor),new Color(1,.65f,.2f,.8f),false);
            Color ghost=new Color(color.r,color.g,color.b,.55f);
            if(definition.prefab is EraserDropTrap eraser){var supportSize=new Vector2(definition.supportWidth,definition.supportHeight);DrawSprite(eraser.SupportSprite,WorldRect(new Rect(anchor+new Vector2(-supportSize.x*.5f,-supportSize.y),supportSize)),ghost);DrawSprite(definition.icon,WorldRect(TrapPlacementService.CollisionBounds(definition,anchor)),ghost);}
            else if(definition.icon!=null)DrawSprite(definition.icon,WorldRect(TrapPlacementService.CollisionBounds(definition,anchor)),ghost);
            if(definition.prefab is BlackHoleTrap)Outline(new Rect(TrapPlacementService.CollisionBounds(definition,anchor).center-definition.influenceSize*.5f,definition.influenceSize),new Color(.7f,.4f,1,.5f),false);
            Text(new Rect(28,133,1210,32),(valid?"可放置 · 左键确认":reason)+"  /  绿：摆放检测 · 蓝：占地 · 橙：碰撞",17,color);
            if(Event.current.type==EventType.MouseDown&&Event.current.button==0)
            {
                if(valid){if(game.PlaceTrap(definition,anchor,Vector2.up,out notice))notice=definition.displayName+" 已布置";}
                else notice=reason;Event.current.Use();
            }
        }
    }
}
