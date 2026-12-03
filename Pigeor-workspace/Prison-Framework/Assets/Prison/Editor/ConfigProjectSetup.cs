using System;
using System.IO;
using System.Linq;
using Prison.Runtime;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Prison.Editor
{
    public static class ConfigProjectSetup
    {
        private const string Root="Assets/Prison";
        private static readonly string[] Ids={"PaperPencil","PaperBlackHole","PaperEraser"};
        private static readonly string[] Names={"Pencil","BlackHole","Eraser"};
        [MenuItem("Prison/Config/Prepare Current Project")]
        public static void Prepare()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before preparing configs.");
            if(!Application.isBatchMode&&EditorSceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save the current scene before migrating configs.");
            Directory.CreateDirectory("Assets/Config");AssetDatabase.Refresh();
            if(!File.Exists("Assets/Config/map.json"))File.Copy(Root+"/Maps/Demo80x45.json","Assets/Config/map.json");
            ConfigMapFile.Load();
            var entries=new System.Collections.Generic.List<TrapConfig>();
            for(int i=0;i<3;i++)entries.Add(PrepareTrap(Ids[i],Names[i]));
            foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Config"}))
            {var root=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));var extra=root.GetComponent<TrapConfig>();if(extra!=null&&!entries.Contains(extra))entries.Add(extra);}
            var player=PreparePlayer();
            var original=EditorSceneManager.GetActiveScene().path;
            var main=EditorSceneManager.OpenScene(Root+"/Scenes/GameMain.unity");
            var bootstrap=UnityEngine.Object.FindObjectOfType<GameBootstrap>();
            bootstrap.InitializeConfiguration(player,entries.ToArray());EditorUtility.SetDirty(bootstrap);EditorSceneManager.SaveScene(main);
            var arenaScene=EditorSceneManager.OpenScene(Root+"/Scenes/DemoArena.unity");
            foreach(var old in UnityEngine.Object.FindObjectsOfType<TileMapRoot>())UnityEngine.Object.DestroyImmediate(old.gameObject);
            var arena=UnityEngine.Object.FindObjectOfType<ArenaController>();
            var sprite=AssetDatabase.LoadAllAssetsAtPath(Root+"/Art/Unit.asset").OfType<Sprite>().First();
            arena.ConfigureMap(sprite,UnityEngine.Object.FindObjectOfType<GoalZone>());EditorUtility.SetDirty(arena);EditorSceneManager.SaveScene(arenaScene);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Root+"/Scenes/GameMain.unity",true),new EditorBuildSettingsScene(Root+"/Scenes/DemoArena.unity",true)};
            if(!AssetDatabase.IsValidFolder(Root+"/Physics"))AssetDatabase.CreateFolder(Root,"Physics");
            string material=Root+"/Configuration/RunnerFriction.physicsMaterial2D";
            if(File.Exists(material))MoveAsset(material,Root+"/Physics/RunnerFriction.physicsMaterial2D");
            AssetDatabase.SaveAssets();
            ArchiveLegacy();AssetDatabase.Refresh();
            if(!string.IsNullOrEmpty(original)&&File.Exists(original))EditorSceneManager.OpenScene(original);
            else EditorSceneManager.OpenScene(Root+"/Scenes/GameMain.unity");
            Validate();
        }
        private static TrapConfig PrepareTrap(string id,string name)
        {
            string path="Assets/Config/"+name+".prefab",oldPath="Assets/Config/Traps/"+id+"Config.prefab";
            if(!File.Exists(path)&&File.Exists(oldPath))MoveAsset(oldPath,path);
            bool loaded=File.Exists(path);
            GameObject root=loaded?PrefabUtility.LoadPrefabContents(path):new GameObject(name+"参数");
            try
            {
                var entry=root.GetComponent<TrapConfig>()??root.AddComponent<TrapConfig>();
                if(entry.parameters==null||entry.parameters.prefab==null)
                {
                    var legacy=entry.legacyDefinition??AssetDatabase.LoadAssetAtPath<TrapDefinition>(Root+"/Configuration/"+id+".asset");
                    if(legacy==null)throw new InvalidOperationException("Cannot migrate "+id);
                    entry.parameters=new TrapParameters();ParameterSnapshot.CopyFields(legacy,entry.parameters);
                    if(legacy.geometryVersion<1)
                    {
                        var normal=TrapPlacementService.SurfaceNormal(legacy.placement);
                        Vector2 Offset(Vector2 size)=>new Vector2(normal.x*size.x*.5f,normal.y*size.y*.5f);
                        var rest=legacy.placementSize;var check=legacy.clearanceSize.x>0&&legacy.clearanceSize.y>0?legacy.clearanceSize:rest;
                        entry.parameters.footprintArea=new TrapArea(rest,Offset(rest));entry.parameters.placementArea=new TrapArea(check,Offset(check));entry.parameters.collisionArea=entry.parameters.footprintArea;
                        if(legacy.prefab is EraserDropTrap)entry.parameters.collisionArea=new TrapArea(new Vector2(5,2),Vector2.down*4);
                    }
                }
                entry.legacyDefinition=null;root.name=entry.parameters.displayName+"参数";
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{if(loaded)PrefabUtility.UnloadPrefabContents(root);else UnityEngine.Object.DestroyImmediate(root);}
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<TrapConfig>();
        }
        private static PlayerConfig PreparePlayer()
        {
            const string path="Assets/Config/Player.prefab";
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing.GetComponent<PlayerConfig>();
            var root=new GameObject("玩家参数");var entry=root.AddComponent<PlayerConfig>();
            var legacy=AssetDatabase.LoadAssetAtPath<GameConfig>(Root+"/Configuration/PartyGameConfig.asset");
            if(legacy!=null)ParameterSnapshot.CopyFields(legacy,entry.parameters);
            var level=AssetDatabase.LoadAssetAtPath<LevelDefinition>(Root+"/Configuration/DemoLevel.asset");
            if(level!=null){entry.parameters.spawn=level.spawn;entry.parameters.goalCenter=level.goalCenter;entry.parameters.goalSize=level.goalSize;entry.parameters.fallLimit=level.fallLimit;}
            PrefabUtility.SaveAsPrefabAsset(root,path);UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<PlayerConfig>();
        }
        private static void MoveAsset(string from,string to){string error=AssetDatabase.MoveAsset(from,to);if(!string.IsNullOrEmpty(error))throw new IOException(error);}
        private static void ArchiveLegacy()
        {
            string project=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            string history=Path.Combine(project,"PrototypeHistory","ConfigBeforeInlinePrefabs-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            void MoveDirectory(string relative)
            {
                var source=Path.GetFullPath(Path.Combine(project,relative));
                if(!Directory.Exists(source))return;
                var destination=Path.GetFullPath(Path.Combine(history,relative.Replace('/','_')));
                if(!source.StartsWith(Path.Combine(project,"Assets")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||!destination.StartsWith(Path.Combine(project,"PrototypeHistory")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new IOException("Archive path outside project.");
                Directory.CreateDirectory(history);Directory.Move(source,destination);if(File.Exists(source+".meta"))File.Move(source+".meta",destination+".meta");
            }
            MoveDirectory(Root+"/Configuration");MoveDirectory(Root+"/Maps");
            if(Directory.Exists("Assets/Config/Traps")&&!Directory.EnumerateFileSystemEntries("Assets/Config/Traps").Any())MoveDirectory("Assets/Config/Traps");
            foreach(string name in new[]{"Bootstrap","Sandbox"})
            {
                string source=Root+"/Scenes/"+name+".unity";
                if(!File.Exists(source))continue;Directory.CreateDirectory(history);File.Move(source,Path.Combine(history,name+".unity"));if(File.Exists(source+".meta"))File.Move(source+".meta",Path.Combine(history,name+".unity.meta"));
            }
        }
        public static void Validate()
        {
            string[] paths={"Player","Pencil","BlackHole","Eraser","BubbleGun","SodaBottle","AdhesiveTape","TapePendulum"};
            foreach(var name in paths)
            {
                var root=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/"+name+".prefab");
                if(root==null)throw new InvalidOperationException("Missing config "+name);
                int missing=root.GetComponentsInChildren<Transform>(true).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                if(missing!=0)throw new InvalidOperationException("Missing script on "+name);
                var trap=root.GetComponent<TrapConfig>();if(trap!=null&&(trap.legacyDefinition!=null||trap.parameters.prefab==null))throw new InvalidOperationException("Invalid inline trap parameters "+name);
            }
            ConfigMapFile.Load();Directory.CreateDirectory("TestResults");File.WriteAllText("TestResults/config-cleanup-validation.txt","PASS: eight inline parameter prefabs; map.json ready; legacy config archived. "+DateTime.Now.ToString("s"));
            Debug.Log("CONFIG_CLEANUP_PASS: Player + 7 traps + map.json.");
        }
    }
    public sealed class ConfigMapBuildExport:IPostprocessBuildWithReport
    {
        public int callbackOrder=>0;
        public void OnPostprocessBuild(BuildReport report)
        {
            ConfigMapFile.Load();var directory=Path.Combine(Path.GetDirectoryName(report.summary.outputPath),"Config");Directory.CreateDirectory(directory);File.Copy("Assets/Config/map.json",Path.Combine(directory,"map.json"),true);
            var source="Assets/Config/Maps";var destination=Path.Combine(directory,"Maps");
            if(Directory.Exists(source))
            {
                Directory.CreateDirectory(destination);
                foreach(var file in Directory.GetFiles(source,"*.json")){ConfigMapFile.Load(file);File.Copy(file,Path.Combine(destination,Path.GetFileName(file)),true);}
            }
        }
    }
}
