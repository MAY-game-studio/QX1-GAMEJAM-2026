using System;
using UnityEngine;
namespace Prison.Runtime
{
    public sealed class NotebookPauseMenu:IDisposable
    {
        public bool VolumeOpen{get;private set;}
        private bool dirty;
        private Font font;
        private readonly Color ink=new Color(.25f,.28f,.23f);
        public void Prepare(){PackArt.Sprite("UI/Pause");PackArt.Sprite("UI/Volume");PackArt.Sprite("UI/Continue");PackArt.Sprite("UI/Back");}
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
            font=menuFont;Fill(new Rect(0,0,1280,720),new Color(.05f,.06f,.045f,.58f));
            NotebookUiStyle.Panel(new Rect(280,160,720,420));
            PackArt.Draw("UI/Pause",new Rect(601,185,78,78));
            if(VolumeOpen)
            {
                Label(new Rect(430,284,420,35),"主音量  "+Mathf.RoundToInt((game.Settings.muted?0:game.Settings.masterVolume)*100)+"%",22);
                float display=game.Settings.muted?0:game.Settings.masterVolume;
                float value=GUI.HorizontalSlider(new Rect(454,329,372,24),display,0,1);if(!Mathf.Approximately(value,display))SetVolume(game,value);
            }
            if(PackArt.Button("UI/Volume",new Rect(355,402,110,104)))ToggleVolume();
            if(PackArt.Button("UI/Continue",new Rect(585,402,110,104)))Continue(game);
            if(NotebookUiStyle.BackButton(new Rect(815,402,110,104)))ReturnToMenu(game);
            if(dirty&&(Event.current.rawType==EventType.MouseUp||Event.current.rawType==EventType.KeyUp)){game.SaveSettings();dirty=false;}
        }
        private void Label(Rect r,string text,int size){GUI.Label(r,text,NotebookUiStyle.Text(font,size,ink));}
        private static void Fill(Rect r,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        public void Dispose(){}
    }
}
