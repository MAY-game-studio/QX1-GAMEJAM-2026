using UnityEngine;
namespace Prison.Runtime
{
    public sealed class PencilTrap : TrapActor
    {
        [SerializeField] private SpriteRenderer idleGraphic, longGraphic;
        private BoxCollider2D hitbox;
        private float animationTime = -1, cooldown;
        private float RestHeight => definition.collisionArea.size.y;
        private float MaxHeight => Mathf.Max(RestHeight,definition.extendedHeight);
        public float CurrentHeight { get; private set; } = 3;
        public override float CooldownRemaining => cooldown;
        public override string ControlStatus => animationTime >= 0 ? "伸缩中" : base.ControlStatus;
        public void Configure(SpriteRenderer idle, SpriteRenderer extended) { idleGraphic = idle; longGraphic = extended; }
        public override void Initialize(TrapDefinition data, Vector2 facing)
        { hitbox = GetComponent<BoxCollider2D>(); base.Initialize(data, facing); }
        public override void ResetAttempt()
        { base.ResetAttempt(); animationTime = -1; cooldown = 0; SetHeight(RestHeight, false); }
        private void SetHeight(float height, bool extended)
        {
            CurrentHeight = height;
            var size=new Vector2(definition.collisionArea.size.x,height);
            var center=definition.collisionArea.offset+Vector2.up*(height-RestHeight)*.5f;
            if (hitbox != null) { hitbox.size = size; hitbox.offset = center; }
            if (idleGraphic != null) { idleGraphic.enabled = !extended; SizeGraphic(idleGraphic,definition.collisionArea.offset,definition.collisionArea.size); }
            if (longGraphic != null) { longGraphic.enabled = extended; SizeGraphic(longGraphic,center,size); }
        }
        public override bool Activate()
        {
            if (!Running || animationTime >= 0 || cooldown > 0) return false;
            animationTime = 0; cooldown = definition.cooldown;GameAudio.Play(SoundCue.Trigger); return true;
        }
        private void FixedUpdate()
        {
            if (!Running) return;
            float dt = Time.fixedDeltaTime; cooldown = Mathf.Max(0,cooldown-dt);
            if (animationTime >= 0)
            {
                float previous = animationTime; animationTime += dt;
                float extend = Mathf.Max(.01f,definition.delay), retract = Mathf.Max(.01f,definition.retractTime);
                float h = previous < extend && animationTime >= extend ? MaxHeight : animationTime <= extend ? Mathf.Lerp(RestHeight,MaxHeight,animationTime/extend) : Mathf.Lerp(MaxHeight,RestHeight,(animationTime-extend)/retract);
                if (animationTime >= extend+retract) { animationTime=-1; SetHeight(RestHeight,false); }
                else SetHeight(h,true);
            }
            if(hitbox!=null)KillInBox(hitbox.bounds.center,hitbox.bounds.size);
        }
    }
}
