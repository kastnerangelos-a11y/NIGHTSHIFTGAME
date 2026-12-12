using NightShift.Audio;
using NightShift.Player;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>
    /// Waist-high saloon gate into the till area. Leaves swing away from the player when they come close and
    /// fall shut behind them. The leaves have no colliders: the gate can never block or trap anyone.
    /// </summary>
    public class SwingGate : MonoBehaviour
    {
        [SerializeField] private Transform[] leaves;
        [SerializeField] private float[] openAngles;     // signed: swing direction per leaf
        [SerializeField] private float senseRadius = 1.25f;

        private Quaternion[] closed;
        private float open01;
        private bool wasOpen;
        private Transform player;

        private void Start()
        {
            closed = new Quaternion[leaves.Length];
            for (int i = 0; i < leaves.Length; i++) closed[i] = leaves[i].localRotation;
            var p = FindFirstObjectByType<FirstPersonController>();
            if (p) player = p.transform;
        }

        private void Update()
        {
            if (player == null) { var p = FindFirstObjectByType<FirstPersonController>(); if (p) player = p.transform; else return; }
            var d = player.position - transform.position; d.y = 0;
            bool want = d.magnitude < senseRadius;
            if (!want)
                foreach (var m in NpcMover.All)
                {
                    var dm = m.transform.position - transform.position; dm.y = 0;
                    if (dm.magnitude < senseRadius) { want = true; break; }     // staff push through it too
                }
            if (want != wasOpen)
            {
                wasOpen = want;
                SFX.Play(want ? ProceduralAudio.Click() : ProceduralAudio.DoorCreak(), transform.position + Vector3.up * 0.8f, want ? 0.25f : 0.18f, 0.2f);
            }
            open01 = Mathf.MoveTowards(open01, want ? 1f : 0f, Time.deltaTime * (want ? 3.5f : 1.6f));
            // small overshoot on closing, like a sprung hinge
            float e = want ? Mathf.SmoothStep(0, 1, open01) : open01 * open01 * (1f + 0.25f * Mathf.Sin(open01 * Mathf.PI));
            for (int i = 0; i < leaves.Length; i++)
                leaves[i].localRotation = closed[i] * Quaternion.Euler(0, openAngles[i] * e, 0);
        }
    }
}
