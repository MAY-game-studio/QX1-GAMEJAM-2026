using System.Collections.Generic;
using UnityEngine;
namespace Prison.Runtime
{
    public sealed class BlackHoleTrap : TrapActor
    {
        private float activeRemaining,cooldown;
        public bool IsAttracting=>activeRemaining>0;
        public override float CooldownRemaining=>cooldown;
        public override string ControlStatus=>IsAttracting?"吸引中":base.ControlStatus;
        public override bool Activate(){if(!Running||IsAttracting||cooldown>0)return false;activeRemaining=Mathf.Max(.1f,definition.attractionDuration);GameAudio.Play(SoundCue.Trigger);return true;}
        private readonly Collider2D[] nearby = new Collider2D[128];
        private readonly HashSet<Rigidbody2D> affected = new HashSet<Rigidbody2D>();
        public override void ResetAttempt()
        {
            base.ResetAttempt();activeRemaining=cooldown=0;
            var box=GetComponent<BoxCollider2D>();
            if(box!=null){box.size=definition.collisionArea.size;box.offset=definition.collisionArea.offset;box.isTrigger=true;}
            if(visual!=null)SizeGraphic(visual,definition.collisionArea.offset,definition.collisionArea.size);
        }
        private void FixedUpdate()
        {
            if (!Running) return;
            if(IsAttracting){activeRemaining=Mathf.Max(0,activeRemaining-Time.fixedDeltaTime);if(!IsAttracting)cooldown=Mathf.Max(.1f,definition.cooldown);}
            else cooldown=Mathf.Max(0,cooldown-Time.fixedDeltaTime);
            if(visual!=null)visual.color=IsAttracting?restingColor:new Color(restingColor.r,restingColor.g,restingColor.b,.45f);
            if(!IsAttracting)return;
            var bounds=definition.collisionArea.At(transform.position);
            foreach(var bubble in FindObjectsOfType<BubbleProjectile>())if(bubble.IsActive&&new Rect(bounds.center-definition.influenceSize*.5f,definition.influenceSize).Contains(bubble.transform.position))bubble.ApplyAttraction((bounds.center-(Vector2)bubble.transform.position).normalized*Mathf.Max(0,definition.force));
            affected.Clear();
            int count = Physics2D.OverlapBoxNonAlloc(bounds.center,definition.influenceSize,0,nearby);
            for(int i=0;i<count;i++)
            {
                var body=nearby[i].attachedRigidbody;
                if(body==null||!body.simulated||body.bodyType!=RigidbodyType2D.Dynamic||!affected.Add(body))continue;
                Vector2 delta=bounds.center-body.worldCenterOfMass;
                Vector2 acceleration=delta.normalized*Mathf.Max(0,definition.force);
                var runner=body.GetComponent<RunnerMotor>();
                if(runner!=null)runner.ApplyAttraction(acceleration);
                else body.AddForce(acceleration*body.mass);
            }
        }
        protected override void OnDrawGizmosSelected()
        { if(definition!=null){Gizmos.color=new Color(.7f,.3f,1,.8f);Gizmos.DrawWireCube(definition.collisionArea.At(transform.position).center,definition.influenceSize);} }
    }
}
