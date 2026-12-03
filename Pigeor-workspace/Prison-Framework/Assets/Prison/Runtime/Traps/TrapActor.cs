using Prison.Core;
using UnityEngine;
namespace Prison.Runtime
{
    public abstract class TrapActor : MonoBehaviour
    {
        protected TrapDefinition definition;
        protected Vector2 direction;
        protected Color restingColor;
        protected SpriteRenderer visual;
        public TrapDefinition Definition => definition;
        public Vector2 Facing=>direction;
        public bool IsAttemptRunning=>Running;
        public TrapCategory Category => definition.category;
        public virtual Vector2 ControlPoint => definition == null ? (Vector2)transform.position : TrapPlacementService.BoundsFor(definition, transform.position, false,Facing).center;
        public virtual float CooldownRemaining => 0;
        public virtual string ControlStatus => CooldownRemaining > 0 ? "冷却 " + CooldownRemaining.ToString("0.0") + "s" : "可激活";
        public virtual void Initialize(TrapDefinition data, Vector2 facing)
        {
            definition = data; direction = facing.normalized;
            visual = GetComponent<SpriteRenderer>();
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            restingColor = visual == null ? Color.white : visual.color;
            ResetAttempt();
        }
        public virtual void ResetAttempt() { if (visual != null) visual.color = restingColor; }
        public virtual bool Activate() => false;
        protected RunnerMotor Runner => GameBootstrap.Instance?.Arena?.Runner;
        protected bool Running => definition != null && GameBootstrap.Instance != null && GameBootstrap.Instance.Session.IsRunning;
        protected bool InRadius(float radius) => Runner != null && Vector2.Distance(Runner.Center, transform.position) < radius;
        protected void HitRunner() { if (GameBootstrap.Instance?.Arena != null) GameBootstrap.Instance.Arena.End(AttemptOutcome.TrapHit); }
        protected void KillInBox(Vector2 center, Vector2 size)
        {
            if (!Running || Runner == null) return;
            var b = Runner.GetComponent<BoxCollider2D>().bounds;
            var player = new Rect((Vector2)b.min + Vector2.one * .025f, (Vector2)b.size - Vector2.one * .05f);
            if (new Rect(center - size * .5f, size).Overlaps(player)) HitRunner();
        }
        protected static void SizeGraphic(SpriteRenderer renderer, Vector2 center, Vector2 size)
        {
            if (renderer == null || renderer.sprite == null) return;
            var b = renderer.sprite.bounds;
            Vector3 scale = new Vector3(size.x / b.size.x, size.y / b.size.y, 1);
            renderer.transform.localScale = scale;
            renderer.transform.localPosition = (Vector3)center - Vector3.Scale(b.center, scale);
        }
        protected virtual void OnDrawGizmosSelected()
        { if (definition != null) { Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(ControlPoint, definition.radius); } }
    }
}
