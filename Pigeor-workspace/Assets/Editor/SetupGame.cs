using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class SetupGame {
 public static void Create(){var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);new GameObject("Prison Game").AddComponent<PrisonGame>();PrisonGame.EnsureCamera();EditorSceneManager.SaveScene(scene,"Assets/Game.unity");EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Game.unity",true)};PlayerSettings.productName="画地为牢";PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;AssetDatabase.SaveAssets();}
}

