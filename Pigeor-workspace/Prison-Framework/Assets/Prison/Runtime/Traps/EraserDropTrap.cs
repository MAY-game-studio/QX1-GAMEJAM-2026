using UnityEngine;
namespace Prison.Runtime
{
    public sealed class EraserDropTrap : TrapActor
    {
        [SerializeField] private SpriteRenderer supportGraphic, eraserGraphic;
        [SerializeField] private Rigidbody2D stone;
        private bool dropped,landed,fallingBeforePhysics;
        private const float MaxPushSpeed=1.5f,PushDeceleration=8;
        public bool IsFalling=>dropped&&!landed&&stone!=null&&stone.velocity.y<-.5f;
        public bool HasDropped => dropped;
        public Rigidbody2D Stone => stone;
        public Sprite SupportSprite => supportGraphic == null ? null : supportGraphic.sprite;
        public override string ControlStatus => dropped ? "本回合已落下" : "可激活";
        public override Vector2 ControlPoint => (Vector2)transform.position + Vector2.down*definition.supportHeight*.5f;
        public void Configure(SpriteRenderer support, SpriteRenderer eraser, Rigidbody2D body) { supportGraphic=support;eraserGraphic=eraser;stone=body; }
        public override void ResetAttempt()
        {
            base.ResetAttempt();dropped=landed=false;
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
            stone.velocity=Vector2.down*2;stone.WakeUp();GameAudio.Play(SoundCue.Trigger);return true;
        }
        private void FixedUpdate()
        {
            if(stone==null)return;
            stone.simulated=Running;
            if(!Running)return;fallingBeforePhysics=IsFalling;
            var hitbox=stone.GetComponent<BoxCollider2D>();
            if(IsFalling&&hitbox!=null)KillInBox(hitbox.bounds.center,hitbox.bounds.size);
            if(dropped)
            {
                float x=Mathf.Clamp(stone.velocity.x,-MaxPushSpeed,MaxPushSpeed);
                if(landed)x=Mathf.MoveTowards(x,0,PushDeceleration*Time.fixedDeltaTime);
                stone.velocity=new Vector2(x,Mathf.Max(stone.velocity.y,-35));
            }
        }
        public void OnStoneContact(Collider2D other)
        { if(Running&&IsFalling&&other.GetComponentInParent<RunnerMotor>()!=null)HitRunner(); }
        public void OnStoneCollision(Collision2D collision)
        {
            bool falling=fallingBeforePhysics&&!landed;
            if(collision.collider.GetComponentInParent<RunnerMotor>()!=null)
            {
                if(Running&&falling)foreach(var contact in collision.contacts)if(contact.normal.y>.5f){HitRunner();break;}
                if(landed)stone.velocity=new Vector2(Mathf.Clamp(stone.velocity.x,-MaxPushSpeed,MaxPushSpeed),stone.velocity.y);
                return;
            }
            if(dropped)foreach(var contact in collision.contacts)if(contact.normal.y>.5f){landed=true;break;}
        }
    }
}
