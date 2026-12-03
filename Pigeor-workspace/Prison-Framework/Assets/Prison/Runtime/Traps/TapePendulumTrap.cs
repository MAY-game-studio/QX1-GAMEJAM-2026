using UnityEngine;
namespace Prison.Runtime
{
    public sealed class TapePendulumTrap:TrapActor
    {
        [SerializeField]private Transform bob;
        [SerializeField]private LineRenderer rope;
        private float elapsed;
        public float RopeLength{get;private set;}
        public Vector2 BobPosition=>bob==null?(Vector2)transform.position:(Vector2)bob.position;
        public Vector2 PivotPosition=>(Vector2)transform.position+Vector2.up*RopeLength;
        public override Vector2 ControlPoint=>BobPosition;
        public void Configure(Transform body,LineRenderer line){bob=body;rope=line;}
        public override void ResetAttempt()
        {
            base.ResetAttempt();elapsed=0;
            if(!TrySupport(definition,transform.position,out _,out float length,out _))length=Mathf.Lerp(definition.ropeMinLength,definition.ropeMaxLength,.5f);
            RopeLength=length;
            if(visual!=null)SizeGraphic(visual,definition.collisionArea.offset,definition.collisionArea.size);
            var box=bob==null?null:bob.GetComponent<BoxCollider2D>();if(box!=null){box.size=definition.collisionArea.size;box.offset=definition.collisionArea.offset;box.isTrigger=true;}
            MoveBob(0);
        }
        private void FixedUpdate()
        {
            if(!Running)return;elapsed+=Time.fixedDeltaTime;MoveBob(elapsed);
            KillInBox(BobPosition+definition.collisionArea.offset,definition.collisionArea.size);
        }
        private void MoveBob(float seconds)
        {
            if(bob==null)return;
            float angle=Mathf.Clamp(definition.swingAngle,0,75)*Mathf.Sin(seconds*Mathf.PI*2/Mathf.Max(.1f,definition.swingPeriod));float radians=angle*Mathf.Deg2Rad;
            bob.localPosition=new Vector2(Mathf.Sin(radians)*RopeLength,RopeLength-Mathf.Cos(radians)*RopeLength);
            if(visual!=null)visual.transform.localRotation=Quaternion.Euler(0,0,angle);
            if(rope!=null){rope.positionCount=2;rope.SetPosition(0,Vector3.up*RopeLength);rope.SetPosition(1,bob.localPosition);}
        }
        public static bool TrySupport(TrapDefinition data,Vector2 center,out Vector2 pivot,out float length,out string reason)
        {
            pivot=center;length=0;reason="";
            if(data==null||float.IsNaN(data.ropeMinLength)||float.IsNaN(data.ropeMaxLength)||data.ropeMinLength<=0||data.ropeMaxLength<data.ropeMinLength||data.ropeMaxLength>100)
            {reason="摆锤绳长范围配置无效";return false;}
            var hit=Physics2D.Raycast(center,Vector2.up,data.ropeMaxLength+.02f,1<<9);
            if(hit.collider==null||hit.normal.y>-.95f){reason="上方需要 "+data.ropeMinLength.ToString("0.#")+"～"+data.ropeMaxLength.ToString("0.#")+" 格内的天花板";return false;}
            length=hit.point.y-center.y;pivot=hit.point;
            if(length<data.ropeMinLength-.001f||length>data.ropeMaxLength+.001f){reason="挂点到摆锤中心须为 "+data.ropeMinLength.ToString("0.#")+"～"+data.ropeMaxLength.ToString("0.#")+" 格";return false;}
            float half=Mathf.Max(.01f,data.supportWidth*.5f-.02f);
            foreach(float side in new[]{-half,half})
            {var support=Physics2D.Raycast(pivot+new Vector2(side,-.05f),Vector2.up,.1f,1<<9);if(support.collider==null||support.normal.y>-.95f||Mathf.Abs(support.point.y-pivot.y)>.01f){reason="天花板需要完整的挂点支撑";return false;}}
            return true;
        }
        public static Rect SweepBounds(TrapDefinition data,Vector2 center)
        {
            if(!TrySupport(data,center,out _,out float length,out _))length=Mathf.Clamp(5,Mathf.Max(.1f,data.ropeMinLength),Mathf.Max(data.ropeMinLength,data.ropeMaxLength));
            float halfWidth=Mathf.Sin(Mathf.Clamp(data.swingAngle,0,75)*Mathf.Deg2Rad)*length+data.collisionArea.size.x*.5f;
            // Reserve the rope and every bob position, including its full 3x3 box.
            float bottom=center.y+data.collisionArea.offset.y-data.collisionArea.size.y*.5f,top=center.y+Mathf.Max(length,length*(1-Mathf.Cos(Mathf.Clamp(data.swingAngle,0,75)*Mathf.Deg2Rad))+data.collisionArea.offset.y+data.collisionArea.size.y*.5f);
            return Rect.MinMaxRect(Mathf.Min(center.x,center.x+data.collisionArea.offset.x-halfWidth),bottom,Mathf.Max(center.x,center.x+data.collisionArea.offset.x+halfWidth),top);
        }
    }
}
