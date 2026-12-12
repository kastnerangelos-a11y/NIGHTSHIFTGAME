using System.Collections;
using NightShift.Audio;
using NightShift.Core;
using NightShift.Horror;
using NightShift.Interaction;
using NightShift.Player;
using NightShift.SaveSystem;
using NightShift.Shift;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Story
{
    /// <summary>
    /// Night 5 (Docs/NarrativeDesign.md §7, §9). At 03:14 the shop goes quiet, someone knocks at the back door,
    /// and a barefoot figure walks away toward the lake. Open the back door and follow her (Alternative / Secret),
    /// or stay at the till until 06:00 and clock out (Standard / Investigation). Village scene, [Managers].
    /// </summary>
    public class EndingDirector : MonoBehaviour
    {
        public static EndingDirector Instance { get; private set; }
        public const int FinalNight = 5;
        public const int Minute0314 = 314;   // shift minutes after 22:00

        public bool FinaleStarted { get; private set; }
        public bool Followed => SaveManager.HasFlag("followed_0314");
        private BackDoorChoice choice;
        private bool ended;

        private int Day => GameClock.Instance != null ? GameClock.Instance.Day : 1;

        private void Awake() => Instance = this;
        private void OnEnable() => ShiftManager.ClockedOutAt += OnClockOut;
        private void OnDisable() => ShiftManager.ClockedOutAt -= OnClockOut;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        // ------------------------------------------------------------------ conditions (§9)

        public static readonly string[] KeyEvidence = { "d_stafflist", "d_timecard", "d_maintenance", "d_usb" };
        public static bool HasKeyEvidence { get { foreach (var e in KeyEvidence) if (!Journal.Has(e)) return false; return true; } }
        public static int LeaNotes { get { int n = 0; for (int i = 1; i <= 5; i++) if (Journal.Has($"d_lea{i}")) n++; return n; } }
        public static bool SecretRoute => SaveManager.GetCounter("walter_trust") >= 3 && LeaNotes >= 5 && !SaveManager.HasFlag("reported_walter");

        // ------------------------------------------------------------------ 03:14

        private void Update()
        {
            if (Day != FinalNight || FinaleStarted || ended) return;
            var shift = ShiftManager.Instance;
            if (shift == null || !shift.ClockedIn || shift.ClockedOut) return;
            if (ShiftManager.ShiftMinutes >= Minute0314 - 2 && ShiftManager.ShiftMinutes < Minute0314 + 120) StartCoroutine(Finale());
        }

        /// <summary>Starts the 03:14 sequence now (tests, debug menu).</summary>
        public void ForceFinale() { if (!FinaleStarted) StartCoroutine(Finale()); }

        private IEnumerator Finale()
        {
            FinaleStarted = true;
            var rig = ShopHorrorRig.Instance;
            Debug.Log("[Ending] 03:14 begins");
            HorrorDirector.Suspended = true;
            if (Radio.Instance != null) Radio.Instance.SendMessage("SetOn", false, SendMessageOptions.DontRequireReceiver);
            SecurityMonitor.Instance?.ShowDate("08.12.2019", "03:14", 600f);
            if (rig == null) yield break;

            // silence, then the lights dip once
            yield return new WaitForSeconds(4f);
            rig.SetPower(false);
            SFX.PlayFar(ProceduralAudio.PowerDown(), rig.W(new Vector3(0, 2.5f, -11f)), 0.6f, 30f, 1.3f);
            yield return new WaitForSeconds(0.4f);
            rig.SetPower(true);
            HUD.Notify("03:14. The light above the emergency exit has gone out.");
            yield return new WaitForSeconds(5f);

            // three knocks at the back door, then nothing
            for (int i = 0; i < 3; i++)
            {
                SFX.PlayFar(ProceduralAudio.Knock(), rig.ExitDoorOutside, 0.75f, 30f, 0.96f);
                yield return new WaitForSeconds(1.6f);
            }
            yield return new WaitForSeconds(2f);
            SFX.PlayFar(ProceduralAudio.Whisper(), rig.ExitDoorOutside, 0.35f, 8f);

            // the back door can be opened tonight
            var go = new GameObject("BackDoorChoice");
            go.transform.position = rig.ExitDoorInside;
            var col = go.AddComponent<BoxCollider>(); col.size = new Vector3(1.2f, 2.2f, 0.4f); col.isTrigger = true;
            choice = go.AddComponent<BackDoorChoice>();
            choice.director = this;

            // a barefoot figure outside, walking away from the shop toward the lake
            var mat = CustomerSpawner.Instance != null ? CustomerSpawner.Instance.NpcMaterial : null;
            var start = rig.W(new Vector3(-6.6f, 0f, -20f));
            var away = rig.Shop.rotation * Vector3.back;
            var girl = Apparition.Spawn(Apparition.GirlProfile(), start, Quaternion.LookRotation(away), mat, Apparition.Mode.Manual);
            girl.lifetime = 0f; girl.scare = 0f; girl.facePlayer = false;
            for (float t = 0; t < 45f && girl != null && !Followed; t += Time.deltaTime)
            {
                girl.transform.position += away * 0.8f * Time.deltaTime;
                yield return null;
            }
            if (girl != null) girl.Vanish(false);
        }

        // ------------------------------------------------------------------ follow

        public void Follow()
        {
            if (Followed || ended) return;
            SaveManager.SetFlag("followed_0314");
            StartCoroutine(FollowRoutine());
        }

        private IEnumerator FollowRoutine()
        {
            var player = FindFirstObjectByType<FirstPersonController>();
            var rig = ShopHorrorRig.Instance;
            if (player) player.SetInputEnabled(false);
            SFX.Play2D(ProceduralAudio.DoorCreak(), 0.8f);
            yield return HUD.Fade(1f, 1.2f);
            if (rig == null || player == null) { End(SecretRoute ? "secret" : "alternative"); yield break; }

            // out of the emergency exit into the rear lot: wet tarmac, the waste container, the dark edge of the field
            var back = rig.Shop.rotation * Vector3.back;     // away from Luzernerstrasse
            var side = rig.Shop.rotation * Vector3.right;
            var outside = rig.ExitDoorOutside; outside.y = rig.Shop.position.y + 0.05f;
            player.Teleport(outside + back * 0.6f, Quaternion.LookRotation(back).eulerAngles.y);
            var mat = CustomerSpawner.Instance != null ? CustomerSpawner.Instance.NpcMaterial : null;
            var girl = Apparition.Spawn(Apparition.GirlProfile(), outside + back * 16f + side * 1.5f, Quaternion.LookRotation(back), mat, Apparition.Mode.Manual);
            girl.lifetime = 0f; girl.scare = 0f; girl.facePlayer = false;
            StoryNpc walter = null;
            if (SecretRoute)
            {
                var wp = outside + back * 7f - side * 2.2f;
                walter = StoryNpc.Spawn(WalterLook(), wp, Quaternion.LookRotation(-back), mat, "walter_pier");
                walter.TalkRadius = 3.2f;
            }
            yield return HUD.Fade(0f, 2f);
            player.SetInputEnabled(true);
            HUD.Notify(walter != null
                ? "The rear lot. Rain on the container lid. By the fence, an old man in a green raincoat, waiting. Beyond him, barefoot on the wet tarmac, her."
                : "The rear lot. Rain on the container lid. At the far edge, where the light stops, someone barefoot, walking away.");

            // she keeps her distance and is gone when you get close; Walter talks if he is there
            float t = 0f;
            while (t < 240f)
            {
                t += Time.deltaTime;
                if (girl != null)
                {
                    girl.transform.position += back * 0.25f * Time.deltaTime;
                    if (Vector3.Distance(player.transform.position, girl.transform.position) < 7f) { girl.Vanish(false); girl = null; Fear.Add(0.2f); }
                }
                if (walter != null && walter.Talked && !DialogueUI.Active) break;
                if (walter == null && girl == null) break;
                yield return null;
            }
            if (girl != null) girl.Vanish(false);
            yield return new WaitForSeconds(walter != null ? 2f : 4f);
            End(walter != null && walter.Talked ? "secret" : "alternative");
        }
        private static CustomerProfile WalterLook() => new CustomerProfile
        {
            name = "Walter", jacket = new Color(0.16f, 0.18f, 0.14f), pants = new Color(0.12f, 0.12f, 0.12f), skin = new Color(0.72f, 0.72f, 0.7f),
            hood = true, longCoat = true, height = 1.86f, walkSpeed = 0.7f,
        };

        // ------------------------------------------------------------------ stay

        private void OnClockOut(int night)
        {
            if (night < FinalNight) { StartCoroutine(StoryFlow.GoHome()); return; }
            if (Followed || ended) return;
            End(HasKeyEvidence ? "investigation" : "standard");
        }

        // ------------------------------------------------------------------ the epilogues

        public void End(string id)
        {
            if (ended) return;
            ended = true;
            Debug.Log($"[Ending] {id} (walter_trust={SaveManager.GetCounter("walter_trust")}, lea_notes={LeaNotes}, evidence={HasKeyEvidence})");
            EndingScreen.Play(id, Epilogue(id));
        }

        public static string[] Epilogue(string id)
        {
            switch (id)
            {
                case "investigation": return new[]
                {
                    "At six, Sandra unlocks the door. You put the USB stick on the counter between you. She looks at it for a long time. Then she picks up the phone.",
                    "The cantonal police reopen the case of Lea Imhof in January. The security firm still has the backup of the Rigiblick's rear camera from 8 December 2019. Three weeks before it would have been deleted.",
                    "The six minutes show a girl in a grey hoodie walking out of the back door at 03:14. Barefoot. Eyes closed. Nobody follows her. Nobody takes her.",
                    "Marco Achermann steps down as manager. Walter Odermatt gives a new statement. Ruth and Beat Imhof finally know what happened in those six minutes. It does not make it better. It makes it true.",
                    "On your last night at the Rigiblick, the CCTV stamp shows the right date. You check it four times.",
                };
                case "alternative": return new[]
                {
                    "Where the light stops there is nobody. Only the rain, the field running down to the black lake, and behind you the lights of the Rigiblick going out one by one.",
                    "At six, Sandra unlocks the door. The till is open. The coffee is cold. Your jacket hangs on the hook.",
                    "On the time card, in the rack, behind the others: R. GISLER  OUT 06:00.",
                    "December 2027. A new night worker starts at the Rigiblick. On the first night, a little after five, the CCTV stamp reads 07.12.2026 for two seconds.",
                };
                case "secret": return new[]
                {
                    "When you look up again, the edge of the lot is empty. Walter is crying, quietly, the way old men do when nobody has asked them anything for a long time.",
                    "In the morning he takes the letter to the police himself. You go with him. He holds his hat in both hands the whole time.",
                    "On 8 December 2027 there is no candle in the Imhofs' window. Ruth Imhof says hello to you on the stairs, for the first time.",
                    "Sandra sleeps through the second week of December. For the first time in seven years.",
                    "On your last night at the Rigiblick you take the rubbish out at three. There are wet footprints on the tarmac by the container. They lead toward the shop.",
                };
                default: return new[]
                {
                    "Somewhere behind the shop, footsteps on wet gravel, going away. You do not go to the back door. You count the till. You count it again.",
                    "At six, Sandra unlocks the door. She looks at you for a long time. \"You're still here,\" she says. \"That's good.\"",
                    "You quit in January. Every December you read the news from Merlischachen, and every December there is nothing new.",
                    "7 December 2027, 18:02. A message from Marco: \"Can you do the second week of December again? Nobody else wants it.\"",
                };
            }
        }
    }

    /// <summary>The emergency exit, on the last night only: "Open the back door".</summary>
    public class BackDoorChoice : Interactable
    {
        public EndingDirector director;
        public override string Prompt => "Open the back door";
        public override void Interact(PlayerInteractor interactor) { director?.Follow(); gameObject.SetActive(false); }
    }
}
