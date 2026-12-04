using UnityEngine;
namespace Prison.Runtime
{
    public sealed class BubbleProjectile:MonoBehaviour
    {
        private TrapActor owner;
        private Vector2 facing;
        private float speed,radius,lifetime,captureTime,impulse;
        private bool push;
        private Vector2 pullVelocity;
        private SpriteRenderer spray;private float visualTime,totalLifetime;
        private const int SodaAnimationFrames=10;
        private bool alignedAnimation;
        public int AnimationFrame{get;private set;}
        public SpriteRenderer SprayGraphic=>spray;
        public bool IsActive=>enabled&&owner!=null&&owner.IsAttemptRunning;
        public Vector2 Velocity=>facing*speed+pullVelocity;
        public void ApplyAttraction(Vector2 acceleration){pullVelocity=Vector2.ClampMagnitude(pullVelocity+acceleration*Time.fixedDeltaTime,25);}
        public void Initialize(TrapActor source,Vector2 direction,TrapDefinition data,bool pushes)
        {
            owner=source;facing=TrapOrientation.Cardinal(direction);speed=Mathf.Max(.1f,data.projectileSpeed);radius=Mathf.Max(.05f,data.bubbleRadius);
            lifetime=Mathf.Max(.01f,data.projectileLifetime);totalLifetime=lifetime;captureTime=Mathf.Max(.01f,data.captureDuration);push=pushes;impulse=Mathf.Max(0,data.force);
            alignedAnimation=PackArt.Sprite("Effects/SodaAnimation/Frame00")!=null;
            if(push&&(alignedAnimation||PackArt.Sprite("Effects/Soda0")!=null)){var drawing=new GameObject("Soda spray artwork");drawing.transform.SetParent(transform,false);spray=drawing.AddComponent<SpriteRenderer>();spray.sortingOrder=25;UpdateSpray();}
            else BubbleVisual.Create(transform,radius,push?new Color(.65f,.95f,1,.9f):new Color(.55f,.75f,1,.9f));
        }
        private void UpdateSpray()
        {
            if(spray==null)return;
            // Uniform canvases preserve the artist's size changes and anchoring.
            // Play the full sequence once over this projectile's lifetime.
            AnimationFrame=alignedAnimation?Mathf.Min(SodaAnimationFrames-1,Mathf.FloorToInt(visualTime/totalLifetime*SodaAnimationFrames)):Mathf.FloorToInt(visualTime*14)%4;
            spray.sprite=PackArt.Sprite(alignedAnimation?"Effects/SodaAnimation/Frame"+AnimationFrame.ToString("00"):"Effects/Soda"+AnimationFrame);
            if(spray.sprite==null)return;
            float scale=radius*2/spray.sprite.bounds.size.y;spray.transform.localScale=new Vector3(scale,scale,1);
            spray.transform.rotation=Quaternion.Euler(0,0,TrapOrientation.Angle(facing)+180);
        }
        private void FixedUpdate()
        {
            if(owner==null){Destroy(gameObject);return;}
            if(!owner.IsAttemptRunning)return;
            visualTime+=Time.fixedDeltaTime;UpdateSpray();
            float dt=Mathf.Min(Time.fixedDeltaTime,lifetime);Vector2 movement=Velocity*dt;float distance=movement.magnitude;var heading=distance>.00001f?movement/distance:facing;
            var hit=Physics2D.CircleCast(transform.position,radius,heading,distance,(1<<8)|(1<<9));
            if(hit.collider!=null)
            {
                var runner=hit.collider.GetComponentInParent<RunnerMotor>();
                if(runner!=null){if(push)runner.ApplyImpulse(facing*impulse);else runner.Capture(captureTime);}
                GameAudio.Play(SoundCue.Pop);Destroy(gameObject);enabled=false;return;
            }
            transform.position+=(Vector3)movement;pullVelocity*=Mathf.Exp(-.5f*dt);lifetime-=Time.fixedDeltaTime;
            if(lifetime<=0){Destroy(gameObject);enabled=false;}
        }
    }
}
