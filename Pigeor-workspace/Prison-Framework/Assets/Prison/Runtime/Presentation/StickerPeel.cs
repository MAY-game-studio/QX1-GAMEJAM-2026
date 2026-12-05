using System.Collections.Generic;
using UnityEngine;
namespace Prison.Runtime
{
    public static class StickerPeel
    {
        private static readonly Dictionary<Sprite,Texture2D> images=new Dictionary<Sprite,Texture2D>();
        private static Material material;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            foreach(var image in images.Values)if(image!=null)Object.Destroy(image);
            images.Clear();if(material!=null)Object.Destroy(material);material=null;
        }
        public static Texture2D Image(Sprite sticker)
        {
            if(sticker==null)return null;
            if(images.TryGetValue(sticker,out var cached)&&cached!=null)return cached;
            var paper=PackArt.Sprite("Stickers/TrayYellow");var shader=Resources.Load<Shader>("Menu/StickerPeel");
            if(paper==null||shader==null)return null;
            if(material==null)material=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            var s=sticker.rect;var p=paper.rect;
            material.SetVector("_StickerUV",new Vector4(s.x/sticker.texture.width,s.y/sticker.texture.height,s.width/sticker.texture.width,s.height/sticker.texture.height));
            material.SetTexture("_Paper",paper.texture);
            // Sample the uncurled yellow paper; the source sticker supplies alpha only.
            material.SetVector("_PaperUV",new Vector4((p.x+p.width*.5f)/paper.texture.width,(p.y+p.height*.3f)/paper.texture.height,p.width*.22f/paper.texture.width,p.height*.4f/paper.texture.height));
            float scale=Mathf.Min(1,256/Mathf.Max(s.width,s.height));int width=Mathf.Max(1,Mathf.RoundToInt(s.width*scale)),height=Mathf.Max(1,Mathf.RoundToInt(s.height*scale));
            var temporary=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);var previous=RenderTexture.active;
            Texture2D result=null;
            try
            {
                Graphics.Blit(sticker.texture,temporary,material);RenderTexture.active=temporary;
                result=new Texture2D(width,height,TextureFormat.RGBA32,false){name=sticker.name+" peeled paper",hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                result.ReadPixels(new Rect(0,0,width,height),0,0);result.Apply(false,true);images[sticker]=result;
            }
            finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(temporary);}
            return result;
        }
        public static void Draw(Sprite sticker,Rect bounds)
        {
            var image=Image(sticker);if(image==null)return;
            var s=sticker.rect;float scale=Mathf.Min(bounds.width/s.width,bounds.height/s.height);var size=new Vector2(s.width,s.height)*scale;
            GUI.DrawTexture(new Rect(bounds.center-size*.5f,size),image,ScaleMode.StretchToFill,true);
        }
    }
}
