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
            font=menuFont;var result=game.Session.LastResult.Value;int winner=game.MatchFinished?game.MatchWinner:result.Winner;bool runnerWon=winner==result.Runner;Color color=game.MatchFinished?(winner==1?red:winner==2?new Color(.25f,.38f,.6f):ink):runnerWon?green:red;
            var paper=(Resources.Load<Texture2D>("ArtPack/Menu/Front")??Resources.Load<Texture2D>("Menu/NotebookFront"));Fill(new Rect(0,0,1280,720),cream);if(paper!=null)GUI.DrawTexture(new Rect(0,0,1280,720),paper,ScaleMode.StretchToFill);
            Label(new Rect(300,46,680,64),game.MatchFinished?"本局结束":"P"+result.Winner+"  本次对局获胜！",42,color);
            Label(new Rect(310,110,660,40),game.MatchFinished?"双方已完成各 6 次角色与陷阱对局":result.Outcome==AttemptOutcome.TimedOut?"时间到，小恐龙未能及时到达曲奇！":runnerWon?"小恐龙吃到曲奇！":"邪恶铅笔头守住了这一页！",24,ink);
            var card=new Rect(344,184,560,390);NotebookUiStyle.Panel(card);
            if(game.MatchFinished)
            {
                if(winner==0)Label(new Rect(400,270,480,160),"本局平局",52,ink);
                else PackArt.Draw(winner==1?"UI/P1MatchWin":"UI/P2MatchWin",new Rect(364,205,552,302));
            }
            else if(PackArt.Draw(runnerWon?"UI/RunnerWin":"UI/TrapperWin",new Rect(400,240,480,270))){}
            else if(runnerWon)
            {
                var view=game.Arena==null?null:game.Arena.Runner.GetComponentInChildren<RunnerAnimationView>();var sprite=view==null?null:view.GetComponent<SpriteRenderer>().sprite;
                if(sprite!=null)DrawSprite(sprite,new Rect(489,249,302,264));
                else Label(new Rect(490,275,300,200),"小恐龙",48,green);
            }
            else DrawPencil(new Rect(565,255,150,262));
            Label(new Rect(404,520,440,35),game.MatchFinished?(winner==0?"双方分数相同":"本局获胜者：P"+winner):"获胜者：P"+winner+" · "+(runnerWon?"角色方":"陷阱方"),27,color);
            PlayerSummary(new Rect(290,585,300,34),game.Match.Player(1));PlayerSummary(new Rect(690,585,300,34),game.Match.Player(2));
            Label(new Rect(340,622,600,29),game.MatchFinished?game.Config.matchRounds+" 回合已结束":"下一场交换身份 · "+Mathf.CeilToInt(game.ResultRemaining)+" 秒后继续",20,ink);
            if(PackArt.Button(game.MatchFinished?"UI/Back":"UI/Continue",new Rect(605,659,70,52),focused:true))game.ContinueAfterResult();
            if(NotebookUiStyle.BackButton(new Rect(1160,30,70,60)))game.Session.ReturnToMenu();
        }
        private void PlayerSummary(Rect r,PartyPlayer player)
        {
            Label(new Rect(r.x,r.y,38,r.height),"P"+player.Id,20,ink);
            PackArt.Draw("UI/Score",new Rect(r.x+44,r.y+3,38,28));PackArt.Number(player.Score,new Rect(r.x+88,r.y,52,r.height));
            NotebookUiStyle.Coins(new Rect(r.x+167,r.y,128,r.height),player.Coins);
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
        private bool Button(Rect r,string text){bool clicked=GUI.Button(r,"",GUIStyle.none);if(clicked)GameAudio.Play(SoundCue.Click);using(ButtonHover.Begin("Result/"+text,r)){Fill(r,cream);Border(r,red,1);Label(r,text,18,red);}return clicked;}
        private void Label(Rect r,string text,int size,Color color){GUI.Label(r,text,NotebookUiStyle.Text(font,size,color));}
        private static void Fill(Rect r,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        private static void Border(Rect r,Color c,float w){Fill(new Rect(r.x,r.y,r.width,w),c);Fill(new Rect(r.x,r.yMax-w,r.width,w),c);Fill(new Rect(r.x,r.y,w,r.height),c);Fill(new Rect(r.xMax-w,r.y,w,r.height),c);}
        private static void Line(Vector2 a,Vector2 b,Color c,float w){var old=GUI.matrix;GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);Fill(new Rect(a.x,a.y,(b-a).magnitude,w),c);GUI.matrix=old;}
    }
}
