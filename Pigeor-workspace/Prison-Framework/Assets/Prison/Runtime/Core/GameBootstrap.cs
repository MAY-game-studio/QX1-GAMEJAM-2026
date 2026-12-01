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
        public GameConfig Config => config;
        public TrapCatalog Catalog => catalog;
        public TrapShop Shop{get;private set;}
        public TileMapData CurrentMap{get;private set;}
        public MessageBus Events { get; private set; }
        public PartyMatch Match { get; private set; }
        public RoundSession Session => Match?.Round;
        public ILocalInputSource Input { get; private set; }
        public PlayerSettingsData Settings { get; private set; }
        public SceneLoader Scenes { get; private set; }
        public ArenaController Arena { get; private set; }
        public string Error { get; private set; }
        public bool CanBuild => !Scenes.IsLoading && Session.Phase == RoundPhase.Build;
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
            Input = new KeyboardInputSource(() => Session.Runner); Scenes = new SceneLoader();
            settingsStore = new SettingsStore(System.IO.Path.Combine(Application.persistentDataPath, "Preferences"));
            Settings = settingsStore.Load(); ApplySettings(); phaseSubscription = Events.Subscribe<PhaseChanged>(OnPhaseChanged);
        }
        public void InitializeConfiguration(PlayerConfig player,TrapConfig[] traps){playerConfiguration=player;trapConfigurations=traps;}
        public void UseInput(ILocalInputSource source) { Input?.Clear(); Input = source ?? throw new ArgumentNullException(nameof(source)); }
        private void Update()
        {
            if (Session == null) return;
            Input.Sample();
            if (Scenes.IsLoading) { Input.Clear(); return; }
            if (Input.PausePressed) Session.TogglePause();
            if (!Session.IsRunning) { Input.Clear(); return; }
            if (Input.ManualPressed && Arena != null) Arena.Traps.ActivateNearest(Arena.Runner.Center);
        }
        private void OnPhaseChanged(PhaseChanged change)
        {
            Time.timeScale=change.Phase==RoundPhase.Pause?0:1;Input?.Clear();
            if(change.Phase==RoundPhase.Build)Shop.EnsureRound(Match.RoundNumber);
        }
        public void AttachArena(ArenaController arena)
        { Arena = arena; if (Session.Phase == RoundPhase.MainMenu) Session.BeginBuild(); }
        public void DetachArena(ArenaController arena) { if (Arena == arena) Arena = null; }
        public void OpenSandbox(string mapPath=null) { if (!Scenes.IsLoading) StartCoroutine(LoadGame(mapPath)); }
        private IEnumerator LoadGame(string mapPath)
        {
            if (!Application.CanStreamedLevelBeLoaded(config.sandboxScene)) { Error = "游戏场景未加入 Build Settings，请运行 Prison/Prepare Demo Game。"; yield break; }
            TileMapData loaded=null;
            try{loaded=ConfigMapFile.Load(mapPath);}
            catch(Exception e)when(e is ArgumentException||e is System.IO.IOException||e is UnauthorizedAccessException)
            {Error="map.json 读取失败："+e.Message;}
            if(loaded==null)yield break;
            Error=null;CurrentMap=loaded;Shop.Reset();Match.NewMatch();yield return Scenes.Load(config.sandboxScene);
        }
        public bool TryRefreshShop(out string reason)
        {
            reason="";
            if(!CanBuild){reason="只能在布置阶段刷新";return false;}
            if(!Shop.HasPool){reason="没有可刷新的陷阱";return false;}
            if(!Match.TryBuy(Session.Trapper,config.refreshCost)){reason="金币不足";return false;}
            Shop.Draw();return true;
        }
        public bool PlaceTrap(TrapDefinition definition, Vector2 point, Vector2 direction, out string reason)
        {
            reason = "";
            if (!CanBuild || Arena == null || definition == null) { reason = "当前不能布置"; return false; }
            if (Arena.Level != null && Arena.Level.IsProtected(point)) { reason = "出生点与终点附近不能布置"; return false; }
            if (!Match.CanBuy(Session.Trapper, definition.cost)) { reason = "金币不足"; return false; }
            if (!Arena.Traps.CanPlace(definition, point, config.placementSpacing, config.manualSpacing, out reason)) return false;
            var actor = Arena.Traps.Place(definition, point, direction, config);
            if (actor == null) { reason = "布置失败"; return false; }
            Match.TryBuy(Session.Trapper, definition.cost); return true;
        }
        public void ApplySettings() { AudioListener.volume = Mathf.Clamp01(Settings.masterVolume); }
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
