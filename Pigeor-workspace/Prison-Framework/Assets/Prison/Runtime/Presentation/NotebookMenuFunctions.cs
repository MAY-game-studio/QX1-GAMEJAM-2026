using System;
using System.Collections.Generic;
using UnityEngine;
namespace Prison.Runtime
{
    public enum HomeAction { Start,Settings,Help,Credits,Quit }
    [Serializable]public sealed class CreditEntry {public string role,name,avatar;}
    [Serializable]public sealed class CreditsDocument {public string title,note;public CreditEntry[] entries;}
    public sealed partial class NotebookMenu
    {
        private readonly Action quitAction;
        private HomeAction selected=HomeAction.Start;
        private int settingSelection,quitSelection=1,sampledFrame=-1;
        private bool preferencesDirty,waitForNeutral;
        private Vector2 creditsScroll;
        private CreditsDocument credits;
        private readonly Dictionary<string,Texture2D> creditPortraits=new Dictionary<string,Texture2D>();
        public HomeAction SelectedAction=>selected;
        public string OpenPanel=>Help.IsOpen?"帮助":popup;
        public int SelectedSetting=>settingSelection;
        public bool QuitAccepted{get;private set;}
        public CreditsDocument Credits
        {
            get{if(credits==null){var file=Resources.Load<TextAsset>("Menu/Credits");if(file!=null)credits=JsonUtility.FromJson<CreditsDocument>(file.text);if(credits==null)credits=new CreditsDocument{title="制作人员",entries=new CreditEntry[0]};}return credits;}
        }
        // One layout drives both the drawn stickers and directional navigation.
        private static readonly Rect[] HomeRects={HomeArtworkRect(1090,738,235,195),HomeArtworkRect(1164,386,222,220),HomeArtworkRect(275,470,195,201),HomeArtworkRect(682,450,212,207),HomeArtworkRect(352,679,232,247)};
        public static Rect ButtonRect(HomeAction action)=>HomeRects[(int)action];
        public void OpenSettings(){if(IsTurning||game==null)return;selected=HomeAction.Settings;Help.Close();popup="设置";settingSelection=0;}
        public void OpenCredits(){if(IsTurning)return;selected=HomeAction.Credits;Help.Close();popup="制作人员";creditsScroll=Vector2.zero;}
        public void OpenQuit(){if(IsTurning)return;selected=HomeAction.Quit;Help.Close();popup="退出游戏";quitSelection=1;}
        public void Back()
        {
            if(game!=null&&game.Scenes.IsLoading)return;
            SavePreferences();if(IsTurning){IsTurning=false;return;}if(Help.IsOpen){Help.Close();return;}popup=null;
        }
        public void Select(HomeAction action){selected=action;}
        public void ActivateSelected()
        {
            if(IsTurning||(game!=null&&game.Scenes.IsLoading))return;
            GameAudio.Play(SoundCue.Click);
            if(Help.IsOpen){Help.Next();return;}
            if(popup=="设置"){if(settingSelection==1)Back();return;}
            if(popup=="制作人员"){Back();return;}
            if(popup=="退出游戏"){if(quitSelection==0)ConfirmQuit();else Back();return;}
            switch(selected){case HomeAction.Start:BeginStart();break;case HomeAction.Settings:OpenSettings();break;case HomeAction.Help:OpenHelp();break;case HomeAction.Credits:OpenCredits();break;case HomeAction.Quit:OpenQuit();break;}
        }
        public void Navigate(Vector2 direction)
        {
            if(direction==Vector2.zero||IsTurning||Help.IsOpen)return;
            if(popup=="设置")
            {
                if(direction.y!=0)settingSelection=Mathf.Clamp(settingSelection+(direction.y>0?-1:1),0,1);
                else if(settingSelection==0&&game!=null){float value=game.Settings.muted?0:game.Settings.masterVolume;SetMasterVolume(value+Mathf.Sign(direction.x)*.05f);}
                return;
            }
            if(popup=="退出游戏"){quitSelection=direction.x<0?0:1;return;}
            if(popup=="制作人员"){creditsScroll.y=Mathf.Max(0,creditsScroll.y-direction.y*48);return;}
            var origin=HomeRects[(int)selected].center;var screenDirection=new Vector2(direction.x,-direction.y);float best=float.MaxValue;var choice=selected;
            for(int i=0;i<HomeRects.Length;i++){if(i==(int)selected)continue;var delta=HomeRects[i].center-origin;float dot=Vector2.Dot(delta,screenDirection);if(dot<=0)continue;float score=delta.sqrMagnitude/dot;if(score<best){best=score;choice=(HomeAction)i;}}
            if(choice!=selected){selected=choice;GameAudio.Play(SoundCue.Click);}
        }
        private void HandleMenuKeys()
        {
            if(sampledFrame==Time.frameCount)return;sampledFrame=Time.frameCount;
            if(waitForNeutral){if(!Input.GetKey(KeyCode.J)&&!Input.GetKey(KeyCode.Space)&&!Input.GetKey(KeyCode.Return)&&!Input.GetKey(KeyCode.Escape))waitForNeutral=false;return;}
            if(Input.GetKeyDown(KeyCode.Escape)){Back();return;}
            if(IsTurning||(game!=null&&game.Scenes.IsLoading))return;
            if(Input.GetKeyDown(KeyCode.W)||Input.GetKeyDown(KeyCode.UpArrow))Navigate(Vector2.up);
            else if(Input.GetKeyDown(KeyCode.S)||Input.GetKeyDown(KeyCode.DownArrow))Navigate(Vector2.down);
            else if(Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow))Navigate(Vector2.left);
            else if(Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow))Navigate(Vector2.right);
            else if(Input.GetKeyDown(KeyCode.J)||Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return))ActivateSelected();
        }
        public void SetMasterVolume(float value){SetVolume(0,value);if(value>0)SetMuted(false);}
        public void SetMusicVolume(float value){SetVolume(1,value);}
        public void SetEffectsVolume(float value){SetVolume(2,value);}
        private void SetVolume(int channel,float value)
        {
            if(game==null)return;value=float.IsNaN(value)||float.IsInfinity(value)?1:Mathf.Clamp01(value);var settings=game.Settings;
            float previous=channel==0?settings.masterVolume:channel==1?settings.musicVolume:settings.effectsVolume;if(Mathf.Approximately(value,previous))return;
            if(channel==0)settings.masterVolume=value;else if(channel==1)settings.musicVolume=value;else settings.effectsVolume=value;preferencesDirty=true;game.ApplySettings();
        }
        public void SetMuted(bool muted){if(game==null||game.Settings.muted==muted)return;game.Settings.muted=muted;preferencesDirty=true;game.ApplySettings();}
        public void RestoreAudioDefaults(){SetMasterVolume(1);SetMusicVolume(.28f);SetEffectsVolume(.8f);SetMuted(false);GameAudio.Play(SoundCue.Click);}
        public void SavePreferences(){if(!preferencesDirty||game==null)return;game.SaveSettings();preferencesDirty=false;}
        public void ConfirmQuit(){if(popup!="退出游戏")return;SavePreferences();QuitAccepted=true;quitAction();}
        private static void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
        private void PopupContents()
        {
            Fill(new Rect(0,0,1280,720),new Color(0,0,0,.5f));var r=popup=="退出游戏"?new Rect(390,230,500,270):popup=="制作人员"?new Rect(280,160,720,390):new Rect(320,140,640,470);NotebookUiStyle.Panel(r);
            Label(new Rect(r.x+20,r.y+15,r.width-40,48),popup=="退出游戏"?"是否退出游戏":popup,30,red);
            if(popup=="设置")SettingsContents(r);
            else if(popup=="制作人员")CreditsContents(r);
            else
            {
                var yes=new Rect(r.x+90,r.y+105,94,104);var no=new Rect(r.x+316,r.y+105,94,104);
                if(QuitIcon(yes,"Accept",quitSelection==0))ConfirmQuit();if(QuitIcon(no,"Cancel",quitSelection==1))Back();
            }
            if(popup!=null&&popup!="退出游戏"&&NotebookUiStyle.BackButton(new Rect(r.center.x-34,r.yMax-65,68,56),popup=="制作人员"||settingSelection==1))Back();
        }
        private bool QuitIcon(Rect r,string image,bool selected)
        {
            bool clicked=GUI.Button(r,"",GUIStyle.none);if(clicked)GameAudio.Play(SoundCue.Click);
            var picture=selected?new Rect(r.x-4,r.y-4,r.width+8,r.height+8):r;
            using(ButtonHover.Begin("Quit/"+image,r,focused:selected))PackArt.Draw("UI/"+image,picture);return clicked;
        }
        private void SettingsContents(Rect r)
        {
            float y=r.y+85,display=game.Settings.muted?0:game.Settings.masterVolume;
            var row=new Rect(r.x+25,y-6,r.width-50,51);
            if(Event.current.type==EventType.MouseDown&&row.Contains(Event.current.mousePosition))settingSelection=0;
            Label(new Rect(r.x+30,y,118,29),"主音量",21,ink);
            float value=GUI.HorizontalSlider(new Rect(r.x+163,y+11,300,20),display,0,1);if(!Mathf.Approximately(value,display))SetMasterVolume(value);
            Label(new Rect(r.x+480,y,112,29),Mathf.RoundToInt(value*100)+"%",20,ink);
            NotebookUiStyle.PlayerKeys(new Rect(r.x+35,r.y+145,270,200),font,1);
            NotebookUiStyle.PlayerKeys(new Rect(r.x+335,r.y+145,270,200),font,2);
            if(Event.current.rawType==EventType.MouseUp||Event.current.rawType==EventType.KeyUp)SavePreferences();
        }
        private void CreditsContents(Rect r)
        {
            var document=Credits;var entries=document.entries??new CreditEntry[0];bool hasNote=!string.IsNullOrWhiteSpace(document.note);
            int columns=Mathf.Clamp(entries.Length,1,5),rows=Mathf.CeilToInt(entries.Length/(float)columns);
            var viewport=new Rect(r.x+24,r.y+88,r.width-48,220);float cellWidth=(viewport.width-20)/columns;
            var content=new Rect(0,0,viewport.width-20,Mathf.Max(viewport.height,rows*204+(hasNote?60:0)));
            creditsScroll=GUI.BeginScrollView(viewport,creditsScroll,content);
            for(int i=0;i<entries.Length;i++)
            {
                var entry=entries[i];float x=i%columns*cellWidth,y=i/columns*204;
                var portrait=CreditPortrait(entry.avatar);
                if(portrait!=null)GUI.DrawTexture(new Rect(x+(cellWidth-96)*.5f,y+10,96,96),portrait,ScaleMode.ScaleToFit,true);
                Label(new Rect(x,y+118,cellWidth,32),string.IsNullOrWhiteSpace(entry.name)?"待填写":entry.name,20,ink);
                Label(new Rect(x,y+154,cellWidth,28),entry.role,18,red);
            }
            if(hasNote)Label(new Rect(10,rows*204,content.width-20,55),document.note,16,ink);GUI.EndScrollView();
        }
        private Texture2D CreditPortrait(string path)
        {if(string.IsNullOrWhiteSpace(path))return null;if(!creditPortraits.TryGetValue(path,out var portrait)){portrait=Resources.Load<Texture2D>(path);creditPortraits[path]=portrait;}return portrait;}
    }
}
