using UnityEditor;
using UnityEngine;
namespace Prison.Editor
{
    public static class NotebookMenuSetup
    {
        public static void Prepare()
        {
            AssetDatabase.Refresh();foreach(string name in new[]{"NotebookFront","NotebookBack"})
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Prison/Resources/Menu/"+name+".png");importer.textureType=TextureImporterType.Default;importer.maxTextureSize=4096;importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();Debug.Log("NOTEBOOK_MENU_SETUP_PASS");
        }
    }
}
