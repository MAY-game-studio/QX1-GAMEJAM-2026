using UnityEngine;
namespace Prison.Runtime
{
    [RequireComponent(typeof(Camera))]
    public sealed class MapCamera : MonoBehaviour
    {
        public Vector2 mapSize = new Vector2(80, 45);
        private RunnerMotor target;
        private bool vertical;
        private float headroom;
        public void Configure(TileMapData data,RunnerMotor runner)
        {
            mapSize=new Vector2(data.width*data.cellSize,data.height*data.cellSize);target=runner;vertical=data.level!=null&&data.level.verticalCamera;headroom=data.level==null?0:data.level.cameraHeadroom;
            UpdateView(true);
        }
        private void LateUpdate()
        {
            UpdateView(false);
        }
        private void UpdateView(bool immediate)
        {
            var camera=GetComponent<Camera>();
            var game=GameBootstrap.Instance;float blend=game==null?0:game.BuildViewBlend;
            camera.rect=GameplayHudLayout.CameraViewport(blend);
            float aspect=Mathf.Max(.1f,(float)camera.pixelWidth/Mathf.Max(1,camera.pixelHeight));
            float overview=Mathf.Max((mapSize.y+2)*.5f,mapSize.x/(2*aspect));
            bool running=game!=null&&(game.Session.Phase==Prison.Core.RoundPhase.Run||game.Session.Phase==Prison.Core.RoundPhase.Pause);
            if(!vertical||!running||target==null)
            {camera.orthographicSize=blend>.001f?overview:Mathf.Max(mapSize.y*.5f,mapSize.x/(2*aspect));transform.position=new Vector3(mapSize.x*.5f,mapSize.y*.5f,-10);return;}
            camera.orthographicSize=mapSize.x/(2*aspect);float half=camera.orthographicSize;
            float y=Mathf.Clamp(target.Center.y+4,half,Mathf.Max(half,mapSize.y+headroom-half));
            // Preserve room for an eight-cell jump, and keep the runner inside
            // the usable viewport without rendering underneath the HUD.
            if(!immediate)y=Mathf.Lerp(transform.position.y,y,1-Mathf.Exp(-8*Time.unscaledDeltaTime));
            y=Mathf.Clamp(y,target.Center.y-half+5,target.Center.y+half-4);
            camera.orthographicSize=Mathf.Lerp(camera.orthographicSize,overview,blend);
            transform.position=new Vector3(mapSize.x*.5f,Mathf.Lerp(y,mapSize.y*.5f,blend),-10);
        }
    }
}
