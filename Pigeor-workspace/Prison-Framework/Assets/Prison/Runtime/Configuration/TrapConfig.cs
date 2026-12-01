using UnityEngine;
using UnityEngine.Serialization;

namespace Prison.Runtime
{
    [DisallowMultipleComponent, AddComponentMenu("Prison/陷阱参数配置")]
    public sealed class TrapConfig : MonoBehaviour
    {
        public TrapParameters parameters=new TrapParameters();
        [FormerlySerializedAs("definition"),HideInInspector]public TrapDefinition legacyDefinition;
        public TrapDefinition CreateRuntimeDefinition()=>ParameterSnapshot.Create<TrapDefinition>(parameters);

        private void OnDrawGizmosSelected()
        {
            if (parameters == null) return;
            Draw(parameters.collisionArea, new Color(1, .65f, .2f));
            Draw(parameters.placementArea, Color.green);
            Draw(parameters.footprintArea, Color.cyan);
        }
        private void Draw(TrapArea area, Color color)
        {
            var rect = area.At(transform.position);
            Gizmos.color = color;
            Gizmos.DrawWireCube(rect.center, rect.size);
        }
    }
}
