using System.Collections.Generic;
using UnityEngine;
namespace Prison.Runtime
{
    public sealed class BlackHoleTrap : TrapActor
    {
        private readonly Collider2D[] nearby = new Collider2D[128];
        private readonly HashSet<Rigidbody2D> affected = new HashSet<Rigidbody2D>();
        public override void ResetAttempt()
        {
            base.ResetAttempt();
            var box=GetComponent<BoxCollider2D>();
            if(box!=null){box.size=definition.collisionArea.size;box.offset=definition.collisionArea.offset;}
            if(visual!=null)SizeGraphic(visual,definition.collisionArea.offset,definition.collisionArea.size);
        }
        private void FixedUpdate()
        {
            if (!Running) return;
            var bounds=definition.collisionArea.At(transform.position);
            affected.Clear();
            int count = Physics2D.OverlapBoxNonAlloc(bounds.center,definition.influenceSize,0,nearby);
            for(int i=0;i<count;i++)
            {
                var body=nearby[i].attachedRigidbody;
                if(body==null||!body.simulated||body.bodyType!=RigidbodyType2D.Dynamic||!affected.Add(body))continue;
                Vector2 delta=bounds.center-body.worldCenterOfMass;
                Vector2 acceleration=delta.normalized*definition.force;
                var runner=body.GetComponent<RunnerMotor>();
                if(runner!=null)runner.ApplyWind(acceleration);
                else body.AddForce(acceleration*body.mass);
            }
            KillInBox(bounds.center,bounds.size);
        }
        protected override void OnDrawGizmosSelected()
        { if(definition!=null){Gizmos.color=new Color(.7f,.3f,1,.8f);Gizmos.DrawWireCube(definition.collisionArea.At(transform.position).center,definition.influenceSize);} }
    }
}
