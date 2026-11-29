using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
// Repair the already open game scene after scripts reload, without recreating it.
[InitializeOnLoad]
public static class GameCameraRepair {
 static GameCameraRepair(){EditorApplication.delayCall+=Repair;}
 [MenuItem("画地为牢/修复游戏摄像机")]
 static void Repair(){if(EditorApplication.isPlayingOrWillChangePlaymode)return;var game=Object.FindObjectOfType<PrisonGame>();if(game==null||Camera.main!=null)return;PrisonGame.EnsureCamera();EditorSceneManager.MarkSceneDirty(game.gameObject.scene);}
}
