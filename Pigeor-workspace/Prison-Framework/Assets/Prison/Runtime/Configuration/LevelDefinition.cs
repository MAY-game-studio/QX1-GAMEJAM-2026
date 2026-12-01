using UnityEngine;
namespace Prison.Runtime
{
    [CreateAssetMenu(menuName = "Prison/Level Definition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        public string displayName = "平台试验场";
        public TileMapAsset map;
        public Vector2 spawn = new Vector2(8, 16.03f);
        public Vector2 goalCenter = new Vector2(74, 19);
        public Vector2 goalSize = new Vector2(5, 6);
        public float fallLimit = -5;
        public bool IsProtected(Vector2 position)
        {
            return Vector2.Distance(position, spawn + Vector2.up * 2) < 6 ||
                   new Rect(goalCenter - goalSize * .5f - Vector2.one * 2, goalSize + Vector2.one * 4).Contains(position);
        }
    }
}
