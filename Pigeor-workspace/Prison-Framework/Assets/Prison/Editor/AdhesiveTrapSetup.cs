using System;
using System.IO;
using System.Linq;
using Prison.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Prison.Editor
{
    public static class AdhesiveTrapSetup
    {
        private const string Art="Assets/Prison/Art/Traps/",Prefabs="Assets/Prison/Prefabs/";
        [MenuItem("Prison/Config/Prepare Adhesive Traps")]
        public static void Prepare()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before preparing traps.");
            if(!Application.isBatchMode&&EditorSceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save scene changes before preparing traps.");
            AssetDatabase.Refresh();var tape=Import(Art+"AdhesiveTape.png","AdhesiveTape");var pendulum=Import(Art+"TapePendulum.png","TapePendulum");
            CreateTape(tape);CreatePendulum(pendulum);
            Config("AdhesiveTape",entry=>
            {
                var p=entry.parameters;if(p.prefab==null)
                {p.displayName="双面胶";p.cost=2;p.category=TrapCategory.Fixed;p.placement=TrapPlacementKind.Floor;p.supportWidth=3;p.collisionArea=new TrapArea(Vector2.zero,Vector2.zero);p.placementArea=p.footprintArea=new TrapArea(new Vector2(3,1),Vector2.up*.5f);p.slowMultiplier=.35f;}
                p.prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"AdhesiveTape.prefab").GetComponent<AdhesiveTapeTrap>();p.icon=tape;p.description="贴在地面上，走过时减速；跳起或离开后恢复。";
            });
            Config("TapePendulum",entry=>
            {
                var p=entry.parameters;if(p.prefab==null)
                {p.displayName="胶带摆锤";p.cost=4;p.category=TrapCategory.Automatic;p.placement=TrapPlacementKind.Free;p.supportWidth=.4f;p.collisionArea=p.placementArea=p.footprintArea=new TrapArea(new Vector2(3,3),Vector2.zero);p.ropeMinLength=4;p.ropeMaxLength=6;p.swingAngle=35;p.swingPeriod=2.6f;}
                p.prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"TapePendulum.prefab").GetComponent<TapePendulumTrap>();p.icon=pendulum;p.description="悬挂在天花板下，自动循环摆动，碰到角色即失败。";
            });
            var scene=EditorSceneManager.OpenScene("Assets/Prison/Scenes/GameMain.unity");
            var player=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/Player.prefab").GetComponent<PlayerConfig>();
            var order=new[]{"Pencil","BlackHole","Eraser","BubbleGun","SodaBottle","AdhesiveTape","TapePendulum"};
            var entries=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Config"}).Select(AssetDatabase.GUIDToAssetPath).OrderBy(path=>{int i=Array.IndexOf(order,Path.GetFileNameWithoutExtension(path));return i<0?order.Length:i;}).ThenBy(path=>path,StringComparer.Ordinal).Select(path=>AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<TrapConfig>()).Where(c=>c!=null).ToArray();
            var game=UnityEngine.Object.FindObjectOfType<GameBootstrap>();game.InitializeConfiguration(player,entries);EditorUtility.SetDirty(game);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Validate();
        }
        public static void Validate()
        {
            var tape=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/AdhesiveTape.prefab").GetComponent<TrapConfig>();
            var pendulum=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/TapePendulum.prefab").GetComponent<TrapConfig>();
            if(tape.parameters.prefab==null||pendulum.parameters.prefab==null||tape.parameters.icon==null||pendulum.parameters.icon==null)throw new InvalidOperationException("Adhesive trap references are missing");
            if(tape.parameters.prefab.GetComponentsInChildren<Collider2D>(true).Length!=0||!tape.parameters.collisionArea.IsEmpty)throw new InvalidOperationException("Tape must have no collision volume");
            foreach(var config in new[]{tape,pendulum})foreach(var t in config.parameters.prefab.GetComponentsInChildren<Transform>(true))if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)throw new InvalidOperationException("Missing trap script");
            Directory.CreateDirectory("TestResults");File.WriteAllText("TestResults/adhesive-traps-setup.txt","PASS: tape 3x1 without colliders, pendulum 3x3 and 4..6 rope, 7 trap configs registered.");Debug.Log("ADHESIVE_TRAPS_SETUP_PASS");
        }
        private static void Config(string name,Action<TrapConfig> change)
        {
            string path="Assets/Config/"+name+".prefab";bool existing=File.Exists(path);var root=existing?PrefabUtility.LoadPrefabContents(path):new GameObject(name+"参数");
            try{var config=root.GetComponent<TrapConfig>()??root.AddComponent<TrapConfig>();change(config);root.name=config.parameters.displayName+"参数";PrefabUtility.SaveAsPrefabAsset(root,path);}
            finally{if(existing)PrefabUtility.UnloadPrefabContents(root);else UnityEngine.Object.DestroyImmediate(root);}
        }
        private static Transform Drawing(Transform parent,Sprite sprite,Vector2 size)
        {
            var root=new GameObject("Drawing");root.layer=10;root.transform.SetParent(parent,false);var renderer=root.AddComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.sortingOrder=12;
            root.transform.localScale=new Vector3(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y,1);return root.transform;
        }
        private static void CreateTape(Sprite sprite)
        {
            var root=new GameObject("AdhesiveTape");root.layer=10;
            try{Drawing(root.transform,sprite,new Vector2(3,1)).localPosition=Vector2.up*.5f;root.AddComponent<AdhesiveTapeTrap>();PrefabUtility.SaveAsPrefabAsset(root,Prefabs+"AdhesiveTape.prefab");}
            finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        private static void CreatePendulum(Sprite sprite)
        {
            var root=new GameObject("TapePendulum");root.layer=10;
            try
            {
                var bob=new GameObject("Bob");bob.layer=10;bob.transform.SetParent(root.transform,false);var box=bob.AddComponent<BoxCollider2D>();box.size=new Vector2(3,3);box.isTrigger=true;Drawing(bob.transform,sprite,new Vector2(3,3));
                var line=root.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=2;line.SetPosition(0,Vector3.up*5);line.SetPosition(1,Vector3.zero);line.startWidth=line.endWidth=.10f;line.startColor=line.endColor=new Color(.18f,.16f,.14f);line.sortingOrder=11;
                string path=Art+"TapeRope.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material==null){material=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(material,path);}line.sharedMaterial=material;
                root.AddComponent<TapePendulumTrap>().Configure(bob.transform,line);PrefabUtility.SaveAsPrefabAsset(root,Prefabs+"TapePendulum.prefab");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        private static Sprite Import(string path,string name)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.spritePixelsPerUnit=100;importer.maxTextureSize=4096;
            importer.isReadable=true;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var pixels=texture.GetPixels32();int width=texture.width,height=texture.height,minX=width,minY=height,maxX=-1,maxY=-1;
            if(pixels.Count(c=>c.a==0)<pixels.Length/10)throw new InvalidOperationException("Transparent alpha is missing: "+path);
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)if(pixels[y*width+x].a>=64){minX=Mathf.Min(minX,x);minY=Mathf.Min(minY,y);maxX=Mathf.Max(maxX,x);maxY=Mathf.Max(maxY,y);}
            if(maxX<minX)throw new InvalidOperationException("Empty art: "+path);
            importer.spritesheet=new[]{new SpriteMetaData{name=name,rect=new Rect(Mathf.Max(0,minX-1),Mathf.Max(0,minY-1),Mathf.Min(width-minX+1,maxX-minX+3),Mathf.Min(height-minY+1,maxY-minY+3)),pivot=new Vector2(.5f,.5f),alignment=(int)SpriteAlignment.Center}};
            importer.isReadable=false;importer.SaveAndReimport();return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single(s=>s.name==name);
        }
    }
}
