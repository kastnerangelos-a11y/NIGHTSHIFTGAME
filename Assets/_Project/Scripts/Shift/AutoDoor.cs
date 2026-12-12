using NightShift.Audio;
using NightShift.Player;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>
    /// Automatic sliding entrance door with the two-tone chime. Opens when the player or a customer is near.
    /// Phase 5 hooks: ForceOpen() (opens for nobody) and Chime().
    /// </summary>
    public class AutoDoor : MonoBehaviour
    {
        [SerializeField] private Transform leftPanel, rightPanel;
        [SerializeField] private float slide = 0.95f;
        [SerializeField] private float senseRadius = 2.4f;
        [SerializeField] private bool chimeOnOpen = true;

        private Vector3 lClosed, rClosed;
        private float open01;
        private float forceUntil;
        private bool opening;
        private Transform player;

        public bool Locked { get; set; }
        /// <summary>0 closed .. 1 fully open.</summary>
        public float Open01 => open01;
        public static readonly System.Collections.Generic.List<AutoDoor> All = new System.Collections.Generic.List<AutoDoor>();
        private UnityEngine.AI.NavMeshObstacle navBlock;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void Start()
        {
            // locked: the doorway is closed to the navmesh, so nobody plans a route through it
            var go = new GameObject("NavBlock"); go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0, 1.2f, 0);
            navBlock = go.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            navBlock.shape = UnityEngine.AI.NavMeshObstacleShape.Box; navBlock.size = new Vector3(2.4f, 2.4f, 0.5f);
            navBlock.carving = true; navBlock.enabled = false;
            lClosed = leftPanel.localPosition; rClosed = rightPanel.localPosition;
            var p = FindFirstObjectByType<FirstPersonController>();
            if (p) player = p.transform;
        }

        public void ForceOpen(float seconds) => forceUntil = Time.time + seconds;
        public void Chime() => SFX.Play(ProceduralAudio.Chime(), transform.position + Vector3.up * 2.4f, 0.55f, 0f);

        private bool Near(Vector3 p)
        {
            var d = p - transform.position; d.y = 0;
            return d.magnitude < senseRadius;
        }

        private void Update()
        {
            bool want = Time.time < forceUntil;
            if (!Locked)
            {
                if (player && Near(player.position)) want = true;
                // anyone walking: customers, staff, story characters
                foreach (var m in NpcMover.All) if (Near(m.transform.position)) { want = true; break; }
            }
            if (navBlock && navBlock.enabled != Locked) navBlock.enabled = Locked;
            if (want != opening)
            {
                opening = want;
                SFX.Play(ProceduralAudio.Whoosh(), transform.position + Vector3.up, 0.32f, 0.08f);
                if (want && chimeOnOpen && open01 < 0.2f) Chime();
            }

            open01 = Mathf.MoveTowards(open01, opening ? 1f : 0f, Time.deltaTime * (opening ? 2.4f : 1.3f));
            float e = Mathf.SmoothStep(0, 1, open01);
            leftPanel.localPosition = lClosed + Vector3.left * slide * e;
            rightPanel.localPosition = rClosed + Vector3.right * slide * e;
        }
    }
}
