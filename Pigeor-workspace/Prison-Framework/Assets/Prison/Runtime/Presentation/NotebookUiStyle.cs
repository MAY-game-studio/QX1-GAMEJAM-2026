using UnityEngine;
namespace Prison.Runtime
{
    public static class NotebookUiStyle
    {
        public static bool BackButton(Rect r,bool focused=false)=>PackArt.Button("UI/Back",r,focused:focused);
        public static void Coins(Rect r,int amount)
        {
            PackArt.Draw("UI/Coin",new Rect(r.x,r.y,r.height,r.height));
            PackArt.Number(amount,new Rect(r.x+r.height+6,r.y,Mathf.Max(1,r.width-r.height-6),r.height));
        }
        public static void PlayerKeys(Rect r,Font font,int player)
        {
            var ink=new Color(.24f,.27f,.23f);
            GUI.Label(new Rect(r.x,r.y,r.width,30),"P"+player,Text(font,22,ink));
            KeyCluster(new Rect(r.x+17,r.y+38,240,94),player);
            GUI.Label(new Rect(r.x,r.y+142,180,46),"移动 / 跳跃 / 蹲下",Text(font,15,ink));
            GUI.Label(new Rect(r.x+177,r.y+142,94,46),"确认 / 激活",Text(font,15,ink));
        }
        public static void CompactPlayerKeys(Rect r,Font font,int player)
        {
            var ink=new Color(.24f,.27f,.23f);
            KeyCluster(new Rect(r.x,r.y,r.width,76),player);
            GUI.Label(new Rect(r.x,r.yMax-28,124,28),"移动 / 选择",Text(font,14,ink));
            GUI.Label(new Rect(r.x+124,r.yMax-28,r.width-124,28),"确认 / 激活",Text(font,14,ink));
        }
        private static void KeyCluster(Rect r,int player)
        {
            // Match the physical keyboard: W/up above A-S-D / left-down-right.
            float size=Mathf.Min(r.width/6,r.height/2.3f),step=size*1.15f;
            string[] keys=player==1?new[]{"W","A","S","D","J"}:new[]{"up","left","down","right","space"};
            PackArt.Draw("Keys/"+keys[0],new Rect(r.x+step,r.y,size,size));
            for(int i=1;i<=3;i++)PackArt.Draw("Keys/"+keys[i],new Rect(r.x+(i-1)*step,r.y+step,size,size));
            PackArt.Draw("Keys/"+keys[4],new Rect(r.x+size*4.4f,r.y+step,size*(player==1?1:1.7f),size));
        }
        // The rect describes the usable paper surface; tape extends outside it.
        public static void Panel(Rect content)
        {
            var outer=new Rect(content.x-content.width*.1f,content.y-content.height*.15f,content.width*1.2f,content.height*1.3f);
            if(!PackArt.Draw("Menu/Panel",outer,null,false))GUI.DrawTexture(content,Texture2D.whiteTexture);
        }
        public static GUIStyle Text(Font font,int size,Color color,TextAnchor alignment=TextAnchor.MiddleCenter)
        {
            var style=new GUIStyle(GUI.skin.label){font=font,fontSize=size,wordWrap=true,alignment=alignment};
            style.normal.textColor=color;
            style.hover=style.normal;style.active=style.normal;style.focused=style.normal;
            style.onNormal=style.normal;style.onHover=style.normal;style.onActive=style.normal;style.onFocused=style.normal;
            return style;
        }
        public static GUIStyle Button()
        {
            var style=new GUIStyle(GUI.skin.button);
            style.hover=style.normal;style.onHover=style.onNormal;
            return style;
        }
    }
}
