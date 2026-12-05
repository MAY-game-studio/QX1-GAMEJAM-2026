using System.Collections.Generic;
using UnityEngine;
namespace Prison.Runtime
{
    public static class PackArt
    {
        private static readonly Dictionary<string,Sprite> images=new Dictionary<string,Sprite>();
        public static Sprite Sprite(string name){if(!images.TryGetValue(name,out var sprite)){sprite=Resources.Load<Sprite>("ArtPack/"+name);images[name]=sprite;}return sprite;}
        public static bool Draw(string name,Rect r,Color? tint=null,bool fit=true)
        {
            var sprite=Sprite(name);if(sprite==null)return false;var s=sprite.rect;
            if(fit){float factor=Mathf.Min(r.width/s.width,r.height/s.height);var size=new Vector2(s.width,s.height)*factor;r=new Rect(r.center-size*.5f,size);}
            var color=GUI.color;GUI.color*=tint??Color.white;GUI.DrawTextureWithTexCoords(r,sprite.texture,new Rect(s.x/sprite.texture.width,s.y/sprite.texture.height,s.width/sprite.texture.width,s.height/sprite.texture.height),true);GUI.color=color;return true;
        }
        public static bool Button(string name,Rect r,string caption=null,bool focused=false)
        {
            bool hit=GUI.Button(r,"",GUIStyle.none);if(hit)GameAudio.Play(SoundCue.Click);
            using(ButtonHover.Begin("Art/"+name,r,focused:focused))
            {
                Draw(name,r);
                if(!string.IsNullOrEmpty(caption))GUI.Label(new Rect(r.x,r.yMax-2,r.width,24),caption,NotebookUiStyle.Text(GUI.skin.font,16,new Color(.22f,.25f,.2f)));
            }
            return hit;
        }
        public static void Number(int value,Rect r)
        {
            string text=Mathf.Max(0,value).ToString();float width=Mathf.Min(r.width/text.Length,r.height*.65f);
            for(int i=0;i<text.Length;i++)Draw("Numbers/"+text[i],new Rect(r.center.x-width*text.Length*.5f+i*width,r.y,width,r.height));
        }
    }
}
