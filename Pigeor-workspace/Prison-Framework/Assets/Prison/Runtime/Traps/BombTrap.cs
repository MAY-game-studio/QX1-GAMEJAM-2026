using UnityEngine;
namespace Prison.Runtime
{
    public sealed class BombTrap : TrapActor
    {
        private float clock;
        private bool armed, spent;
        public override void ResetAttempt() { base.ResetAttempt(); clock = 0; armed = spent = false; }
        private void Update()
        {
            if (!Running || spent) return;
            if (!armed && InRadius(definition.senseRadius)) armed = true;
            if (!armed) return;
            clock += Time.deltaTime;
            visual.color = Color.Lerp(restingColor, Color.white, Mathf.PingPong(clock * 8, 1));
            if (clock < definition.delay) return;
            if (clock < definition.delay + .24f) { visual.color = Color.red; if (InRadius(definition.radius)) HitRunner(); }
            else { spent = true; visual.color = Color.gray; }
        }
    }
}
