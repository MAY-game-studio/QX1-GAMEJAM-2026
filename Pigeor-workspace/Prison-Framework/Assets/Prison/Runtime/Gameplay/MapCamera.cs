using UnityEngine;
namespace Prison.Runtime
{
    [RequireComponent(typeof(Camera))]
    public sealed class MapCamera : MonoBehaviour
    {
        public Vector2 mapSize = new Vector2(80, 45);
        private void LateUpdate()
        {
            var camera = GetComponent<Camera>();
            camera.orthographicSize = Mathf.Max(mapSize.y * .5f, mapSize.x / (2 * Mathf.Max(.1f, camera.aspect)));
            transform.position = new Vector3(mapSize.x * .5f, mapSize.y * .5f, -10);
        }
    }
}
