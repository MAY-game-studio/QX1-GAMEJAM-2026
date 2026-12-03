using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Prison.Editor
{
    public static class PlayerAnimationPreview
    {
        public static void Capture()
        {
            var objects=new List<GameObject>();var old=RenderTexture.active;var target=new RenderTexture(1600,1000,24);var pixels=new Texture2D(1600,1000,TextureFormat.RGB24,false);
            try
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prison/Prefabs/RunnerCharacter.prefab");
                string[] names={"Idle","Run","Jump","Crouch","Dizzy","Die"};
                for(int i=0;i<names.Length;i++)
                {
                    var actor=(GameObject)PrefabUtility.InstantiatePrefab(prefab);objects.Add(actor);actor.GetComponent<Animator>().enabled=false;
                    actor.transform.position=new Vector3(1000+(i%3-1)*10,i<3?4:-4,0);
                    var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Prison/Animations/Player/"+names[i]+".anim");clip.SampleAnimation(actor,names[i]=="Die"?clip.length-.01f:.2f);
                    var label=new GameObject(names[i]);objects.Add(label);label.transform.position=actor.transform.position+Vector3.down;var text=label.AddComponent<TextMesh>();text.text=names[i];text.font=Font.CreateDynamicFontFromOSFont("Arial",32);text.fontSize=32;text.characterSize=.18f;text.anchor=TextAnchor.MiddleCenter;text.color=new Color(.15f,.18f,.2f);label.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;
                }
                var cameraObject=new GameObject("Animation preview camera");objects.Add(cameraObject);var camera=cameraObject.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=10;camera.transform.position=new Vector3(1001,1,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.91f,.92f,.88f);camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,1600,1000),0,0);pixels.Apply();var colors=pixels.GetPixels32();Directory.CreateDirectory("TestResults");using(var writer=new BinaryWriter(File.Create("TestResults/player-animation-preview.bmp")))
                {
                    int bytes=1600*1000*3;writer.Write((ushort)0x4D42);writer.Write(54+bytes);writer.Write(0);writer.Write(54);writer.Write(40);writer.Write(1600);writer.Write(1000);writer.Write((ushort)1);writer.Write((ushort)24);writer.Write(0);writer.Write(bytes);for(int i=0;i<4;i++)writer.Write(0);foreach(var c in colors){writer.Write(c.b);writer.Write(c.g);writer.Write(c.r);}
                }
                Debug.Log("PLAYER_ANIMATION_PREVIEW_PASS");
            }
            finally{RenderTexture.active=old;foreach(var go in objects)Object.DestroyImmediate(go);Object.DestroyImmediate(pixels);target.Release();Object.DestroyImmediate(target);}
        }
    }
}
