using UnityEngine;
namespace Prison.Runtime
{
    public sealed partial class NotebookMenu
    {
        // Restore paper beneath the baked buttons, then composite separate sprites.
        // Hover motion never samples or warps the background.
        private const float HomeArtWidth=1546,HomeArtHeight=1032,HomeCropTop=23;
        private Texture2D homeArt;
        private Material homeMotion;
        private RenderTexture homeCanvas;
        private readonly float[] homeAmounts=new float[5],homeVelocities=new float[5];
        private readonly Vector4[] homeIcons=new Vector4[5],homeMotions=new Vector4[5],homeRestore=new Vector4[5];
        private static readonly Rect[] HomeIconRects={HomeArtworkRect(1121.5f,774.5f,172,122),HomeArtworkRect(1164,387,210,213),HomeArtworkRect(275,469,193,215),HomeArtworkRect(682,450,212,207),HomeArtworkRect(356,677,224,246)};
        private static readonly Rect[] HomeRestoreRects={new Rect(1084,709,247,207),new Rect(1158,358,222,225),new Rect(269,440,205,227),new Rect(676,421,224,219),new Rect(350,648,236,258)};
        private int homeUpdatedFrame=-1;
        private static Rect HomeArtworkRect(float x,float y,float width,float height)
        {
            float scale=720/HomeArtHeight,left=(1280-HomeArtWidth*scale)*.5f;
            return new Rect(left+x*scale,(y-HomeCropTop)*scale,width*scale,height*scale);
        }
        private bool EnsureIllustratedHome()
        {
            if(homeMotion!=null)return true;
            homeArt=Resources.Load<Texture2D>("ArtPack/Menu/HomePage");
            var shader=Resources.Load<Shader>("Menu/HomeMotion");
            if(homeArt==null||shader==null||!shader.isSupported)return false;
            var paper=Resources.Load<Texture2D>("ArtPack/Menu/HomePaper");if(paper==null)return false;
            homeMotion=new Material(shader){hideFlags=HideFlags.HideAndDontSave};homeMotion.SetTexture("_PaperTex",paper);
            foreach(var name in new[]{"Start","Settings","Help","Credits","Exit"})SetArtworkIcon(name);
            homeCanvas=new RenderTexture(1280,720,0,RenderTextureFormat.ARGB32){name="Illustrated notebook cover",hideFlags=HideFlags.HideAndDontSave};
            homeCanvas.Create();return true;
        }
        private void SetArtworkIcon(string name)
        {
            var icon=Resources.Load<Texture2D>("ArtPack/UI/"+name);if(icon==null)return;
            homeMotion.SetTexture("_"+name+"Tex",icon);
        }
        private RenderTexture RenderIllustratedHome()
        {
            float artWidth=HomeArtWidth/HomeArtHeight*720/1280;
            homeMotion.SetVector("_ArtRect",new Vector4((1-artWidth)*.5f,0,artWidth,1));
            float time=Time.unscaledTime;
            for(int i=0;i<HomeRects.Length;i++)
            {
                var r=HomeIconRects[i];var restore=HomeRestoreRects[i];float amount=homeAmounts[i],phase=time*13.5f+i*.8f;
                homeIcons[i]=new Vector4(r.center.x/1280,1-r.center.y/720,r.width/1280,r.height/720);
                homeRestore[i]=new Vector4(restore.x/HomeArtWidth,1-restore.yMax/HomeArtHeight,restore.width/HomeArtWidth,restore.height/HomeArtHeight);
                homeMotions[i]=new Vector4(Mathf.Sin(phase*.73f)*.6f*amount/1280,Mathf.Cos(phase*.87f)*.4f*amount/720,(i==0?Mathf.PI*.25f:0)+Mathf.Sin(phase)*.85f*Mathf.Deg2Rad*amount,(.04f+.015f*Mathf.Sin(time*4.3f))*amount);
            }
            homeMotion.SetVectorArray("_Icons",homeIcons);homeMotion.SetVectorArray("_Restore",homeRestore);homeMotion.SetVectorArray("_Motion",homeMotions);
            var previous=RenderTexture.active;Graphics.Blit(homeArt,homeCanvas,homeMotion);RenderTexture.active=previous;return homeCanvas;
        }
        private bool DrawIllustratedHome()
        {
            if(!EnsureIllustratedHome())return false;
            bool interactive=popup==null&&!IsTurning&&GUI.enabled;
            for(int i=0;i<HomeRects.Length;i++)
            {
                if(interactive&&GUI.Button(HomeRects[i],GUIContent.none,GUIStyle.none)){Select((HomeAction)i);ActivateSelected();interactive=popup==null&&!IsTurning;}
            }
            if(Event.current.type==EventType.Repaint)
            {
                if(homeUpdatedFrame!=Time.frameCount)
                {
                    homeUpdatedFrame=Time.frameCount;
                    UpdateHomeHover(Event.current.mousePosition,interactive,Mathf.Min(Time.unscaledDeltaTime,.05f));
                }
                RenderIllustratedHome();
            }
            if(IsTurning)
            {
                bool enabled=GUI.enabled;GUI.enabled=false;
                if(!TutorialCompletedThisLaunch)Help.Draw(game,font);else Fill(new Rect(0,0,1280,720),new Color(.94f,.93f,.87f));
                GUI.enabled=enabled;foldPaper=new Rect(0,0,1280,720);material.SetTexture("_Front",homeCanvas);
                GUI.DrawTexture(new Rect(0,0,1280,720),RenderFold(Progress),ScaleMode.StretchToFill,true);
            }
            else GUI.DrawTexture(new Rect(0,0,1280,720),homeCanvas,ScaleMode.StretchToFill,false);
            if(popup!=null&&!IsTurning)Popup();return true;
        }
        private void UpdateHomeHover(Vector2 mouse,bool interactive,float dt)
        {
            for(int i=0;i<homeAmounts.Length;i++)
            {
                bool active=interactive&&HomeRects[i].Contains(mouse);
                homeAmounts[i]=Mathf.SmoothDamp(homeAmounts[i],active?1:0,ref homeVelocities[i],.09f,Mathf.Infinity,dt);
                if(!active&&homeAmounts[i]<.0001f)homeAmounts[i]=homeVelocities[i]=0;
            }
        }
        private void DisposeIllustratedHome()
        {
            if(homeMotion!=null)UnityEngine.Object.Destroy(homeMotion);
            if(homeCanvas!=null){homeCanvas.Release();UnityEngine.Object.Destroy(homeCanvas);}
        }
    }
}
