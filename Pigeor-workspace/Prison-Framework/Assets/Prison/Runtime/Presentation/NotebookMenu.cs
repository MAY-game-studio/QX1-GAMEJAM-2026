using System;
using System.Collections.Generic;
using UnityEngine;
namespace Prison.Runtime
{
    public sealed class NotebookMenu:IDisposable
    {
        public const float TurnDuration=1.05f;
        public NotebookHelpMenu Help{get;}=new NotebookHelpMenu();
        public bool TutorialCompletedThisLaunch{get;private set;}
        public NotebookMenu(){Help.Completed+=OnHelpCompleted;}
        public void Bind(GameBootstrap bootstrap){game=bootstrap;}
        private void OnHelpCompleted(bool tutorial){if(!tutorial)return;TutorialCompletedThisLaunch=true;game?.OpenRandomSandbox();}
        public void OpenHelp(){if(IsTurning)return;popup=null;Help.Open();}
        public bool IsTurning{get;private set;}
        public float Progress=>IsTurning?Mathf.Clamp01((Time.realtimeSinceStartup-started)/TurnDuration):0;
        private float started,renderedProgress=-1;private string popup;
        private Texture2D front,back;private RenderTexture curl;private Material material;private Mesh mesh;
        private Font font;private GameBootstrap game;

