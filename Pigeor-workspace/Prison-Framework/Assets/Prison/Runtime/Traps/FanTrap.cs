using UnityEngine;
namespace Prison.Runtime
{
    public sealed class FanTrap : TrapActor
    {
        private void FixedUpdate()
        {
            if (!Running || Runner == null) return;
            Vector2 delta = Runner.transform.position - transform.position;
            float along = Vector2.Dot(delta, direction);
            float side = Mathf.Abs(delta.x * direction.y - delta.y * direction.x);
            if (along > 0 && along < definition.range && side < 1) Runner.ApplyWind(direction * definition.force);
        }
    }
}
