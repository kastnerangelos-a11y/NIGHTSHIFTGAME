using System.Collections;
using System.Collections.Generic;
using NightShift.Core;
using NightShift.Horror;
using NightShift.SaveSystem;
using NightShift.Shift;
using UnityEngine;

namespace NightShift.Story
{
    /// <summary>
    /// People at the Rigiblick outside the customer flow (Docs/NarrativeDesign.md §3, §7):
    /// Sandra waits behind the till for the 22:00 handover on nights 1 and 2, arrives early at 05:30 on night 3,
    /// and on night 4 ("off sick") stands by the bin container around 03:00. Village scene, [Managers].
    /// </summary>
    public class ShopStoryDirector : MonoBehaviour
    {
        public static ShopStoryDirector Instance { get; private set; }
        public StoryNpc Sandra { get; private set; }

        private int Day => GameClock.Instance != null ? GameClock.Instance.Day : 1;
        private bool night3Spawned, night4Spawned;

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private IEnumerator Start()
        {
            yield return null; // shop rig, nav and clock ready
            if ((Day == 1 || Day == 2) && !SaveManager.HasFlag($"talked_sandra_n{Day}") && ShiftManager.ShiftMinutes < 60f && ShiftManager.Instance != null && !ShiftManager.Instance.ClockedOut)
                SpawnHandover();
        }

        private void Update()
        {
            var shift = ShiftManager.Instance;
            if (shift == null) return;
            float sm = ShiftManager.ShiftMinutes;
            if (Day == 3 && !night3Spawned && shift.ClockedIn && sm >= 450 && sm < 500 && !SaveManager.HasFlag("talked_sandra_n3")) { night3Spawned = true; StartCoroutine(SandraArrivesEarly()); }
            if (Day == 4 && !night4Spawned && shift.ClockedIn && sm >= 300 && sm < 420 && !SaveManager.HasFlag("talked_sandra_car_n4")) { night4Spawned = true; SpawnByContainer(); }
            if (Day == 4 && Sandra != null && sm >= 330 && !Sandra.Talking && !Sandra.Talked && Sandra.name.EndsWith("Container")) { Destroy(Sandra.gameObject); Sandra = null; }   // half past three: she drives home
        }

        public static CustomerProfile SandraLook() => new CustomerProfile
        {
            name = "Sandra", jacket = new Color(0.46f, 0.45f, 0.47f), pants = new Color(0.14f, 0.14f, 0.18f), skin = new Color(0.86f, 0.72f, 0.62f),
            hair = new Color(0.42f, 0.18f, 0.08f), longHair = true, height = 1.66f, walkSpeed = 1.1f,
        };

        private Material Mat() => CustomerSpawner.Instance != null ? CustomerSpawner.Instance.NpcMaterial : null;

        private void SpawnHandover()
        {
            var rig = ShopHorrorRig.Instance;
            if (rig == null) return;
            var pos = rig.W(new Vector3(6.2f, 0.04f, -12.6f));
            var look = rig.W(new Vector3(2f, 0f, -11f)) - pos; look.y = 0;
            Sandra = StoryNpc.Spawn(SandraLook(), pos, Quaternion.LookRotation(look), Mat(), $"sandra_n{Day}");
            Sandra.TalkRadius = 3.6f;
            Sandra.OnTalked = () => StartCoroutine(SandraLeaves());
            Debug.Log($"[Story] Sandra waits behind the till for the handover (night {Day})");
        }

        /// <summary>Through the saloon gate, out of the front door, up the road to her car.</summary>
        private IEnumerator SandraLeaves()
        {
            var rig = ShopHorrorRig.Instance; var nav = ShopNav.Instance;
            if (Sandra == null || rig == null || nav == null) yield break;
            yield return new WaitForSeconds(1.0f);
            var pts = new List<Vector3> { rig.W(new Vector3(5.6f, 0, -11.9f)), rig.W(new Vector3(4.1f, 0, -12.2f)), rig.W(new Vector3(4.05f, 0, -13.2f)),
                                          rig.W(new Vector3(2.6f, 0, -13.3f)), rig.W(new Vector3(1.6f, 0, -12.6f)) };
            pts.AddRange(nav.Route("DoorIn", "DoorOut", "WalkApproach", "WalkSpawn"));
            yield return Sandra.Walk(pts);
            if (Sandra) Destroy(Sandra.gameObject);
            Sandra = null;
        }

        private IEnumerator SandraArrivesEarly()
        {
            var rig = ShopHorrorRig.Instance; var nav = ShopNav.Instance;
            if (rig == null || nav == null) yield break;
            var start = nav.P("WalkSpawn");
            Sandra = StoryNpc.Spawn(SandraLook(), start, Quaternion.identity, Mat(), "sandra_n3");
            Sandra.TalkRadius = 0f;   // not while walking in
            var pts = nav.Route("WalkApproach", "DoorOut", "DoorIn");
            pts.Add(rig.W(new Vector3(1.6f, 0, -11.2f)));
            yield return Sandra.Walk(pts);
            if (Sandra == null) yield break;
            Sandra.TalkRadius = 4f;
            NightShift.UI.HUD.Notify("Sandra. Half an hour early.");
        }

        private void SpawnByContainer()
        {
            var rig = ShopHorrorRig.Instance;
            var bin = FindFirstObjectByType<TrashContainer>();
            if (rig == null || bin == null) return;
            var pos = bin.transform.position + rig.Shop.right * 1.3f; pos.y = bin.transform.position.y;
            var look = rig.W(new Vector3(0, 0, -8f)) - pos; look.y = 0;
            Sandra = StoryNpc.Spawn(SandraLook(), pos, Quaternion.LookRotation(look), Mat(), "sandra_car_n4");
            Sandra.name += "_Container";
            Sandra.TalkRadius = 3.4f;
            Debug.Log("[Story] Sandra stands by the bin container (night 4)");
        }
    }
}
