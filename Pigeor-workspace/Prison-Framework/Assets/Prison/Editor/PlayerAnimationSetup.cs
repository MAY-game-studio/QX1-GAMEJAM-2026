using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Prison.Runtime;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Prison.Editor
{
    public static class PlayerAnimationSetup
    {
        private const string Art="Assets/Prison/Art/PlayerV2/",DirectoryPath="Assets/Prison/Animations/Player/";
        [MenuItem("Prison/Player/Prepare Animator")]
        public static void Prepare()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before preparing player animations.");
            if(!Application.isBatchMode&&EditorSceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save the active scene first.");
            AssetDatabase.Refresh();Directory.CreateDirectory(DirectoryPath);AssetDatabase.Refresh();
            var idle=ImportSheet("Idle",5,"wait_player",1,null);
            var run=ImportSheet("Run",5,"run_player",1,idle.anchor);
            var jump=ImportSheet("Jump",1,"jump_player",0,idle.anchor);
            var crouch=ImportSheet("Crouch",4,"crouch_player",1,idle.anchor);
            var dizzy=ImportSheet("Dizzy",4,"dizzy_player",1,idle.anchor);
            var deathFrames=new List<Sprite>();Vector2? deathAnchor=null;for(int i=0;i<15;i++){var frame=ImportSheet("Die/Die"+i,1,"die_player"+i,0,deathAnchor);deathAnchor=frame.anchor;deathFrames.Add(frame.frames[0]);}
            var clips=new Dictionary<string,AnimationClip>{
                {"Idle",Clip("Idle",idle.frames,6,true)},
                {"Run",Clip("Run",run.frames,10,true)},
                {"Jump",Clip("Jump",jump.frames,10,true)},
                {"Crouch",Clip("Crouch",crouch.frames,8,true)},
                {"Dizzy",Clip("Dizzy",dizzy.frames,8,true)},
                {"Die",Clip("Die",deathFrames.ToArray(),12,false)}
            };
            string controllerPath=DirectoryPath+"Player.controller";var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if(controller==null)controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            foreach(var parameter in controller.parameters.ToArray())controller.RemoveParameter(parameter);
            foreach(var name in new[]{"Grounded","Moving","Crouching","Captured","Dead"})controller.AddParameter(name,AnimatorControllerParameterType.Bool);
            controller.AddParameter("RunRate",AnimatorControllerParameterType.Float);
            var machine=controller.layers[0].stateMachine;foreach(var state in machine.states.ToArray())machine.RemoveState(state.state);foreach(var transition in machine.anyStateTransitions.ToArray())machine.RemoveAnyStateTransition(transition);
            var states=new Dictionary<string,AnimatorState>();int row=0;
            foreach(var pair in clips){var state=machine.AddState(pair.Key,new Vector3(300,row++*70));state.motion=pair.Value;state.writeDefaultValues=false;states[pair.Key]=state;}
            machine.defaultState=states["Idle"];states["Run"].speedParameter="RunRate";states["Run"].speedParameterActive=true;
            void Transition(string name,params string[] conditions)
            {
                var t=machine.AddAnyStateTransition(states[name]);t.hasExitTime=false;t.duration=0;t.canTransitionToSelf=false;
                foreach(var condition in conditions)t.AddCondition(condition.StartsWith("!")?AnimatorConditionMode.IfNot:AnimatorConditionMode.If,0,condition.TrimStart('!'));
            }
            Transition("Die","Dead");Transition("Dizzy","!Dead","Captured");Transition("Crouch","!Dead","!Captured","Crouching");Transition("Jump","!Dead","!Captured","!Crouching","!Grounded");Transition("Run","!Dead","!Captured","!Crouching","Grounded","Moving");Transition("Idle","!Dead","!Captured","!Crouching","Grounded","!Moving");
            EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
            string prefabPath="Assets/Prison/Prefabs/RunnerCharacter.prefab";bool exists=File.Exists(prefabPath);var root=exists?PrefabUtility.LoadPrefabContents(prefabPath):new GameObject("RunnerCharacter");
            try
            {
                var drawing=root.GetComponent<SpriteRenderer>();if(drawing==null)drawing=root.AddComponent<SpriteRenderer>();drawing.sprite=idle.frames[0];drawing.color=Color.white;drawing.sortingOrder=20;
                var animator=root.GetComponent<Animator>();if(animator==null)animator=root.AddComponent<Animator>();animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.updateMode=AnimatorUpdateMode.Normal;
                var view=root.GetComponent<RunnerAnimationView>();if(view==null)view=root.AddComponent<RunnerAnimationView>();
                view.ConfigureReferences(idle.frames[0],crouch.frames[0]);
                var player=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/Player.prefab").GetComponent<PlayerConfig>();
                var size=player.parameters.standingSize;
                root.transform.localScale=new Vector3(size.x/drawing.sprite.bounds.size.x,size.y/drawing.sprite.bounds.size.y,1);PrefabUtility.SaveAsPrefabAsset(root,prefabPath);
            }
            finally{if(exists)PrefabUtility.UnloadPrefabContents(root);else UnityEngine.Object.DestroyImmediate(root);}
            var scene=EditorSceneManager.OpenScene("Assets/Prison/Scenes/DemoArena.unity");var motor=UnityEngine.Object.FindObjectOfType<RunnerMotor>();
            var previous=motor.transform.Find("RunnerCharacter");if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var character=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath),motor.transform);character.name="RunnerCharacter";character.transform.localPosition=Vector3.zero;
            var old=motor.transform.Find("Visual");if(old!=null)old.gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Directory.CreateDirectory("TestResults");File.WriteAllText("TestResults/player-animation-setup.txt","PASS: 34 transparent V2 sheet frames, 6 animation clips, Player Animator controller, RunnerCharacter prefab, and DemoArena integration.");Debug.Log("PLAYER_ANIMATION_SETUP_PASS");
        }
        private static AnimationClip Clip(string name,Sprite[] frames,float fps,bool loop)
        {
            string path=DirectoryPath+name+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}clip.frameRate=fps;
            var keys=frames.Select((sprite,index)=>new ObjectReferenceKeyframe{time=index/fps,value=sprite}).Concat(new[]{new ObjectReferenceKeyframe{time=frames.Length/fps,value=frames.Last()}}).ToArray();
            AnimationUtility.SetObjectReferenceCurve(clip,new EditorCurveBinding{path="",type=typeof(SpriteRenderer),propertyName="m_Sprite"},keys);
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(clip,settings);EditorUtility.SetDirty(clip);return clip;
        }
        private static (Sprite[] frames,Vector2 anchor) ImportSheet(string name,int count,string prefix,int first,Vector2? sourceAnchor)
        {
            string path=Art+name+".png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.maxTextureSize=name.StartsWith("Die/")?2048:8192;
            importer.isReadable=true;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.SaveAndReimport();
            importer.GetSourceTextureWidthAndHeight(out int sourceWidth,out int sourceHeight);
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var pixels=texture.GetPixels32();float ratioX=(float)texture.width/sourceWidth,ratioY=(float)texture.height/sourceHeight;
            var rects=new RectInt[count];for(int i=0;i<count;i++){int left=Mathf.RoundToInt((float)i*texture.width/count),right=Mathf.RoundToInt((float)(i+1)*texture.width/count);rects[i]=AlphaBounds(pixels,texture.width,new RectInt(left,0,right-left,texture.height));}
            Vector2 anchor=sourceAnchor??new Vector2(rects[0].center.x/ratioX,rects[0].yMin/ratioY);
            var entries=new SpriteMetaData[count];
            for(int i=0;i<count;i++)
            {
                var point=new Vector2((anchor.x+(float)i*sourceWidth/count)*ratioX,anchor.y*ratioY);var crop=rects[i];
                int left=Mathf.Min(crop.xMin,Mathf.FloorToInt(point.x)),bottom=Mathf.Min(crop.yMin,Mathf.FloorToInt(point.y));int right=Mathf.Max(crop.xMax,Mathf.CeilToInt(point.x)+1),top=Mathf.Max(crop.yMax,Mathf.CeilToInt(point.y)+1);crop=new RectInt(left,bottom,right-left,top-bottom);
                entries[i]=new SpriteMetaData{name=prefix+(count==1?"":(i+first).ToString()),rect=new Rect(crop.x/ratioX,crop.y/ratioY,crop.width/ratioX,crop.height/ratioY),alignment=(int)SpriteAlignment.Custom,pivot=new Vector2((point.x-crop.x)/crop.width,(point.y-crop.y)/crop.height)};
            }
            importer.spritePixelsPerUnit=100;importer.spritesheet=entries;importer.isReadable=false;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();return (entries.Select(e=>sprites.Single(sprite=>sprite.name==e.name)).ToArray(),anchor);
        }
        private static RectInt AlphaBounds(Color32[] pixels,int width,RectInt roi)
        {
            int minX=roi.xMax,minY=roi.yMax,maxX=-1,maxY=-1;
            for(int y=roi.yMin;y<roi.yMax;y++)for(int x=roi.xMin;x<roi.xMax;x++)if(pixels[y*width+x].a>=16){minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}
            if(maxX<minX)throw new InvalidOperationException("Empty player sheet cell: "+roi);return new RectInt(minX,minY,maxX-minX+1,maxY-minY+1);
        }
    }
}
