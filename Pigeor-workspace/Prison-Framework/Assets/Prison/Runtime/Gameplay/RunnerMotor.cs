using UnityEngine;
using System.Collections.Generic;
namespace Prison.Runtime
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class RunnerMotor : MonoBehaviour
    {
        [SerializeField] private LayerMask groundMask = 1 << 9;
        [SerializeField] private Transform visual;
        private Rigidbody2D body;
        private BoxCollider2D box;
        private float horizontal, wind, coyote, jumpBuffer, jumpStart, heldTime;
        private float pullVelocity;
        private bool variableJump, released;
        private Vector2 standingSize=new Vector2(3,4),crouchingSize=new Vector2(3,3);
        private float captureRemaining;
        private GameObject captureVisual;
        private float captureDiameter;
        private float stepClock,previousVerticalSpeed;
        private int stepVariant;private bool sampledGround;
        private Vector3 captureBaseScale;
        private readonly Dictionary<TrapActor,float> surfaceSlows=new Dictionary<TrapActor,float>();
        private readonly RaycastHit2D[] groundHits=new RaycastHit2D[8];
        private readonly Collider2D[] headHits=new Collider2D[8];
        private ContactFilter2D SolidSurfaceFilter
        {
            get{var filter=new ContactFilter2D();filter.SetLayerMask(groundMask.value|(1<<10));filter.useTriggers=false;return filter;}
        }
        public float SurfaceSpeedMultiplier
        {get{float value=1;foreach(var entry in surfaceSlows)if(entry.Key!=null&&entry.Key.isActiveAndEnabled)value=Mathf.Min(value,entry.Value);return value;}}
        public void SetSurfaceSlow(TrapActor source,float multiplier){if(source!=null)surfaceSlows[source]=Mathf.Clamp(multiplier,.05f,1);}
        public void RemoveSurfaceSlow(TrapActor source){if(source!=null)surfaceSlows.Remove(source);}
        public bool IsCaptured=>captureRemaining>0;
        public float CaptureRemaining=>captureRemaining;
        public bool IsCrouching { get; private set; }
        public bool IsGrounded { get; private set; }
        public Vector2 Velocity => body.velocity;
        public Vector2 Feet => body.position;
        public Vector2 CurrentSize => IsCrouching ? crouchingSize : standingSize;
        public Vector2 Center => body.position + box.offset;
        public void ConfigureDimensions(GameConfig config)
        {standingSize=new Vector2(Mathf.Max(.1f,config.standingSize.x),Mathf.Max(.1f,config.standingSize.y));crouchingSize=new Vector2(Mathf.Max(.1f,config.crouchingSize.x),Mathf.Clamp(config.crouchingSize.y,.1f,standingSize.y));SetCrouch(IsCrouching);}
        private void Awake()
        {
            body = GetComponent<Rigidbody2D>(); box = GetComponent<BoxCollider2D>();
            if (visual == null) visual = transform.Find("Visual");
        }
        public void Initialize(Transform bodyVisual) { visual = bodyVisual; }
        public void ResetRunner(Vector2 position)
        {
            if (body == null) Awake();
            body.interpolation = RigidbodyInterpolation2D.None;
            transform.localScale = Vector3.one; transform.position = position; body.position = position; body.velocity = Vector2.zero;
            horizontal = wind = coyote = jumpBuffer = heldTime = 0;stepClock=0;previousVerticalSpeed=0;sampledGround=false;
            pullVelocity=0;
            surfaceSlows.Clear();
            captureRemaining=0;ClearCaptureVisual();
            variableJump = released = IsGrounded = false; SetCrouch(false);
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
        public void SetSimulated(bool simulated) { if (body == null) Awake(); body.simulated = simulated; }
        public void ApplyWind(Vector2 force)
        {if(IsCaptured)return;wind = Mathf.Clamp(wind + force.x * Time.fixedDeltaTime, -20, 20); body.AddForce(new Vector2(0, force.y)); }
        public void ApplyAttraction(Vector2 acceleration)
        {
            if(IsCaptured)return;if(body==null)Awake();
            pullVelocity=Mathf.Clamp(pullVelocity+acceleration.x*Time.fixedDeltaTime,-20,20);
            body.AddForce(new Vector2(0,acceleration.y)*body.mass);
        }
        public bool Capture(float duration)
        {
            if(IsCaptured||duration<=0)return false;GameAudio.Play(SoundCue.Catch);
            if(body==null)Awake();captureRemaining=duration;horizontal=wind=pullVelocity=coyote=jumpBuffer=0;variableJump=false;released=true;body.velocity=Vector2.zero;body.gravityScale=0;
            ClearCaptureVisual();captureDiameter=Mathf.Max(box.size.x,box.size.y)+.6f;captureVisual=BubbleVisual.Create(transform,captureDiameter*.5f,new Color(.5f,.85f,1,.95f),"CaptureBubble");captureBaseScale=captureVisual.transform.localScale;captureVisual.transform.localPosition=box.offset;
            return true;
        }
        public void ApplyImpulse(Vector2 impulse)
        {
            if(IsCaptured)return;if(body==null)Awake();wind=Mathf.Clamp(wind+impulse.x,-35,35);
            body.velocity=new Vector2(body.velocity.x,Mathf.Clamp(body.velocity.y+impulse.y,-45,45));variableJump=false;released=true;jumpBuffer=coyote=0;
        }
        private void ClearCaptureVisual(){if(captureVisual!=null){captureVisual.SetActive(false);Destroy(captureVisual);captureVisual=null;}}
        private bool HasStandingRoom()
        {
            float extra=standingSize.y-crouchingSize.y;if(extra<=.001f)return true;
            int count=Physics2D.OverlapBox(body.position+Vector2.up*(crouchingSize.y+extra*.5f),new Vector2(Mathf.Max(.01f,standingSize.x-.1f),Mathf.Max(.01f,extra-.06f)),0,SolidSurfaceFilter,headHits);
            for(int i=0;i<count;i++)if(headHits[i]!=box&&headHits[i].attachedRigidbody!=body)return false;
            return true;
        }
        private bool HasGroundContact()
        {
            // Solid trap bodies (including a fallen eraser) are walkable surfaces;
            // effect triggers and side contacts must not grant a jump.
            if(body.velocity.y>.1f)return false;
            int count=Physics2D.BoxCast(body.position+Vector2.up*.12f,new Vector2(Mathf.Max(.01f,box.size.x-.2f),.12f),0,Vector2.down,SolidSurfaceFilter,groundHits,.2f);
            for(int i=0;i<count;i++)if(groundHits[i].collider!=box&&groundHits[i].rigidbody!=body&&groundHits[i].normal.y>.5f)return true;
            return false;
        }
        private void SetCrouch(bool crouch)
        {
            IsCrouching=crouch;var size=crouch?crouchingSize:standingSize;
            box.size=size;box.offset=Vector2.up*size.y*.5f;
            if(visual!=null){visual.localScale=new Vector3(size.x,size.y,1);visual.localPosition=box.offset;}
            if(captureVisual!=null){float scale=(Mathf.Max(size.x,size.y)+.6f)/Mathf.Max(.001f,captureDiameter);captureVisual.transform.localScale=new Vector3(captureBaseScale.x*scale,captureBaseScale.y*scale,1);captureVisual.transform.localPosition=box.offset;}
        }
        private void FixedUpdate()
        {
            var game = GameBootstrap.Instance;
            if (game != null && game.Session.IsRunning) SimulateInput(game.Input, game.Config, Time.fixedDeltaTime);
        }
        // Injectable input makes movement and exact dimensions testable with real Physics2D.
        public void SimulateInput(ILocalInputSource input, GameConfig config, float dt)
        {
            if (body == null) Awake();
            ConfigureDimensions(config);
            if(IsCaptured)
            {
                captureRemaining=Mathf.Max(0,captureRemaining-dt);body.gravityScale=0;body.velocity=Vector2.zero;input.ConsumeJump();IsGrounded=false;
                if(captureVisual!=null)captureVisual.transform.localPosition=box.offset;
                if(!IsCaptured){GameAudio.Play(SoundCue.Pop);ClearCaptureVisual();body.gravityScale=config.gravity/Mathf.Max(.01f,Mathf.Abs(Physics2D.gravity.y));}
                return;
            }
            float gravity = Mathf.Max(1, config.gravity);
            float effectiveGravity = body.velocity.y < -.01f ? gravity * Mathf.Max(1, config.fallGravityMultiplier) : gravity;
            body.gravityScale = effectiveGravity / Mathf.Max(.01f, Mathf.Abs(Physics2D.gravity.y));
            bool wasGrounded=IsGrounded;
            IsGrounded = HasGroundContact();
            if(sampledGround&&!wasGrounded&&IsGrounded&&previousVerticalSpeed<-.5f)GameAudio.Play(SoundCue.Land);sampledGround=true;
            coyote = IsGrounded ? .09f : Mathf.Max(0, coyote - dt);
            bool wantsCrouch = IsGrounded && input.CrouchHeld;
            if (wantsCrouch) SetCrouch(true);
            else if (!IsCrouching || HasStandingRoom()) SetCrouch(false);
            jumpBuffer = input.ConsumeJump() ? .12f : Mathf.Max(0, jumpBuffer - dt);
            Vector2 velocity = body.velocity;
            float maxHeight = Mathf.Max(config.minJumpHeight, config.maxJumpHeight);
            if (jumpBuffer > 0 && coyote > 0 && !IsCrouching)
            {
                velocity.y = Mathf.Sqrt(2 * gravity * maxHeight);
                jumpStart = body.position.y; heldTime = 0; variableJump = true; released = false;
                jumpBuffer = coyote = 0; IsGrounded = false;GameAudio.Play(SoundCue.Jump);
            }
            if (variableJump && velocity.y > 0)
            {
                if (input.JumpHeld && !released) heldTime += dt;
                else if (!released)
                {
                    released = true;
                    float height = Mathf.Lerp(config.minJumpHeight, maxHeight, Mathf.Clamp01(heldTime / Mathf.Max(.01f, config.fullJumpHoldTime)));
                    float remaining = Mathf.Max(0, height - (body.position.y - jumpStart));
                    velocity.y = Mathf.Min(velocity.y, Mathf.Sqrt(2 * gravity * remaining));
                }
            }
            else variableJump = false;
            float slow=IsGrounded?SurfaceSpeedMultiplier:1;
            float target=input.Move*(IsCrouching?Mathf.Clamp(config.crouchSpeed,0,config.runSpeed):config.runSpeed)*slow;
            if(slow<.999f)horizontal=Mathf.Clamp(horizontal,-config.runSpeed*slow,config.runSpeed*slow);
            bool reversingInAir=!IsGrounded&&Mathf.Abs(input.Move)>.01f&&horizontal*input.Move<0;
            float acceleration=IsCrouching?config.crouchBraking:Mathf.Abs(input.Move)<.01f?config.releaseDeceleration:IsGrounded?config.acceleration:reversingInAir?config.airTurnAcceleration:config.airAcceleration;
            // Reconcile wall impacts instead of keeping hidden full-speed momentum.
            if (Mathf.Abs(body.velocity.x) < .05f && Mathf.Abs(horizontal) > 1) horizontal = 0;
            horizontal = Mathf.MoveTowards(horizontal, target, Mathf.Max(1, acceleration) * dt);
            wind = Mathf.MoveTowards(wind, 0, 14 * dt);
            // Proportional damping keeps even weak attraction effective; the
            // existing fan/soda momentum keeps its independent braking behavior.
            pullVelocity*=Mathf.Exp(-4*dt);
            velocity.x = horizontal + wind + pullVelocity; velocity.y = Mathf.Max(velocity.y, -45);
            body.velocity = velocity;previousVerticalSpeed=velocity.y;
            stepClock-=dt;
            if(IsGrounded&&Mathf.Abs(velocity.x)>.35f&&stepClock<=0){GameAudio.Play(SurfaceSpeedMultiplier<.999f?SoundCue.Sticky:(SoundCue)((int)SoundCue.Step1+(stepVariant++%3)));stepClock=IsCrouching?.4f:.22f;}
            if(!IsGrounded||Mathf.Abs(velocity.x)<=.35f)stepClock=0;
        }
        public void SetPlayerColor(int player)
        {
            if (visual == null) return;
            var renderer = visual.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.color = player == 1 ? new Color(.35f,.85f,.95f) : new Color(1,.65f,.35f);
        }
    }
}
