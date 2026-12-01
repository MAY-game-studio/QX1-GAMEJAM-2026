using NUnit.Framework;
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
        public bool PausePressed => false;
        public bool ConsumeJump(){bool result=JumpPressed;JumpPressed=false;return result;}
        public void Sample(){}
        public void Clear(){Move=0;JumpHeld=CrouchHeld=JumpPressed=false;}
    }
    public sealed class RunnerMovementTests
    {
        private GameObject ground, actor, ceiling;
        private RunnerMotor motor;
        private GameConfig config;
        private TestLocalInput input;
        private PhysicsMaterial2D material;
        private SimulationMode2D oldMode;
        private const float Dt=1f/120f;
        [SetUp]public void Setup()
        {
            oldMode=Physics2D.simulationMode;Physics2D.simulationMode=SimulationMode2D.Script;
            config=ScriptableObject.CreateInstance<GameConfig>();input=new TestLocalInput();
            ground=new GameObject("Test ground");ground.layer=9;ground.transform.position=new Vector2(0,-.5f);ground.AddComponent<BoxCollider2D>().size=new Vector2(1000,1);
            actor=new GameObject("Test runner");actor.layer=8;var rb=actor.AddComponent<Rigidbody2D>();rb.constraints=RigidbodyConstraints2D.FreezeRotation;
            material=new PhysicsMaterial2D("Test zero friction"){friction=0,bounciness=0};actor.AddComponent<BoxCollider2D>().sharedMaterial=material;motor=actor.AddComponent<RunnerMotor>();motor.ResetRunner(new Vector2(0,.03f));motor.SetSimulated(true);Physics2D.SyncTransforms();
            for(int i=0;i<30;i++)Step();
        }
        private void Step(){motor.SimulateInput(input,config,Dt);Physics2D.Simulate(Dt);}
        [TearDown]public void Cleanup(){Object.DestroyImmediate(actor);Object.DestroyImmediate(ground);if(ceiling!=null)Object.DestroyImmediate(ceiling);Object.DestroyImmediate(material);Object.DestroyImmediate(config);Physics2D.simulationMode=oldMode;}
        private float Jump(int holdTicks)
        {
            float start=motor.Feet.y,maximum=start;input.JumpPressed=true;
            for(int i=0;i<220;i++){input.JumpHeld=i<holdTicks;Step();maximum=Mathf.Max(maximum,motor.Feet.y);}
            return maximum-start;
        }
        [Test]public void TapJumpReachesFiveCells(){Assert.That(Jump(1),Is.InRange(4.75f,5.4f));}
        [Test]public void HeldJumpReachesEightCells(){Assert.That(Jump(60),Is.InRange(7.7f,8.2f));}
        [Test]public void IntermediateHoldReachesIntermediateHeight(){Assert.That(Jump(18),Is.InRange(6.55f,7.15f));}
        [Test]public void AccelerationIsGradualAndClampedAtMaxSpeed()
        {input.Move=1;Step();Assert.Greater(motor.Velocity.x,0);Assert.Less(motor.Velocity.x,config.runSpeed*.1f);for(int i=0;i<100;i++)Step();Assert.That(motor.Velocity.x,Is.EqualTo(config.runSpeed).Within(.1f));}
        [Test]public void GroundCrouchKeepsFeetAndBrakesWithoutAirCrouch()
        {
            input.Move=1;for(int i=0;i<100;i++)Step();float feet=motor.Feet.y;input.CrouchHeld=true;for(int i=0;i<25;i++)Step();
            Assert.IsTrue(motor.IsCrouching);Assert.AreEqual(new Vector2(3,3),actor.GetComponent<BoxCollider2D>().size);Assert.That(motor.Velocity.x,Is.InRange(4f,8f));for(int i=0;i<25;i++)Step();Assert.Less(Mathf.Abs(motor.Velocity.x),.1f);Assert.That(motor.Feet.y,Is.EqualTo(feet).Within(.05f));
            motor.ResetRunner(new Vector2(0,10));input.CrouchHeld=true;Step();Assert.IsFalse(motor.IsCrouching);Assert.AreEqual(new Vector2(3,4),actor.GetComponent<BoxCollider2D>().size);
        }
        [Test]public void FullJumpAirTimeIsBelowOneSecond()
        {
            float start=motor.Feet.y,highest=start;input.JumpPressed=true;input.JumpHeld=true;int frames=0;
            do{Step();highest=Mathf.Max(highest,motor.Feet.y);frames++;}while(frames<240&&!(frames>5&&motor.IsGrounded));
            float duration=frames*Dt;Assert.That(highest-start,Is.InRange(7.7f,8.2f));Assert.That(duration,Is.InRange(.8f,1f));
            TestContext.WriteLine("Full jump height="+(highest-start).ToString("F3")+" cells; airtime="+duration.ToString("F3")+"s");
        }
        [Test]public void CrouchBrakingHasControlledSlide()
        {
            input.Move=1;for(int i=0;i<100;i++)Step();float start=motor.Feet.x;input.CrouchHeld=true;int frames=0;
            do{Step();frames++;}while(frames<120&&Mathf.Abs(motor.Velocity.x)>.05f);
            float duration=frames*Dt,distance=motor.Feet.x-start;Assert.That(duration,Is.InRange(.3f,.45f));Assert.That(distance,Is.InRange(2.3f,3.3f));
            TestContext.WriteLine("Crouch stop="+duration.ToString("F3")+"s; slide="+distance.ToString("F3")+" cells");
        }
        [Test]public void CannotStandThroughLowCeiling()
        {
            input.CrouchHeld=true;Step();ceiling=new GameObject("Low ceiling");ceiling.layer=9;ceiling.transform.position=new Vector2(0,3.65f);ceiling.AddComponent<BoxCollider2D>().size=new Vector2(10,.7f);Physics2D.SyncTransforms();
            input.CrouchHeld=false;Step();Assert.IsTrue(motor.IsCrouching);Object.DestroyImmediate(ceiling);ceiling=null;Step();Assert.IsFalse(motor.IsCrouching);
        }
    }
}
