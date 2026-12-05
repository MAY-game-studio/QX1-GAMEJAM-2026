using UnityEngine;
using UnityEngine.SceneManagement;
namespace Prison.Runtime
{
    public static class GameFont
    {
        private static Font main;
        public static Font Main
        {
            get
            {
                if(main==null)main=Resources.Load<Font>("Fonts/MaokenAssortedBlack");
                if(main==null)main=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},18);
                return main;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded-=ApplyWorldLabels;SceneManager.sceneLoaded+=ApplyWorldLabels;
        }
        private static void ApplyWorldLabels(Scene scene,LoadSceneMode mode)
        {
            var font=Main;if(font==null)return;
            foreach(var root in scene.GetRootGameObjects())foreach(var text in root.GetComponentsInChildren<TextMesh>(true))
            {
                text.font=font;var renderer=text.GetComponent<MeshRenderer>();if(renderer!=null)renderer.sharedMaterial=font.material;
            }
        }
    }
}
