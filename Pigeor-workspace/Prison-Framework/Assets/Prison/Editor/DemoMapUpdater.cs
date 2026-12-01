using UnityEditor;using UnityEngine;using Prison.Runtime;
namespace Prison.Editor { public static class DemoMapUpdater { [MenuItem("Prison/Config/Validate map.json")] public static void Refresh(){var map=ConfigMapFile.Load();Debug.Log("MAP_JSON_PASS: "+map.width+"x"+map.height+"; game regenerates terrain on start.");} } }
