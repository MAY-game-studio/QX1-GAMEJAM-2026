using System;
using System.Collections;
using Prison.Core;
using UnityEngine;
namespace Prison.Runtime
{
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance { get; private set; }
        [SerializeField] private PlayerConfig playerConfiguration;
        [SerializeField] private TrapConfig[] trapConfigurations;
        private GameConfig config;
        private TrapCatalog catalog;
        private IDisposable phaseSubscription;
        private SettingsStore settingsStore;
        private float previousTimeScale;
        private readonly BuildTurn buildTurn=new BuildTurn();
        private int buildRound;
        public BuildTurn BuildTurn=>buildTurn;
        public float BuildViewBlend{get;private set;}
        public float ResultRemaining{get;private set;}
        private float resultElapsed;
        public int DisplayRound=>(Match.RoundNumber+1)/2;
        public int AttemptInRound=>(Match.RoundNumber-1)%2+1;
        public bool MatchFinished=>Session.Phase==RoundPhase.Result&&Match.RoundNumber>=Mathf.Max(1,config.matchRounds)*2;
        public int MatchWinner=>!MatchFinished||Match.Player(1).Score==Match.Player(2).Score?0:Match.Player(1).Score>Match.Player(2).Score?1:2;
        public bool ShowingDeath=>Session.Phase==RoundPhase.Result&&Session.LastResult.HasValue&&Session.LastResult.Value.Outcome!=AttemptOutcome.Arrived&&resultElapsed<config.deathPresentationDuration;
        public bool IsMapTransition{get;private set;}
        public float MapTurnProgress{get;private set;}
        public Texture2D PreviousMapImage{get;private set;}
        public GameConfig Config => config;
        public TrapCatalog Catalog => catalog;
        public TrapShop Shop{get;private set;}
        public event Action RotatePlacementRequested;
        public TileMapData CurrentMap{get;private set;}
        public System.Collections.Generic.IReadOnlyList<MapChoice> Maps{get;private set;}
        public int SelectedMapIndex{get;private set;}
        public MapChoice SelectedMap=>Maps[SelectedMapIndex];
        public MessageBus Events { get; private set; }
        public PartyMatch Match { get; private set; }
        public RoundSession Session => Match?.Round;
        public ILocalInputSource Input { get; private set; }
        public PlayerSettingsData Settings { get; private set; }
        public SceneLoader Scenes { get; private set; }
        public ArenaController Arena { get; private set; }
        public string Error { get; private set; }
        public bool CanBuild => CanEditBuild(Session.Trapper);
        public bool CanEditBuild(int player)=>player>=1&&player<=2&&!Scenes.IsLoading&&Session.Phase==RoundPhase.Build&&!buildTurn.HasConfirmed(player);
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
#if UNITY_EDITOR
            // An already-open scene can retain its old serialized fields during script
            // reload. Resolve the canonical assets until that scene is reopened.
            if(playerConfiguration==null)
            {
                var asset=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/Player.prefab");
                if(asset!=null)playerConfiguration=asset.GetComponent<PlayerConfig>();
            }
            if(trapConfigurations==null||trapConfigurations.Length==0)
            {
                var entries=new System.Collections.Generic.List<TrapConfig>();
                foreach(var name in new[]{"Pencil","BlackHole","Eraser"})
                {var asset=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/"+name+".prefab");if(asset!=null)entries.Add(asset.GetComponent<TrapConfig>());}
                trapConfigurations=entries.ToArray();
            }
            // Include newly added config prefabs even when the open editor scene
            // still holds the previously serialized catalog during hot reload.
            var registered=new System.Collections.Generic.List<TrapConfig>(trapConfigurations);
            var configGuids=UnityEditor.AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Config"});
            var paths=Array.ConvertAll(configGuids,UnityEditor.AssetDatabase.GUIDToAssetPath);Array.Sort(paths,StringComparer.Ordinal);
            foreach(var path in paths)
            {var root=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);var entry=root==null?null:root.GetComponent<TrapConfig>();if(entry!=null&&!registered.Contains(entry))registered.Add(entry);}
            trapConfigurations=registered.ToArray();
#endif
            if(playerConfiguration==null||trapConfigurations==null||trapConfigurations.Length==0)
            {Debug.LogError("缺少 Assets/Config 中的玩家或陷阱配置 Prefab。",this);enabled=false;return;}
            config=playerConfiguration.CreateRuntimeConfig();
            catalog=ScriptableObject.CreateInstance<TrapCatalog>();
            var definitions=new System.Collections.Generic.List<TrapDefinition>();
            foreach(var entry in trapConfigurations)if(entry!=null)definitions.Add(entry.CreateRuntimeDefinition());
            catalog.definitions=definitions.ToArray();
            Shop=new TrapShop(catalog.definitions,config.shopSlots);
            Instance = this; DontDestroyOnLoad(gameObject); previousTimeScale = Time.timeScale;
            Events = new MessageBus(); Match = new PartyMatch(Events, config.startingCoins, config.roundIncome, config.goalScore);
            Maps=MapSelection.Discover();
            Input = new KeyboardInputSource(() => Session.Runner); Scenes = new SceneLoader();
            settingsStore = new SettingsStore(System.IO.Path.Combine(Application.persistentDataPath, "Preferences"));
            Settings = settingsStore.Load(); ApplySettings(); phaseSubscription = Events.Subscribe<PhaseChanged>(OnPhaseChanged);
            if(GetComponent<GameAudio>()==null)gameObject.AddComponent<GameAudio>();
        }
        public void InitializeConfiguration(PlayerConfig player,TrapConfig[] traps){playerConfiguration=player;trapConfigurations=traps;}
        public void UseInput(ILocalInputSource source) { Input?.Clear(); Input = source ?? throw new ArgumentNullException(nameof(source)); }
        private void Update()
        {
            if (Session == null) return;
            BuildViewBlend=IsMapTransition?0:Mathf.MoveTowards(BuildViewBlend,Session.Phase==RoundPhase.Build||Session.Phase==RoundPhase.Ready?1:0,Time.unscaledDeltaTime/.45f);
            Input.Sample();
            if(IsMapTransition){Input.Clear();return;}
            if (Scenes.IsLoading) { Input.Clear(); return; }
            if (Input.PausePressed) Session.TogglePause();
            if(Session.Phase==RoundPhase.Result)
            {
                resultElapsed+=Time.unscaledDeltaTime;
                float death=Session.LastResult.Value.Outcome==AttemptOutcome.Arrived?0:config.deathPresentationDuration;
                ResultRemaining=Mathf.Max(0,config.resultDuration+death-resultElapsed);
                if(!ShowingDeath&&((!MatchFinished&&ResultRemaining<=0)||UnityEngine.Input.GetKeyDown(KeyCode.J)||UnityEngine.Input.GetKeyDown(KeyCode.Space)))ContinueAfterResult();
                Input.Clear();return;
            }
            if(Session.Phase==RoundPhase.Build){buildTurn.Tick(Time.deltaTime);if(TryStartFromBuild())return;}
            if (!Session.IsRunning) { if(Session.Phase==RoundPhase.Build&&Input.RotatePressed)RotatePlacementRequested?.Invoke();Input.Clear();return; }
            if (Input.ManualPressed && Arena != null&&!Arena.Traps.ActivateNearest(Arena.Runner.Center))GameAudio.Play(SoundCue.Invalid);
        }
        private void OnPhaseChanged(PhaseChanged change)
        {
            Time.timeScale=change.Phase==RoundPhase.Pause?0:1;Input?.Clear();
            if(change.Phase==RoundPhase.MainMenu)buildRound=0;
            if(change.Phase==RoundPhase.Result){resultElapsed=0;ResultRemaining=Mathf.Max(.5f,config.resultDuration);}
            if(change.Phase==RoundPhase.Build){Shop.EnsureRound(Match.RoundNumber);if(buildRound!=Match.RoundNumber){buildTurn.Reset(config.buildDuration);buildRound=Match.RoundNumber;}}
        }
        public void AttachArena(ArenaController arena)
        { Arena = arena; if (Session.Phase == RoundPhase.MainMenu) Session.BeginBuild(); }
        public void DetachArena(ArenaController arena) { if (Arena == arena) Arena = null; }
        public void OpenSandbox(string mapPath=null) { if (!Scenes.IsLoading) StartCoroutine(LoadGame(mapPath)); }
        public bool OpenRandomSandbox()
        {
            if(Session.Phase!=RoundPhase.MainMenu||Scenes.IsLoading)return false;
            Maps=MapSelection.Discover();
            int index=MapSelection.PickRandom(Maps);
            if(index<0){Error="没有可用地图，请检查 Config 中的地图文件。";return false;}
            SelectedMapIndex=index;OpenSandbox();return true;
        }
        public bool ContinueAfterResult()
        {
            if(Session.Phase!=RoundPhase.Result||Scenes.IsLoading||IsMapTransition||ShowingDeath||resultElapsed<.35f)return false;
            if(MatchFinished){Session.ReturnToMenu();return true;}
            if(Match.RoundNumber%(Mathf.Max(1,config.roundsPerMap)*2)==0&&Maps.Count>1){StartCoroutine(TurnMap());return true;}
            return Match.NextRound();
        }
        private IEnumerator TurnMap()
        {
            GameAudio.Play(SoundCue.Page);
            IsMapTransition=true;MapTurnProgress=0;BuildViewBlend=0;
            try
            {
                if(Camera.main!=null&&SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                {
                    var camera=Camera.main;var oldTarget=camera.targetTexture;var oldRect=camera.rect;var active=RenderTexture.active;
                    var texture=RenderTexture.GetTemporary(1280,720,24);camera.targetTexture=texture;camera.rect=new Rect(0,0,1,1);camera.Render();RenderTexture.active=texture;
                    PreviousMapImage=new Texture2D(1280,720,TextureFormat.RGB24,false);PreviousMapImage.ReadPixels(new Rect(0,0,1280,720),0,0);PreviousMapImage.Apply();
                    camera.targetTexture=oldTarget;camera.rect=oldRect;RenderTexture.active=active;RenderTexture.ReleaseTemporary(texture);
                }
                int next=(SelectedMapIndex+1)%Maps.Count;
                for(int i=0;i<Maps.Count&&Maps[next].Error!=null;i++)next=(next+1)%Maps.Count;
                SelectedMapIndex=next;CurrentMap=ConfigMapFile.Load(SelectedMap.Path);
                yield return Scenes.Load(config.sandboxScene);
                float elapsed=0;
                while(elapsed<NotebookMenu.TurnDuration){elapsed+=Time.unscaledDeltaTime;MapTurnProgress=Mathf.Clamp01(elapsed/NotebookMenu.TurnDuration);yield return null;}
                elapsed=0;while(elapsed<config.mapPreviewDuration){elapsed+=Time.unscaledDeltaTime;yield return null;}
                Match.NextRound();
            }
            finally{IsMapTransition=false;MapTurnProgress=0;if(PreviousMapImage!=null)Destroy(PreviousMapImage);PreviousMapImage=null;}
        }
        public bool SelectMap(int index)
        {
            if(Session.Phase!=RoundPhase.MainMenu||Scenes.IsLoading||index<0||index>=Maps.Count)return false;
            SelectedMapIndex=index;Error=null;return true;
        }
        private IEnumerator LoadGame(string mapPath)
        {
            if (!Application.CanStreamedLevelBeLoaded(config.sandboxScene)) { Error = "游戏场景未加入 Build Settings，请运行 Prison/Prepare Demo Game。"; yield break; }
            TileMapData loaded=null;
            try{loaded=ConfigMapFile.Load(mapPath??SelectedMap.Path);}
            catch(Exception e)when(e is ArgumentException||e is System.IO.IOException||e is UnauthorizedAccessException)
            {Error="map.json 读取失败："+e.Message;}
            if(loaded==null)yield break;
            Error=null;CurrentMap=loaded;Shop.Reset();Match.NewMatch();yield return Scenes.Load(config.sandboxScene);
        }
        public bool ConfirmBuild(int player)
        {if(Session.Phase!=RoundPhase.Build||Scenes.IsLoading||!buildTurn.Confirm(player))return false;TryStartFromBuild();return true;}
        private bool TryStartFromBuild()
        {if(Session.Phase!=RoundPhase.Build||!buildTurn.Complete)return false;Session.Ready();Session.StartAttempt();return true;}
        public bool TryBuyTape(out string reason){bool result=BuyTapeInternal(out reason);GameAudio.Play(result?SoundCue.Click:SoundCue.Invalid);return result;}
        private bool BuyTapeInternal(out string reason)
        {
            reason="";if(!CanEditBuild(Session.Runner)){reason="角色方已确认或当前不能购买";return false;}
            if(Match.TapePurchased){reason=Match.TapeUsed?"本回合已使用涂改带":"已购买，请选择场上陷阱";return false;}
            if(!Match.TryBuyTape(config.correctionTapeCost)){reason="金币不足";return false;}return true;
        }
        public bool TryEraseTrap(Vector2 point,out string reason){bool result=EraseTrapInternal(point,out reason);GameAudio.Play(result?SoundCue.Roller:SoundCue.Invalid);return result;}
        private bool EraseTrapInternal(Vector2 point,out string reason)
        {
            reason="";if(!CanEditBuild(Session.Runner)||Arena==null){reason="当前不能涂掉贴纸";return false;}
            if(!Match.TapePurchased||Match.TapeUsed){reason="请先购买涂改带，每回合可使用一次";return false;}
            var actor=Arena.Traps.TrapAt(point);if(actor==null){reason="请选择场上一个陷阱贴纸";return false;}
            if(!Match.TryUseTape())return false;return Arena.Traps.Remove(actor);
        }
        public bool TryRefreshShop(out string reason){bool result=RefreshShopInternal(out reason);GameAudio.Play(result?SoundCue.Click:SoundCue.Invalid);return result;}
        private bool RefreshShopInternal(out string reason)
        {
            reason="";
            if(!CanBuild){reason="只能在布置阶段刷新";return false;}
            if(!Shop.HasPool){reason="没有可刷新的陷阱";return false;}
            if(!Match.TryBuy(Session.Trapper,config.refreshCost)){reason="金币不足";return false;}
            Shop.Draw();return true;
        }
        public void TuneBlackHoles(float strength,Vector2 influenceSize)
        {
            strength=Mathf.Max(0,strength);influenceSize=new Vector2(Mathf.Max(.1f,influenceSize.x),Mathf.Max(.1f,influenceSize.y));
            void Apply(TrapDefinition data)
            {if(data!=null&&data.prefab is BlackHoleTrap){data.force=strength;data.influenceSize=influenceSize;}}
            if(catalog!=null)foreach(var data in catalog.definitions)Apply(data);
            if(Arena!=null)foreach(var actor in Arena.Traps.Actors)if(actor is BlackHoleTrap)Apply(actor.Definition);
        }
        public bool PlaceTrap(TrapDefinition definition, Vector2 point, Vector2 direction, out string reason){bool result=PlaceTrapInternal(definition,point,direction,out reason);GameAudio.Play(result?SoundCue.Place:SoundCue.Invalid);return result;}
        private bool PlaceTrapInternal(TrapDefinition definition, Vector2 point, Vector2 direction, out string reason)
        {
            reason = "";
            if (!CanBuild || Arena == null || definition == null) { reason = "当前不能布置"; return false; }
            if (Arena.Level != null && Arena.Level.IsProtected(point)) { reason = "出生点与终点附近不能布置"; return false; }
            if (!Match.CanBuy(Session.Trapper, definition.cost)) { reason = "金币不足"; return false; }
            if (!Arena.Traps.CanPlace(definition, point, config.placementSpacing, config.manualSpacing, out reason,direction)) return false;
            var actor = Arena.Traps.Place(definition, point, direction, config);
            if (actor == null) { reason = "布置失败"; return false; }
            Match.TryBuy(Session.Trapper, definition.cost); return true;
        }
        public void ApplySettings() { AudioListener.volume = Settings.muted?0:Mathf.Clamp01(Settings.masterVolume); }
        public void SaveSettings()
        {
            try { settingsStore.Save(Settings); }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException) { Error = "设置保存失败：" + e.Message; Debug.LogWarning(Error); }
        }
        private void OnDestroy()
        {
            if (Instance != this) return;
            phaseSubscription?.Dispose(); Match?.Dispose(); Events?.Clear(); Time.timeScale = previousTimeScale; Instance = null;
            if(catalog!=null){foreach(var data in catalog.definitions)if(data!=null)Destroy(data);Destroy(catalog);}
            if(config!=null)Destroy(config);
        }
    }
}
