using System.Collections.Generic;
using UnityEngine;
namespace Prison.Runtime
{
    public sealed class TrapPlacementService : MonoBehaviour
    {
        private readonly List<TrapActor> actors = new List<TrapActor>();
        public IReadOnlyList<TrapActor> Actors => actors;
        public static Rect BoundsFor(TrapDefinition definition,Vector2 anchor,bool clearance,Vector2? facing=null)
        {
            return clearance ? PlacementBounds(definition,anchor,facing) : FootprintBounds(definition,anchor,facing);
        }
        private static Rect AreaBounds(TrapDefinition definition,TrapArea area,Vector2 anchor,Vector2? facing)=>definition.directional?TrapOrientation.Bounds(area,anchor,facing??Vector2.right,TrapOrientation.HorizontalOnly(definition)):area.At(anchor);
        private static Rect IncludeSwing(TrapDefinition definition,Vector2 anchor,Rect area)
        {if(!(definition.prefab is TapePendulumTrap))return area;var swing=TapePendulumTrap.SweepBounds(definition,anchor);return Rect.MinMaxRect(Mathf.Min(area.xMin,swing.xMin),Mathf.Min(area.yMin,swing.yMin),Mathf.Max(area.xMax,swing.xMax),Mathf.Max(area.yMax,swing.yMax));}
        public static Rect PlacementBounds(TrapDefinition definition,Vector2 anchor,Vector2? facing=null)=>IncludeSwing(definition,anchor,AreaBounds(definition,definition.placementArea,anchor,facing));
        public static Rect FootprintBounds(TrapDefinition definition,Vector2 anchor,Vector2? facing=null)=>IncludeSwing(definition,anchor,AreaBounds(definition,definition.footprintArea,anchor,facing));
        public static Rect CollisionBounds(TrapDefinition definition,Vector2 anchor,Vector2? facing=null)=>AreaBounds(definition,definition.collisionArea,anchor,facing);
        public static Vector2 SurfaceNormal(TrapPlacementKind kind)
        {
            switch(kind)
            {
                case TrapPlacementKind.Floor:return Vector2.up;
                case TrapPlacementKind.Ceiling:return Vector2.down;
                case TrapPlacementKind.LeftWall:return Vector2.right;
                case TrapPlacementKind.RightWall:return Vector2.left;
                default:return Vector2.zero;
            }
        }
        public bool TryGetAnchor(TrapDefinition definition,Vector2 cursor,out Vector2 anchor,out string reason)
        {
            anchor=new Vector2(Mathf.Round(cursor.x*2)/2,Mathf.Round(cursor.y*2)/2);reason="";
            if(definition==null){reason="未选择陷阱";return false;}
            if(definition.prefab is TapePendulumTrap)return TapePendulumTrap.TrySupport(definition,anchor,out _,out _,out reason);
            if(definition.placement==TrapPlacementKind.Free)return true;
            var normal=SurfaceNormal(definition.placement);
            var hit=Physics2D.Raycast(anchor+normal*.9f,-normal,1.8f,1<<9);
            if(hit.collider==null||Vector2.Dot(hit.normal,normal)<.95f)
            {reason="请靠近要求的地面、天花板或墙面安装";return false;}
            anchor=hit.point;return true;
        }
        public bool CanPlace(TrapDefinition definition,Vector2 point,float spacing,float manualSpacing,out string reason,Vector2? facing=null)
        {
            reason="";
            if(definition==null||definition.prefab==null){reason="陷阱资源未就绪";return false;}
            if(TrapOrientation.HorizontalOnly(definition)&&facing.HasValue&&Mathf.Abs(facing.Value.y)>Mathf.Abs(facing.Value.x)){reason="泡泡枪只能朝左或朝右";return false;}
            bool collisionValid=definition.collisionArea.IsValid||(definition.prefab is AdhesiveTapeTrap&&definition.collisionArea.IsEmpty);
            if(!collisionValid||!definition.placementArea.IsValid||!definition.footprintArea.IsValid)
            {reason="陷阱范围配置无效：宽高须为正数";return false;}
            if(definition.prefab is TapePendulumTrap&&!TapePendulumTrap.TrySupport(definition,point,out _,out _,out reason))return false;
            var rest=BoundsFor(definition,point,false,facing);var clearance=BoundsFor(definition,point,true,facing);
            if(definition.placement!=TrapPlacementKind.Free)
            {
                var normal=SurfaceNormal(definition.placement);
                var tangent=new Vector2(normal.y,-normal.x);
                float half=Mathf.Max(.01f,definition.supportWidth*.5f-.06f);
                foreach(float offset in new[]{-half,0,half})
                {
                    var start=point+tangent*offset+normal*.06f;
                    var hit=Physics2D.Raycast(start,-normal,.16f,1<<9);
                    if(hit.collider==null||Mathf.Abs(Vector2.Dot(hit.point-point,normal))>.04f||Vector2.Dot(hit.normal,normal)<.95f)
                    {reason="安装面需要完整的 "+definition.supportWidth.ToString("0.#")+" 格平整支撑";return false;}
                }
            }
            if(OverlapsMap(clearance))
            {reason=definition.placement==TrapPlacementKind.Floor?"摆放判定框与墙体重叠，需 "+clearance.height.ToString("0.#")+" 格净空":"摆放判定框不能与地图墙体重叠";return false;}
            var game=GameBootstrap.Instance;
            if(game!=null&&game.Arena!=null&&game.Arena.Level!=null)
            {
                var map=game.Arena.Level.map.data;
                if(clearance.xMin<0||clearance.yMin<0||clearance.xMax>map.width*map.cellSize||clearance.yMax>map.height*map.cellSize)
                {reason="陷阱超出地图范围";return false;}
                if(game.Arena.Level.IsProtected(rest.center)){reason="出生点与终点附近不能布置";return false;}
            }
            foreach(var actor in actors)
            {
                if(actor==null)continue;
                if(clearance.Overlaps(FootprintBounds(actor.Definition,actor.transform.position,actor.Facing)))
                {reason="摆放判定框与已有陷阱的占地面积重叠";return false;}
                if(definition.category==TrapCategory.Manual&&actor.Category==TrapCategory.Manual&&Vector2.Distance(rest.center,actor.ControlPoint)<manualSpacing)
                {reason="手操陷阱间距至少 "+manualSpacing.ToString("0.0")+" 格";return false;}
            }
            return true;
        }
        private static bool OverlapsMap(Rect area)
        {
            // Tile-map walls are axis-aligned rectangles. Physics queries include their
            // contact skin, so confirm actual penetration instead of rejecting flush mounts.
            foreach(var wall in Physics2D.OverlapBoxAll(area.center,area.size,0,1<<9))
            {
                var bounds=wall.bounds;
                float width=Mathf.Min(area.xMax,bounds.max.x)-Mathf.Max(area.xMin,bounds.min.x);
                float height=Mathf.Min(area.yMax,bounds.max.y)-Mathf.Max(area.yMin,bounds.min.y);
                if(width>.001f&&height>.001f)return true;
            }
            return false;
        }
        public TrapActor Place(TrapDefinition definition,Vector2 point,Vector2 direction,GameConfig config)
        {
            if(!CanPlace(definition,point,config.placementSpacing,config.manualSpacing,out _,direction))return null;
            var actor=Instantiate(definition.prefab,point,Quaternion.identity,transform);actor.name=definition.displayName;
            actor.Initialize(definition,direction);actors.Add(actor);return actor;
        }
        public TrapActor NearestManual(Vector2 point)
        {
            TrapActor nearest=null;float best=float.MaxValue;
            foreach(var actor in actors){if(actor==null||actor.Category!=TrapCategory.Manual)continue;float d=(actor.ControlPoint-point).sqrMagnitude;if(d<best){best=d;nearest=actor;}}
            return nearest;
        }
        public bool ActivateNearest(Vector2 point){var nearest=NearestManual(point);return nearest!=null&&nearest.Activate();}
        public void ResetAttempt(){foreach(var actor in actors)if(actor!=null)actor.ResetAttempt();}
        public TrapActor TrapAt(Vector2 point)
        {for(int i=actors.Count-1;i>=0;i--){var actor=actors[i];if(actor!=null&&FootprintBounds(actor.Definition,actor.transform.position,actor.Facing).Contains(point))return actor;}return null;}
        public bool Remove(TrapActor actor)
        {if(actor==null||!actors.Remove(actor))return false;actor.gameObject.SetActive(false);Destroy(actor.gameObject);return true;}
        public bool RemoveNearest(Vector2 point)
        {
            for(int i=actors.Count-1;i>=0;i--){if(actors[i]==null||Vector2.Distance(point,actors[i].ControlPoint)>1)continue;var actor=actors[i];actors.RemoveAt(i);Destroy(actor.gameObject);return true;}return false;
        }
    }
}
