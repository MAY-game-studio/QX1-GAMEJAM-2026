using Prison.Core;
using UnityEngine;
namespace Prison.Runtime
{
    public sealed partial class PartyGameUI : MonoBehaviour
    {
        private GameBootstrap game;
        private readonly NotebookMenu notebook=new NotebookMenu();
        private bool wasMenu=true;
        private readonly NotebookMenu mapNotebook=new NotebookMenu();
        private readonly NotebookResultMenu resultMenu=new NotebookResultMenu();
        private readonly NotebookPauseMenu pauseMenu=new NotebookPauseMenu();
        public NotebookPauseMenu PauseMenu=>pauseMenu;
        private Camera menuCamera;
        public NotebookMenu Notebook=>notebook;
        private Texture2D pixel;
        private Font font;
        private int selection = -1;

        private Vector2 placementFacing=Vector2.right;
        private string notice = "";
        private readonly Color panel = new Color(.065f,.09f,.14f,.97f), muted = new Color(.58f,.66f,.76f), accent = new Color(.45f,.88f,.92f);
        private const float Width = 1280, Height = 720;
        private void Awake() { pauseMenu.Prepare(); var cameraObject=new GameObject("Notebook Menu Camera");cameraObject.transform.SetParent(transform,false);menuCamera=cameraObject.AddComponent<Camera>();menuCamera.cullingMask=0;menuCamera.depth=-100;menuCamera.clearFlags=CameraClearFlags.SolidColor;menuCamera.backgroundColor=new Color(.76f,.73f,.65f);game = GetComponent<GameBootstrap>();notebook.Bind(game);game.RotatePlacementRequested+=RotatePlacement;pixel = Texture2D.whiteTexture; font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 18); }
        private void Update(){if(menuCamera!=null)menuCamera.enabled=game.Session!=null&&(game.Session.Phase==RoundPhase.MainMenu||game.BuildViewBlend>0);UpdateHud();}
        private void OnDestroy(){pauseMenu.Close(game);pauseMenu.Dispose();notebook.Dispose();mapNotebook.Dispose();DisposeHud();if(game!=null)game.RotatePlacementRequested-=RotatePlacement;}
        private void RotatePlacement()
        {
            if(selection<0||selection>=game.Shop.Offers.Count||!game.Shop.Offers[selection].directional)return;
            placementFacing=TrapOrientation.Next(placementFacing);notice="放置朝向 "+TrapOrientation.Symbol(placementFacing);
        }
        private void Box(Rect r, Color color) { GUI.color = color; GUI.DrawTexture(r, pixel); GUI.color = Color.white; }
        private void Text(Rect r, string text, int size = 18, Color? color = null)
        { GUI.Label(r, text, new GUIStyle(GUI.skin.label) { font = font, fontSize = size, wordWrap = true, normal = { textColor = color ?? Color.white } }); }
        private bool Button(Rect r, string text, bool primary = false)
        {
            Color before = GUI.backgroundColor; GUI.backgroundColor = primary ? new Color(.3f,.8f,.85f) : new Color(.2f,.28f,.4f);
            bool pressed = GUI.Button(r, text); GUI.backgroundColor = before;if(pressed)GameAudio.Play(SoundCue.Click); return pressed;
        }
        private string Keys(int player) => player == 1 ? "W 跳跃 · A / D 移动 · S 蹲下" : "↑ 跳跃 · ← / → 移动 · ↓ 蹲下";
        private void OnGUI()
        {
            if (game.Session == null) return;
            if(game.Session.Phase!=RoundPhase.Pause)pauseMenu.Close(game);
            Matrix4x4 old = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / Width, Screen.height / Height, 1));
            GUI.skin.font = font; GUI.skin.button.fontSize = 18;
            // Gameplay interaction is sampled separately from IMGUI keyboard focus.
            if ((game.Session.IsRunning||game.Session.Phase==RoundPhase.Result) && Event.current.isKey && (Event.current.keyCode == KeyCode.Space || Event.current.keyCode == KeyCode.Return)) Event.current.Use();
            if (game.Session.Phase == RoundPhase.MainMenu){if(!wasMenu)notebook.Home();wasMenu=true;MainMenu();}
            else
            {
                wasMenu=false;DrawGameplayHud();
                switch (game.Session.Phase)
                {
                    case RoundPhase.Build: break;
                    case RoundPhase.Ready: ReadyOverlay(); break;
                    case RoundPhase.Run: DrawTrapHints(); break;
                    case RoundPhase.Result: if(!game.ShowingDeath&&!game.IsMapTransition)ResultOverlay(); break;
                    case RoundPhase.Pause: PauseOverlay(); break;
                }
            }
            if(game.IsMapTransition&&game.PreviousMapImage!=null&&game.MapTurnProgress<1)GUI.DrawTexture(new Rect(0,0,1280,720),mapNotebook.RenderMapFold(game.PreviousMapImage,game.MapTurnProgress),ScaleMode.StretchToFill,true);
            if (game.Scenes.IsLoading&&!game.IsMapTransition) { Box(new Rect(0,0,Width,Height), new Color(.025f,.04f,.07f,.98f)); Text(new Rect(450,320,600,80), "正在载入试验场…", 28, accent); }
            if (!string.IsNullOrEmpty(game.Error)) Text(new Rect(30,675,1200,40), game.Error, 16, Color.red);
            GUI.matrix = old;
        }
        private void MainMenu(){notebook.Draw(game,font);}
        private string ManualKey()=>game.Session.Trapper==1?"J":"空格";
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
        private void ResultOverlay(){resultMenu.Draw(game,font);}
        private void PauseOverlay(){pauseMenu.Draw(game,font);}
        private Rect WorldRect(Rect r)
        {
            var a=Camera.main.WorldToScreenPoint(new Vector3(r.xMin,r.yMax,0));var b=Camera.main.WorldToScreenPoint(new Vector3(r.xMax,r.yMin,0));
            return new Rect(a.x/Screen.width*Width,(1-a.y/Screen.height)*Height,(b.x-a.x)/Screen.width*Width,(a.y-b.y)/Screen.height*Height);
        }
        private void Outline(Rect world,Color color,bool fill=true)
        {
            Rect r=WorldRect(world);if(fill)Box(r,new Color(color.r,color.g,color.b,.10f));
            Box(new Rect(r.x-2,r.y-2,r.width+4,4),Color.white);Box(new Rect(r.x-2,r.yMax-2,r.width+4,4),Color.white);Box(new Rect(r.x-2,r.y,4,r.height),Color.white);Box(new Rect(r.xMax-2,r.y,4,r.height),Color.white);
            Box(new Rect(r.x,r.y,r.width,3),color);Box(new Rect(r.x,r.yMax-3,r.width,3),color);Box(new Rect(r.x,r.y,3,r.height),color);Box(new Rect(r.xMax-3,r.y,3,r.height),color);
        }
        private void DrawSprite(Sprite sprite,Rect rectangle,Color color,bool fit=false,bool mirror=false)
        {
            if(sprite==null)return;var texture=sprite.texture;var r=sprite.rect;if(fit){float ratio=Mathf.Min(rectangle.width/r.width,rectangle.height/r.height);var size=new Vector2(r.width,r.height)*ratio;rectangle=new Rect(rectangle.center-size*.5f,size);}GUI.color=color;
            GUI.DrawTextureWithTexCoords(rectangle,texture,new Rect((mirror?r.xMax:r.x)/texture.width,r.y/texture.height,(mirror?-r.width:r.width)/texture.width,r.height/texture.height),true);GUI.color=Color.white;
        }
        private void DrawTrapHints()
        {
            if(Camera.main==null||game.Arena==null)return;
            foreach(var actor in game.Arena.Traps.Actors)if(actor!=null&&actor is BlackHoleTrap)
                Outline(new Rect(TrapPlacementService.CollisionBounds(actor.Definition,actor.transform.position).center-actor.Definition.influenceSize*.5f,actor.Definition.influenceSize),new Color(.65f,.35f,.9f,.28f),false);
            var nearest=game.Arena.Traps.NearestManual(game.Arena.Runner.Center);if(nearest==null)return;
            Outline(TrapPlacementService.BoundsFor(nearest.Definition,nearest.transform.position,false,nearest.Facing),accent,false);
            var p=WorldRect(new Rect(nearest.ControlPoint+Vector2.up*2,Vector2.zero));
            var label=new Rect(p.x-95,p.y-28,190,49);Box(label,new Color(.97f,.95f,.87f,.86f));
            HudLabel(label,nearest.name+" / "+ManualKey()+"\n"+nearest.ControlStatus,14,p2Ink);
        }
    }
}
