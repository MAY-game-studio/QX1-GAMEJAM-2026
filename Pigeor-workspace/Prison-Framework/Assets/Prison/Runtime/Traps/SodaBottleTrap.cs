using UnityEngine;
namespace Prison.Runtime
{
    public sealed class SodaBottleTrap:DirectionalTrapActor
    {
        private float cooldown,burst,clock;
        public bool IsSpraying=>burst>0;
        public override float CooldownRemaining=>cooldown;
        public override string ControlStatus=>IsSpraying?"喷射中":base.ControlStatus;
        public override void ResetAttempt(){base.ResetAttempt();cooldown=burst=clock=0;}
        public override bool Activate()
        {
            if(!Running||cooldown>0||burst>0)return false;
            cooldown=Mathf.Max(.1f,definition.cooldown);burst=Mathf.Max(.01f,definition.burstDuration);clock=0;GameAudio.Play(SoundCue.Trigger);return true;
        }
        private void FixedUpdate()
        {
            if(!Running)return;float dt=Time.fixedDeltaTime;cooldown=Mathf.Max(0,cooldown-dt);
            if(burst<=0)return;clock-=dt;
            if(clock<=0){Shoot(true);clock+=Mathf.Max(.03f,definition.projectileInterval);}
            burst=Mathf.Max(0,burst-dt);
        }
    }
}
