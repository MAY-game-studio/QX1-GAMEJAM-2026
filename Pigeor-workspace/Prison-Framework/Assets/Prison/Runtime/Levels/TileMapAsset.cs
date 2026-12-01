using UnityEngine;
namespace Prison.Runtime
{
    [CreateAssetMenu(menuName = "Prison/Tile Map")]
    public sealed class TileMapAsset : ScriptableObject
    {
        public TileMapData data;
    }
}
