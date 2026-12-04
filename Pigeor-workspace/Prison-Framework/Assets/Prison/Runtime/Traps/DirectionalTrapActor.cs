using UnityEngine;
namespace Prison.Runtime
{
    public abstract class DirectionalTrapActor:TrapActor
    {
        public Vector2 Muzzle=>(Vector2)transform.position+TrapOrientation.Rotate(definition.muzzleOffset,Facing);
        public override void Initialize(TrapDefinition data,Vector2 facing)
        {facing=TrapOrientation.Cardinal(facing);transform.localScale=Vector3.one;transform.rotation=Quaternion.Euler(0,0,TrapOrientation.Angle(facing));base.Initialize(data,facing);}
        public override void ResetAttempt()
        {
            base.ResetAttempt();
            foreach(var projectile in GetComponentsInChildren<BubbleProjectile>(true)){projectile.enabled=false;Destroy(projectile.gameObject);}
            var box=GetComponent<BoxCollider2D>();if(box!=null){box.size=definition.collisionArea.size;box.offset=definition.collisionArea.offset;}
            if(visual!=null&&visual.sprite!=null)
            {
                visual.transform.localRotation=Quaternion.identity;visual.flipX=true;
                var bounds=visual.sprite.bounds;float scale=Mathf.Min(definition.collisionArea.size.x/bounds.size.x,definition.collisionArea.size.y/bounds.size.y);
                visual.transform.localScale=new Vector3(scale,scale,1);visual.transform.localPosition=(Vector3)definition.collisionArea.offset-Vector3.Scale(new Vector3(-bounds.center.x,bounds.center.y,0),visual.transform.localScale);
            }
        }
        protected void Shoot(bool push)
        {
            GameAudio.Play(SoundCue.Shoot);
            var go=new GameObject(push?"Soda bubble":"Capture bubble");go.transform.SetParent(transform,false);go.transform.SetPositionAndRotation(Muzzle,Quaternion.identity);
            go.AddComponent<BubbleProjectile>().Initialize(this,Facing,definition,push);
        }
    }
}
