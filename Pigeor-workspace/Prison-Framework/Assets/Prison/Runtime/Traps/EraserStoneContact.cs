using UnityEngine;
namespace Prison.Runtime
{
    public sealed class EraserStoneContact : MonoBehaviour
    {
        private void OnCollisionEnter2D(Collision2D collision) { GetComponentInParent<EraserDropTrap>()?.OnStoneContact(collision.collider); }
        private void OnCollisionStay2D(Collision2D collision) { GetComponentInParent<EraserDropTrap>()?.OnStoneContact(collision.collider); }
    }
}
