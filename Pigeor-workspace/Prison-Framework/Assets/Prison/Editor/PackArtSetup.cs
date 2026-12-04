using System;
using System.IO;
using System.Linq;
using Prison.Runtime;
using UnityEditor;
using UnityEngine;
namespace Prison.Editor
{
    public static class PackArtSetup
    {
        private const string Root="Assets/Prison/Resources/ArtPack/";
        [MenuItem("Prison/Art/Apply Supplied Art Pack")]
        public static void Prepare()
        {
            AssetDatabase.Refresh();
            foreach(var path in Directory.GetFiles(Root,"*.png",SearchOption.AllDirectories))
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;
                importer.maxTextureSize=path.Contains("/Menu/")?4096:2048;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.isReadable=false;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
            }
            Update("PaperPencil",go=>{go.transform.Find("Idle").GetComponent<SpriteRenderer>().sprite=Load("Traps/PencilIdle");go.transform.Find("Extended").GetComponent<SpriteRenderer>().sprite=Load("Traps/PencilLong");});
            Update("PaperBlackHole",go=>go.transform.Find("Core").GetComponent<SpriteRenderer>().sprite=Load("Traps/BlackHole"));
            Update("PaperEraser",go=>{go.transform.Find("Support").GetComponent<SpriteRenderer>().sprite=Load("Traps/EraserSupport");go.transform.Find("Eraser/Drawing").GetComponent<SpriteRenderer>().sprite=Load("Traps/EraserStone");});
            Update("BubbleGun",go=>go.transform.Find("Body").GetComponent<SpriteRenderer>().sprite=Load("Traps/BubbleGun"));
            Update("SodaBottle",go=>go.transform.Find("Body").GetComponent<SpriteRenderer>().sprite=Load("Traps/SodaBottle"));
            Update("AdhesiveTape",go=>go.transform.Find("Drawing").GetComponent<SpriteRenderer>().sprite=Load("Traps/AdhesiveTape"));
            Update("TapePendulum",go=>go.transform.Find("Bob/Drawing").GetComponent<SpriteRenderer>().sprite=Load("Traps/TapePendulum"));
            foreach(var name in new[]{"Pencil","BlackHole","Eraser","BubbleGun","SodaBottle","AdhesiveTape","TapePendulum"})
            {
                string path="Assets/Config/"+name+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
                try{root.GetComponent<TrapConfig>().parameters.icon=Load(name=="Eraser"?"Traps/EraserStone":name=="AdhesiveTape"?"Traps/AdhesiveTape":"Stickers/"+name);PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            AssetDatabase.SaveAssets();Validate();
        }
        private static Sprite Load(string name){var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+name+".png");if(sprite==null)throw new InvalidOperationException("Missing artwork: "+name);return sprite;}
        private static void Update(string name,Action<GameObject> change)
        {string path="Assets/Prison/Prefabs/"+name+".prefab";var root=PrefabUtility.LoadPrefabContents(path);try{change(root);PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}}
        public static void Validate()
        {
            foreach(var name in new[]{"Pencil","BlackHole","Eraser","BubbleGun","SodaBottle","AdhesiveTape","TapePendulum"})
            {
                var config=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/"+name+".prefab").GetComponent<TrapConfig>();
                if(config.parameters.icon==null||!AssetDatabase.GetAssetPath(config.parameters.icon).StartsWith(Root))throw new InvalidOperationException("Old icon: "+name);
                foreach(var renderer in config.parameters.prefab.GetComponentsInChildren<SpriteRenderer>())if(renderer.sprite!=null&&!AssetDatabase.GetAssetPath(renderer.sprite).StartsWith(Root))throw new InvalidOperationException("Old renderer: "+name);
            }
            Debug.Log("PACK_ART_VALIDATION_PASS");
        }
    }
}
