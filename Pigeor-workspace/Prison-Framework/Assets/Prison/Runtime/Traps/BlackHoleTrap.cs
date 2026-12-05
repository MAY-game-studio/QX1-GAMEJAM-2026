using System.Collections.Generic;
using UnityEngine;
namespace Prison.Runtime
{
    public sealed class BlackHoleTrap : TrapActor
    {
        private float activeRemaining,cooldown;
        private float visualAngle,visualTime;
        private Vector3 restingScale;
        private Quaternion restingRotation;
        private bool hasVisualPose;
        public bool IsAttracting=>activeRemaining>0;
        public override float CooldownRemaining=>cooldown;
        public override string ControlStatus=>IsAttracting?"吸引中":cooldown>0?"冷却 "+cooldown.ToString("0.0")+"s":"待机";
        private void BeginAttraction(){activeRemaining=Mathf.Max(.1f,definition.attractionDuration);GameAudio.Play(SoundCue.Trigger);}
        private readonly Collider2D[] nearby = new Collider2D[128];
        private readonly HashSet<Rigidbody2D> affected = new HashSet<Rigidbody2D>();
        public override void ResetAttempt()
        {
            base.ResetAttempt();activeRemaining=cooldown=visualAngle=visualTime=0;
            var box=GetComponent<BoxCollider2D>();
            if(box!=null){box.size=definition.collisionArea.size;box.offset=definition.collisionArea.offset;box.isTrigger=true;}
            if(visual!=null)
            {
                if(!hasVisualPose){restingRotation=visual.transform.localRotation;hasVisualPose=true;}
                visual.transform.localRotation=restingRotation;SizeGraphic(visual,definition.collisionArea.offset,definition.collisionArea.size);
                restingScale=visual.transform.localScale;visual.color=new Color(restingColor.r,restingColor.g,restingColor.b,.55f*restingColor.a);
            }
        }
        private void FixedUpdate()
        {
            if (!Running) return;
            if(IsAttracting){activeRemaining=Mathf.Max(0,activeRemaining-Time.fixedDeltaTime);if(!IsAttracting)cooldown=Mathf.Max(.1f,definition.cooldown);}
            else {cooldown=Mathf.Max(0,cooldown-Time.fixedDeltaTime);if(cooldown<=0)BeginAttraction();}
            if(visual!=null)
            {
                visual.color=IsAttracting?restingColor:new Color(restingColor.r,restingColor.g,restingColor.b,.55f*restingColor.a);
                if(IsAttracting)
                {
                    visualAngle=(visualAngle-90*Time.fixedDeltaTime)%360;visualTime+=Time.fixedDeltaTime;
                    visual.transform.localRotation=restingRotation*Quaternion.Euler(0,0,visualAngle);
                    visual.transform.localScale=restingScale*(1+.06f*Mathf.Sin(visualTime*7));
                }
                else visual.transform.localScale=restingScale;
            }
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
