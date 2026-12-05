using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
namespace Prison.Runtime
{
    [Serializable]public sealed class HelpPage
    {
        public string title,subtitle,leftTitle,leftBody,rightTitle,rightBody,dinosaurLine,pencilLine,aside,illustration;
        public bool keyPrompts;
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
        public bool IsTyping=>IsOpen&&VisibleCharacters<totalCharacters;
        public float TypingProgress=>totalCharacters==0?1:VisibleCharacters/(float)totalCharacters;
        private const float CharactersPerSecond=32;
        private enum HelpText {Title,Subtitle,LeftTitle,LeftBody,RightTitle,RightBody,Aside,Dinosaur,Pencil}
        private sealed class TextBlock
        {
            public readonly string Full;
            public readonly int Start;
            public readonly int[] Characters;
            private int cachedCount=-1;
            private string cachedText;
            public TextBlock(string text,int start){Full=text??"";Start=start;Characters=StringInfo.ParseCombiningCharacters(Full);}
            public string Reveal(int pageCharacters)
            {
                int count=Mathf.Clamp(pageCharacters-Start,0,Characters.Length);
                if(count==Characters.Length)return Full;
                if(count!=cachedCount)
                {
                    cachedCount=count;int end=Characters[count];
                    // Transparent trailing text keeps wrapping and centered labels in their final positions.
                    cachedText=Full.Substring(0,end)+"<color=#00000000>"+Full.Substring(end)+"</color>";
                }
                return cachedText;
            }
        }
        private readonly Dictionary<HelpText,TextBlock> textBlocks=new Dictionary<HelpText,TextBlock>();
        private GameConfig textConfig;
        private int preparedPage=-1,totalCharacters;
        private float typingStarted;
        private bool textCompleted;
        private int VisibleCharacters=>!IsOpen||textCompleted?totalCharacters:Mathf.Clamp(Mathf.FloorToInt((Time.realtimeSinceStartup-typingStarted)*CharactersPerSecond),0,totalCharacters);
        private int sampledFrame=-1,handledFrame=-1;
        private HelpDocument document;
        private Texture2D paper;
        private Font font;
        private readonly Dictionary<string,Texture2D> illustrations=new Dictionary<string,Texture2D>();
        private readonly Color ink=new Color(.24f,.27f,.23f),red=new Color(.60f,.25f,.22f),green=new Color(.25f,.49f,.38f);
        public void Open(bool tutorial=false,GameConfig config=null){EnsureContent();PageIndex=0;IsTutorial=tutorial;IsOpen=true;textConfig=config;StartPage();}
        public void Close(){IsOpen=false;IsTutorial=false;}
        public void CompleteText(){if(IsOpen)textCompleted=true;}
        public void Previous(){if(IsOpen&&PageIndex>0){PageIndex--;GameAudio.Play(SoundCue.Page);StartPage();}}
        public void Next()
        {
            if(!IsOpen)return;
            if(IsTyping){CompleteText();return;}
            GameAudio.Play(SoundCue.Page);
            if(PageIndex+1<PageCount){PageIndex++;StartPage();}
            else {bool tutorial=IsTutorial;Close();Completed?.Invoke(tutorial);}
        }
        private void StartPage()
        {
            preparedPage=-1;EnsurePageText(textConfig);typingStarted=Time.realtimeSinceStartup;textCompleted=false;
            GameAudio.Dialogue(()=>IsTyping);
        }
        private void EnsurePageText(GameConfig config)
        {
            if(preparedPage==PageIndex&&textConfig==config)return;
            preparedPage=PageIndex;textConfig=config;textBlocks.Clear();totalCharacters=0;
            var page=document.pages[PageIndex];
            Add(HelpText.Title,page.title);Add(HelpText.Subtitle,page.subtitle);
            Add(HelpText.LeftTitle,page.leftTitle);Add(HelpText.LeftBody,page.leftBody);
            Add(HelpText.RightTitle,page.rightTitle);Add(HelpText.RightBody,page.rightBody);
            Add(HelpText.Aside,page.aside);Add(HelpText.Dinosaur,page.dinosaurLine);Add(HelpText.Pencil,page.pencilLine);
        }
        private void Add(HelpText key,string text)
        {
            var block=new TextBlock(textConfig==null?text:Resolve(text,textConfig),totalCharacters);
            textBlocks.Add(key,block);totalCharacters+=block.Characters.Length;
        }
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
        private void EnsureArt(){if(paper==null)paper=Resources.Load<Texture2D>("ArtPack/Menu/Front")??Resources.Load<Texture2D>("Menu/NotebookFront");}
        public void Draw(GameBootstrap game,Font menuFont)
        {
            EnsureContent();EnsureArt();EnsurePageText(game.Config);font=menuFont;var page=document.pages[PageIndex];
            Fill(new Rect(0,0,1280,720),new Color(.79f,.77f,.70f));
            if(paper!=null)GUI.DrawTexture(new Rect(0,0,1280,720),paper,ScaleMode.StretchToFill);
            // Keep teaching on the upper sheet, leaving the lower corners for the speakers.
            NotebookUiStyle.Panel(new Rect(224,32,816,474));
            TypedLabel(new Rect(270,53,724,44),HelpText.Title,30,red);
            TypedLabel(new Rect(270,104,724,44),HelpText.Subtitle,18,ink);
            var image=Illustration(page.illustration);
            if(image!=null)GUI.DrawTexture(new Rect(270,164,724,216),image,ScaleMode.ScaleToFit,true);
            else
            {
                ContentCard(new Rect(260,162,354,218),HelpText.LeftTitle,HelpText.LeftBody,green,page.keyPrompts?"UI/ConfirmJ":null);
                ContentCard(new Rect(650,162,354,218),HelpText.RightTitle,HelpText.RightBody,red,page.keyPrompts?"UI/ConfirmSpace":null);
            }
            TypedLabel(new Rect(270,383,724,26),HelpText.Aside,16,ink);
            if(PageIndex>0&&Button(new Rect(282,414,116,30),"← 上一页"))Previous();
            if(NextButton(new Rect(586,414,72,50),IsTyping?"显示全部":PageIndex==PageCount-1?(IsTutorial?"进入游戏":"完成"):"下一页"))Next();
            Label(new Rect(921,35,80,26),(PageIndex+1)+" / "+PageCount,16,ink);
            if(NotebookUiStyle.BackButton(new Rect(38,30,68,56)))Close();
            Portrait(new Rect(72,519,190,180),true);Portrait(new Rect(1018,510,187,184),false);
            Speech(new Rect(271,460,341,260),HelpText.Dinosaur,true);
            Speech(new Rect(675,407,359,271),HelpText.Pencil,false);
        }
        private Texture2D Illustration(string path)
        {if(string.IsNullOrWhiteSpace(path))return null;if(!illustrations.TryGetValue(path,out var art)){art=Resources.Load<Texture2D>(path);illustrations[path]=art;}return art;}
        private void ContentCard(Rect r,HelpText title,HelpText body,Color accent,string keyPrompt)
        {
            TypedLabel(new Rect(r.x,r.y,r.width,34),title,23,accent);
            var content=new Rect(r.x+8,r.y+42,r.width-16,keyPrompt==null?r.height-42:76);var style=Style(19,ink,TextAnchor.UpperLeft);
            while(style.fontSize>14&&style.CalcHeight(new GUIContent(textBlocks[body].Full),content.width)>content.height)style.fontSize--;
            style.richText=true;GUI.Label(content,textBlocks[body].Reveal(VisibleCharacters),style);
            if(keyPrompt!=null)PackArt.Draw(keyPrompt,new Rect(r.center.x-100,r.y+122,200,96));
        }
        private void Portrait(Rect r,bool dinosaur){PackArt.Draw(dinosaur?"UI/RunnerAvatar":"UI/TrapperAvatar",r);}
        private void Speech(Rect r,HelpText text,bool dinosaur)
        {
            if(string.IsNullOrWhiteSpace(textBlocks[text].Full))return;
            PackArt.Draw(dinosaur?"UI/Speech1":"UI/Speech2",r,null,false);
            TypedLabel(new Rect(r.x+38,r.y+36,r.width-76,r.height-108),text,21,dinosaur?green:red);
        }
        private bool Button(Rect r,string text)
        {bool clicked=GUI.Button(r,"",GUIStyle.none);if(clicked)GameAudio.Play(SoundCue.Click);using(ButtonHover.Begin("Help/"+text,r))Label(r,text,18,red);return clicked;}
        private bool NextButton(Rect r,string label)
        {bool clicked=GUI.Button(r,"",GUIStyle.none);if(clicked)GameAudio.Play(SoundCue.Click);using(ButtonHover.Begin("Help/Next",r)){PackArt.Draw("UI/Next",r);Label(new Rect(r.x-10,r.yMax+3,r.width+20,22),label,15,red);}return clicked;}
        private GUIStyle Style(int size,Color color,TextAnchor align)=>NotebookUiStyle.Text(font,size,color,align);
        private void TypedLabel(Rect r,HelpText text,int size,Color color)
        {var style=Style(size,color,TextAnchor.MiddleCenter);style.richText=true;GUI.Label(r,textBlocks[text].Reveal(VisibleCharacters),style);}
        private void Label(Rect r,string text,int size,Color color){GUI.Label(r,text??"",Style(size,color,TextAnchor.MiddleCenter));}
        private static void Fill(Rect r,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        public void Dispose(){Close();}
    }
}
