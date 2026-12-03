using System;
using Prison.Core;
using UnityEngine;
namespace Prison.Runtime
{
    [RequireComponent(typeof(Animator),typeof(SpriteRenderer))]
    public sealed class RunnerAnimationView:MonoBehaviour
    {
        private Animator animator;
        private SpriteRenderer drawing;
        private RunnerMotor motor;
        private GameBootstrap game;
        private IDisposable subscription;
        private RoundPhase previousPhase;
        private bool dead;
        public Animator Animator=>animator;
        private void Awake(){animator=GetComponent<Animator>();drawing=GetComponent<SpriteRenderer>();motor=GetComponentInParent<RunnerMotor>();}
        private void Start()
        {
            if(motor==null){enabled=false;return;}
            var old=motor.transform.Find("Visual");if(old!=null)old.gameObject.SetActive(false);
            game=GameBootstrap.Instance;
            if(game!=null){subscription=game.Events.Subscribe<PhaseChanged>(OnPhase);OnPhase(new PhaseChanged(game.Session.Phase));}
            else ResetPresentation();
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
