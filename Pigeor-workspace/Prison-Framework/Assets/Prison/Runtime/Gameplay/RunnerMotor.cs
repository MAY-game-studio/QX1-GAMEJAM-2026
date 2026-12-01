using UnityEngine;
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
        private bool variableJump, released;
        private Vector2 standingSize=new Vector2(3,4),crouchingSize=new Vector2(3,3);
        public bool IsCrouching { get; private set; }
        public bool IsGrounded { get; private set; }
        public Vector2 Velocity => body.velocity;
        public Vector2 Feet => body.position;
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
            horizontal = wind = coyote = jumpBuffer = heldTime = 0;
            variableJump = released = IsGrounded = false; SetCrouch(false);
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
        public void SetSimulated(bool simulated) { if (body == null) Awake(); body.simulated = simulated; }
        public void ApplyWind(Vector2 force)
        { wind = Mathf.Clamp(wind + force.x * Time.fixedDeltaTime, -20, 20); body.AddForce(new Vector2(0, force.y)); }
        private bool HasStandingRoom()
        {float extra=standingSize.y-crouchingSize.y;if(extra<=.001f)return true;return Physics2D.OverlapBox(body.position+Vector2.up*(crouchingSize.y+extra*.5f),new Vector2(Mathf.Max(.01f,standingSize.x-.1f),Mathf.Max(.01f,extra-.06f)),0,groundMask)==null;}
        private void SetCrouch(bool crouch)
        {
            IsCrouching=crouch;var size=crouch?crouchingSize:standingSize;
            box.size=size;box.offset=Vector2.up*size.y*.5f;
            if(visual!=null){visual.localScale=new Vector3(size.x,size.y,1);visual.localPosition=box.offset;}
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
            float gravity = Mathf.Max(1, config.gravity);
            float effectiveGravity = body.velocity.y < -.01f ? gravity * Mathf.Max(1, config.fallGravityMultiplier) : gravity;
            body.gravityScale = effectiveGravity / Mathf.Max(.01f, Mathf.Abs(Physics2D.gravity.y));
            IsGrounded = Physics2D.BoxCast(body.position + Vector2.up * .12f, new Vector2(Mathf.Max(.01f,box.size.x-.2f), .12f), 0, Vector2.down, .2f, groundMask) && body.velocity.y <= .1f;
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
                jumpBuffer = coyote = 0; IsGrounded = false;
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
            float target = IsCrouching ? 0 : input.Move * config.runSpeed;
            float acceleration = IsCrouching ? config.crouchBraking : Mathf.Abs(input.Move) < .01f ? config.releaseDeceleration : IsGrounded ? config.acceleration : config.airAcceleration;
            // Reconcile wall impacts instead of keeping hidden full-speed momentum.
            if (Mathf.Abs(body.velocity.x) < .05f && Mathf.Abs(horizontal) > 1) horizontal = 0;
            horizontal = Mathf.MoveTowards(horizontal, target, Mathf.Max(1, acceleration) * dt);
            wind = Mathf.MoveTowards(wind, 0, 14 * dt);
            velocity.x = horizontal + wind; velocity.y = Mathf.Max(velocity.y, -45);
            body.velocity = velocity;
        }
        public void SetPlayerColor(int player)
        {
            if (visual == null) return;
            var renderer = visual.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.color = player == 1 ? new Color(.35f,.85f,.95f) : new Color(1,.65f,.35f);
        }
    }
}
