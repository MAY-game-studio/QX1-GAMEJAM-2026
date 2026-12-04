using UnityEngine;
namespace Prison.Runtime
{
    public sealed class LevelArtTheme:MonoBehaviour
    {
        [InspectorName("背景")]public Sprite background;
        [InspectorName("低处地形")]public Sprite grass;
        [InspectorName("木平台")]public Sprite wood;
        [InspectorName("高处平台（可选）")]public Sprite upperPlatform;
        public float lowerTerrainTop=11,upperPlatformBottom=30;
        [InspectorName("终点旗帜")]public Sprite flag;
        [InspectorName("地形布局参考")]public Sprite layoutReference;
        [InspectorName("合成构图参考")]public Sprite compositeReference;
        public Color paperColor=new Color(.94f,.93f,.89f,1);
        public void Apply(GameObject geometry,TileMapData map,GoalZone goal)
        {
            var backdrop=new GameObject("Notebook background");backdrop.transform.SetParent(transform,false);
            var bg=backdrop.AddComponent<SpriteRenderer>();bg.sprite=background;bg.sortingOrder=-100;
            var size=new Vector2(map.width*map.cellSize,map.height*map.cellSize);Fit(bg,size*.5f,size);
            foreach(var box in geometry.GetComponentsInChildren<BoxCollider2D>())
            {
                var visual=box.transform.Find("Visual");if(visual==null)continue;var renderer=visual.GetComponent<SpriteRenderer>();
                renderer.sprite=upperPlatform!=null&&box.bounds.min.y>=upperPlatformBottom*map.cellSize-.01f?upperPlatform:box.bounds.max.y<=lowerTerrainTop*map.cellSize+.01f?grass:wood;renderer.color=Color.white;renderer.drawMode=SpriteDrawMode.Sliced;
                visual.localScale=Vector3.one;visual.localPosition=Vector3.zero;renderer.size=box.size;renderer.sortingOrder=0;
            }
            if(goal!=null)
            {
                var old=goal.transform.Find("Finish Gate");if(old!=null)old.gameObject.SetActive(false);
                var drawing=new GameObject("Cookie goal");drawing.transform.SetParent(transform,false);var renderer=drawing.AddComponent<SpriteRenderer>();renderer.sprite=GoalZone.CookieSprite;renderer.sortingOrder=2;
                var info=map.level;var dimensions=PackArt.Sprite("Traps/Cookie")!=null?new Vector2(5,2):new Vector2(3.4f,3.4f);var bottom=info.goalCenter-Vector2.up*info.goalSize.y*.5f;Fit(renderer,bottom+Vector2.up*dimensions.y*.5f,dimensions);
            }
            foreach(var camera in FindObjectsOfType<MapCamera>())camera.GetComponent<Camera>().backgroundColor=paperColor;
        }
        private static void Fit(SpriteRenderer renderer,Vector2 center,Vector2 size)
        {var b=renderer.sprite.bounds;var scale=new Vector3(size.x/b.size.x,size.y/b.size.y,1);renderer.transform.localScale=scale;renderer.transform.position=(Vector3)center-Vector3.Scale(b.center,scale);}
    }
}
