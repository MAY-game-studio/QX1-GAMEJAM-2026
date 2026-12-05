using System;
using Prison.Core;
using UnityEngine;
namespace Prison.Runtime
{
    public sealed class ArenaController : MonoBehaviour
    {
        [SerializeField] private RunnerMotor runner;
        [SerializeField] private TrapPlacementService placement;
        private LevelDefinition level;
        [SerializeField]private Sprite terrainSprite;
        [SerializeField]private GoalZone goal;
        private TileMapAsset runtimeMap;
        private IDisposable subscription;
        private float seconds;
        private bool resetOnRun = true;
        public RunnerMotor Runner => runner;
        public TrapPlacementService Traps => placement;
        public LevelDefinition Level => level;
        public Vector2 SpawnPoint => level != null ? level.spawn : GameBootstrap.Instance.Config.spawn;
        public float Seconds => seconds;
        public float Remaining => Mathf.Max(0,Mathf.Max(1,GameBootstrap.Instance.Config.runDuration)-seconds);
        public void Initialize(RunnerMotor motor, TrapPlacementService traps, LevelDefinition definition = null) { runner = motor; placement = traps; level = definition; }
        public void ConfigureMap(Sprite sprite,GoalZone goalZone){terrainSprite=sprite;goal=goalZone;}
        private void Start()
        {
            var game = GameBootstrap.Instance;
            if (game == null) { Debug.LogError("请从 Bootstrap 场景进入游戏。", this); enabled = false; return; }
            if(game.CurrentMap==null||terrainSprite==null){Debug.LogError("未读取 map.json 或缺少墙体 Sprite。",this);enabled=false;return;}
            // Baked geometry is retained only as an editor preview; gameplay always
            // replaces it with the current JSON before enabling the runner.
            foreach(var old in FindObjectsOfType<TileMapRoot>())if(old.gameObject.scene==gameObject.scene)old.gameObject.SetActive(false);
            runtimeMap=ScriptableObject.CreateInstance<TileMapAsset>();runtimeMap.data=game.CurrentMap;
            level=ScriptableObject.CreateInstance<LevelDefinition>();level.map=runtimeMap;level.displayName=runtimeMap.data.name;
            level.spawn=game.Config.spawn;level.goalCenter=game.Config.goalCenter;level.goalSize=game.Config.goalSize;level.fallLimit=game.Config.fallLimit;
            var info=runtimeMap.data.level;
            if(info!=null){level.spawn=info.spawn;level.goalCenter=info.goalCenter;level.goalSize=info.goalSize;level.fallLimit=info.fallLimit;}
            var geometry=TileMapGeometry.Generate(runtimeMap,terrainSprite,Vector2.zero);
            foreach(var renderer in geometry.GetComponentsInChildren<SpriteRenderer>())renderer.color=new Color(.28f,.36f,.45f);
            if(goal!=null)
            {
                goal.transform.position=level.goalCenter;goal.GetComponent<BoxCollider2D>().size=level.goalSize;
                var visual=goal.transform.Find("Finish Gate");if(visual!=null)visual.localScale=new Vector3(level.goalSize.x,level.goalSize.y,1);
            }
            foreach(var camera in FindObjectsOfType<MapCamera>())camera.Configure(runtimeMap.data,runner);
            var startMarker=GameObject.Find("起点");if(startMarker!=null)startMarker.transform.position=level.spawn+Vector2.up*6;
            var endMarker=GameObject.Find("终点");if(endMarker!=null)endMarker.transform.position=level.goalCenter+Vector2.up*5;
            if(info!=null&&!string.IsNullOrEmpty(info.artwork))
            {
                var art=Resources.Load<GameObject>("LevelArt/"+info.artwork);
                if(art!=null){var theme=Instantiate(art,geometry.transform).GetComponent<LevelArtTheme>();theme.Apply(geometry,runtimeMap.data,goal);if(endMarker!=null)endMarker.SetActive(false);}
            }
            Physics2D.SyncTransforms();runner.ConfigureDimensions(game.Config);
            subscription = game.Events.Subscribe<PhaseChanged>(OnPhase);
            game.AttachArena(this); OnPhase(new PhaseChanged(game.Session.Phase));
        }
        private void OnPhase(PhaseChanged change)
        {
            runner.SetSimulated(change.Phase == RoundPhase.Run || change.Phase == RoundPhase.Pause);
            if (change.Phase == RoundPhase.Build || change.Phase == RoundPhase.Ready)
            { runner.ResetRunner(SpawnPoint); runner.SetPlayerColor(GameBootstrap.Instance.Session.Runner); seconds = 0; placement.ResetAttempt(); resetOnRun = true; }
            if (change.Phase == RoundPhase.Run && resetOnRun)
            { runner.ResetRunner(SpawnPoint); seconds = 0; placement.ResetAttempt(); resetOnRun = false; }
            if (change.Phase == RoundPhase.Result) resetOnRun = true;
        }
        private void Update()
        {
            var game = GameBootstrap.Instance;
            if (game == null || !game.Session.IsRunning) return;
            seconds = Mathf.Min(seconds+Time.deltaTime,Mathf.Max(1,game.Config.runDuration));
            if (runner.Feet.y < (level != null ? level.fallLimit : -5)) End(AttemptOutcome.Fell);
            else if (Remaining<=0) End(AttemptOutcome.TimedOut);
        }
        public void End(AttemptOutcome outcome)
        {
            if(!GameBootstrap.Instance.Session.IsRunning)return;
            if(outcome==AttemptOutcome.Fell&&Camera.main!=null){var point=Camera.main.ViewportToWorldPoint(new Vector3(.5f,.12f,10));runner.ResetRunner(new Vector2(runner.Feet.x,point.y));}
            GameBootstrap.Instance.Session.Finish(outcome, seconds);
        }
        private void OnDestroy() { subscription?.Dispose(); if (GameBootstrap.Instance != null) GameBootstrap.Instance.DetachArena(this);if(level!=null)Destroy(level);if(runtimeMap!=null)Destroy(runtimeMap); }
    }
}
