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
            foreach(var name in new[]{"Player","Pencil","BlackHole","Eraser"})
            {
                string path="Assets/Config/"+name+".prefab";if(!File.Exists(path))return;
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                bool Valid(GameObject go)=>go!=null&&(name=="Player"?(Component)go.GetComponent<PlayerConfig>():go.GetComponent<TrapConfig>())!=null;
                if(!Valid(prefab))
                {
                    // New prefabs may have been imported before their assembly loaded.
                    AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
                    if(!Valid(AssetDatabase.LoadAssetAtPath<GameObject>(path))){Debug.LogError("配置 Prefab 脚本未就绪："+path);return;}
                }
            }
            Directory.CreateDirectory("TestResults");File.WriteAllText("TestResults/config-import-validation.txt","PASS: 4 inline config prefabs imported with their expected component types.");
        }
    }
}
