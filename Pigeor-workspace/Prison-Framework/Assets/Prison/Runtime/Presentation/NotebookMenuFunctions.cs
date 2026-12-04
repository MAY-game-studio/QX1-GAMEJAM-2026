using System;
using UnityEngine;
namespace Prison.Runtime
{
    public enum HomeAction { Start,Settings,Help,Credits,Quit }
    [Serializable]public sealed class CreditEntry {public string role,name;}
    [Serializable]public sealed class CreditsDocument {public string title,note;public CreditEntry[] entries;}
    public sealed partial class NotebookMenu
    {
        private readonly Action quitAction;
        private HomeAction selected=HomeAction.Start;
        private int settingSelection,quitSelection=1,sampledFrame=-1;
        private bool preferencesDirty,waitForNeutral;
        private Vector2 creditsScroll;
        private CreditsDocument credits;
        public HomeAction SelectedAction=>selected;
        public string OpenPanel=>Help.IsOpen?"帮助":popup;
        public int SelectedSetting=>settingSelection;
        public bool QuitAccepted{get;private set;}
        public CreditsDocument Credits
        {
            get{if(credits==null){var file=Resources.Load<TextAsset>("Menu/Credits");if(file!=null)credits=JsonUtility.FromJson<CreditsDocument>(file.text);if(credits==null)credits=new CreditsDocument{title="制作人员",entries=new CreditEntry[0]};}return credits;}
        }
        private static readonly Rect[] HomeRects={new Rect(935,510,225,115),new Rect(325,145,150,105),new Rect(930,175,165,105),new Rect(600,330,160,125),new Rect(300,430,135,115)};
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
            if(popup=="设置"){if(settingSelection==3)SetMuted(!game.Settings.muted);else if(settingSelection==4)RestoreAudioDefaults();else if(settingSelection==5)Back();return;}
            if(popup=="制作人员"){Back();return;}
            if(popup=="退出游戏"){if(quitSelection==0)ConfirmQuit();else Back();return;}
            switch(selected){case HomeAction.Start:BeginStart();break;case HomeAction.Settings:OpenSettings();break;case HomeAction.Help:OpenHelp();break;case HomeAction.Credits:OpenCredits();break;case HomeAction.Quit:OpenQuit();break;}
        }
        public void Navigate(Vector2 direction)
        {
            if(direction==Vector2.zero||IsTurning||Help.IsOpen)return;
            if(popup=="设置")
            {
                if(direction.y!=0)settingSelection=Mathf.Clamp(settingSelection+(direction.y>0?-1:1),0,5);
                else if(settingSelection<3&&game!=null){float value=settingSelection==0?game.Settings.masterVolume:settingSelection==1?game.Settings.musicVolume:game.Settings.effectsVolume;SetVolume(settingSelection,value+Mathf.Sign(direction.x)*.05f);}
                else if(settingSelection==3)SetMuted(direction.x<0);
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
        public void SetMasterVolume(float value){SetVolume(0,value);}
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
            Fill(new Rect(0,0,1280,720),new Color(0,0,0,.5f));var r=popup=="退出游戏"?new Rect(390,230,500,270):new Rect(320,140,640,470);Card(r,new Color(.97f,.95f,.86f));
            Label(new Rect(r.x+20,r.y+15,r.width-40,48),popup,30,red);
            if(popup=="设置")SettingsContents(r);
            else if(popup=="制作人员")CreditsContents(r);
            else
            {
                Label(new Rect(r.x+30,r.y+80,r.width-60,60),Application.isEditor?"退出游戏将停止编辑器运行。":"确定退出游戏？",22,ink);
                var yes=new Rect(r.x+55,r.y+170,165,58);var no=new Rect(r.x+280,r.y+170,165,58);
                FocusOutline(quitSelection==0?yes:no);
                if(PlainButton(yes,"退出游戏"))ConfirmQuit();if(PlainButton(no,"继续留在这里"))Back();
                PackArt.Draw("UI/Accept",new Rect(yes.x-36,yes.y+9,30,37));PackArt.Draw("UI/Cancel",new Rect(no.xMax+7,no.y+9,30,37));
            }
            if(popup!=null&&popup!="退出游戏"&&PlainButton(new Rect(r.center.x-120,r.yMax-63,240,43),"返回记事本"))Back();
        }
        private void SettingsContents(Rect r)
        {
            var settings=game.Settings;string[] labels={"总音量","背景音乐","音效"};float[] values={settings.masterVolume,settings.musicVolume,settings.effectsVolume};
            for(int i=0;i<3;i++)
            {
                float y=r.y+85+i*59;var row=new Rect(r.x+25,y-6,r.width-50,51);if(settingSelection==i)FocusOutline(row);
                if(Event.current.type==EventType.MouseDown&&row.Contains(Event.current.mousePosition))settingSelection=i;
                Label(new Rect(r.x+37,y,118,29),labels[i],21,ink);float value=GUI.HorizontalSlider(new Rect(r.x+173,y+11,280,20),values[i],0,1);SetVolume(i,value);
                Label(new Rect(r.x+470,y,112,29),Mathf.RoundToInt(value*100)+"%",20,ink);
            }
            var mute=new Rect(r.x+42,r.y+275,245,43);if(settingSelection==3)FocusOutline(mute);if(PlainButton(mute,settings.muted?"静音：开":"静音：关")){settingSelection=3;SetMuted(!settings.muted);}
            var reset=new Rect(r.x+353,r.y+275,245,43);if(settingSelection==4)FocusOutline(reset);if(PlainButton(reset,"恢复默认音量")){settingSelection=4;RestoreAudioDefaults();}
            Label(new Rect(r.x+20,r.y+330,r.width-40,45),"即时生效，返回时保存。\n↑↓ 选择，←→ 调整，J / 空格确认，Esc 返回。",16,ink);
            if(settingSelection==5)FocusOutline(new Rect(r.center.x-120,r.yMax-63,240,43));
            if(Event.current.rawType==EventType.MouseUp||Event.current.rawType==EventType.KeyUp)SavePreferences();
        }
        private void CreditsContents(Rect r)
        {
            var document=Credits;var entries=document.entries??new CreditEntry[0];var viewport=new Rect(r.x+35,r.y+75,r.width-70,290);var content=new Rect(0,0,viewport.width-20,Mathf.Max(viewport.height,entries.Length*58+60));
            creditsScroll=GUI.BeginScrollView(viewport,creditsScroll,content);
            for(int i=0;i<entries.Length;i++){var entry=entries[i];Label(new Rect(8,i*58,150,45),entry.role,20,red);Label(new Rect(165,i*58,content.width-175,45),string.IsNullOrWhiteSpace(entry.name)?"待填写":entry.name,20,ink);}
            Label(new Rect(10,entries.Length*58,content.width-20,55),document.note??"",16,ink);GUI.EndScrollView();
        }
        private void FocusOutline(Rect r){var color=new Color(.2f,.5f,.4f);Fill(new Rect(r.x-4,r.y-4,r.width+8,3),color);Fill(new Rect(r.x-4,r.yMax+1,r.width+8,3),color);Fill(new Rect(r.x-4,r.y,3,r.height),color);Fill(new Rect(r.xMax+1,r.y,3,r.height),color);}
    }
}
