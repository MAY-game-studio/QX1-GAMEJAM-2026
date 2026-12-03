using UnityEngine;
namespace Prison.Runtime
{
    public sealed class BubbleGunTrap:DirectionalTrapActor
    {
        private float clock;
        public override string ControlStatus=>"自动发射 "+clock.ToString("0.0")+"s";
        public override void ResetAttempt(){base.ResetAttempt();clock=Mathf.Max(0,definition.delay);}
        private void FixedUpdate()
        {
            if(!Running)return;clock-=Time.fixedDeltaTime;
            if(clock<=0){Shoot(false);clock+=Mathf.Max(.1f,definition.projectileInterval);}
        }
    }
}