        private readonly Color ink=new Color(.24f,.27f,.23f),red=new Color(.55f,.22f,.19f);
        private Rect foldPaper=new Rect(150,80,1065,590);
        private static readonly Rect Paper=new Rect(150,80,1065,590);
        public void BeginStart(){if(IsTurning||Help.IsOpen||(game!=null&&game.Scenes.IsLoading))return;popup=null;started=Time.realtimeSinceStartup;IsTurning=true;}
        public void Home(){if(IsTurning)return;popup=null;Help.Close();}
        public void Tick(){Help.HandleKeyboard();if(IsTurning&&Progress>=1){IsTurning=false;if(!TutorialCompletedThisLaunch)Help.Open(true);else game?.OpenRandomSandbox();}}
        public void Draw(GameBootstrap bootstrap,Font menuFont)
        {
            game=bootstrap;font=menuFont;Tick();
            if((Help.IsOpen||Help.HandledInputThisFrame)&&Event.current.isKey)Event.current.Use();
            if(Help.IsOpen){Help.Draw(game,font);return;}
            EnsureArt();
            Fill(new Rect(0,0,1280,720),new Color(.76f,.73f,.65f));
            Fill(new Rect(160,91,1065,590),new Color(.35f,.31f,.25f,.18f));
            GUI.DrawTexture(Paper,front,ScaleMode.StretchToFill);
            if(IsTurning){GUI.enabled=false;if(!TutorialCompletedThisLaunch)Help.Draw(game,font);else Label(new Rect(300,280,680,80),"正在翻开随机的一页…",30,ink);GUI.enabled=true;}
            if(IsTurning)
            {
                GUI.DrawTexture(new Rect(0,0,1280,720),RenderFold(Progress),ScaleMode.StretchToFill,true);
                var color=GUI.color;GUI.color=new Color(1,1,1,1-Mathf.Clamp01(Progress/.18f));GUI.enabled=false;HomeContents();GUI.enabled=true;GUI.color=color;
            }
            else{GUI.DrawTexture(new Rect(0,0,1280,720),RenderFold(.012f),ScaleMode.StretchToFill,true);HomeContents();}
            Rings();
            if(popup!=null&&!IsTurning)Popup();
        }
        private void HomeContents()
        {
            Card(new Rect(418,22,480,108),new Color(.96f,.94f,.86f));Label(new Rect(430,36,454,70),"画地为牢",52,red);
            NoteButton(new Rect(325,145,150,105),"设置",-4,()=>popup="设置");
            NoteButton(new Rect(930,175,165,105),"帮助",3,OpenHelp);
            NoteButton(new Rect(600,330,160,125),"制作人员",-2,()=>popup="制作人员");
            NoteButton(new Rect(300,430,135,115),"其他",4,()=>popup="其他");
            NoteButton(new Rect(935,510,225,115),"开始游戏  ↗",-2,BeginStart,true);
        }
        private void Popup()
        {
            Fill(new Rect(0,0,1280,720),new Color(0,0,0,.3f));var r=new Rect(426,230,440,260);Card(r,new Color(.96f,.94f,.86f));Label(new Rect(448,252,396,55),popup,32,red);Label(new Rect(448,322,396,40),"功能预留",22,ink);if(PlainButton(new Rect(546,408,200,50),"返回记事本"))popup=null;
        }
        private void NoteButton(Rect r,string title,float angle,Action action,bool primary=false)
        {
            var old=GUI.matrix;GUIUtility.RotateAroundPivot(angle,r.center);bool hover=r.Contains(Event.current.mousePosition);
            if(GUI.Button(r,"",GUIStyle.none))action();Card(r,primary?new Color(.91f,.86f,.66f):hover?new Color(.98f,.96f,.86f):new Color(.93f,.93f,.83f));Label(r,title,primary?28:24,primary?red:ink);GUI.matrix=old;
        }
        private bool PlainButton(Rect r,string text){bool hit=GUI.Button(r,"",GUIStyle.none);Card(r,new Color(.95f,.93f,.82f));Label(r,text,22,red);return hit;}
        private void Label(Rect r,string text,int size,Color color){GUI.Label(r,text,new GUIStyle(GUI.skin.label){font=font,fontSize=size,alignment=TextAnchor.MiddleCenter,wordWrap=true,normal={textColor=color}});}
        private static void Fill(Rect r,Color color){var old=GUI.color;GUI.color*=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        private void Card(Rect r,Color color){Fill(new Rect(r.x+4,r.y+5,r.width,r.height),new Color(.2f,.18f,.13f,.16f));Fill(r,color);Line(new Vector2(r.x,r.y+2),new Vector2(r.xMax,r.y),ink,2);Line(new Vector2(r.xMax,r.y),new Vector2(r.xMax-1,r.yMax),ink,2);Line(new Vector2(r.xMax,r.yMax),new Vector2(r.x,r.yMax-2),ink,2);Line(new Vector2(r.x,r.yMax),new Vector2(r.x,r.y),ink,2);}
        private static void Line(Vector2 a,Vector2 b,Color color,float width){var matrix=GUI.matrix;GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);Fill(new Rect(a.x,a.y,(b-a).magnitude,width),color);GUI.matrix=matrix;}
        private void Rings(){for(int i=0;i<4;i++){var center=new Vector2(150,154+i*146);for(int n=0;n<36;n++){float a=n*Mathf.PI/18,b=(n+1)*Mathf.PI/18;Line(center+new Vector2(Mathf.Cos(a)*31,Mathf.Sin(a)*24),center+new Vector2(Mathf.Cos(b)*31,Mathf.Sin(b)*24),new Color(.37f,.36f,.31f),5);}}}
        private void EnsureArt(){if(front!=null)return;front=Resources.Load<Texture2D>("Menu/NotebookFront");back=Resources.Load<Texture2D>("Menu/NotebookBack");material=new Material(Resources.Load<Shader>("Menu/NotebookPage")){hideFlags=HideFlags.HideAndDontSave};material.SetTexture("_Front",front);material.SetTexture("_Back",back);mesh=new Mesh{name="Notebook page curl"};curl=new RenderTexture(1280,720,0,RenderTextureFormat.ARGB32);}
        public RenderTexture RenderMapFold(Texture2D image,float progress){EnsureArt();foldPaper=new Rect(0,0,1280,720);material.SetTexture("_Front",image);return RenderFold(progress);}
        public RenderTexture RenderFold(float progress)
        {
            EnsureArt();if(Mathf.Approximately(renderedProgress,progress)&&curl.IsCreated())return curl;renderedProgress=progress;const int nx=64,ny=36;const float radius=46;var vertices=new Vector3[(nx+1)*(ny+1)];var uv=new Vector2[vertices.Length];var colors=new Color[vertices.Length];var frontTriangles=new List<int>();var backTriangles=new List<int>();
            var normal=new Vector2(.8f,.6f);float maximum=Vector2.Dot(foldPaper.max,normal),minimum=Vector2.Dot(foldPaper.min,normal),line=Mathf.Lerp(maximum+3,minimum-240,progress);
            for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++)
            {
                int i=y*(nx+1)+x;var point=new Vector2(foldPaper.x+foldPaper.width*x/nx,foldPaper.y+foldPaper.height*y/ny);float d=Mathf.Max(0,Vector2.Dot(point,normal)-line),angle=Mathf.Min(Mathf.PI,d/radius),mapped=d<Mathf.PI*radius?radius*Mathf.Sin(angle):-(d-Mathf.PI*radius);point+=normal*(mapped-d);
                vertices[i]=new Vector3(point.x,point.y,0);uv[i]=new Vector2((float)x/nx,1-(float)y/ny);float shade=.75f+.25f*Mathf.Abs(Mathf.Cos(angle));colors[i]=new Color(shade,shade,shade,.5f+.5f*Mathf.Cos(angle));
            }
            for(int y=0;y<ny;y++)for(int x=0;x<nx;x++){int a=y*(nx+1)+x,b=a+1,c=a+nx+1,d=c+1;var list=colors[a].a<.5f?backTriangles:frontTriangles;list.AddRange(new[]{a,c,b,b,c,d});}
            mesh.Clear();mesh.vertices=vertices;mesh.uv=uv;mesh.colors=colors;mesh.subMeshCount=2;mesh.SetTriangles(frontTriangles,0);mesh.SetTriangles(backTriangles,1);
            var previous=RenderTexture.active;Graphics.SetRenderTarget(curl);GL.Clear(true,true,Color.clear);GL.PushMatrix();GL.LoadPixelMatrix(0,1280,720,0);GL.modelview=Matrix4x4.identity;
            material.SetVector("_Offset",new Vector4(8,12,0,0));material.SetFloat("_Shadow",1);material.SetPass(0);Graphics.DrawMeshNow(mesh,Matrix4x4.Translate(new Vector3(8,12,0)),0);Graphics.DrawMeshNow(mesh,Matrix4x4.Translate(new Vector3(8,12,0)),1);
            material.SetVector("_Offset",Vector4.zero);material.SetFloat("_Shadow",0);material.SetPass(0);Graphics.DrawMeshNow(mesh,Matrix4x4.identity,0);Graphics.DrawMeshNow(mesh,Matrix4x4.identity,1);GL.PopMatrix();RenderTexture.active=previous;return curl;
        }
        public void Dispose(){Help.Completed-=OnHelpCompleted;Help.Dispose();if(material!=null)UnityEngine.Object.Destroy(material);if(mesh!=null)UnityEngine.Object.Destroy(mesh);if(curl!=null){curl.Release();UnityEngine.Object.Destroy(curl);}}
    }
}
