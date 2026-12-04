using System;
using UnityEditor;
using UnityEngine;
namespace Prison.Editor
{
    public static class ColaAnimationSetup
    {
        [MenuItem("Prison/Art/Prepare Cola Animation")]
        public static void Prepare()
        {
            AssetDatabase.Refresh();
            for(int i=0;i<10;i++)
            {
                string path="Assets/Prison/Resources/ArtPack/Effects/SodaAnimation/Frame"+i.ToString("00")+".png";
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);if(importer==null)throw new InvalidOperationException("Missing frame "+i);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;importer.maxTextureSize=2048;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteAlignment=(int)SpriteAlignment.Center;importer.SetTextureSettings(settings);importer.SaveAndReimport();
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(sprite==null||sprite.rect.size!=new Vector2(1750,935))throw new InvalidOperationException("Frame canvas changed: "+i);
            }
            Debug.Log("COLA_ANIMATION_IMPORT_PASS: 10 aligned 1750x935 frames.");
        }
    }
}
