using UnityEngine;
using System.Collections.Generic;
namespace Prison.Runtime
{
    public static class TrapOrientation
    {
        private static readonly Vector2[] horizontal={Vector2.right,Vector2.left},cardinals={Vector2.right,Vector2.up,Vector2.left,Vector2.down};
        public static bool HorizontalOnly(TrapDefinition data)=>data!=null&&data.prefab is BubbleGunTrap;
        public static IReadOnlyList<Vector2> Directions(TrapDefinition data)=>HorizontalOnly(data)?horizontal:cardinals;
        public static Vector2 Normalize(TrapDefinition data,Vector2 facing)=>HorizontalOnly(data)?(facing.x<0?Vector2.left:Vector2.right):Cardinal(facing);
        public static Vector2 Offset(TrapDefinition data,Vector2 offset,Vector2 facing)=>HorizontalOnly(data)?new Vector2(offset.x*Normalize(data,facing).x,offset.y):Rotate(offset,facing);
        public static Vector2 Cardinal(Vector2 facing)
        {if(facing.sqrMagnitude<.001f)return Vector2.right;return Mathf.Abs(facing.x)>=Mathf.Abs(facing.y)?(facing.x>=0?Vector2.right:Vector2.left):(facing.y>=0?Vector2.up:Vector2.down);}
        public static Vector2 Next(Vector2 facing){facing=Cardinal(facing);return new Vector2(-facing.y,facing.x);}
        public static Vector2 Next(TrapDefinition data,Vector2 facing)=>HorizontalOnly(data)?-Normalize(data,facing):Next(facing);
        public static float Angle(Vector2 facing){facing=Cardinal(facing);return Mathf.Atan2(facing.y,facing.x)*Mathf.Rad2Deg;}
        public static Vector2 Rotate(Vector2 value,Vector2 facing)
        {facing=Cardinal(facing);return new Vector2(value.x*facing.x-value.y*facing.y,value.x*facing.y+value.y*facing.x);}
        public static Rect Bounds(TrapArea area,Vector2 anchor,Vector2 facing,bool horizontalMirror=false)
        {if(horizontalMirror)return new Rect(anchor+new Vector2(area.offset.x*(facing.x<0?-1:1),area.offset.y)-area.size*.5f,area.size);var size=Rotate(area.size,facing);size=new Vector2(Mathf.Abs(size.x),Mathf.Abs(size.y));return new Rect(anchor+Rotate(area.offset,facing)-size*.5f,size);}
        public static string Symbol(Vector2 facing){facing=Cardinal(facing);return facing==Vector2.right?"→":facing==Vector2.up?"↑":facing==Vector2.left?"←":"↓";}
    }
}
