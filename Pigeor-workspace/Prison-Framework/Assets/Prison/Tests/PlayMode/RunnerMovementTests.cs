using NUnit.Framework;
using System.Collections.Generic;
using Prison.Runtime;
using UnityEngine;
namespace Prison.Tests
{
    public sealed class TestLocalInput : ILocalInputSource
    {
        public float Move { get; set; }
        public bool FastFall => false;
        public bool JumpHeld { get; set; }
        public bool CrouchHeld { get; set; }
        public bool JumpPressed;
        public bool ManualPressed => false;
        public bool RotatePressed { get;set; }
        public bool PausePressed => false;
        public bool ConsumeJump(){bool result=JumpPressed;JumpPressed=false;return result;}
        public void Sample(){}
        public void Clear(){Move=0;JumpHeld=CrouchHeld=JumpPressed=RotatePressed=false;}
    }
    public sealed class RunnerMovementTests
    {
        private GameObject ground, actor, ceiling;
        private RunnerMotor motor;
        private GameConfig config;
        private TestLocalInput input;
        private PhysicsMaterial2D material;
        private SimulationMode2D oldMode;
        private readonly List<Collider2D> unrelatedColliders=new List<Collider2D>();
        private const float Dt=1f/120f;
        [SetUp]public void Setup()
        {
            oldMode=Physics2D.simulationMode;Physics2D.simulationMode=SimulationMode2D.Script;
            // Other play tests can leave a map scene loaded. It must not become
            // an accidental ceiling in this isolated movement measurement.
            unrelatedColliders.Clear();foreach(var other in Object.FindObjectsOfType<Collider2D>())if(other.enabled){unrelatedColliders.Add(other);other.enabled=false;}
            config=ScriptableObject.CreateInstance<GameConfig>();input=new TestLocalInput();
            ground=new GameObject("Test ground");ground.layer=9;ground.transform.position=new Vector2(0,-.5f);ground.AddComponent<BoxCollider2D>().size=new Vector2(1000,1);
            actor=new GameObject("Test runner");actor.layer=8;var rb=actor.AddComponent<Rigidbody2D>();rb.constraints=RigidbodyConstraints2D.FreezeRotation;
            material=new PhysicsMaterial2D("Test zero friction"){friction=0,bounciness=0};actor.AddComponent<BoxCollider2D>().sharedMaterial=material;motor=actor.AddComponent<RunnerMotor>();motor.ResetRunner(new Vector2(0,.03f));motor.SetSimulated(true);Physics2D.SyncTransforms();
            for(int i=0;i<30;i++)Step();
        }
        private void Step(){motor.SimulateInput(input,config,Dt);Physics2D.Simulate(Dt);}
        [TearDown]public void Cleanup(){Object.DestroyImmediate(actor);Object.DestroyImmediate(ground);if(ceiling!=null)Object.DestroyImmediate(ceiling);Object.DestroyImmediate(material);Object.DestroyImmediate(config);foreach(var other in unrelatedColliders)if(other!=null)other.enabled=true;Physics2D.simulationMode=oldMode;}
        private float Jump(int holdTicks)
        {
            float start=motor.Feet.y,maximum=start;input.JumpPressed=true;
            for(int i=0;i<220;i++){input.JumpHeld=i<holdTicks;Step();maximum=Mathf.Max(maximum,motor.Feet.y);}
            return maximum-start;
        }
        [Test]public void TapJumpMatchesConfiguredHeight(){Assert.That(Jump(1),Is.InRange(config.minJumpHeight-.3f,config.minJumpHeight+.4f));}
        [Test]public void HeldJumpMatchesConfiguredHeight(){Assert.That(Jump(60),Is.InRange(config.maxJumpHeight-.4f,config.maxJumpHeight+.2f));}
        [Test]public void IntermediateHoldReachesIntermediateHeight(){Assert.That(Jump(18),Is.InRange(Mathf.Lerp(config.minJumpHeight,config.maxJumpHeight,18*Dt/config.fullJumpHoldTime)-.4f,Mathf.Lerp(config.minJumpHeight,config.maxJumpHeight,18*Dt/config.fullJumpHoldTime)+.4f));}
        [Test]public void AccelerationIsGradualAndClampedAtMaxSpeed()
        {input.Move=1;Step();Assert.Greater(motor.Velocity.x,0);Assert.Less(motor.Velocity.x,config.runSpeed*.1f);for(int i=0;i<100;i++)Step();Assert.That(motor.Velocity.x,Is.EqualTo(config.runSpeed).Within(.1f));}
        [Test]public void GroundCrouchKeepsFeetAndBrakesWithoutAirCrouch()
        {
            input.Move=1;for(int i=0;i<100;i++)Step();float feet=motor.Feet.y;input.CrouchHeld=true;for(int i=0;i<25;i++)Step();
            Assert.IsTrue(motor.IsCrouching);Assert.AreEqual(new Vector2(3,3),actor.GetComponent<BoxCollider2D>().size);Assert.That(motor.Velocity.x,Is.InRange(config.crouchSpeed+1,config.runSpeed-1));for(int i=0;i<25;i++)Step();Assert.That(motor.Velocity.x,Is.EqualTo(config.crouchSpeed).Within(.1f));Assert.That(motor.Feet.y,Is.EqualTo(feet).Within(.05f));
            input.Move=0;for(int i=0;i<15;i++)Step();Assert.Less(Mathf.Abs(motor.Velocity.x),.1f);
            motor.ResetRunner(new Vector2(0,10));input.CrouchHeld=true;Step();Assert.IsFalse(motor.IsCrouching);Assert.AreEqual(new Vector2(3,4),actor.GetComponent<BoxCollider2D>().size);
        }
        [Test]public void FullJumpAirTimeIsBelowOneSecond()
        {
            float start=motor.Feet.y,highest=start;input.JumpPressed=true;input.JumpHeld=true;int frames=0;
            do{Step();highest=Mathf.Max(highest,motor.Feet.y);frames++;}while(frames<240&&!(frames>5&&motor.IsGrounded));
            float duration=frames*Dt;Assert.That(highest-start,Is.InRange(config.maxJumpHeight-.4f,config.maxJumpHeight+.2f));Assert.That(duration,Is.InRange(.8f,1f));
            TestContext.WriteLine("Full jump height="+(highest-start).ToString("F3")+" cells; airtime="+duration.ToString("F3")+"s");
        }
        [Test]public void CrouchBrakingHasControlledSlide()
        {
            input.Move=1;for(int i=0;i<100;i++)Step();float start=motor.Feet.x;input.Move=0;input.CrouchHeld=true;int frames=0;
            do{Step();frames++;}while(frames<120&&Mathf.Abs(motor.Velocity.x)>.05f);
            float duration=frames*Dt,distance=motor.Feet.x-start;Assert.That(duration,Is.EqualTo(config.runSpeed/config.crouchBraking).Within(.04f));Assert.That(distance,Is.EqualTo(config.runSpeed*config.runSpeed/(2*config.crouchBraking)).Within(.4f));
            TestContext.WriteLine("Crouch stop="+duration.ToString("F3")+"s; slide="+distance.ToString("F3")+" cells");
        }
        [Test]public void CannotStandThroughLowCeiling()
        {
            input.CrouchHeld=true;Step();ceiling=new GameObject("Low ceiling");ceiling.layer=9;ceiling.transform.position=new Vector2(0,3.65f);ceiling.AddComponent<BoxCollider2D>().size=new Vector2(10,.7f);Physics2D.SyncTransforms();
            input.CrouchHeld=false;Step();Assert.IsTrue(motor.IsCrouching);Object.DestroyImmediate(ceiling);ceiling=null;Step();Assert.IsFalse(motor.IsCrouching);
        }
        [Test]public void SolidTrapSupportsLandingAndJumping()
        {
            ceiling=new GameObject("Solid trap platform");ceiling.layer=10;ceiling.transform.position=new Vector2(0,1);
            ceiling.AddComponent<BoxCollider2D>().size=new Vector2(8,2);motor.ResetRunner(new Vector2(0,2.03f));Physics2D.SyncTransforms();
            for(int i=0;i<30;i++)Step();Assert.IsTrue(motor.IsGrounded,"A solid trap top must provide ground contact.");
            Assert.That(Jump(1),Is.InRange(config.minJumpHeight-.3f,config.minJumpHeight+.4f));
        }
        [Test]public void TriggerTrapCannotProvideGroundOrAllowAnAirJump()
        {
            ground.SetActive(false);ceiling=new GameObject("Trap trigger");ceiling.layer=10;ceiling.transform.position=Vector2.zero;
            var trigger=ceiling.AddComponent<BoxCollider2D>();trigger.size=new Vector2(8,1);trigger.isTrigger=true;
            motor.ResetRunner(new Vector2(0,.55f));Physics2D.SyncTransforms();Step();Assert.IsFalse(motor.IsGrounded);
            input.JumpPressed=input.JumpHeld=true;Step();Assert.IsFalse(motor.IsGrounded);Assert.Less(motor.Velocity.y,0);
        }
        [TestCase(false)][TestCase(true)]public void TrapCeilingBlocksStandingOnlyWhenSolid(bool trigger)
        {
            input.CrouchHeld=true;Step();ceiling=new GameObject("Trap ceiling");ceiling.layer=10;ceiling.transform.position=new Vector2(0,3.65f);
            var obstacle=ceiling.AddComponent<BoxCollider2D>();obstacle.size=new Vector2(10,.7f);obstacle.isTrigger=trigger;Physics2D.SyncTransforms();
            input.CrouchHeld=false;Step();Assert.AreEqual(!trigger,motor.IsCrouching);
        }
        [Test]public void CrouchedPlayerCanMoveSlowlyInBothDirections()
        {
            input.CrouchHeld=true;input.Move=1;for(int i=0;i<80;i++)Step();
            Assert.IsTrue(motor.IsCrouching);Assert.That(motor.Velocity.x,Is.EqualTo(4).Within(.1f));Assert.AreEqual(new Vector2(3,3),actor.GetComponent<BoxCollider2D>().size);
            input.Move=-1;for(int i=0;i<80;i++)Step();Assert.That(motor.Velocity.x,Is.EqualTo(-4).Within(.1f));
            config.crouchSpeed=2;for(int i=0;i<40;i++)Step();Assert.That(motor.Velocity.x,Is.EqualTo(-2).Within(.1f));
        }
        [Test]public void FullSpeedJumpCanReverseBeforeLanding()
        {
            input.Move=1;for(int i=0;i<100;i++)Step();Assert.That(motor.Velocity.x,Is.EqualTo(config.runSpeed).Within(.1f));
            input.JumpPressed=input.JumpHeld=true;for(int i=0;i<5;i++)Step();float start=motor.Feet.y;Assert.IsFalse(motor.IsGrounded);
            input.Move=-1;for(int i=0;i<40;i++)Step();Assert.IsFalse(motor.IsGrounded);Assert.Greater(motor.Feet.y,start);Assert.Less(motor.Velocity.x,-1);
        }
    }
}
