using UnityEngine;
namespace Prison.Runtime
{
    public static class GameplayHudLayout
    {
        public static readonly Rect BuildMap=new Rect(250,66,780,360);
        public static Rect CameraViewport(float blend)
        {
            var r=BuildMap;var target=new Rect(r.x/1280,(720-r.yMax)/720,r.width/1280,r.height/720);
            return new Rect(Mathf.Lerp(0,target.x,blend),Mathf.Lerp(0,target.y,blend),Mathf.Lerp(1,target.width,blend),Mathf.Lerp(1,target.height,blend));
        }
    }
}
