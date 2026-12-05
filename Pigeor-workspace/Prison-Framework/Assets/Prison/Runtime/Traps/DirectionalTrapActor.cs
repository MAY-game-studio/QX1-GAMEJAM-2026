using UnityEngine;
namespace Prison.Runtime
{
    public abstract class DirectionalTrapActor:TrapActor
    {
        public Vector2 Muzzle=>(Vector2)transform.position+TrapOrientation.Offset(definition,definition.muzzleOffset,Facing);
        public override void Initialize(TrapDefinition data,Vector2 facing)
        {facing=TrapOrientation.Normalize(data,facing);transform.localScale=Vector3.one;transform.rotation=Quaternion.Euler(0,0,TrapOrientation.HorizontalOnly(data)?0:TrapOrientation.Angle(facing));base.Initialize(data,facing);}
        public override void ResetAttempt()
        {
            base.ResetAttempt();
            foreach(var projectile in GetComponentsInChildren<BubbleProjectile>(true)){projectile.enabled=false;Destroy(projectile.gameObject);}
            bool horizontal=TrapOrientation.HorizontalOnly(definition);var offset=horizontal?TrapOrientation.Offset(definition,definition.collisionArea.offset,Facing):definition.collisionArea.offset;
            var box=GetComponent<BoxCollider2D>();if(box!=null){box.size=definition.collisionArea.size;box.offset=offset;}
            if(visual!=null&&visual.sprite!=null)
            {
                visual.transform.localRotation=Quaternion.identity;visual.flipX=!horizontal||Facing.x>0;visual.flipY=false;
                var bounds=visual.sprite.bounds;float scale=Mathf.Min(definition.collisionArea.size.x/bounds.size.x,definition.collisionArea.size.y/bounds.size.y);
                visual.transform.localScale=new Vector3(scale,scale,1);visual.transform.localPosition=(Vector3)offset-Vector3.Scale(new Vector3(visual.flipX?-bounds.center.x:bounds.center.x,bounds.center.y,0),visual.transform.localScale);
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
