using System.IO;
using Prison.Runtime;
using UnityEditor;
using UnityEngine;
namespace Prison.Editor
{
    [InitializeOnLoad]
    public static class ConfigImportRepair
    {
        static ConfigImportRepair()
        {
            EditorApplication.delayCall+=ValidateImports;
            EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=ValidateImports;};
        }
        private static void ValidateImports()
        {
            if(EditorApplication.isCompiling||EditorApplication.isPlayingOrWillChangePlaymode)return;
            foreach(var levelArt in new[]{"Assets/Prison/Resources/LevelArt/NotebookSakura.prefab","Assets/Prison/Resources/LevelArt/NotebookWheat.prefab"})if(File.Exists(levelArt))
            {
                var theme=AssetDatabase.LoadAssetAtPath<GameObject>(levelArt);
                if(theme==null||theme.GetComponent<LevelArtTheme>()==null)AssetDatabase.ImportAsset(levelArt,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
            }
            foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prison/Prefabs"}))
            {
                string assetPath=AssetDatabase.GUIDToAssetPath(guid);var root=AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if(root!=null&&System.Array.Exists(root.GetComponentsInChildren<Transform>(true),t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0))AssetDatabase.ImportAsset(assetPath,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
            }
            foreach(var name in new[]{"Player","Pencil","BlackHole","Eraser","BubbleGun","SodaBottle"})
            {
                string path="Assets/Config/"+name+".prefab";if(!File.Exists(path))return;
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                bool Valid(GameObject go)=>go!=null&&(name=="Player"?go.GetComponent<PlayerConfig>()!=null:go.GetComponent<TrapConfig>()!=null&&go.GetComponent<TrapConfig>().parameters.prefab!=null);
                if(!Valid(prefab))
                {
                    // New prefabs may have been imported before their assembly loaded.
                    AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
                    if(!Valid(AssetDatabase.LoadAssetAtPath<GameObject>(path))){Debug.LogError("配置 Prefab 脚本未就绪："+path);return;}
                }
            }
            Directory.CreateDirectory("TestResults");File.WriteAllText("TestResults/config-import-validation.txt","PASS: 6 inline config prefabs imported with their expected component types.");
        }
    }
}
