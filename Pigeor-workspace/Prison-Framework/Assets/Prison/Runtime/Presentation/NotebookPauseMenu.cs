using System;
using UnityEngine;
namespace Prison.Runtime
{
    public sealed class NotebookPauseMenu:IDisposable
    {
        public bool VolumeOpen{get;private set;}
        private bool dirty;
        private Texture2D circle,paper;
        private Font font;
        private readonly Color ink=new Color(.25f,.28f,.23f),accent=new Color(.55f,.22f,.19f);
        public void Prepare(){EnsureArt();}
        public void ToggleVolume(){VolumeOpen=!VolumeOpen;}
        public void SetVolume(GameBootstrap game,float value)
        {
            value=float.IsNaN(value)?1:Mathf.Clamp01(value);
            if(Mathf.Approximately(game.Settings.masterVolume,value)&&!game.Settings.muted)return;
            game.Settings.masterVolume=value;if(value>0)game.Settings.muted=false;game.ApplySettings();dirty=true;
        }
        public void Close(GameBootstrap game){if(dirty&&game!=null){game.SaveSettings();dirty=false;}VolumeOpen=false;}
        public void Continue(GameBootstrap game){Close(game);game.Session.TogglePause();}
        public void ReturnToMenu(GameBootstrap game){Close(game);game.Session.ReturnToMenu();}
        public void Draw(GameBootstrap game,Font menuFont)
        {
            font=menuFont;EnsureArt();Fill(new Rect(0,0,1280,720),new Color(.05f,.06f,.045f,.58f));
            var panel=new Rect(280,160,720,420);Fill(new Rect(panel.x+8,panel.y+10,panel.width,panel.height),new Color(0,0,0,.19f));GUI.DrawTexture(panel,paper,ScaleMode.StretchToFill);
            Border(panel,ink,2);
            Disc(new Vector2(640,224),49,new Color(.94f,.91f,.79f));if(!PackArt.Draw("UI/Pause",new Rect(601,185,78,78)))Label(new Rect(591,200,98,48),"暂停",29,accent);
            if(VolumeOpen)
            {
                Label(new Rect(430,284,420,35),"总音量  "+Mathf.RoundToInt(game.Settings.masterVolume*100)+"%"+(game.Settings.muted?"（静音）":""),22,ink);
                SetVolume(game,GUI.HorizontalSlider(new Rect(454,329,372,24),game.Settings.masterVolume,0,1));
                Label(new Rect(418,353,444,24),"拖动调节 · 0% 静音",15,ink);
            }
            if(CircleButton(new Vector2(410,454),76,"音量",VolumeOpen))ToggleVolume();
            if(CircleButton(new Vector2(640,454),76,"继续",false))Continue(game);
            if(CircleButton(new Vector2(870,454),76,"返回主界面",false))ReturnToMenu(game);
            Label(new Rect(460,541,360,25),"Esc 继续游戏",15,ink);
            if(dirty&&(Event.current.rawType==EventType.MouseUp||Event.current.rawType==EventType.KeyUp)){game.SaveSettings();dirty=false;}
        }
        private void EnsureArt()
        {
            if(circle!=null)return;paper=(Resources.Load<Texture2D>("ArtPack/Menu/Front")??Resources.Load<Texture2D>("Menu/NotebookFront"));const int size=256;circle=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Pause circle",hideFlags=HideFlags.HideAndDontSave};var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {float px=(x+.5f-size*.5f)/size*2,py=(y+.5f-size*.5f)/size*2;float angle=Mathf.Atan2(py,px),distance=Mathf.Sqrt(px*px+py*py);float edge=.965f+.006f*Mathf.Sin(angle*5)+.004f*Mathf.Cos(angle*9);float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(edge-.012f,edge+.004f,distance));float outline=Mathf.SmoothStep(0,1,Mathf.InverseLerp(edge-.043f,edge-.032f,distance));var c=Color.Lerp(Color.white,ink,outline);c.a=alpha;pixels[y*size+x]=c;}
            circle.SetPixels(pixels);circle.Apply();
        }
        private void Disc(Vector2 center,float radius,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(new Rect(center.x-radius,center.y-radius,radius*2,radius*2),circle);GUI.color=old;}
        private bool CircleButton(Vector2 center,float radius,string text,bool selected)
        {
            var r=new Rect(center.x-radius,center.y-radius,radius*2,radius*2);bool inside=(Event.current.mousePosition-center).sqrMagnitude<=radius*radius;
            bool click=GUI.Button(r,"",GUIStyle.none)&&inside;if(click)GameAudio.Play(SoundCue.Click);Disc(center,radius,selected?new Color(.91f,.85f,.64f):inside?new Color(.98f,.94f,.78f):new Color(.96f,.94f,.85f));string image=text=="音量"?"Volume":text=="继续"?"Continue":"Exit";PackArt.Draw("UI/"+image,new Rect(r.x+22,r.y+10,r.width-44,r.height-40));Label(new Rect(r.x,r.yMax-30,r.width,27),text,18,accent);return click;
        }
        private void Label(Rect r,string text,int size,Color color){GUI.Label(r,text,new GUIStyle(GUI.skin.label){font=font,fontSize=size,alignment=TextAnchor.MiddleCenter,wordWrap=true,normal={textColor=color}});}
        private static void Fill(Rect r,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        private static void Border(Rect r,Color color,float thickness){Fill(new Rect(r.x,r.y,r.width,thickness),color);Fill(new Rect(r.x,r.yMax-thickness,r.width,thickness),color);Fill(new Rect(r.x,r.y,thickness,r.height),color);Fill(new Rect(r.xMax-thickness,r.y,thickness,r.height),color);}
        public void Dispose(){if(circle!=null)UnityEngine.Object.Destroy(circle);}
    }
}
