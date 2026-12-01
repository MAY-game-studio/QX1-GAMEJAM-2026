using UnityEngine;
namespace Prison.Runtime
{
    public sealed class PulseTrap : TrapActor
    {
        private float clock = -1, cooldown;
        public override float CooldownRemaining => cooldown;
        public override void ResetAttempt() { base.ResetAttempt(); clock = -1; cooldown = 0; }
        public override bool Activate()
        {
            if (!Running || cooldown > 0 || clock >= 0) return false;
            clock = 0; cooldown = definition.cooldown; return true;
        }
        private void Update()
        {
            if (!Running) return;
            cooldown = Mathf.Max(0, cooldown - Time.deltaTime);
            if (clock < 0) return;
            clock += Time.deltaTime;
            visual.color = clock < definition.delay ? Color.white : Color.red;
            if (clock >= definition.delay && clock < definition.delay + .24f && InRadius(definition.radius)) HitRunner();
            if (clock >= definition.delay + .24f) { clock = -1; visual.color = restingColor; }
        }
    }
}
