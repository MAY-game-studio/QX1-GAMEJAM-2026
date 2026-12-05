using System;
using System.IO;
using System.Linq;
using Prison.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Prison.Editor
{
    public static class BubbleTrapSetup
    {
        private const string Art="Assets/Prison/Art/Traps/";
        private const string Prefabs="Assets/Prison/Prefabs/";
        [MenuItem("Prison/Config/Prepare Bubble Traps")]
        public static void Prepare()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before preparing traps.");
            if(!Application.isBatchMode&&EditorSceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save scene changes before preparing traps.");
            AssetDatabase.Refresh();
            var eraser=Import(Art+"EraserSheet.png",new[]{"EraserSupport","EraserStone"},true);
            var hole=Import(Art+"BlackHole.png",new[]{"BlackHole"},false)[0];
            var gun=Import(Art+"BubbleGun.png",new[]{"BubbleGun"},false)[0];
            var soda=Import(Art+"SodaBottle.png",new[]{"SodaBottle"},false)[0];
            UpdateArt("PaperEraser",root=>{root.transform.Find("Support").GetComponent<SpriteRenderer>().sprite=eraser[0];root.transform.Find("Eraser/Drawing").GetComponent<SpriteRenderer>().sprite=eraser[1];});
            UpdateArt("PaperBlackHole",root=>root.transform.Find("Core").GetComponent<SpriteRenderer>().sprite=hole);
            EditConfig("Eraser",entry=>entry.parameters.icon=eraser[1]);EditConfig("BlackHole",entry=>entry.parameters.icon=hole);
            CreateEmitter<BubbleGunTrap>("BubbleGun",gun);CreateEmitter<SodaBottleTrap>("SodaBottle",soda);
            EditConfig("BubbleGun",entry=>
            {
                bool fresh=entry.parameters.prefab==null;
                var p=entry.parameters;if(fresh){Defaults(p);p.displayName="泡泡枪";p.cost=4;p.category=TrapCategory.Automatic;p.delay=.35f;p.projectileInterval=2;p.projectileSpeed=8;p.projectileLifetime=2;p.bubbleRadius=.55f;p.captureDuration=1.25f;p.muzzleOffset=new Vector2(1.2f,.45f);}
                p.prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"BubbleGun.prefab").GetComponent<BubbleGunTrap>();p.icon=gun;
                p.description="自动发射泡泡，短暂困住角色。确认位置后用方向键选择朝向。";
            });
            EditConfig("SodaBottle",entry=>
            {
                bool fresh=entry.parameters.prefab==null;
                var p=entry.parameters;if(fresh){Defaults(p);p.displayName="汽水瓶";p.cost=3;p.category=TrapCategory.Manual;p.cooldown=3;p.burstDuration=1.2f;p.projectileInterval=.12f;p.projectileSpeed=15;p.projectileLifetime=.3f;p.bubbleRadius=.35f;p.force=12;p.muzzleOffset=new Vector2(1.2f,.1f);}
                p.prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"SodaBottle.prefab").GetComponent<SodaBottleTrap>();p.icon=soda;
                p.description="手动喷射直线气泡推动角色。确认位置后用方向键选择朝向。";
            });
            var scene=EditorSceneManager.OpenScene("Assets/Prison/Scenes/GameMain.unity");
            var player=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/Player.prefab").GetComponent<PlayerConfig>();
            var names=new[]{"Pencil","BlackHole","Eraser","BubbleGun","SodaBottle"}.Concat(AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Config"}).Select(AssetDatabase.GUIDToAssetPath).Where(path=>AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<TrapConfig>()!=null).Select(Path.GetFileNameWithoutExtension)).Distinct().ToArray();
            var entries=names.Select(name=>AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/"+name+".prefab").GetComponent<TrapConfig>()).ToArray();
            var bootstrap=UnityEngine.Object.FindObjectOfType<GameBootstrap>();bootstrap.InitializeConfiguration(player,entries);EditorUtility.SetDirty(bootstrap);EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();Validate();
        }
        private static void Defaults(TrapParameters p)
        {p.directional=true;p.placement=TrapPlacementKind.Free;p.collisionArea=p.placementArea=p.footprintArea=new TrapArea(new Vector2(2,3),Vector2.zero);}
        private static void EditConfig(string name,Action<TrapConfig> change)
        {
            string path="Assets/Config/"+name+".prefab";bool exists=File.Exists(path);var root=exists?PrefabUtility.LoadPrefabContents(path):new GameObject(name+"参数");
            try{var entry=root.GetComponent<TrapConfig>();if(entry==null)entry=root.AddComponent<TrapConfig>();change(entry);root.name=entry.parameters.displayName+"参数";PrefabUtility.SaveAsPrefabAsset(root,path);}
            finally{if(exists)PrefabUtility.UnloadPrefabContents(root);else UnityEngine.Object.DestroyImmediate(root);}
        }
        private static void UpdateArt(string name,Action<GameObject> update)
        {
            string path=Prefabs+name+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
            try{update(root);PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        private static void CreateEmitter<T>(string name,Sprite sprite)where T:DirectionalTrapActor
        {
            string path=Prefabs+name+".prefab";bool exists=File.Exists(path);var root=exists?PrefabUtility.LoadPrefabContents(path):new GameObject(name);root.layer=10;
            try
            {
                var box=root.GetComponent<BoxCollider2D>();if(box==null)box=root.AddComponent<BoxCollider2D>();box.size=new Vector2(2,3);box.offset=Vector2.zero;box.isTrigger=true;
                var body=root.transform.Find("Body");if(body==null){var child=new GameObject("Body");child.layer=10;child.transform.SetParent(root.transform,false);body=child.transform;}
                var renderer=body.GetComponent<SpriteRenderer>();if(renderer==null)renderer=body.gameObject.AddComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.flipX=true;renderer.sortingOrder=10;
                var b=sprite.bounds;float fit=Mathf.Min(2/b.size.x,3/b.size.y);var scale=new Vector3(fit,fit,1);body.localScale=scale;body.localPosition=-Vector3.Scale(b.center,scale);
                if(root.GetComponent<T>()==null)root.AddComponent<T>();PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{if(exists)PrefabUtility.UnloadPrefabContents(root);else UnityEngine.Object.DestroyImmediate(root);}
        }
        private static Sprite[] Import(string path,string[] names,bool vertical)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.isReadable=true;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.spritePixelsPerUnit=100;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var pixels=texture.GetPixels32();int w=texture.width,h=texture.height;
            if(pixels.Count(p=>p.a==0)<pixels.Length/10)throw new InvalidOperationException("Transparent alpha missing: "+path);
            var metadata=new SpriteMetaData[names.Length];
            for(int i=0;i<names.Length;i++)
            {
                var roi=new RectInt(0,0,w,h);if(names.Length==2&&vertical)roi=i==0?new RectInt(0,h/2,w,h-h/2):new RectInt(0,0,w,h/2);
                var crop=Bounds(pixels,w,roi);metadata[i]=new SpriteMetaData{name=names[i],rect=new Rect(crop.x,crop.y,crop.width,crop.height),alignment=(int)SpriteAlignment.Center,pivot=new Vector2(.5f,.5f)};
            }
            importer.spritesheet=metadata;importer.isReadable=false;importer.SaveAndReimport();
            var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();return names.Select(name=>sprites.Single(sprite=>sprite.name==name)).ToArray();
        }
        private static RectInt Bounds(Color32[] pixels,int width,RectInt roi)
        {
            int minX=roi.xMax,minY=roi.yMax,maxX=-1,maxY=-1;
            for(int y=roi.yMin;y<roi.yMax;y++){int count=0;for(int x=roi.xMin;x<roi.xMax;x++)if(pixels[y*width+x].a>=64)count++;if(count>=8){minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}}
            if(maxY<minY)throw new InvalidOperationException("Sprite region is empty.");
            for(int x=roi.xMin;x<roi.xMax;x++){int count=0;for(int y=minY;y<=maxY;y++)if(pixels[y*width+x].a>=64)count++;if(count>=8){minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);}}
            minX=Mathf.Max(roi.xMin,minX-2);minY=Mathf.Max(roi.yMin,minY-2);maxX=Mathf.Min(roi.xMax-1,maxX+2);maxY=Mathf.Min(roi.yMax-1,maxY+2);return new RectInt(minX,minY,maxX-minX+1,maxY-minY+1);
        }
        public static void Validate()
        {
            foreach(var name in new[]{"Pencil","BlackHole","Eraser","BubbleGun","SodaBottle"})
            {
                var entry=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/"+name+".prefab").GetComponent<TrapConfig>();
                if(entry.parameters.prefab==null||entry.parameters.icon==null)throw new InvalidOperationException("Invalid trap references: "+name);
                int missing=entry.parameters.prefab.GetComponentsInChildren<Transform>(true).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                if(missing!=0)throw new InvalidOperationException("Missing trap script: "+name);
            }
            Directory.CreateDirectory("TestResults");File.WriteAllText("TestResults/bubble-traps-setup.txt","PASS: 5 trap configs, updated transparent eraser/black-hole art, and 2 directional emitters with 2x3 areas.");Debug.Log("BUBBLE_TRAPS_SETUP_PASS");
        }
    }
}
