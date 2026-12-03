using UnityEngine;
namespace Prison.Runtime
{
    public sealed class BubbleProjectile:MonoBehaviour
    {
        private TrapActor owner;
        private Vector2 facing;
        private float speed,radius,lifetime,captureTime,impulse;
        private bool push;
        public void Initialize(TrapActor source,Vector2 direction,TrapDefinition data,bool pushes)
        {
            owner=source;facing=TrapOrientation.Cardinal(direction);speed=Mathf.Max(.1f,data.projectileSpeed);radius=Mathf.Max(.05f,data.bubbleRadius);
            lifetime=Mathf.Max(.01f,data.projectileLifetime);captureTime=Mathf.Max(.01f,data.captureDuration);push=pushes;impulse=Mathf.Max(0,data.force);
            BubbleVisual.Create(transform,radius,push?new Color(.65f,.95f,1,.9f):new Color(.55f,.75f,1,.9f));
        }
        private void FixedUpdate()
        {
            if(owner==null){Destroy(gameObject);return;}
            if(!owner.IsAttemptRunning)return;
            float dt=Mathf.Min(Time.fixedDeltaTime,lifetime);float distance=speed*dt;
            var hit=Physics2D.CircleCast(transform.position,radius,facing,distance,(1<<8)|(1<<9));
            if(hit.collider!=null)
            {
                var runner=hit.collider.GetComponentInParent<RunnerMotor>();
                if(runner!=null){if(push)runner.ApplyImpulse(facing*impulse);else runner.Capture(captureTime);}
                Destroy(gameObject);enabled=false;return;
            }
            transform.position+=(Vector3)(facing*distance);lifetime-=Time.fixedDeltaTime;
            if(lifetime<=0){Destroy(gameObject);enabled=false;}
        }
    }
}
