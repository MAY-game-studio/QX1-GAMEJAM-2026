using System;
using Prison.Core;
using UnityEngine;
namespace Prison.Runtime
{
    [RequireComponent(typeof(Animator),typeof(SpriteRenderer))]
    public sealed class RunnerAnimationView:MonoBehaviour
    {
        [SerializeField] private Sprite standingReference, crouchingReference;
        private Animator animator;
        private SpriteRenderer drawing;
        private RunnerMotor motor;
        private GameBootstrap game;
        private IDisposable subscription;
        private RoundPhase previousPhase;
        private bool dead;
        public Animator Animator=>animator;
        private void Awake(){animator=GetComponent<Animator>();drawing=GetComponent<SpriteRenderer>();motor=GetComponentInParent<RunnerMotor>();}
        public void ConfigureReferences(Sprite standing, Sprite crouching){standingReference=standing;crouchingReference=crouching;}
        // Scale from stable pose references, never the changing animation frame.
        // This preserves foot anchoring and the larger death silhouette.
        public void SyncDimensions()
        {
            if(motor==null||drawing==null)return;
            if(standingReference==null)standingReference=drawing.sprite;
            var reference=motor.IsCrouching&&crouchingReference!=null?crouchingReference:standingReference;
            if(reference==null)return;
            var bounds=reference.bounds;var size=motor.CurrentSize;
            var scale=new Vector3(size.x/Mathf.Max(.001f,bounds.size.x),size.y/Mathf.Max(.001f,bounds.size.y),1);
            transform.localScale=scale;
            float centerX=drawing.flipX?-bounds.center.x:bounds.center.x;
            transform.localPosition=new Vector3(-centerX*scale.x,-bounds.min.y*scale.y,0);
        }
        private void LateUpdate(){SyncDimensions();}
        private void Start()
        {
            if(motor==null){enabled=false;return;}
            var old=motor.transform.Find("Visual");if(old!=null)old.gameObject.SetActive(false);
            game=GameBootstrap.Instance;
            if(game!=null){subscription=game.Events.Subscribe<PhaseChanged>(OnPhase);OnPhase(new PhaseChanged(game.Session.Phase));}
            else ResetPresentation();
            SyncDimensions();
        }
        private void ResetPresentation()
        {
            dead=false;drawing.flipX=false;drawing.color=Color.white;
            animator.Rebind();animator.SetBool("Grounded",true);animator.SetBool("Moving",false);animator.SetBool("Crouching",false);animator.SetBool("Captured",false);animator.SetBool("Dead",false);animator.SetFloat("RunRate",1);animator.Play("Idle",0,0);animator.Update(0);
        }
        private void OnPhase(PhaseChanged change)
        {
            if(change.Phase==RoundPhase.Build||change.Phase==RoundPhase.Ready||(change.Phase==RoundPhase.Run&&previousPhase!=RoundPhase.Pause))ResetPresentation();
            if(change.Phase==RoundPhase.Result)dead=game.Session.LastResult.HasValue&&game.Session.LastResult.Value.Outcome!=AttemptOutcome.Arrived;
            previousPhase=change.Phase;
        }
        private void Update()
        {
            if(motor==null)return;
            bool active=game==null||game.Session.Phase==RoundPhase.Run||game.Session.Phase==RoundPhase.Pause;
            bool captured=active&&motor.IsCaptured,grounded=!active||motor.IsGrounded;
            float horizontal=motor.Velocity.x;
            animator.SetBool("Dead",dead);animator.SetBool("Captured",captured);animator.SetBool("Grounded",grounded);
            animator.SetBool("Crouching",active&&grounded&&motor.IsCrouching);animator.SetBool("Moving",active&&Mathf.Abs(horizontal)>.15f);
            animator.SetFloat("RunRate",Mathf.Clamp(Mathf.Abs(horizontal)/(game==null?16:Mathf.Max(1,game.Config.runSpeed)),.45f,1.3f));
            float facing=active&&game!=null&&Mathf.Abs(game.Input.Move)>.01f?game.Input.Move:horizontal;
            if(!dead&&!captured&&Mathf.Abs(facing)>.15f)drawing.flipX=facing<0;
        }
        private void OnDestroy(){subscription?.Dispose();}
    }
}
