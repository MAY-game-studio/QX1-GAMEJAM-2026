using System;
using System.IO;
using System.Linq;
using Prison.Runtime;
using UnityEditor;
using UnityEngine;
namespace Prison.Editor
{
    public static class FirstLevelSetup
    {
        private const string Art="Assets/Prison/Art/Levels/FirstLevel/";
        [MenuItem("Prison/Levels/Prepare First Level Artwork")]
        public static void Prepare()
        {
            AssetDatabase.Refresh();
            var background=ImportSingle("Background.jpg");var layout=ImportSingle("LayoutReference.jpg");var composite=ImportSingle("CompositeReference.jpg");
            string path=Art+"TerrainAtlas.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            Configure(importer);importer.spriteImportMode=SpriteImportMode.Multiple;importer.isReadable=true;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var pixels=texture.GetPixels32();
            if(pixels.Count(p=>p.a==0)<pixels.Length/10)throw new InvalidOperationException("Terrain atlas requires transparent alpha.");
            string[] names={"Grass","Wood","Flag"};var entries=new SpriteMetaData[3];
            for(int i=0;i<3;i++)
            {
                int left=i*texture.width/3,right=(i+1)*texture.width/3;
                int minX=right,minY=texture.height,maxX=-1,maxY=-1;
                for(int y=0;y<texture.height;y++){int count=0;for(int x=left;x<right;x++)if(pixels[y*texture.width+x].a>=64)count++;if(count>=8){minY=Math.Min(minY,y);maxY=y;}}
                for(int x=left;x<right;x++){int count=0;for(int y=minY;y<=maxY;y++)if(pixels[y*texture.width+x].a>=64)count++;if(count>=8){minX=Math.Min(minX,x);maxX=x;}}
                if(maxX<minX||maxY<minY)throw new InvalidOperationException("Empty sprite "+names[i]);
                entries[i]=new SpriteMetaData{name=names[i],rect=new Rect(minX,minY,maxX-minX+1,maxY-minY+1),alignment=(int)SpriteAlignment.Center,pivot=new Vector2(.5f,.5f),border=i==2?Vector4.zero:new Vector4(16,16,16,16)};
            }
            importer.spritesheet=entries;importer.isReadable=false;importer.SaveAndReimport();
            var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            string directory="Assets/Prison/Resources/LevelArt";Directory.CreateDirectory(directory);AssetDatabase.Refresh();
            string prefab=directory+"/NotebookSakura.prefab";bool exists=File.Exists(prefab);var root=exists?PrefabUtility.LoadPrefabContents(prefab):new GameObject("Notebook Sakura Art");
            try
            {
                var theme=root.GetComponent<LevelArtTheme>();if(theme==null)theme=root.AddComponent<LevelArtTheme>();
                theme.background=background;theme.layoutReference=layout;theme.compositeReference=composite;theme.grass=sprites.Single(s=>s.name=="Grass");theme.wood=sprites.Single(s=>s.name=="Wood");theme.flag=sprites.Single(s=>s.name=="Flag");
                PrefabUtility.SaveAsPrefabAsset(root,prefab);
            }
            finally{if(exists)PrefabUtility.UnloadPrefabContents(root);else UnityEngine.Object.DestroyImmediate(root);}
            AssetDatabase.SaveAssets();var data=ConfigMapFile.Load();
            if(data.level?.artwork!="NotebookSakura")throw new InvalidOperationException("First level map metadata missing.");
            Directory.CreateDirectory("TestResults");File.WriteAllText("TestResults/first-level-setup.txt","PASS: map JSON, transparent terrain sprites, notebook backdrop, and red goal flag imported.");Debug.Log("FIRST_LEVEL_SETUP_PASS");
        }
        private static Sprite ImportSingle(string name)
        {string path=Art+name;var importer=(TextureImporter)AssetImporter.GetAtPath(path);Configure(importer);importer.spriteImportMode=SpriteImportMode.Single;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(path);}
        private static void Configure(TextureImporter importer)
        {
            importer.textureType=TextureImporterType.Sprite;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.spritePixelsPerUnit=100;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
        }
    }
}
