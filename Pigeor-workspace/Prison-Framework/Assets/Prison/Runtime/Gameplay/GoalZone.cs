using Prison.Core;
using UnityEngine;
namespace Prison.Runtime
{
    public sealed class GoalZone : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<RunnerMotor>() != null && GameBootstrap.Instance != null && GameBootstrap.Instance.Arena != null)
                GameBootstrap.Instance.Arena.End(AttemptOutcome.Arrived);
        }
    }
}
