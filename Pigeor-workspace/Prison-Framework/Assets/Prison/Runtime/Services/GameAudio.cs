using System;
using System.Collections;
using System.Collections.Generic;
using Prison.Core;
using UnityEngine;
namespace Prison.Runtime
{
    public enum SoundCue { Dialog,Click,Page,Peel,Place,Invalid,Roller,Tick,Go,Step1,Step2,Step3,Sticky,Jump,Land,Hit,Catch,Pop,Trigger,Shoot,Win }
    public sealed class GameAudio:MonoBehaviour
    {
        public static GameAudio Instance{get;private set;}
        [SerializeField,Range(0,1)]private float musicVolume=.28f;
        [SerializeField,Range(0,1)]private float effectsVolume=.8f;
        private static readonly string[] names={"02_dialog","03_pen_tap","04_page","05_peel","06_place","07_invalid","08_roller","09_tick","09_go","10_step_1","10_step_2","10_step_3","10_sticky","11_jump","12_land","13_hit","14_catch","14_pop","15_trigger","16_shoot","17_win"};
        private readonly Dictionary<SoundCue,AudioClip> clips=new Dictionary<SoundCue,AudioClip>();
        private readonly Dictionary<SoundCue,float> lastPlayed=new Dictionary<SoundCue,float>();
        private readonly Dictionary<SoundCue,int> counts=new Dictionary<SoundCue,int>();
        private AudioSource music,ui,world;
        private GameBootstrap game;
        private IDisposable phases,results;
        private RoundPhase previous;
        private int countdown;
        private bool pendingWin;
        private Coroutine dialogue;
        public AudioSource Music=>music;
        public int PlayCount(SoundCue cue)=>counts.TryGetValue(cue,out var count)?count:0;
        public bool HasClip(SoundCue cue)=>clips.TryGetValue(cue,out var clip)&&clip!=null;
        public static bool Play(SoundCue cue)=>Instance!=null&&Instance.PlayCue(cue);
        private AudioSource Source(string label)
        {var go=new GameObject(label);go.transform.SetParent(transform,false);var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.dopplerLevel=0;return source;}
        private void Awake()
        {
            if(Instance!=null&&Instance!=this){Destroy(this);return;}Instance=this;game=GetComponent<GameBootstrap>();
            music=Source("Happy Clappy Loop BGM");ui=Source("UI sound effects");world=Source("Gameplay sound effects");
            music.loop=true;music.priority=128;ui.priority=32;world.priority=64;music.volume=musicVolume;ui.volume=world.volume=effectsVolume;
            music.clip=Resources.Load<AudioClip>("Audio/01_bgm");
            for(int i=0;i<names.Length;i++)clips[(SoundCue)i]=Resources.Load<AudioClip>("Audio/"+names[i]);
        }
        private void Start()
        {
            if(game==null||game.Events==null){enabled=false;return;}previous=game.Session.Phase;
            phases=game.Events.Subscribe<PhaseChanged>(OnPhase);results=game.Events.Subscribe<AttemptResult>(OnResult);
            if(music.clip!=null)music.Play();
        }
        private bool PlayCue(SoundCue cue)
        {
            if(!HasClip(cue))return false;
            float gap=cue==SoundCue.Dialog?.075f:cue==SoundCue.Invalid?.15f:cue==SoundCue.Shoot?.075f:.035f;
            if(lastPlayed.TryGetValue(cue,out float last)&&Time.unscaledTime-last<gap)return false;
            lastPlayed[cue]=Time.unscaledTime;counts[cue]=PlayCount(cue)+1;
            bool userInterface=(int)cue<=(int)SoundCue.Go||cue==SoundCue.Win;
            (userInterface?ui:world).PlayOneShot(clips[cue],cue==SoundCue.Dialog?.35f:cue==SoundCue.Shoot?.65f:1);
            return true;
        }
        private void OnPhase(PhaseChanged change)
        {
            if(change.Phase==RoundPhase.Pause){music.Pause();world.Pause();Play(SoundCue.Page);}
            else if(previous==RoundPhase.Pause){music.UnPause();world.UnPause();Play(SoundCue.Page);}
            if(change.Phase==RoundPhase.Run&&previous!=RoundPhase.Pause){Play(SoundCue.Go);countdown=Mathf.CeilToInt(game.Config.runDuration);}
            if(change.Phase==RoundPhase.Build)countdown=Mathf.CeilToInt(game.BuildTurn.Remaining);
            if(change.Phase!=RoundPhase.Run&&change.Phase!=RoundPhase.Pause)world.Stop();
            if(change.Phase!=RoundPhase.Result)pendingWin=false;
            previous=change.Phase;
        }
        private void OnResult(AttemptResult result){pendingWin=true;if(result.IsDeath)Play(SoundCue.Hit);}
        private void Update()
        {
            if(game==null||game.Session==null)return;
            music.volume=game.Settings.musicVolume;ui.volume=world.volume=game.Settings.effectsVolume;
            float remaining=game.Session.Phase==RoundPhase.Build?game.BuildTurn.Remaining:game.Session.Phase==RoundPhase.Run&&game.Arena!=null?game.Arena.Remaining:-1;
            if(remaining>=0){int second=Mathf.CeilToInt(remaining);if(second!=countdown){countdown=second;if(second<=5&&second>0)Play(SoundCue.Tick);}}
            if(pendingWin&&game.Session.Phase==RoundPhase.Result&&!game.ShowingDeath){pendingWin=false;Play(SoundCue.Win);}
        }
        public static void Dialogue(Func<bool> speaking=null){if(Instance==null)return;if(Instance.dialogue!=null)Instance.StopCoroutine(Instance.dialogue);Instance.dialogue=Instance.StartCoroutine(Instance.DialogueBeeps(speaking));}
        private IEnumerator DialogueBeeps(Func<bool> speaking){for(int i=0;speaking==null?i<3:speaking();i++){Play(SoundCue.Dialog);yield return new WaitForSecondsRealtime(.09f);}dialogue=null;}
        private void OnDestroy(){phases?.Dispose();results?.Dispose();if(Instance==this)Instance=null;}
    }
}
