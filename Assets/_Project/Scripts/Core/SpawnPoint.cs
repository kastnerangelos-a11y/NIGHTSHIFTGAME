using UnityEngine;

namespace NightShift.Core
{
    /// <summary>Named arrival point. SceneDoor sets SpawnPoint.Pending; GameBootstrap moves the player here on load.</summary>
    public class SpawnPoint : MonoBehaviour
    {
        public string id = "default";

        /// <summary>Id of the spawn point to use in the next loaded scene (null = keep scene default).</summary>
        public static string Pending;

        /// <summary>Id of the spawn point the player arrived at in the current scene (null = scene default / Continue).</summary>
        public static string Arrived;

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.6f, 0.8f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.9f, 0.3f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.9f, transform.position + Vector3.up * 0.9f + transform.forward * 0.6f);
        }
    }
}
