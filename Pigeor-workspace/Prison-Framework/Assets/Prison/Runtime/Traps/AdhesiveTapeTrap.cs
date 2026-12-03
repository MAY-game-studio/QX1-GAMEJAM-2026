using UnityEngine;
namespace Prison.Runtime
{
    public sealed class AdhesiveTapeTrap:TrapActor
    {
        private RunnerMotor affected;
        public override void ResetAttempt()
        {
            ClearSlow();base.ResetAttempt();
            if(visual!=null)SizeGraphic(visual,definition.footprintArea.offset,definition.footprintArea.size);
        }
        private void FixedUpdate()
        {
            var runner=Runner;if(!Running||runner==null){ClearSlow();return;}
            var area=definition.footprintArea.At(transform.position);var box=runner.GetComponent<BoxCollider2D>().bounds;
            bool touching=runner.IsGrounded&&Mathf.Abs(runner.Feet.y-area.yMin)<.18f&&box.max.x>area.xMin+.02f&&box.min.x<area.xMax-.02f;
            if(!touching){ClearSlow();return;}
            if(affected!=runner)ClearSlow();affected=runner;runner.SetSurfaceSlow(this,definition.slowMultiplier);
        }
        private void ClearSlow(){if(affected!=null)affected.RemoveSurfaceSlow(this);affected=null;}
        private void OnDisable(){ClearSlow();}
    }
}
