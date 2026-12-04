using Prison.Core;
using UnityEngine;
namespace Prison.Runtime
{
    public sealed class NotebookResultMenu
    {
        private Font font;
        private readonly Color ink=new Color(.24f,.27f,.23f),red=new Color(.60f,.25f,.22f),green=new Color(.25f,.49f,.38f),cream=new Color(.98f,.96f,.87f);
        public void Draw(GameBootstrap game,Font menuFont)
        {
            font=menuFont;var result=game.Session.LastResult.Value;int winner=game.MatchFinished?(game.Match.Player(1).Score==game.Match.Player(2).Score?0:game.Match.Player(1).Score>game.Match.Player(2).Score?1:2):result.Winner;bool runnerWon=winner==result.Runner;Color color=runnerWon?green:red;
            var paper=(Resources.Load<Texture2D>("ArtPack/Menu/Front")??Resources.Load<Texture2D>("Menu/NotebookFront"));Fill(new Rect(0,0,1280,720),cream);if(paper!=null)GUI.DrawTexture(new Rect(0,0,1280,720),paper,ScaleMode.StretchToFill);
            Border(new Rect(14,9,1252,702),red,2);
            Label(new Rect(300,46,680,64),game.MatchFinished?(game.Match.Player(1).Score==game.Match.Player(2).Score?"本局平局！":"P"+(game.Match.Player(1).Score>game.Match.Player(2).Score?1:2)+"  本局获胜！"):"P"+result.Winner+"  本次对局获胜！",42,color);
            Label(new Rect(310,110,660,40),game.MatchFinished?"双方已完成各 6 次角色与陷阱对局":runnerWon?"小恐龙吃到曲奇！":"邪恶铅笔头守住了这一页！",24,ink);
            var card=new Rect(344,184,560,390);Fill(new Rect(card.x+7,card.y+9,card.width,card.height),new Color(0,0,0,.10f));Fill(card,cream);Border(card,red,2);
            Platform(new Rect(714,200,250,31));Platform(new Rect(122,464,290,31));
            for(int side=-1;side<=1;side+=2)for(int i=0;i<3;i++)
            {var a=new Vector2(640+side*(174+i*4),320+i*35);var b=a+new Vector2(side*(80+i*7),-40+i*30);Line(a,b,color,3);}
            if(PackArt.Draw(runnerWon?"UI/RunnerWin":"UI/TrapperWin",new Rect(400,240,480,270))){}
            else if(runnerWon)
            {
                var view=game.Arena==null?null:game.Arena.Runner.GetComponentInChildren<RunnerAnimationView>();var sprite=view==null?null:view.GetComponent<SpriteRenderer>().sprite;
                if(sprite!=null)DrawSprite(sprite,new Rect(489,249,302,264));
                else Label(new Rect(490,275,300,200),"小恐龙",48,green);
            }
            else DrawPencil(new Rect(565,255,150,262));
            Label(new Rect(404,520,440,35),game.MatchFinished?(winner==0?"双方分数相同":"本局获胜者：P"+winner):"获胜者：P"+winner+" · "+(runnerWon?"角色方":"陷阱方"),27,color);
            var p1=game.Match.Player(1);var p2=game.Match.Player(2);
            Label(new Rect(260,585,760,30),"P1  "+p1.Score+" 分 / "+p1.Coins+" 金币       P2  "+p2.Score+" 分 / "+p2.Coins+" 金币",20,ink);
            Label(new Rect(340,622,600,29),game.MatchFinished?game.Config.matchRounds+" 回合已结束 · J / 空格返回主菜单":"下一场交换身份 · "+Mathf.CeilToInt(game.ResultRemaining)+" 秒后继续",20,ink);
            if(Button(new Rect(510,661,260,37),game.MatchFinished?"J / 空格 · 返回主菜单":"J / 空格 · 继续"))game.ContinueAfterResult();
            if(Button(new Rect(1040,39,195,39),"返回主菜单"))game.Session.ReturnToMenu();
        }
        private void Platform(Rect r){Fill(new Rect(r.x+4,r.y+5,r.width,r.height),new Color(0,0,0,.12f));Fill(r,new Color(.66f,.48f,.32f));Border(r,ink,2);Line(new Vector2(r.x+7,r.y+11),new Vector2(r.xMax-6,r.y+9),new Color(.41f,.29f,.22f),2);}
        private void DrawPencil(Rect r)
        {
            Fill(new Rect(r.x,r.y,r.width,r.height-55),new Color(.91f,.77f,.43f));Border(new Rect(r.x,r.y,r.width,r.height-55),ink,3);
            Fill(new Rect(r.x+3,r.y+3,r.width-6,40),new Color(.86f,.57f,.58f));Fill(new Rect(r.x+3,r.y+43,r.width-6,16),new Color(.69f,.69f,.64f));
            Line(new Vector2(r.x,r.yMax-55),new Vector2(r.center.x,r.yMax),ink,3);Line(new Vector2(r.xMax,r.yMax-55),new Vector2(r.center.x,r.yMax),ink,3);
            Line(new Vector2(r.x+29,r.y+93),new Vector2(r.x+61,r.y+110),ink,5);Line(new Vector2(r.xMax-29,r.y+93),new Vector2(r.xMax-61,r.y+110),ink,5);
            Line(new Vector2(r.x+49,r.y+155),new Vector2(r.center.x,r.y+169),ink,4);Line(new Vector2(r.center.x,r.y+169),new Vector2(r.xMax-49,r.y+155),ink,4);
        }
        private void DrawSprite(Sprite sprite,Rect r)
        {var s=sprite.rect;float scale=Mathf.Min(r.width/s.width,r.height/s.height);var size=new Vector2(s.width,s.height)*scale;GUI.DrawTextureWithTexCoords(new Rect(r.center-size*.5f,size),sprite.texture,new Rect(s.x/sprite.texture.width,s.y/sprite.texture.height,s.width/sprite.texture.width,s.height/sprite.texture.height),true);}
        private bool Button(Rect r,string text){bool clicked=GUI.Button(r,"",GUIStyle.none);if(clicked)GameAudio.Play(SoundCue.Click);Fill(r,r.Contains(Event.current.mousePosition)?new Color(.98f,.91f,.69f):cream);Border(r,red,1);Label(r,text,18,red);return clicked;}
        private void Label(Rect r,string text,int size,Color color){GUI.Label(r,text,new GUIStyle(GUI.skin.label){font=font,fontSize=size,alignment=TextAnchor.MiddleCenter,wordWrap=true,normal={textColor=color}});}
        private static void Fill(Rect r,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        private static void Border(Rect r,Color c,float w){Fill(new Rect(r.x,r.y,r.width,w),c);Fill(new Rect(r.x,r.yMax-w,r.width,w),c);Fill(new Rect(r.x,r.y,w,r.height),c);Fill(new Rect(r.xMax-w,r.y,w,r.height),c);}
        private static void Line(Vector2 a,Vector2 b,Color c,float w){var old=GUI.matrix;GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);Fill(new Rect(a.x,a.y,(b-a).magnitude,w),c);GUI.matrix=old;}
    }
}
