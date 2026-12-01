using System;
using System.IO;
using System.Linq;
using Prison.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;

namespace Prison.Editor
{
    public sealed class TileMapImporterWindow : EditorWindow
    {
        private TileMapData preview;
        private string jsonPath, error;
        private Vector2 origin;
        private Sprite sprite;

        [MenuItem("Prison/Level Editor/Open Web Editor")]
        public static void OpenWebEditor()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../Tools/LevelEditor/index.html"));
            if (!File.Exists(path)) { EditorUtility.DisplayDialog("未找到网页编辑器", path, "确定"); return; }
            Application.OpenURL(new Uri(path).AbsoluteUri);
        }
        [MenuItem("Prison/Level Editor/Import JSON Map")]
        public static void Open() { GetWindow<TileMapImporterWindow>("地图导入").minSize = new Vector2(420, 360); }
        private void OnGUI()
        {
            EditorGUILayout.LabelField("网页地图导入", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("选择导出的 JSON，保存为地图资产，再生成场景墙体。原点为左下角；空气不生成对象。", MessageType.Info);
            GUI.enabled = !EditorApplication.isPlaying;
            if (GUILayout.Button("选择地图 JSON", GUILayout.Height(30)))
            {
                string path = EditorUtility.OpenFilePanel("选择地图", "", "json");
                if (!string.IsNullOrEmpty(path)) Load(path);
            }
            if (preview != null)
            {
                EditorGUILayout.LabelField("文件", jsonPath);
                EditorGUILayout.LabelField("名称", preview.name);
                EditorGUILayout.LabelField("尺寸", preview.width + " × " + preview.height + " 格 / 每格 " + preview.cellSize + " 单位");
                EditorGUILayout.LabelField("合并后墙体", preview.MergeWalls().Count.ToString());
                origin = EditorGUILayout.Vector2Field("场景原点偏移", origin);
                sprite = (Sprite)EditorGUILayout.ObjectField("墙体 Sprite", sprite, typeof(Sprite), false);
                EditorGUILayout.HelpBox("墙体使用 Ground 层（9）与 BoxCollider2D。导入会新建独立根对象，不删除已有场景内容。若叠加在 Sandbox 中，请手动移除旧地形。", MessageType.None);
                if (GUILayout.Button("保存资产并生成墙体", GUILayout.Height(36))) Generate();
            }
            GUI.enabled = true;
            if (EditorApplication.isPlaying) EditorGUILayout.HelpBox("请停止 Play 后导入地图。", MessageType.Warning);
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
        }
        private void Load(string path)
        {
            try
            {
                if (new FileInfo(path).Length > 2 * 1024 * 1024) throw new ArgumentException("文件超过 2 MB。");
                preview = TileMapData.Parse(File.ReadAllText(path)); jsonPath = path; error = null;
                if (sprite == null) sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Prison/Art/Unit.asset").OfType<Sprite>().FirstOrDefault();
            }
            catch (Exception e) when (e is ArgumentException || e is IOException || e is UnauthorizedAccessException)
            { preview = null; error = e.Message; }
        }
        private void Generate()
        {
            if (preview == null || EditorApplication.isPlaying) return;
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) { error = "请退出 Prefab 编辑模式后导入。"; return; }
            if (sprite == null) { error = "请选择墙体 Sprite。"; return; }
            if (preview.MergeWalls().Count > 3000 && !EditorUtility.DisplayDialog("较大的地图", "合并后墙体仍超过 3000 个，生成可能需要一些时间。是否继续？", "生成", "取消")) return;
            if (!float.IsFinite(origin.x) || !float.IsFinite(origin.y)) { error = "原点坐标无效。"; return; }
            string path = EditorUtility.SaveFilePanelInProject("保存地图资产", "TileMap", "asset", "选择地图资产保存位置");
            if (string.IsNullOrEmpty(path)) return;
            if (AssetDatabase.LoadMainAssetAtPath(path) != null) { error = "该位置已有资产，请使用新名称，避免覆盖。"; return; }
            var asset = CreateInstance<TileMapAsset>(); asset.data = preview;
            AssetDatabase.CreateAsset(asset, path);
            var root = GenerateGeometry(asset, sprite, origin);
            Undo.RegisterCreatedObjectUndo(root, "Import Tile Map");
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;
            EditorSceneManager.MarkSceneDirty(root.scene);
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
            error = null;
        }
        public static GameObject GenerateGeometry(TileMapAsset asset,Sprite sprite,Vector2 origin)=>TileMapGeometry.Generate(asset,sprite,origin);
    }
}
