using NightShift.Player;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>Box volume (local space) around the shop interior. Reports the player's arrival and whether they are inside.</summary>
    public class ShopZone : MonoBehaviour
    {
        public static ShopZone Instance { get; private set; }
        [SerializeField] private Vector3 size = new Vector3(16, 4, 11);

        private Transform player;
        public bool PlayerInside { get; private set; }

        private void Awake() => Instance = this;

        private void Start()
        {
            var p = FindFirstObjectByType<FirstPersonController>();
            if (p) player = p.transform;
            InvokeRepeating(nameof(Check), 0.5f, 0.25f);
        }

        public bool Contains(Vector3 world)
        {
            var l = transform.InverseTransformPoint(world);
            return Mathf.Abs(l.x) <= size.x / 2 && Mathf.Abs(l.z) <= size.z / 2 && l.y > -1f && l.y < size.y;
        }

        private void Check()
        {
            if (!player) return;
            PlayerInside = Contains(player.position);
            if (PlayerInside) ShiftManager.Instance?.PlayerArrived();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0, size.y / 2, 0), size);
        }
    }
}
