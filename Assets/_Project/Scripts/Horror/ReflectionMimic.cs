using System.Collections.Generic;
using UnityEngine;

namespace NightShift.Horror
{
    /// <summary>
    /// "The reflection": a figure with the protagonist's body and clothes that stands on the other side of a pane of
    /// glass and repeats the player's movement like a mirror image - a moment late.
    ///
    /// This is scripted, supernatural movement and deliberately has nothing to do with NPC navigation: no
    /// NavMeshAgent, no NpcMover, no collision. The transform is set directly from the player's recorded path,
    /// mirrored across the glass plane; the walk animation follows from the motion (NpcAnimator measures it).
    /// </summary>
    public class ReflectionMimic : MonoBehaviour
    {
        public Transform player;
        public Vector3 planePoint, planeNormal = Vector3.forward;
        public float delay = 0.55f;
        /// <summary>When set, the figure stops copying and only turns its head towards the player.</summary>
        public bool frozen;

        struct Sample { public float t; public Vector3 pos; public float yaw; }
        readonly Queue<Sample> trail = new Queue<Sample>();
        Sample cur;
        bool has;

        public Vector3 Mirror(Vector3 p)
        {
            var n = planeNormal.normalized;
            return p - 2f * Vector3.Dot(p - planePoint, n) * n;
        }

        public float MirrorYaw(float yaw)
        {
            var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var n = planeNormal.normalized;
            var r = f - 2f * Vector3.Dot(f, n) * n;
            return Mathf.Atan2(r.x, r.z) * Mathf.Rad2Deg;
        }

        void LateUpdate()
        {
            if (!player) return;
            trail.Enqueue(new Sample { t = Time.time, pos = player.position, yaw = player.eulerAngles.y });
            while (trail.Count > 0 && trail.Peek().t <= Time.time - delay) { cur = trail.Dequeue(); has = true; }
            if (!has || frozen) return;
            var p = Mirror(cur.pos);
            p.y = transform.position.y;                       // stays on its own ground
            transform.SetPositionAndRotation(p, Quaternion.Euler(0, MirrorYaw(cur.yaw), 0));
        }
    }
}
