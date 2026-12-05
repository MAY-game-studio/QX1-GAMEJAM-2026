using UnityEngine;
namespace Prison.Runtime
{
    public static class GameplayHudLayout
    {
        public static readonly Rect BuildMap=new Rect(250,66,780,360);
        public static readonly Rect StickerTray=new Rect(240,574,795,138);
        public static readonly Rect BuildConfirmNote=new Rect(454,421,372,130);
        public static readonly Rect CardDescriptionNote=new Rect(254,421,178,151);
        public static Rect ConfirmButton(int player)=>new Rect(481+(player-1)*196,485,144,32);
        public static Rect StickerSlot(int slot)=>new Rect(444+slot*190,596,108,108);
        public static Rect StickerIcon(int slot)=>new Rect(450+slot*190,596,96,82);
        public static Rect CameraViewport(float blend)
        {
            var r=BuildMap;var target=new Rect(r.x/1280,(720-r.yMax)/720,r.width/1280,r.height/720);
            return new Rect(Mathf.Lerp(0,target.x,blend),Mathf.Lerp(0,target.y,blend),Mathf.Lerp(1,target.width,blend),Mathf.Lerp(1,target.height,blend));
        }
    }
}
