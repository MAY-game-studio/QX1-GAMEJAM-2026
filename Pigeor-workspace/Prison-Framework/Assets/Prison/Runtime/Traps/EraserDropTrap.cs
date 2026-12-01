using UnityEngine;
namespace Prison.Runtime
{
    public sealed class EraserDropTrap : TrapActor
    {
        [SerializeField] private SpriteRenderer supportGraphic, eraserGraphic;
        [SerializeField] private Rigidbody2D stone;
        private bool dropped;
        public bool HasDropped => dropped;
        public Rigidbody2D Stone => stone;
        public Sprite SupportSprite => supportGraphic == null ? null : supportGraphic.sprite;
        public override string ControlStatus => dropped ? "本回合已落下" : "可激活";
        public override Vector2 ControlPoint => (Vector2)transform.position + Vector2.down*definition.supportHeight*.5f;
        public void Configure(SpriteRenderer support, SpriteRenderer eraser, Rigidbody2D body) { supportGraphic=support;eraserGraphic=eraser;stone=body; }
        public override void ResetAttempt()
        {
            base.ResetAttempt();dropped=false;
            var supportSize=new Vector2(definition.supportWidth,definition.supportHeight);
            var supportCenter=Vector2.down*definition.supportHeight*.5f;
            if(supportGraphic!=null)SizeGraphic(supportGraphic,supportCenter,supportSize);
            var supportBox=GetComponent<BoxCollider2D>();
            if(supportBox!=null){supportBox.size=supportSize;supportBox.offset=supportCenter;}
            if(stone!=null)
            {
                stone.bodyType=RigidbodyType2D.Kinematic;stone.velocity=Vector2.zero;stone.angularVelocity=0;
                stone.transform.localPosition=definition.collisionArea.offset;stone.transform.localRotation=Quaternion.identity;
                var box=stone.GetComponent<BoxCollider2D>();
                if(box!=null){box.size=definition.collisionArea.size;box.offset=Vector2.zero;}
                stone.position=stone.transform.position;
                stone.simulated=GameBootstrap.Instance!=null&&GameBootstrap.Instance.Session.IsRunning;
            }
            if(eraserGraphic!=null)SizeGraphic(eraserGraphic,Vector2.zero,definition.collisionArea.size);
        }
        public override bool Activate()
        {
            if(!Running||dropped||stone==null)return false;
            dropped=true;stone.simulated=true;stone.bodyType=RigidbodyType2D.Dynamic;
            stone.gravityScale=definition.fallAcceleration/Mathf.Max(.01f,Mathf.Abs(Physics2D.gravity.y));
            stone.velocity=Vector2.down*2;stone.WakeUp();return true;
        }
        private void FixedUpdate()
        {
            if(stone==null)return;
            stone.simulated=Running;
            if(!Running)return;
            var hitbox=stone.GetComponent<BoxCollider2D>();
            if(hitbox!=null)KillInBox(hitbox.bounds.center,hitbox.bounds.size);
            if(stone.velocity.y < -35)stone.velocity=new Vector2(stone.velocity.x,-35);
        }
        public void OnStoneContact(Collider2D other)
        { if(Running&&other.GetComponentInParent<RunnerMotor>()!=null)HitRunner(); }
    }
}
