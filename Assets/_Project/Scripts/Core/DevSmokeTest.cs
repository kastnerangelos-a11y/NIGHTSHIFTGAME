using System.Collections;
using System.Collections.Generic;
using NightShift.Horror;
using NightShift.Interaction;
using NightShift.Player;
using NightShift.Shift;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightShift.Core
{
    /// <summary>
    /// Automated smoke test, only active when the player is started with -nsSmokeTest.
    /// Apartment -> Village (home) -> shop: clock in, do every task through the real Interact() calls,
    /// serve a walk-in customer and a car customer -> back to the Apartment. Logs PASS/FAIL lines and quits.
    /// </summary>
    public class DevSmokeTest : MonoBehaviour
    {
        private int failures;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (!System.Environment.CommandLine.Contains("-nsSmokeTest")) return;
            Application.runInBackground = true; // keep testing when the window has no focus
            var go = new GameObject("DevSmokeTest");
            DontDestroyOnLoad(go);
            go.AddComponent<DevSmokeTest>();
        }

        private void Check(bool ok, string what)
        {
            if (!ok) failures++;
            Debug.Log($"[SmokeTest] {(ok ? "OK  " : "FAIL")} {what}");
        }

        private IEnumerator Start()
        {
            HorrorDirector.Suspended = true; // horror events only when the test triggers them
            yield return MenuTest();
            yield return StoryTest();
            yield return Measure("start", 3f);
            yield return RoutineTest();          // phone, keys, wallet, clothes, front door -> Village
            yield return Measure("village", 5f);
            yield return VillageLifeTest();
            yield return ScooterTest();
            yield return OfficeDoorTest();       // loads the shop office spawn
            yield return StaffRouteTest();       // walks (real movement + collisions) gate -> till -> corridor -> office -> stockroom -> sales floor
            yield return Measure("shop", 3f);
            string shot = System.IO.Path.Combine(Application.dataPath, "..", "smoke_shop.png");
            ScreenCapture.CaptureScreenshot(shot);
            yield return new WaitForSeconds(0.5f);
            yield return ShiftTest();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath, "..", "smoke_shop_after.png"));
            yield return new WaitForSeconds(0.5f);
            Time.timeScale = 1f;
            yield return HorrorTest();
            Time.timeScale = 1f;
            yield return Go("Apartment", "FromVillage");
            yield return Measure("apartment-return", 3f);
            yield return HomeTest();
            yield return NextDayTest();
            yield return ContinueTest();
            Debug.Log(failures == 0 ? "[SmokeTest] PASS" : $"[SmokeTest] FAILED ({failures})");
            Application.Quit(failures == 0 ? 0 : 1);
        }

        private IEnumerator ShiftTest()
        {
            var shift = ShiftManager.Instance;
            var player = FindFirstObjectByType<PlayerInteractor>();
            Check(shift != null && player != null && ShopNav.Instance != null && CashRegister.Instance != null && CustomerSpawner.Instance != null, "shop systems present");
            if (shift == null || player == null) yield break;

            GameClock.Instance.Load(GameClock.Instance.Day, 22 * 60 + 2);
            yield return null;
            FindFirstObjectByType<TimeClock>().Interact(player);
            Check(shift.ClockedIn, "clock in at the time clock");

            // handover note
            FindFirstObjectByType<HandoverNote>().Interact(player);
            yield return new WaitForSeconds(0.2f);
            Check(shift.IsDone("handover"), "handover note read");
            NightShift.UI.HUD.CloseReaderIfOpen();
            player.Controller.SetInputEnabled(true);

            // office hub: back-office PC cycles through its programs
            var pc = FindFirstObjectByType<OfficeComputer>();
            Check(pc != null, "office: back-office PC present");
            if (pc != null)
            {
                for (int i = 0; i < 4; i++) { yield return null; pc.Interact(player); yield return null; NightShift.UI.HUD.CloseReaderIfOpen(); }
                player.Controller.SetInputEnabled(true);
                Check(SaveSystem.SaveManager.HasFlag("pc_archive_seen"), "office PC: shift report, stock, staff and archive open");
            }

            // restock all four gaps
            var spots = FindObjectsByType<RestockSpot>(FindObjectsSortMode.None);
            foreach (var spot in spots)
            {
                Carryable box = null;
                foreach (var c in FindObjectsByType<Carryable>(FindObjectsSortMode.None)) if (c.ItemTag == "stockbox" && c.gameObject.activeSelf && !c.IsHeld) { box = c; break; }
                if (box == null) break;
                box.Interact(player);
                spot.Interact(player);
                yield return null;
            }
            Check(spots.Length == 4 && shift.IsDone("restock"), $"restock {spots.Length} shelf gaps");

            // coffee beans
            foreach (var c in FindObjectsByType<Carryable>(FindObjectsSortMode.None)) if (c.ItemTag == "beans") { c.Interact(player); break; }
            FindFirstObjectByType<CoffeeMachine>().Interact(player);
            Check(shift.IsDone("coffee"), "coffee machine refilled");

            // mop the spill
            foreach (var c in FindObjectsByType<Carryable>(FindObjectsSortMode.None)) if (c.ItemTag == "mop") { c.Interact(player); break; }
            FindFirstObjectByType<Spill>().Interact(player);
            yield return new WaitForSeconds(3f);
            Check(shift.IsDone("spill"), "spill mopped");
            if (player.Held != null) player.Held.Drop(player);

            // bins -> container
            var container = FindFirstObjectByType<TrashContainer>();
            foreach (var bin in FindObjectsByType<TrashBin>(FindObjectsSortMode.None))
            {
                bin.Interact(player);
                yield return null;
                container.Interact(player);
                yield return null;
            }
            Check(shift.IsDone("trash"), "bins emptied into the container");

            // a walk-in customer, then a car customer (regulars talk; the test answers with the first choice)
            NightShift.UI.DialogueUI.AutoChoose = 0;
            NightShift.UI.DialogueUI.AutoAdvance = 0.4f;
            Time.timeScale = 4f;
            var sp = CustomerSpawner.Instance;
            yield return ServeOne(() => sp.SpawnIndex(sp.IndexOfFirstWalker()), "walk-in customer", false);
            yield return ServeOne(() => sp.SpawnIndex(sp.IndexOfFirstCar()), "car customer", true);
            Time.timeScale = 1f;
            Check(shift.Served == 2, $"served count = {shift.Served}");
            int rigged = 0;
            foreach (var na in FindObjectsByType<NightShift.Characters.NpcAnimator>(FindObjectsSortMode.None)) if (na.GetComponent<Animator>().avatar != null) rigged++;
            Debug.Log($"[SmokeTest]      rigged Blender characters in the scene: {rigged}");
            int prefabs = 0;
            foreach (var id in new[] { "urs", "bruno", "nico", "kaelin", "selin", "reto", "mirjam", "ulrich", "hana", "dario", "goran", "jasmin", "sandra", "marco", "zgraggen", "walter", "lea", "greycoat", "reflection", "player" })
            {
                var p = Resources.Load<GameObject>("Characters/" + id);
                if (p != null && p.GetComponentInChildren<Animator>() is Animator a && a.avatar != null && a.avatar.isHuman) prefabs++;
            }
            Check(prefabs == 20, $"Blender character prefabs load as humanoids ({prefabs}/20)");

            // the protagonist's own body: visible when looking down, hands act, no head in front of the camera
            var pb = player.GetComponent<NightShift.Player.PlayerBody>();
            Check(pb != null && pb.Built, "the player has a first-person body");
            if (pb != null && pb.Built)
            {
                var fpcB = player.Controller;
                Vector3 feet = fpcB.transform.position, fwd = fpcB.transform.forward;
                fpcB.FaceTowards(feet + fwd * 0.45f);
                yield return new WaitForSecondsRealtime(0.4f);
                var camB = player.Cam;
                var footBone = pb.BodyAnimator.GetBoneTransform(HumanBodyBones.LeftFoot);
                var vp = camB.WorldToViewportPoint(footBone.position);
                Check(vp.z > 0 && vp.x > 0 && vp.x < 1 && vp.y > 0 && vp.y < 1, $"looking down shows the player's own feet (viewport {vp.x:0.00}, {vp.y:0.00})");
                var headBone = pb.BodyAnimator.GetBoneTransform(HumanBodyBones.Head);
                Check(headBone.lossyScale.x < 0.01f, "the first-person body has no head in front of the camera");
                ScreenCapture.CaptureScreenshot(Shot("smoke_playerbody_down.png"));
                yield return new WaitForSecondsRealtime(0.2f);
                Vector3 target = camB.transform.position + fwd * 0.55f + Vector3.down * 0.25f;
                fpcB.FaceTowards(target);
                pb.ReachFor(target);
                float best = 0f, tR = 0f; bool shot = false;
                while (tR < 0.9f)
                {
                    tR += Time.unscaledDeltaTime; best = Mathf.Max(best, pb.ReachWeight);
                    if (!shot && tR > 0.35f) { shot = true; ScreenCapture.CaptureScreenshot(Shot("smoke_playerbody_reach.png")); }
                    yield return null;
                }
                Check(best > 0.6f, $"the right hand reaches for what is used (IK weight {best:0.00})");
                fpcB.FaceTowards(feet + fwd * 3f + Vector3.up * 1.6f);

                // the reflection: scripted mirror movement, never NavMesh navigation
                var rigR = ShopHorrorRig.Instance;
                var refl = rigR != null ? HorrorDirector.SpawnReflection(rigR, fpcB.transform, sp.NpcMaterial) : null;
                Check(refl != null, "the reflection can be summoned");
                if (refl != null)
                {
                    var mim = refl.GetComponent<ReflectionMimic>();
                    mim.delay = 0.1f;
                    yield return new WaitForSecondsRealtime(0.5f);
                    float err = Vector3.ProjectOnPlane(refl.transform.position - mim.Mirror(fpcB.transform.position), Vector3.up).magnitude;
                    Check(err < 0.15f, $"the reflection stands at the player's mirror position across the shop front ({err:0.00} m)");
                    Check(refl.GetComponentInChildren<UnityEngine.AI.NavMeshAgent>() == null && refl.GetComponentInChildren<NpcMover>() == null,
                          "the reflection does not use NPC navigation");
                    Check(refl.Body != null && refl.Body.anim != null, "the reflection uses the rigged 'reflection' character");
                    refl.Vanish(false);
                }
            }
            Debug.Log($"[SmokeTest] tasks: restock={shift.Get("restock").progress}/4 serve={shift.Get("serve").progress}/{shift.Get("serve").target}");
        }

        // ------------------------------------------------------------------ Phase 5: every horror event

        private static string Shot(string name) => System.IO.Path.Combine(Application.dataPath, "..", name);
        private static int Apparitions() => FindObjectsByType<Apparition>(FindObjectsSortMode.None).Length;

        private IEnumerator WaitIdle(HorrorDirector hd, float maxReal)
        {
            float t = 0;
            while (hd.Busy && t < maxReal) { t += Time.unscaledDeltaTime; yield return null; }
        }

        private IEnumerator HorrorTest()
        {
            var hd = HorrorDirector.Instance;
            var rig = ShopHorrorRig.Instance;
            var fpc = FindFirstObjectByType<FirstPersonController>();
            Check(hd != null && rig != null && Fear.Instance != null && Radio.Instance != null && PumpDisplay.Find(2) != null && SecurityMonitor.Instance != null,
                "horror systems present (director, shop rig, fear, radio, pump display, CCTV)");
            if (hd == null || rig == null || fpc == null) yield break;
            GameClock.Instance.Load(GameClock.Instance.Day, 22 * 60 + 5);
            GameClock.Instance.SetRunning(false); // no scheduled events in the middle of the test
            float yaw = rig.Shop.eulerAngles.y;
            Check((Camera.main.cullingMask & (1 << Apparition.CctvLayer)) == 0, "player camera does not render the CCTV-only layer");

            // power cut: stand in the aisle looking at the front glass
            fpc.Teleport(rig.W(new Vector3(-3.7f, 0.1f, -10.2f)), yaw);
            yield return new WaitForSeconds(0.5f);
            hd.Trigger("blackout");
            yield return new WaitForSeconds(2.0f);
            Check(!rig.PowerOn && Apparitions() == 1, "blackout: lights out, someone outside the glass");
            ScreenCapture.CaptureScreenshot(Shot("smoke_blackout.png"));
            yield return WaitIdle(hd, 30f);
            Check(rig.PowerOn && Apparitions() == 0 && Fear.Level > 0.2f, $"blackout: power back, she is gone, fear {Fear.Level:F2}");
            ScreenCapture.CaptureScreenshot(Shot("smoke_after_blackout.png"));
            yield return new WaitForSeconds(0.3f);

            // door opens for nobody, footsteps behind
            hd.Trigger("door_chime"); yield return WaitIdle(hd, 20f);
            Check(!hd.Busy, "door chime ran");
            hd.Trigger("footsteps"); yield return WaitIdle(hd, 20f);
            Check(!hd.Busy, "footsteps ran");

            // CCTV: watch the monitor in the office
            var mon = SecurityMonitor.Instance;
            var monPos = mon.transform.position;
            fpc.Teleport(new Vector3(monPos.x, rig.W(Vector3.zero).y + 0.1f, monPos.z) + rig.Shop.forward * 1.3f, yaw + 180f);
            yield return new WaitForSeconds(0.5f);
            hd.Trigger("cctv_figure");
            yield return new WaitForSeconds(1.0f);
            bool cctvFig = false;
            foreach (var a in FindObjectsByType<Apparition>(FindObjectsSortMode.None)) if (a.mode == Apparition.Mode.CctvOnly) cctvFig = true;
            Check(mon.CurrentCamera == 3 && cctvFig, "CCTV: monitor holds CAM 4 with a figure only the camera sees");
            yield return new WaitForSeconds(3.2f);
            ScreenCapture.CaptureScreenshot(Shot("smoke_cctv.png"));
            yield return new WaitForSeconds(0.4f);
            fpc.Teleport(rig.W(new Vector3(-0.3f, 0.1f, -16.4f)), yaw + 180f); // walk into storage
            yield return WaitIdle(hd, 20f);
            Check(Apparitions() == 0 && GameObject.Find("FallenBox") != null, "CCTV: storage is empty, a box fell");

            // knocking at the chained exit, stops when you come to the door
            fpc.Teleport(rig.W(new Vector3(4.5f, 0.1f, -12.5f)), yaw + 180f);
            hd.Trigger("knocking");
            yield return new WaitForSeconds(6f);
            Check(hd.Busy && hd.Running == "knocking", $"knocking in progress (busy={hd.Busy} running={hd.Running})");
            fpc.Teleport(rig.W(new Vector3(-6.4f, 0.1f, -16.6f)), yaw + 180f);
            yield return WaitIdle(hd, 20f);
            Check(!hd.Busy, "knocking stopped when the player reached the exit door");

            // pump 2 display
            fpc.Teleport(rig.W(new Vector3(1.0f, 0.1f, 1.5f)), yaw + 90f);
            hd.Trigger("pump_message");
            yield return new WaitForSeconds(1.2f);
            Check(PumpDisplay.Find(2).Current == "HILF MIR", $"pump 2 says '{PumpDisplay.Find(2).Current.Replace('\n', ' ')}'");
            ScreenCapture.CaptureScreenshot(Shot("smoke_pump.png"));
            Time.timeScale = 4f;
            yield return WaitIdle(hd, 30f);
            Time.timeScale = 1f;
            Check(!hd.Busy && PumpDisplay.Find(2).Current.StartsWith("PUMP"), $"pump display back to normal ('{PumpDisplay.Find(2).Current.Replace('\n', ' ')}', busy={hd.Busy})");

            // radio bulletin
            fpc.Teleport(rig.W(new Vector3(5.6f, 0.1f, -16.6f)), yaw + 180f);
            hd.Trigger("radio");
            yield return new WaitForSeconds(3f);
            Check(Radio.Instance.Broadcasting && Radio.Instance.IsOn, "radio switched itself on and is reading the news");
            Time.timeScale = 4f;
            yield return WaitIdle(hd, 30f);
            Time.timeScale = 1f;
            Check(!hd.Busy, "radio bulletin finished");

            // the raincoat man watching from the forecourt edge; walk toward him
            fpc.Teleport(rig.W(new Vector3(0f, 0.1f, -8.0f)), yaw);
            hd.Trigger("watcher");
            yield return new WaitForSeconds(0.5f);
            Check(Apparitions() == 1, "watcher stands at the edge of the forecourt");
            fpc.Teleport(rig.W(new Vector3(-9f, 0.1f, 6f)), yaw);
            yield return WaitIdle(hd, 20f);
            Check(Apparitions() == 0, "watcher gone when approached");

            // walk home: under a street lamp
            fpc.Teleport(rig.W(new Vector3(0f, 0.1f, 14f)), yaw);
            yield return new WaitForSeconds(0.5f);
            hd.Trigger("walk_home");
            yield return new WaitForSeconds(0.5f);
            var girl = FindFirstObjectByType<Apparition>();
            Check(girl != null, "walk home: someone under a street lamp" + (girl ? $" ({Vector3.Distance(girl.transform.position, fpc.transform.position):F0} m away)" : ""));
            if (girl != null)
            {
                var to = girl.transform.position - fpc.transform.position; to.y = 0;
                fpc.Teleport(fpc.transform.position, Quaternion.LookRotation(to).eulerAngles.y);
                yield return new WaitForSeconds(0.4f);
                ScreenCapture.CaptureScreenshot(Shot("smoke_lamp.png"));
                yield return new WaitForSeconds(0.3f);
                fpc.Teleport(girl.transform.position + girl.transform.forward * 6f + Vector3.up * 0.1f, yaw); // 6 m in front of her
            }
            yield return WaitIdle(hd, 25f);
            Check(Apparitions() == 0 && !hd.Busy, "walk home: lamp went out, she is gone");
            Debug.Log($"[SmokeTest] fear after the horror test: {Fear.Level:F2}");
            GameClock.Instance.SetRunning(true);
        }

        // ------------------------------------------------------------------ 3.0: daily routine, phone, living world

        private static T Pickup<T>(string belonging) where T : Story.BelongingPickup
        {
            foreach (var p in FindObjectsByType<Story.BelongingPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (p.Belonging == belonging) return (T)p;
            return null;
        }

        private IEnumerator RoutineTest()
        {
            var player = FindFirstObjectByType<PlayerInteractor>();
            var phoneUi = Phone.PhoneUI.Instance;
            Check(player != null && phoneUi != null && Phone.MessageDirector.Instance != null, "apartment: phone UI and message director present");
            if (player == null || phoneUi == null) yield break;
            var keyPick = Pickup<Story.BelongingPickup>(Story.Belongings.Keys);
            Check(keyPick, "apartment: keyring in the bowl by the front door");
            Check(Story.Belongings.Has(Story.Belongings.Phone) && !Story.Belongings.Has(Story.Belongings.Keys), "new game: phone in your pocket, keys still in the bowl");
            Check(FindObjectsByType<Story.WorkClothes>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0, "no chores at home: nothing to do but take the keys and go");
            Debug.Log($"[SmokeTest]      objective: {Story.Routine.Objective()}");

            phoneUi.Open();
            yield return new WaitForSeconds(0.8f);
            Check(Phone.PhoneUI.IsOpen, "phone opens with Tab");
            ScreenCapture.CaptureScreenshot(Shot("smoke_phone_home.png"));
            yield return new WaitForSeconds(0.3f);
            int threads = Phone.PhoneInbox.Threads().Count;
            Check(threads >= 3, $"messages: {threads} conversations with history");
            phoneUi.Show("messages"); yield return new WaitForSeconds(0.3f);
            ScreenCapture.CaptureScreenshot(Shot("smoke_phone_messages.png")); yield return new WaitForSeconds(0.3f);
            phoneUi.OpenThread("marco"); yield return new WaitForSeconds(0.3f);
            ScreenCapture.CaptureScreenshot(Shot("smoke_phone_thread.png")); yield return new WaitForSeconds(0.3f);
            foreach (var app in new[] { "schedule", "tasks", "notes", "weather", "map" })
            {
                phoneUi.Show(app);
                yield return new WaitForSeconds(0.25f);
                Check(phoneUi.CurrentApp == app, $"phone app '{app}' opens");
                ScreenCapture.CaptureScreenshot(Shot($"smoke_phone_{app}.png"));
                yield return new WaitForSeconds(0.25f);
            }
            Check(Phone.PhoneMapInfo.Instance != null && Phone.PhoneMapInfo.Instance.map != null, $"phone map baked ({(Phone.PhoneMapInfo.Instance ? Phone.PhoneMapInfo.Instance.homeToStationMetres : 0):F0} m to work)");
            phoneUi.Close();
            yield return new WaitForSeconds(0.5f);
            Check(!Phone.PhoneUI.IsOpen, "phone closes");

            // the front door won't let you go without keys
            var door = FindFirstObjectByType<SceneDoor>();
            Check(door != null, "front door present");
            if (door == null) yield break;
            door.Interact(player);
            yield return new WaitForSeconds(1.2f);
            Check(SceneManager.GetActiveScene().name == "Apartment", "front door: can't leave without your keys");

            keyPick.Interact(player);
            Check(Story.Belongings.Has(Story.Belongings.Keys) && Story.Belongings.Has(Story.Belongings.Wallet), "took keys (and wallet) from the bowl");
            player.Controller.SetInputEnabled(true);
            Debug.Log($"[SmokeTest]      objective: {Story.Routine.Objective()}");

            // leave: door locks behind you, flags for the lights/lock
            door.Interact(player);
            float t = 0;
            while (SceneManager.GetActiveScene().name != "Village" && t < 30f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return null; yield return null;
            int n = Story.Belongings.Night;
            Check(SceneManager.GetActiveScene().name == "Village" && SaveSystem.SaveManager.HasFlag($"left_home_d{n}") && SaveSystem.SaveManager.HasFlag($"locked_d{n}"),
                $"left the flat through the front door and locked it (lights left on: {SaveSystem.SaveManager.HasFlag($"left_lights_d{n}")})");
        }

        private IEnumerator ScooterTest()
        {
            var sc = FindFirstObjectByType<NightShift.World.ScooterRide>();
            var player = FindFirstObjectByType<PlayerInteractor>();
            Check(sc != null, "village: your scooter is parked by the front door");
            if (sc == null || player == null) yield break;
            var fpc = player.Controller;
            Vector3 home = fpc.transform.position;
            Check(Vector3.Distance(home, sc.transform.position) < 8f, $"scooter: {Vector3.Distance(home, sc.transform.position):F1} m from the door spawn");
            Vector3 start = sc.transform.position;
            Debug.Log($"[SmokeTest]      scooter parked at {start} yaw {sc.transform.eulerAngles.y:F0}, player at {home}");
            sc.Interact(player);
            yield return null;
            Check(sc.Riding && !fpc.enabled, "scooter: got on");
            sc.AutoThrottle = 1f; sc.AutoSteer = 0f;
            float t = 0; while (t < 3f) { t += Time.deltaTime; yield return null; }
            float driven = Vector3.Distance(start, sc.transform.position);
            float kmh = sc.Speed * 3.6f;
            ScreenCapture.CaptureScreenshot(Shot("smoke_scooter.png"));
            sc.AutoThrottle = -1f;
            t = 0; while (sc.Speed > 0.3f && t < 6f) { t += Time.deltaTime; yield return null; }
            sc.AutoThrottle = 0f;
            yield return null;
            float ground = sc.transform.position.y;
            bool onGround = Physics.Raycast(sc.transform.position + Vector3.up * 1f, Vector3.down, out var gh, 3f) && Mathf.Abs(gh.point.y - ground) < 0.4f;
            Check(driven > 4f || kmh > 10f, $"scooter: drives ({driven:F1} m in 3 s, {kmh:F0} km/h)");
            Check(onGround, "scooter: stays on the road surface");
            sc.Dismount();
            sc.AutoThrottle = null; sc.AutoSteer = null;
            yield return new WaitForSeconds(0.3f);
            Check(!sc.Riding && fpc.enabled && fpc.GetComponent<CharacterController>().enabled && player.enabled
                  && Vector3.Distance(fpc.transform.position, sc.transform.position) < 2.5f, "scooter: got off, walking again next to it");
            yield return CommuteTest(sc, player, fpc);
            // put things back where the following tests expect them
            fpc.Teleport(home, fpc.transform.eulerAngles.y);
            yield return null;
        }

        /// <summary>
        /// The whole commute with the real controllers: walking checks along the route (the ground holds the player
        /// everywhere), then an autopilot rides the scooter from the front door to the Rigiblick forecourt
        /// (pure pursuit on the baked route) and records stops, jolts and fall-throughs.
        /// </summary>
        private IEnumerator CommuteTest(NightShift.World.ScooterRide sc, PlayerInteractor player, NightShift.Player.FirstPersonController fpc)
        {
            var info = NightShift.Phone.PhoneMapInfo.Instance;
            if (info == null || info.route == null || info.route.Length < 3) { Check(false, "commute: route baked into PhoneMapInfo"); yield break; }
            var route = new List<Vector2>(info.route);
            var dense = new List<Vector2> { route[0] };
            for (int i = 1; i < route.Count; i++)
            {
                float len = Vector2.Distance(route[i - 1], route[i]); int n = Mathf.Max(1, Mathf.CeilToInt(len / 2f));
                for (int k = 1; k <= n; k++) dense.Add(Vector2.Lerp(route[i - 1], route[i], (float)k / n));
            }
            float total = 0; for (int i = 1; i < dense.Count; i++) total += Vector2.Distance(dense[i - 1], dense[i]);

            // --- walking: stand the player on the route every ~50 m, the controller must land on a surface
            int walkSpots = 0, walkBad = 0; float acc = 0;
            for (int i = 1; i < dense.Count - 6; i++)
            {
                acc += Vector2.Distance(dense[i - 1], dense[i]);
                if (acc < 50f) continue;
                acc = 0; walkSpots++;
                var p = dense[i];
                if (!Physics.Raycast(new Vector3(p.x, 400f, p.y), Vector3.down, out var top, 800f, ~0, QueryTriggerInteraction.Ignore)) { walkBad++; continue; }
                var dir = dense[Mathf.Min(i + 2, dense.Count - 1)] - p;
                fpc.Teleport(top.point + Vector3.up * 0.15f, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg);
                float tt = 0; while (tt < 0.35f) { tt += Time.deltaTime; yield return null; }
                float drop = top.point.y - fpc.transform.position.y;
                if (drop > 0.5f || drop < -0.6f) { walkBad++; Debug.Log($"[SmokeTest]      walk spot {walkSpots}: player ended {drop:F2} m off the surface at {p}"); }
            }
            Check(walkSpots > 5 && walkBad == 0, $"commute on foot: player stands on the surface at all {walkSpots} spots along the {total:F0} m route ({walkBad} bad)");

            // --- riding: autopilot from the parked scooter to the forecourt
            fpc.Teleport(sc.transform.position - sc.transform.right * 0.9f, sc.transform.eulerAngles.y);
            yield return null;
            sc.Interact(player);
            yield return null;
            int idx = 0; float t = 0, stuckFor = 0, maxJolt = 0, minClear = 99f; int stops = 0, falls = 0, shots = 0; bool wasStuck = false;
            float lastY = sc.transform.position.y, lastVy = 0, nextShot = 120f, ridden = 0; Vector3 lastPos = sc.transform.position;
            bool arrived = false;
            while (t < 260f)
            {
                t += Time.deltaTime;
                var pos = sc.transform.position; var p2 = new Vector2(pos.x, pos.z);
                ridden += Vector3.Distance(new Vector3(lastPos.x, 0, lastPos.z), new Vector3(pos.x, 0, pos.z)); lastPos = pos;
                // progress along the route (search ahead only)
                float bd = float.MaxValue; int bi = idx;
                for (int i = idx; i < Mathf.Min(dense.Count, idx + 40); i++) { float d = (dense[i] - p2).sqrMagnitude; if (d < bd) { bd = d; bi = i; } }
                idx = bi;
                if (Vector2.Distance(p2, info.station) < 19f) { arrived = true; break; }
                // pure pursuit, 6-9 m ahead
                float look = 6f + sc.Speed * 0.25f; int ti = idx; float la = 0;
                while (ti < dense.Count - 1 && la < look) { la += Vector2.Distance(dense[ti], dense[ti + 1]); ti++; }
                var tgt = dense[ti] - p2;
                var fwd = new Vector2(sc.transform.forward.x, sc.transform.forward.z).normalized;
                float ang = Vector2.SignedAngle(tgt.normalized, fwd);     // + = target to the right
                sc.AutoSteer = Mathf.Clamp(ang / 22f, -1f, 1f);
                float corner = Mathf.Abs(ang);
                sc.AutoThrottle = corner > 50f ? (sc.Speed > 3f ? -0.6f : 0.5f) : corner > 25f ? (sc.Speed > 6f ? 0f : 0.7f) : 0.85f;
                // stuck?  back off a little and try again
                if (sc.Speed < 0.4f) stuckFor += Time.deltaTime; else { stuckFor = 0; wasStuck = false; }
                if (stuckFor > 1.5f && !wasStuck) { stops++; wasStuck = true; Debug.Log($"[SmokeTest]      ride: stopped at {ridden:F0} m ({p2})"); }
                if (stuckFor > 1.5f) { sc.AutoThrottle = -1f; sc.AutoSteer = -sc.AutoSteer; if (stuckFor > 3.6f) stuckFor = 0.2f; }   // back out, wheel turned the other way
                if (stops > 8) break;
                // jolts: vertical acceleration spikes; fall-through: nothing under the wheels
                float vy = (pos.y - lastY) / Mathf.Max(Time.deltaTime, 1e-3f);
                if (t > 0.5f)
                {
                    float j = Mathf.Abs(vy - lastVy);
                    if (j > 2.5f) Debug.Log($"[SmokeTest]      ride: jolt {j:F1} at {ridden:F0} m ({p2}), speed {sc.Speed:F1}");
                    maxJolt = Mathf.Max(maxJolt, j);
                }
                lastVy = vy; lastY = pos.y;
                if (!Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore)) falls++;
                if (ridden > nextShot && shots < 5) { ScreenCapture.CaptureScreenshot(Shot($"smoke_ride_{shots}.png")); shots++; nextShot += 160f; }
                yield return null;
            }
            sc.AutoThrottle = -1f; sc.AutoSteer = 0f;
            float bt = 0; while (sc.Speed > 0.3f && bt < 5f) { bt += Time.deltaTime; yield return null; }
            ScreenCapture.CaptureScreenshot(Shot("smoke_ride_arrived.png"));
            yield return null;
            Debug.Log($"[SmokeTest]      ride: {ridden:F0} m in {t:F0} s, {stops} stops, max vertical jolt {maxJolt:F1} m/s per frame, {falls} frames without ground");
            Check(arrived, $"commute by scooter: home -> Rigiblick forecourt ({ridden:F0} m in {t:F0} s, avg {ridden / Mathf.Max(t, 1f) * 3.6f:F0} km/h)");
            Check(stops == 0, $"commute by scooter: never got stuck ({stops} stops)");
            Check(falls == 0, "commute by scooter: always ground under the wheels");
            Check(maxJolt < 4f, $"commute by scooter: no sudden jumps (max jolt {maxJolt:F1})");
            sc.AutoThrottle = 0f;
            yield return null;
            sc.Dismount();
            sc.AutoThrottle = null; sc.AutoSteer = null;
            yield return new WaitForSeconds(0.3f);
            Check(!sc.Riding && fpc.enabled, "commute by scooter: parked at the station, walking again");
            yield return ScooterSafetyTest(sc, player, fpc);
        }

        /// <summary>
        /// Walls are put in the scooter's way on purpose: it must never enter one, must slide along an oblique one,
        /// must be able to back away from a head-on one, must be pushed out of one that appears on top of it, and
        /// the recovery (hold R / lost the ground) must put it back on a free piece of road.
        /// </summary>
        private IEnumerator ScooterSafetyTest(NightShift.World.ScooterRide sc, PlayerInteractor player, NightShift.Player.FirstPersonController fpc)
        {
            fpc.Teleport(sc.transform.position - sc.transform.right * 0.9f, sc.transform.eulerAngles.y);
            yield return null;
            sc.Interact(player);
            yield return null;
            sc.AutoThrottle = 0f; sc.AutoSteer = 0f;
            bool Grounded() => Physics.Raycast(sc.transform.position + Vector3.up * 1f, Vector3.down, out var g, 2.5f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(g.point.y - sc.transform.position.y) < 0.3f;
            Vector3 Fwd() { var f = sc.transform.forward; f.y = 0; return f.normalized; }
            float Clear(Collider c)
            {   // distance from the wall to the centre line of the body (0 = inside)
                float m = 99f; Vector3 b = sc.transform.position + Vector3.up * 0.64f, f = Fwd();
                for (int i = 0; i <= 4; i++) { var q = b + f * Mathf.Lerp(-0.52f, 0.58f, i / 4f); m = Mathf.Min(m, Vector3.Distance(c.ClosestPoint(q), q)); }
                return m;
            }
            GameObject Wall(Vector3 centre, Vector3 normal)
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cube); w.name = "SmokeTestWall";
                w.transform.localScale = new Vector3(9f, 2.4f, 0.4f);
                w.transform.SetPositionAndRotation(centre + Vector3.up * 1.1f, Quaternion.LookRotation(normal));
                Physics.SyncTransforms();
                return w;
            }

            // recovery: back on a free piece of road
            int rec0 = sc.Recoveries; Vector3 before = sc.transform.position;
            bool ok = sc.Recover();
            yield return null; yield return null;
            Check(ok && sc.Recoveries == rec0 + 1 && Grounded(), $"scooter recovery: put back on the road {Vector3.Distance(before, sc.transform.position):F1} m away, wheels on the ground");

            // oblique wall: slide along it, never enter it
            Vector3 p0 = sc.transform.position, f0 = Fwd();
            var wall = Wall(p0 + f0 * 5f, Quaternion.AngleAxis(55f, Vector3.up) * f0);
            var wc = wall.GetComponent<Collider>();
            sc.AutoThrottle = 1f; float t = 0, minClear = 99f;
            float nextLog = 0f;
            while (t < 3.5f)
            {
                t += Time.deltaTime; minClear = Mathf.Min(minClear, Clear(wc));
                if (t >= nextLog) { nextLog += 0.25f; Debug.Log($"[SmokeTest]      oblique t={t:F2} moved={Vector3.Distance(p0, sc.transform.position):F2} speed={sc.Speed:F2} yaw={sc.transform.eulerAngles.y:F0} clear={Clear(wc):F2} stuck={sc.Stuck}"); }
                yield return null;
            }
            float slid = Vector3.Distance(p0, sc.transform.position);
            Check(minClear > 0.2f, $"scooter vs oblique wall: body never enters it (closest {minClear:F2} m)");
            Check(slid > 6.5f, $"scooter vs oblique wall: slides along instead of wedging ({slid:F1} m travelled in 3.5 s)");
            Destroy(wall);
            sc.AutoThrottle = -1f; t = 0; while (sc.Speed > 0.2f && t < 5f) { t += Time.deltaTime; yield return null; }
            sc.AutoThrottle = 0f;

            // head-on wall: stop in front of it, then back away
            sc.Recover(); yield return null; yield return null;
            p0 = sc.transform.position; f0 = Fwd();
            wall = Wall(p0 + f0 * 4.5f, f0); wc = wall.GetComponent<Collider>();
            sc.AutoThrottle = 1f; t = 0; minClear = 99f;
            while (t < 4.5f) { t += Time.deltaTime; minClear = Mathf.Min(minClear, Clear(wc)); yield return null; }
            Vector3 atWall = sc.transform.position;
            Check(minClear > 0.2f && Mathf.Abs(sc.Speed) < 0.5f, $"scooter vs head-on wall: stops in front of it (closest {minClear:F2} m, speed {sc.Speed:F1})");
            Check(sc.Stuck, "scooter vs head-on wall: notices it is stuck (offers hold R)");
            sc.AutoThrottle = -1f; t = 0; while (t < 2.5f) { t += Time.deltaTime; yield return null; }
            float backed = Vector3.Dot(atWall - sc.transform.position, f0);
            Check(backed > 1f, $"scooter vs head-on wall: backs away freely ({backed:F1} m in 2.5 s)");
            sc.AutoThrottle = 0f; t = 0; while (Mathf.Abs(sc.Speed) > 0.1f && t < 4f) { t += Time.deltaTime; yield return null; }

            // a wall appears on top of the scooter: pushed out sideways
            wall.transform.SetPositionAndRotation(sc.transform.position + sc.transform.right * 0.15f + Vector3.up * 1.1f, Quaternion.LookRotation(sc.transform.right));
            Physics.SyncTransforms();
            float inside = Clear(wc);
            t = 0; while (t < 1f) { t += Time.deltaTime; yield return null; }
            Check(inside < 0.05f && Clear(wc) > 0.25f, $"scooter inside a wall: pushed back out (clearance {inside:F2} -> {Clear(wc):F2} m)");
            Destroy(wall);
            yield return null;

            // lost the ground (dropped below the world): comes back by itself
            rec0 = sc.Recoveries;
            sc.transform.position += Vector3.down * 60f;
            t = 0; while (t < 4f && sc.Recoveries == rec0) { t += Time.deltaTime; yield return null; }
            yield return null; yield return null;
            Check(sc.Recoveries == rec0 + 1 && Grounded(), $"scooter below the world: back on the road by itself after {t:F1} s");

            sc.Dismount();
            sc.AutoThrottle = null; sc.AutoSteer = null;
            yield return new WaitForSeconds(0.3f);
        }

        private IEnumerator VillageLifeTest()
        {
            var life = NightShift.World.NeighbourhoodLife.Instance;
            var windows = FindFirstObjectByType<NightShift.World.WindowLights>();
            Check(life != null && FindFirstObjectByType<NightShift.World.TimeOfDayLighting>() != null && windows != null, "village: neighbourhood life, time-of-day lighting and window lights present");
            Check(GameObject.Find("RigiblickSign") != null, "village: Rigiblick advance sign on the route");
            Debug.Log($"[SmokeTest]      objective: {Story.Routine.Objective()}");
            float t = 0;
            while (life != null && life.ActiveVehicles == 0 && t < 14f) { t += Time.deltaTime; yield return null; }
            Check(life != null && life.ActiveVehicles > 0, $"village: traffic on Luzernerstrasse ({(life ? life.ActiveVehicles : 0)} vehicles)");
            Check(windows != null && windows.LitCount > 0, $"village: lit windows at {GameClock.Instance.TimeString} ({(windows ? windows.LitCount : 0)})");
            ScreenCapture.CaptureScreenshot(Shot("smoke_village_evening.png"));
            yield return new WaitForSeconds(0.4f);
            var phoneUi = Phone.PhoneUI.Instance;
            if (phoneUi != null)
            {
                phoneUi.Open(); yield return new WaitForSeconds(0.7f);
                phoneUi.Show("map"); yield return new WaitForSeconds(0.5f);
                ScreenCapture.CaptureScreenshot(Shot("smoke_phone_map_village.png"));
                yield return new WaitForSeconds(0.3f);
                phoneUi.Close(); yield return new WaitForSeconds(0.5f);
            }
            // soundscape: loops running outside, a far-off sound, the church bell, footsteps that know the ground
            var scape = NightShift.Audio.Soundscape.Instance;
            Check(scape != null, "village: soundscape present");
            if (scape != null)
            {
                int playing = 0;
                foreach (var s in scape.GetComponentsInChildren<AudioSource>()) if (s.isPlaying && s.clip != null && s.clip.length > 5f) playing++;
                Check(playing == 3 && scape.Indoors < 0.05f, $"soundscape: rain, wind and roof loops running, player outdoors (indoors {scape.Indoors:0.00})");
                string what = scape.PlayDistant();
                Check(scape.EventsPlayed > 0, $"soundscape: far-off sound plays ({what})");
                int before = scape.BellStrikes;
                StartCoroutine(scape.Strike(2));
                yield return new WaitForSeconds(2.6f);
                Check(scape.BellStrikes == before + 2, $"soundscape: church bell strikes ({(scape.hasChurch ? "from the tower, " + Vector3.Distance(scape.churchPos, Camera.main.transform.position).ToString("0") + " m away" : "no church found")})");
                var fp = FindFirstObjectByType<FirstPersonController>();
                var grounds = new HashSet<NightShift.Audio.ProceduralAudio.Ground>();
                if (fp != null)
                {
                    Vector3 home = fp.transform.position; float homeYaw = fp.transform.eulerAngles.y;
                    for (int k = 0; k < 24; k++)
                    {
                        float ang = k * Mathf.PI / 6f, r = k < 12 ? 6f : 14f;
                        Vector3 p = home + new Vector3(Mathf.Cos(ang) * r, 3f, Mathf.Sin(ang) * r);
                        if (!Physics.Raycast(p, Vector3.down, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore)) continue;
                        if (!(hit.collider is TerrainCollider) && !hit.collider.name.StartsWith("Roads_Surface")) continue;
                        fp.Teleport(hit.point + Vector3.up * 0.05f, 0f); yield return null; yield return null;
                        grounds.Add(fp.ProbeGround());
                    }
                    fp.Teleport(home, homeYaw); yield return null;
                }
                Check(grounds.Count >= 2, $"footsteps: different ground around the front door ({string.Join(", ", grounds)})");
            }

            // late night: fewer windows, part of the lamps off
            int early = windows ? windows.LitCount : 0;
            GameClock.Instance.Load(GameClock.Instance.Day, 2 * 60 + 30);
            yield return new WaitForSeconds(2.5f);
            Check(windows != null && windows.LitCount < early && NightShift.World.TimeOfDayLighting.LampsReduced, $"village at 02:30: {(windows ? windows.LitCount : 0)} windows lit (was {early}), street lamps reduced");
            ScreenCapture.CaptureScreenshot(Shot("smoke_village_0230.png"));
            yield return new WaitForSeconds(0.4f);
            GameClock.Instance.Load(GameClock.Instance.Day, 18 * 60 + 40);
            yield return new WaitForSeconds(1.2f);
        }

        private IEnumerator OfficeDoorTest()
        {
            yield return Go("Village", "ShopOffice");
            var player = FindFirstObjectByType<PlayerInteractor>();
            Door office = null;
            foreach (var d in FindObjectsByType<Door>(FindObjectsSortMode.None)) if (d.IsLocked && d.DisplayName.Contains("office")) office = d;
            Check(office != null, "shop: office door is locked before the shift");
            if (office == null || player == null) yield break;
            Story.Belongings.Leave(Story.Belongings.Keys);
            office.Interact(player);
            Check(office.IsLocked, "office door stays locked without your keyring");
            Story.Belongings.Take(Story.Belongings.Keys);
            office.Interact(player);
            Check(!office.IsLocked, "office door unlocks with your keyring");
        }

        // ------------------------------------------------------------------ walk test: the player controller really walks the staff route

        private bool walkFailed;

        private IEnumerator Walk(FirstPersonController fpc, ShopHorrorRig rig, Vector3[] localPts, string what)
        {
            foreach (var lp in localPts)
            {
                var target = rig.W(lp);
                float stuck = 0, t = 0;
                Vector3 last = fpc.transform.position;
                while (true)
                {
                    var d = target - fpc.transform.position; d.y = 0;
                    if (d.magnitude < 0.2f) break;
                    fpc.ScriptedWish = d.normalized;
                    yield return null;
                    if (NightShift.UI.DialogueUI.Blocking) { last = fpc.transform.position; continue; }   // someone is talking to you
                    t += Time.deltaTime;
                    var moved = fpc.transform.position - last; moved.y = 0;
                    stuck = moved.magnitude < 0.003f ? stuck + Time.deltaTime : 0f;
                    last = fpc.transform.position;
                    if (stuck > 1.5f || t > 20f)
                    {
                        fpc.ScriptedWish = null;
                        walkFailed = true;
                        var at = rig.L(fpc.transform.position);
                        Debug.Log($"[SmokeTest]      walk blocked on the way to {what}: at ({at.x:F2}, {at.z:F2}) heading for ({lp.x:F2}, {lp.z:F2})");
                        yield break;
                    }
                }
            }
            fpc.ScriptedWish = null;
        }

        private static Door DoorNear(Vector3 world)
        {
            Door best = null; float bd = 1.6f;
            foreach (var d in FindObjectsByType<Door>(FindObjectsSortMode.None))
            {
                float dist = Vector3.Distance(d.transform.position, world);
                if (dist < bd) { bd = dist; best = d; }
            }
            return best;
        }

        private IEnumerator OpenDoor(ShopHorrorRig rig, Vector3 hingeLocal, PlayerInteractor player, string label)
        {
            var d = DoorNear(rig.W(hingeLocal));
            if (d == null) { Check(false, $"walk: {label} exists"); yield break; }
            if (d.IsLocked) d.Interact(player);      // unlock (keys)
            if (!d.IsOpen) d.Interact(player);
            yield return new WaitForSeconds(0.9f);
            Check(d.IsOpen, $"walk: {label} opens");
        }

        private IEnumerator StaffRouteTest()
        {
            var rig = ShopHorrorRig.Instance;
            var fpc = FindFirstObjectByType<FirstPersonController>();
            var player = FindFirstObjectByType<PlayerInteractor>();
            if (rig == null || fpc == null || player == null) { Check(false, "walk test: shop rig / player present"); yield break; }
            float yaw = rig.Shop.eulerAngles.y;
            Story.Belongings.Take(Story.Belongings.Keys);
            fpc.Teleport(rig.W(new Vector3(0f, 0.1f, -8.4f)), yaw + 180f);
            yield return new WaitForSeconds(0.6f);

            walkFailed = false;
            yield return Walk(fpc, rig, new[] { new Vector3(1.6f, 0, -12.6f), new Vector3(2.6f, 0, -13.3f), new Vector3(3.35f, 0, -13.3f), new Vector3(4.05f, 0, -13.2f), new Vector3(4.1f, 0, -12.2f), new Vector3(5.6f, 0, -11.45f) }, "the till");
            Check(!walkFailed, "walk: sales floor -> saloon gate -> behind the till (nothing blocks the way)");
            var till = FindFirstObjectByType<CashRegister>();
            Check(!walkFailed && till != null && Vector3.Distance(fpc.transform.position + Vector3.up * 1.6f, till.transform.position) < 2.0f, "walk: standing at the register, within reach");
            ScreenCapture.CaptureScreenshot(Shot("smoke_walk_till.png"));
            yield return new WaitForSeconds(0.3f);

            yield return OpenDoor(rig, new Vector3(6.4f, 0, -14.075f), player, "staff door behind the till");
            walkFailed = false;
            yield return Walk(fpc, rig, new[] { new Vector3(6.9f, 0, -12.9f), new Vector3(6.9f, 0, -14.85f), new Vector3(4.5f, 0, -14.85f) }, "the corridor");
            Check(!walkFailed, "walk: till -> staff door -> employee corridor");

            yield return OpenDoor(rig, new Vector3(4.0f, 0, -15.625f), player, "office door (unlocked with your keyring)");
            walkFailed = false;
            yield return Walk(fpc, rig, new[] { new Vector3(4.5f, 0, -15.0f), new Vector3(4.5f, 0, -16.2f), new Vector3(5.55f, 0, -16.4f) }, "the time clock");
            Check(!walkFailed, "walk: corridor -> office -> in front of the time clock");
            var tc = FindFirstObjectByType<TimeClock>();
            Check(!walkFailed && tc != null && Vector3.Distance(fpc.transform.position + Vector3.up * 1.5f, tc.transform.position) < 1.2f, "walk: time clock within arm's reach");
            fpc.Teleport(fpc.transform.position, yaw); // face the clock (it hangs on the corridor wall, looking into the office)
            yield return new WaitForSeconds(0.4f);
            ScreenCapture.CaptureScreenshot(Shot("smoke_walk_office.png"));
            yield return new WaitForSeconds(0.3f);

            walkFailed = false;
            yield return Walk(fpc, rig, new[] { new Vector3(4.5f, 0, -16.2f), new Vector3(4.5f, 0, -14.85f), new Vector3(0.55f, 0, -14.85f) }, "the corridor's west end");
            Check(!walkFailed, "walk: office -> corridor west end");
            yield return OpenDoor(rig, new Vector3(1.0f, 0, -15.625f), player, "back stockroom door");
            walkFailed = false;
            yield return Walk(fpc, rig, new[] { new Vector3(0.55f, 0, -15.0f), new Vector3(0.55f, 0, -16.1f), new Vector3(-1.0f, 0, -16.05f), new Vector3(-3.0f, 0, -16.1f), new Vector3(-6.0f, 0, -16.25f), new Vector3(-5.8f, 0, -14.6f) }, "the stockroom");
            Check(!walkFailed, "walk: corridor -> stockroom -> customer-side stockroom door");
            yield return OpenDoor(rig, new Vector3(-6.3f, 0, -14.075f), player, "stockroom door to the sales floor");
            walkFailed = false;
            yield return Walk(fpc, rig, new[] { new Vector3(-5.8f, 0, -13.15f), new Vector3(-3.7f, 0, -13.15f), new Vector3(-3.7f, 0, -10.5f) }, "the sales floor");
            Check(!walkFailed, "walk: stockroom -> sales floor aisle");
            fpc.ScriptedWish = null;
            Check(SaveSystem.SaveManager.HasFlag("talked_sandra_n1"), "handover: Sandra talked to you behind the till");
            float w = 0;
            while (Story.ShopStoryDirector.Instance != null && Story.ShopStoryDirector.Instance.Sandra != null && w < 60f) { w += Time.deltaTime; yield return null; }
            Check(Story.ShopStoryDirector.Instance != null && Story.ShopStoryDirector.Instance.Sandra == null, $"handover: Sandra left the shop ({w:F0}s)");
        }

        private IEnumerator NextDayTest()
        {
            int day = GameClock.Instance.Day;
            SaveSystem.SaveManager.SetFlag($"night{day}_clockout");
            // clocking out sends you home: fade, sleep through the day, wake in the flat the next evening
            Story.Belongings.Take(Story.Belongings.Keys);
            StartCoroutine(Story.StoryFlow.GoHome());
            float t = 0;
            while (GameClock.Instance == null || GameClock.Instance.Day == day) { t += Time.unscaledDeltaTime; if (t > 30f) break; yield return null; }
            yield return new WaitForSeconds(3f);
            t = 0;
            while (Story.StoryFlow.InIntro && t < 30f) { t += Time.unscaledDeltaTime; yield return null; }
            var player = FindFirstObjectByType<PlayerInteractor>();
            if (player == null) { Check(false, "woke up in the flat"); yield break; }
            Check(!Story.Belongings.Has(Story.Belongings.Keys), "coming home: keys back in the bowl by the door");
            Check(!Story.StoryFlow.InIntro && player.Controller.InputEnabled && SaveSystem.SaveManager.HasChapter(day + 1), $"night {day + 1}: chapter card shown, checkpoint saved, control back");
            int now = GameClock.Instance.Day;
            Check(now == day + 1, $"slept: night {now}, {GameClock.Instance.TimeString}");
            Check(GameClock.Instance.Minutes >= 20 * 60 + 50 && GameClock.Instance.Minutes <= 21 * 60 + 30, $"night {now} starts at 21:00 ({GameClock.Instance.TimeString})");
            var keys = Pickup<Story.BelongingPickup>(Story.Belongings.Keys);
            Debug.Log($"[SmokeTest]      changes tonight: {string.Join(", ", Story.DailyChanges.For(now))}");
            if (Story.DailyChanges.IsActive("keys_fridge"))
                Check(keys != null && keys.Displaced && keys.transform.position.y < 0.9f, $"night {now}: the keys are not in the bowl ({(keys ? keys.transform.position.ToString("F2") : "-")})");
            var opp = GameObject.Find("OppositeWindow");
            bool oppExpected = Story.DailyChanges.IsActive("window_light_opposite");
            int fams = 0, applied = 0;
            foreach (var f in FindObjectsByType<Story.FamiliarityProp>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { fams++; if (f.Applied) applied++; }
            Debug.Log($"[SmokeTest]      night {now}: {applied} of {fams} familiar things are different (story changes happen at the station)");
            Check(!oppExpected || (opp != null && opp.activeInHierarchy), "a light is on in the window opposite");
            var fpc = FindFirstObjectByType<FirstPersonController>();
            if (keys != null && fpc != null)
            {
                var k = keys.transform.position;
                fpc.Teleport(new Vector3(k.x + 0.9f, 0.05f, k.z + 0.7f), Quaternion.LookRotation(new Vector3(-0.9f, 0, -0.7f)).eulerAngles.y);
                yield return new WaitForSeconds(0.5f);
                ScreenCapture.CaptureScreenshot(Shot("smoke_night2_keys.png"));
                yield return new WaitForSeconds(0.4f);
            }
            yield return new WaitForSeconds(2f);
            Debug.Log($"[SmokeTest]      inbox after night {now} started: {Phone.PhoneInbox.Log.Count} entries, unread {Phone.PhoneInbox.Unread()}");
        }

        // ------------------------------------------------------------------ polish: title screen, new game, continue

        private IEnumerator MenuTest()
        {
            Check(SceneManager.GetActiveScene().name == "MainMenu" && NightShift.UI.MainMenu.Instance != null, "game starts on the title screen");
            if (NightShift.UI.MainMenu.Instance == null) yield break;
            yield return new WaitForSeconds(3.5f);
            ScreenCapture.CaptureScreenshot(Shot("smoke_menu.png"));
            yield return new WaitForSeconds(0.3f);
            var amb = FindFirstObjectByType<NightShift.UI.MenuAmbience>();
            if (amb != null)
            {
                StartCoroutine(amb.Appear());
                yield return new WaitForSeconds(1.0f);
                Check(Apparitions() == 1, "title screen: she appears under the lamp");
                ScreenCapture.CaptureScreenshot(Shot("smoke_menu_ghost.png"));
                yield return new WaitForSeconds(5f);
            }
            var menu = NightShift.UI.MainMenu.Instance;
            menu.BuildControls(); yield return null;
            Check(menu.Page == "Controls" && menu.PageLines >= NightShift.UI.ControlsPage.RowCount + 4, $"title screen: Controls page lists {NightShift.UI.ControlsPage.RowCount} bindings ({menu.PageLines} lines)");
            ScreenCapture.CaptureScreenshot(Shot("smoke_menu_controls.png"));
            yield return new WaitForSeconds(0.4f);
            menu.BuildCredits(); yield return null;
            Check(menu.Page == "Credits" && menu.PageLines >= 12, $"title screen: Credits page ({menu.PageLines} lines)");
            ScreenCapture.CaptureScreenshot(Shot("smoke_menu_credits.png"));
            yield return new WaitForSeconds(0.4f);
            menu.NewGame();
            if (SaveSystem.SaveManager.HasSave) { yield return null; menu.NewGame(); } // confirm "start over"
            float t = 0;
            while (SceneManager.GetActiveScene().name != "Apartment" && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return null; yield return null;
            Check(SceneManager.GetActiveScene().name == "Apartment" && GameClock.Instance != null && GameClock.Instance.Day == 1,
                $"new game starts in the apartment, night 1, {GameClock.Instance?.TimeString}");
        }

        // ------------------------------------------------------------------ story: chapter card, opening, journal, dialogue

        private IEnumerator StoryTest()
        {
            var flow = Story.StoryFlow.Instance;
            Check(flow != null && Story.StoryFlow.HandlesGreeting, "new game: story flow takes over the greeting");
            float t = 0;
            while (!NightShift.UI.ChapterCard.Showing && t < 5f) { t += Time.unscaledDeltaTime; yield return null; }
            Check(NightShift.UI.ChapterCard.Showing, "chapter card for night 1 appears");
            yield return new WaitForSecondsRealtime(4.5f);
            ScreenCapture.CaptureScreenshot(Shot("smoke_chapter_card.png"));
            t = 0;
            while (!Story.OpeningSequence.Running && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            Check(Story.OpeningSequence.Running, "opening sequence starts after the card");
            yield return new WaitForSecondsRealtime(4.0f);
            var fpc = FindFirstObjectByType<FirstPersonController>();
            Check(fpc != null && fpc.SeatedOffset > 0.3f, "opening: waking up in the armchair");
            ScreenCapture.CaptureScreenshot(Shot("smoke_opening_armchair.png"));
            t = 0;
            while (Story.StoryFlow.InIntro && t < 90f) { t += Time.unscaledDeltaTime; yield return null; }
            Check(!Story.StoryFlow.InIntro && SaveSystem.SaveManager.HasFlag("opening_done") && fpc.SeatedOffset == 0f && fpc.InputEnabled,
                $"opening finished: standing, in control ({t:F0}s)");
            Check(SaveSystem.SaveManager.HasChapter(1), "chapter checkpoint for night 1 saved");
            Check(Phone.PhoneInbox.Has("n1_marco"), "Marco's message arrived during the opening");

            // look out of the window: the title
            fpc.Teleport(new Vector3(3.2f, 0.05f, 5.6f), 0f);
            yield return new WaitForSecondsRealtime(3.5f);
            ScreenCapture.CaptureScreenshot(Shot("smoke_title_window.png"));
            yield return new WaitForSecondsRealtime(0.3f);

            // knowledge is tracked silently; there is no journal / quest screen any more
            Story.Journal.Discover("p_marco");
            Story.Journal.Discover("d_handover1");
            Check(Story.Journal.Has("p_marco") && SaveSystem.SaveManager.HasFlag("journal_p_marco"), "story knowledge is tracked silently (saved flags)");
            Check(NightShift.UI.JournalUI.Instance == null, "no journal / quest UI in the game");

            // dialogue with choices
            NightShift.UI.DialogueUI.AutoChoose = 0;
            NightShift.UI.DialogueUI.AutoAdvance = 0.6f;
            int before = SaveSystem.SaveManager.GetCounter("sandra_trust");
            bool done = false;
            Check(NightShift.UI.DialogueUI.Play("sandra_n1", null, () => done = true), "dialogue starts");
            yield return new WaitForSecondsRealtime(0.4f);
            ScreenCapture.CaptureScreenshot(Shot("smoke_dialogue.png"));
            t = 0;
            while (!done && t < 60f) { t += Time.unscaledDeltaTime; yield return null; }
            Check(done && SaveSystem.SaveManager.HasFlag("talked_sandra_n1") && SaveSystem.SaveManager.GetCounter("sandra_trust") == before + 1 && Story.Journal.Has("p_sandra"),
                $"dialogue: choices set trust ({SaveSystem.SaveManager.GetCounter("sandra_trust")}), flags and journal ({t:F0}s)");
            Check(fpc.InputEnabled, "dialogue: control returns afterwards");
            // from here on the test answers every conversation with the first choice, quickly
            SaveSystem.SaveManager.ClearFlag("talked_sandra_n1");
            SaveSystem.SaveManager.SetCounter("sandra_trust", 0);
            int convs = Story.DialogueDatabase.All.Count;
            int broken = 0;
            foreach (var c in Story.DialogueDatabase.All.Values)
                foreach (var n in c.nodes.Values)
                {
                    if (!string.IsNullOrEmpty(n.next) && !c.nodes.ContainsKey(n.next)) { broken++; Debug.Log($"[SmokeTest]      {c.id}/{n.id}: missing next {n.next}"); }
                    foreach (var ch in n.choices) if (!string.IsNullOrEmpty(ch.next) && !c.nodes.ContainsKey(ch.next)) { broken++; Debug.Log($"[SmokeTest]      {c.id}/{n.id}: missing choice target {ch.next}"); }
                    foreach (var j in n.journal) if (!Story.JournalContent.All.ContainsKey(j)) { broken++; Debug.Log($"[SmokeTest]      {c.id}/{n.id}: unknown journal {j}"); }
                    foreach (var ch in n.choices) if (!string.IsNullOrEmpty(ch.journal) && !Story.JournalContent.All.ContainsKey(ch.journal)) { broken++; Debug.Log($"[SmokeTest]      {c.id}: unknown journal {ch.journal}"); }
                }
            Check(broken == 0, $"dialogue database: {convs} conversations, all links valid");
        }

        private IEnumerator ContinueTest()
        {
            var fpc = FindFirstObjectByType<FirstPersonController>();
            var saved = new Vector3(2.4f, 0.05f, 5.0f);
            if (fpc) fpc.Teleport(saved, 90f);
            yield return null;
            SaveSystem.SaveManager.Save();
            SceneManager.LoadScene("MainMenu");
            yield return null; yield return null;
            yield return new WaitForSeconds(1f);
            Check(NightShift.UI.MainMenu.Instance != null && SaveSystem.SaveManager.HasSave, "back on the title screen with a save");
            NightShift.UI.MainMenu.Instance?.Continue();
            float t = 0;
            while (SceneManager.GetActiveScene().name != "Apartment" && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSeconds(0.5f);
            fpc = FindFirstObjectByType<FirstPersonController>();
            float d = fpc ? Vector3.Distance(fpc.transform.position, saved) : 999f;
            Check(d < 0.5f, $"continue puts you back where you saved ({d:F2} m off)");
        }

        private IEnumerator HomeTest()
        {
            var hd = HorrorDirector.Instance;
            var fpc = FindFirstObjectByType<FirstPersonController>();
            Check(hd != null && Fear.Instance != null, "apartment: director + fear present");
            if (hd == null) yield break;
            // the flat is only where the night starts: no story or horror events at home
            HorrorDirector.Suspended = false;
            if (fpc) fpc.Teleport(new Vector3(1.5f, 0.05f, 2.6f), 195f);
            yield return new WaitForSeconds(8f);
            var tv = FindFirstObjectByType<NightShift.Apartment.Television>();
            Check(!hd.Busy && Apparitions() == 0 && (tv == null || !tv.IsOn) && GameObject.Find("WetFootprints") == null, "apartment: nothing happens at home");
            HorrorDirector.Suspended = true;
            ScreenCapture.CaptureScreenshot(Shot("smoke_home.png"));
            yield return new WaitForSeconds(0.5f);
        }

        private IEnumerator ServeOne(System.Action spawn, string label, bool car)
        {
            spawn();
            float t = 0;
            var reg = CashRegister.Instance;
            while (t < 180f && !(reg.Current != null && reg.Current.AtCounter)) { t += Time.unscaledDeltaTime; yield return null; }
            Check(reg.Current != null && reg.Current.AtCounter, $"{label} reached the counter ({t:F0}s real)");
            if (reg.Current != null) Debug.Log($"[SmokeTest]      basket: {string.Join(", ", reg.Current.Basket.ConvertAll(b => b.ToString()))}");
            var cust = reg.Current;
            var carObj = cust != null ? cust.Car : null;
            Check(reg.DebugServeCurrent(), $"{label} served at the till");
            t = 0;
            while (t < 180f && (cust != null || (car && carObj != null))) { t += Time.unscaledDeltaTime; yield return null; }
            Check(cust == null && (!car || carObj == null), $"{label} left{(car ? " and drove off" : "")} ({t:F0}s real)");
        }

        private IEnumerator Go(string scene, string spawn)
        {
            SpawnPoint.Pending = spawn;
            var op = SceneManager.LoadSceneAsync(scene);
            if (op == null) { Check(false, $"scene {scene} in build"); Application.Quit(1); yield break; }
            while (!op.isDone) yield return null;
            yield return null; yield return null;
        }

        private IEnumerator Measure(string label, float seconds)
        {
            int frames = 0; float t = 0;
            while (t < seconds) { t += Time.unscaledDeltaTime; frames++; yield return null; }
            var p = FindFirstObjectByType<FirstPersonController>();
            Debug.Log($"[SmokeTest] {label}: scene={SceneManager.GetActiveScene().name} player={(p ? p.transform.position.ToString("F1") : "MISSING")} fps={frames / t:F0} lights={FindObjectsByType<Light>(FindObjectsSortMode.None).Length}");
            Check(p != null && p.transform.position.y > -50f, $"{label}: player present and above ground");
        }
    }
}
