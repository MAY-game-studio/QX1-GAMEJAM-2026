using System;
using System.Collections.Generic;
using UnityEngine;
namespace Prison.Runtime
{
    [Serializable]public sealed class HelpPage
    {
        public string title,subtitle,leftTitle,leftBody,rightTitle,rightBody,dinosaurLine,pencilLine,aside,illustration;
    }
    [Serializable]public sealed class HelpDocument {public HelpPage[] pages;}

    public sealed class NotebookHelpMenu:IDisposable
    {
        public bool IsOpen{get;private set;}
        public bool IsTutorial{get;private set;}
        public event Action<bool> Completed;
        public int PageIndex{get;private set;}
        public int PageCount{get{EnsureContent();return document.pages.Length;}}
        public bool HandledInputThisFrame=>handledFrame==Time.frameCount;
        private int sampledFrame=-1,handledFrame=-1;
        private HelpDocument document;
        private Texture2D paper,circle;
        private Font font;
        private readonly Dictionary<string,Texture2D> illustrations=new Dictionary<string,Texture2D>();
        private readonly Color ink=new Color(.24f,.27f,.23f),red=new Color(.60f,.25f,.22f),green=new Color(.25f,.49f,.38f),cream=new Color(.98f,.96f,.87f);
        public void Open(bool tutorial=false){EnsureContent();PageIndex=0;IsTutorial=tutorial;IsOpen=true;GameAudio.Dialogue();}
        public void Close(){IsOpen=false;IsTutorial=false;}
        public void Previous(){if(IsOpen&&PageIndex>0){PageIndex--;GameAudio.Play(SoundCue.Page);GameAudio.Dialogue();}}
        public void Next(){if(!IsOpen)return;GameAudio.Play(SoundCue.Page);GameAudio.Dialogue();if(PageIndex+1<PageCount)PageIndex++;else {bool tutorial=IsTutorial;Close();Completed?.Invoke(tutorial);}}
        public void HandleKeyboard()
        {
            if(!IsOpen||sampledFrame==Time.frameCount)return;sampledFrame=Time.frameCount;
            if(Input.GetKeyDown(KeyCode.Escape)){handledFrame=Time.frameCount;Close();}
            else if(Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow)){handledFrame=Time.frameCount;Previous();}
            else if(Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.J)||Input.GetKeyDown(KeyCode.Space)){handledFrame=Time.frameCount;Next();}
        }
        public string Resolve(string text,GameConfig config)
        {
            return (text??"").Replace("{BuildSeconds}",config.buildDuration.ToString("0"))
                .Replace("{TapeCost}",config.correctionTapeCost.ToString()).Replace("{RefreshCost}",config.refreshCost.ToString())
                .Replace("{GoalScore}",config.goalScore.ToString()).Replace("{RoundIncome}",config.roundIncome.ToString());
        }
        private void EnsureContent()
        {
            if(document!=null)return;var file=Resources.Load<TextAsset>("Menu/HelpPages");
            if(file!=null)document=JsonUtility.FromJson<HelpDocument>(file.text);
            if(document==null||document.pages==null||document.pages.Length==0)
                document=new HelpDocument{pages=new[]{new HelpPage{title="游戏帮助",subtitle="两位玩家轮流扮演角色方与陷阱方。",leftTitle="P1",leftBody="WASD 操作\nJ 确认 / 激活",rightTitle="P2",rightBody="方向键操作\n空格 确认 / 激活",dinosaurLine="去吃曲奇吧！",pencilLine="这页还在写呢。",aside="一起翻页吧！"}}};
        }
        private void EnsureArt()
        {
            if(circle!=null)return;paper=(Resources.Load<Texture2D>("ArtPack/Menu/Front")??Resources.Load<Texture2D>("Menu/NotebookFront"));const int size=128;
            circle=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Help UI circle",hideFlags=HideFlags.HideAndDontSave};var colors=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){float radius=new Vector2(x+.5f-size*.5f,y+.5f-size*.5f).magnitude/(size*.5f);colors[y*size+x]=new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.96f,.99f,radius)));}
            circle.SetPixels(colors);circle.Apply();
        }
        public void Draw(GameBootstrap game,Font menuFont)
        {
            EnsureContent();EnsureArt();font=menuFont;var page=document.pages[PageIndex];
            Fill(new Rect(0,0,1280,720),new Color(.79f,.77f,.70f));
            if(paper!=null)GUI.DrawTexture(new Rect(0,0,1280,720),paper,ScaleMode.StretchToFill);
            var sheet=new Rect(224,84,744,400);Fill(new Rect(232,94,744,400),new Color(.2f,.17f,.12f,.15f));Fill(sheet,cream);Border(sheet,red,2);
            // The content area can later display a Resources image, retaining navigation and character callouts.
            Label(new Rect(266,103,660,40),page.title,30,red);
            Label(new Rect(266,150,660,42),Resolve(page.subtitle,game.Config),18,ink);
            var image=Illustration(page.illustration);
            if(image!=null)GUI.DrawTexture(new Rect(264,203,664,200),image,ScaleMode.ScaleToFit,true);
            else
            {
                ContentCard(new Rect(264,205,320,196),page.leftTitle,Resolve(page.leftBody,game.Config),green);
                ContentCard(new Rect(604,205,324,196),page.rightTitle,Resolve(page.rightBody,game.Config),red);
            }
            if(PageIndex>0&&Button(new Rect(250,434,116,30),"← 上一页"))Previous();
            if(TriangleButton(new Rect(552,413,88,58),PageIndex==PageCount-1?(IsTutorial?"进入游戏":"完成"):"下一页"))Next();
            Label(new Rect(795,436,142,28),(PageIndex+1)+" / "+PageCount,16,ink);
            if(Button(new Rect(38,30,165,42),"← 返回主菜单"))Close();
            DrawPencil(new Rect(1040,126,52,294));
            Portrait(new Rect(75,523,166,166),true);Portrait(new Rect(935,545,162,162),false);
            Speech(new Rect(264,560,187,94),Resolve(page.dinosaurLine,game.Config),green);
            Speech(new Rect(746,509,180,108),Resolve(page.pencilLine,game.Config),red);
            Speech(new Rect(1037,489,183,58),Resolve(page.aside,game.Config),red);
            Label(new Rect(375,680,530,24),"A / D 或 ← / → 翻页  ·  J / 空格 下一页  ·  Esc 返回",14,ink);
        }
        private Texture2D Illustration(string path)
        {if(string.IsNullOrWhiteSpace(path))return null;if(!illustrations.TryGetValue(path,out var art)){art=Resources.Load<Texture2D>(path);illustrations[path]=art;}return art;}
        private void ContentCard(Rect r,string title,string body,Color accent)
        {
            Fill(new Rect(r.x+3,r.y+4,r.width,r.height),new Color(0,0,0,.07f));Fill(r,new Color(.95f,.93f,.83f));
            Line(new Vector2(r.x+15,r.y+46),new Vector2(r.xMax-15,r.y+46),accent,1);
            Label(new Rect(r.x+16,r.y+8,r.width-32,33),title,23,accent);
            var content=new Rect(r.x+18,r.y+58,r.width-36,r.height-70);var style=Style(19,ink,TextAnchor.UpperLeft);
            while(style.fontSize>14&&style.CalcHeight(new GUIContent(body),content.width)>content.height)style.fontSize--;
            GUI.Label(content,body,style);
        }
        private void Portrait(Rect r,bool dinosaur)
        {
            if(PackArt.Draw(dinosaur?"UI/RunnerAvatar":"UI/TrapperAvatar",r))return;
            var color=dinosaur?green:red;Oval(r,color);Oval(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),cream);
            var center=new Vector2(r.center.x,r.y+59);
            if(dinosaur)
            {
                Oval(new Rect(center.x-36,center.y-22,68,52),new Color(.65f,.80f,.48f));Oval(new Rect(center.x-17,center.y-39,60,44),new Color(.65f,.80f,.48f));
                Oval(new Rect(center.x+17,center.y-29,5,5),ink);Line(center+new Vector2(23,-4),center+new Vector2(39,-6),ink,2);
                Line(center+new Vector2(-26,18),center+new Vector2(-49,-3),green,8);Line(center+new Vector2(-13,22),center+new Vector2(-20,34),green,8);
            }
            else
            {
                Fill(new Rect(center.x-20,center.y-31,40,59),new Color(.90f,.73f,.36f));Border(new Rect(center.x-20,center.y-31,40,59),ink,2);
                Line(center+new Vector2(-20,28),center+new Vector2(0,44),ink,2);Line(center+new Vector2(20,28),center+new Vector2(0,44),ink,2);
                Line(center+new Vector2(-13,-5),center+new Vector2(-3,0),ink,3);Line(center+new Vector2(13,-5),center+new Vector2(3,0),ink,3);
            }
            Label(new Rect(r.x,r.yMax-47,r.width,32),dinosaur?"小恐龙":"邪恶铅笔头",20,color);
        }
        private void DrawPencil(Rect r)
        {
            if(PackArt.Draw("Menu/PencilGreen",r))return;
            Fill(new Rect(r.x+5,r.y+8,r.width,r.height-36),new Color(0,0,0,.12f));Fill(new Rect(r.x,r.y,r.width,r.height-40),new Color(.91f,.77f,.43f));Border(new Rect(r.x,r.y,r.width,r.height-40),ink,2);
            Fill(new Rect(r.x+2,r.y+2,r.width-4,25),new Color(.86f,.57f,.58f));Fill(new Rect(r.x+2,r.y+27,r.width-4,12),new Color(.69f,.69f,.64f));
            Line(new Vector2(r.x,r.yMax-40),new Vector2(r.center.x,r.yMax),ink,2);Line(new Vector2(r.xMax,r.yMax-40),new Vector2(r.center.x,r.yMax),ink,2);
            Line(new Vector2(r.x+14,r.y+40),new Vector2(r.x+14,r.yMax-40),cream,2);Label(new Rect(r.x+5,r.y+93,r.width-10,90),"铅\n笔",24,ink);
        }
        private void Speech(Rect r,string text,Color color)
        {if(PackArt.Draw("UI/Speech1",r,null,false)){Label(new Rect(r.x+15,r.y+9,r.width-30,r.height-18),text,17,color);return;}Oval(new Rect(r.x+2,r.y+3,r.width,r.height),new Color(.2f,.17f,.12f,.12f));Oval(r,color);Oval(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),cream);Label(new Rect(r.x+15,r.y+9,r.width-30,r.height-18),text,17,color);}
        private bool Button(Rect r,string text)
        {bool clicked=GUI.Button(r,"",GUIStyle.none);if(clicked)GameAudio.Play(SoundCue.Click);Fill(r,r.Contains(Event.current.mousePosition)?new Color(.98f,.91f,.69f):cream);Border(r,red,1);Label(r,text,18,red);return clicked;}
        private bool TriangleButton(Rect r,string label)
        {
            bool clicked=GUI.Button(r,"",GUIStyle.none);if(clicked)GameAudio.Play(SoundCue.Click);if(PackArt.Draw("UI/Next",r)){Label(new Rect(r.x-10,r.yMax-10,r.width+20,25),label,15,red);return clicked;}Vector2 a=new Vector2(r.center.x,r.y),b=new Vector2(r.x,r.yMax),c=new Vector2(r.xMax,r.yMax);
            if(r.Contains(Event.current.mousePosition))Fill(new Rect(r.center.x-28,r.y+27,56,26),new Color(.98f,.91f,.69f));
            Line(a,b,red,2);Line(b,c,red,2);Line(c,a,red,2);Label(new Rect(r.x,r.y+27,r.width,28),label,17,red);return clicked;
        }
        private GUIStyle Style(int size,Color color,TextAnchor align)=>new GUIStyle(GUI.skin.label){font=font,fontSize=size,wordWrap=true,alignment=align,normal={textColor=color}};
        private void Label(Rect r,string text,int size,Color color){GUI.Label(r,text??"",Style(size,color,TextAnchor.MiddleCenter));}
        private void Oval(Rect r,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,circle);GUI.color=old;}
        private static void Fill(Rect r,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        private static void Border(Rect r,Color c,float w){Fill(new Rect(r.x,r.y,r.width,w),c);Fill(new Rect(r.x,r.yMax-w,r.width,w),c);Fill(new Rect(r.x,r.y,w,r.height),c);Fill(new Rect(r.xMax-w,r.y,w,r.height),c);}
        private static void Line(Vector2 a,Vector2 b,Color color,float width){var old=GUI.matrix;GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);Fill(new Rect(a.x,a.y,(b-a).magnitude,width),color);GUI.matrix=old;}
        public void Dispose(){if(circle!=null)UnityEngine.Object.Destroy(circle);}
    }
}
