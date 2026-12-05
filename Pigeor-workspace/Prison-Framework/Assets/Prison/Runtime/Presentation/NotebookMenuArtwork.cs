using UnityEngine;
namespace Prison.Runtime
{
    public sealed partial class NotebookMenu
    {
        // The artist supplied a finished cover. Animate its local image regions,
        // leaving the composition and the invisible input rectangles in place.
        private const float HomeArtWidth=1546,HomeArtHeight=1032,HomeCropTop=23;
        private Texture2D homeArt;
        private Material homeMotion;
        private RenderTexture homeCanvas;
        private readonly float[] homeAmounts=new float[5],homeVelocities=new float[5];
        private readonly Vector4[] homeZones=new Vector4[5],homeMotions=new Vector4[5];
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
            homeMotion=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            // Use the separate transparent exports over their matching cover drawings.
            SetArtworkIcon("Help",new Rect(275,446,193,215));
            SetArtworkIcon("Settings",new Rect(1164,364,210,213));
            SetArtworkIcon("Exit",new Rect(356,654,224,246));
            homeCanvas=new RenderTexture(1280,720,0,RenderTextureFormat.ARGB32){name="Illustrated notebook cover",hideFlags=HideFlags.HideAndDontSave};
            homeCanvas.Create();return true;
        }
        private void SetArtworkIcon(string name,Rect pixels)
        {
            var icon=Resources.Load<Texture2D>("ArtPack/UI/"+name);if(icon==null)return;
            homeMotion.SetTexture("_"+name+"Tex",icon);
            homeMotion.SetVector("_"+name+"Rect",new Vector4(pixels.x/HomeArtWidth,1-pixels.yMax/HomeArtHeight,pixels.width/HomeArtWidth,pixels.height/HomeArtHeight));
        }
        private RenderTexture RenderIllustratedHome()
        {
            float artWidth=HomeArtWidth/HomeArtHeight*720/1280;
            homeMotion.SetVector("_ArtRect",new Vector4((1-artWidth)*.5f,0,artWidth,1));
            float time=Time.unscaledTime;
            for(int i=0;i<HomeRects.Length;i++)
            {
                var r=HomeRects[i];float amount=homeAmounts[i],phase=time*13.5f+i*.8f;
                homeZones[i]=new Vector4(r.center.x/1280,1-r.center.y/720,(r.width*.5f+8)/1280,(r.height*.5f+8)/720);
                homeMotions[i]=new Vector4(Mathf.Sin(phase*.73f)*.6f*amount/1280,Mathf.Cos(phase*.87f)*.4f*amount/720,Mathf.Sin(phase)*.85f*Mathf.Deg2Rad*amount,(.04f+.015f*Mathf.Sin(time*4.3f))*amount);
            }
            homeMotion.SetVectorArray("_Zones",homeZones);homeMotion.SetVectorArray("_Motion",homeMotions);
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
                    for(int i=0;i<homeAmounts.Length;i++)
                    {
                        bool active=interactive&&(selected==(HomeAction)i||HomeRects[i].Contains(Event.current.mousePosition));
                        homeAmounts[i]=Mathf.SmoothDamp(homeAmounts[i],active?1:0,ref homeVelocities[i],.09f,Mathf.Infinity,Mathf.Min(Time.unscaledDeltaTime,.05f));
                    }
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
        private void DisposeIllustratedHome()
        {
            if(homeMotion!=null)UnityEngine.Object.Destroy(homeMotion);
            if(homeCanvas!=null){homeCanvas.Release();UnityEngine.Object.Destroy(homeCanvas);}
        }
    }
}
