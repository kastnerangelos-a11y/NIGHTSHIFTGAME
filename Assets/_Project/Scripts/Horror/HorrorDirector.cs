using System.Collections;
using System.Collections.Generic;
using NightShift.Apartment;
using NightShift.Audio;
using NightShift.Core;
using NightShift.Interaction;
using NightShift.Player;
using NightShift.SaveSystem;
using NightShift.Shift;
using NightShift.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightShift.Horror
{
    /// <summary>
    /// Decides when something happens. Night 1 is scripted against the shift clock (minutes after 22:00);
    /// later nights draw a few events from a pool at seeded times. After clock-out: the walk home and the flat.
    /// One event at a time, each fires once per night (session memory + save flag).
    ///
    /// Night 1:  95 door opens for nobody · 150 footsteps behind you · 185 CAM 4 shows someone in storage ·
    ///           after the raincoat man leaves, he watches from the forecourt · 265 power cut, a girl at the glass ·
    ///           290 knocking at the chained exit · 330 pump 2 display · 400 radio bulletin ·
    ///           walk home: under a street lamp · home: knocking, the TV, wet footprints.
    /// </summary>
    public class HorrorDirector : MonoBehaviour
    {
        public static HorrorDirector Instance { get; private set; }

        private static int stateDay = -1, stateSession = -1;
        private static readonly HashSet<string> fired = new HashSet<string>();
        private static bool raincoatSeen, raincoatGone;
        private static float raincoatGoneAt;
        private static CustomerProfile raincoatLook;

        /// <summary>Stops scheduled events (Trigger still works). Used by the smoke test.</summary>
        public static bool Suspended;

        public bool Busy { get; private set; }
        public string Running { get; private set; }

        private Transform player;
        private Camera cam;
        private Material npcMat;
        private float nextTick, sceneStart;
        private bool isVillage, isApartment;
        private List<(string key, int minute)> randomPlan;
        private List<Light> lamps;

        private int Day => GameClock.Instance != null ? GameClock.Instance.Day : 1;

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Start()
        {
            var fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc) player = fpc.transform;
            cam = Camera.main;
            if (cam) cam.cullingMask &= ~(1 << Apparition.CctvLayer);   // the player never sees the CCTV-only layer
            var scene = SceneManager.GetActiveScene().name;
            isVillage = scene == "Village"; isApartment = scene == "Apartment";
            sceneStart = Time.time;
        }

        private Material NpcMat()
        {
            if (npcMat) return npcMat;
            if (CustomerSpawner.Instance != null && CustomerSpawner.Instance.NpcMaterial) return npcMat = CustomerSpawner.Instance.NpcMaterial;
            npcMat = new Material(Shader.Find("Standard")) { name = "NPCCloth_Runtime", color = Color.white };
            npcMat.SetFloat("_Glossiness", 0.2f);
            return npcMat;
        }

        // ------------------------------------------------------------------ scheduling

        private void Update()
        {
            if (stateDay != Day || stateSession != SaveManager.SessionId) { stateDay = Day; stateSession = SaveManager.SessionId; fired.Clear(); raincoatSeen = raincoatGone = false; raincoatLook = null; randomPlan = null; }
            TrackRaincoat();
            if (Time.time < nextTick || player == null) return;
            nextTick = Time.time + 0.5f;
            if (Busy || Suspended) return;

            // Focused restructure: nothing happens at home or on the road. The Rigiblick is the game.
            if (isApartment || !isVillage) return;

            var shift = ShiftManager.Instance;
            if (shift == null || shift.ClockedOut || !shift.ClockedIn) return;

            float sm = ShiftManager.ShiftMinutes;
            bool inShop = ShopZone.Instance != null && ShopZone.Instance.PlayerInside;
            bool alone = Customer.All.Count == 0;

            // quiet periods: never two events close together
            if (Time.time - lastEventEnd < QuietSeconds) return;
            foreach (var b in NightPlan(Day))
            {
                if (sm < b.minute) continue;
                bool ok = b.where == Where.ShopAlone ? inShop && alone
                        : b.where == Where.NearShop ? NearShop(40f)
                        : b.where == Where.Office ? SecurityMonitor.Instance != null && SecurityMonitor.Instance.Watched(cam)
                        : true;
                if (ok && Fire(b.key)) return;
            }
        }

        private enum Where { ShopAlone, NearShop, Office, Anywhere }
        private struct Beat { public string key; public int minute; public Where where; public Beat(string k, int m, Where w) { key = k; minute = m; where = w; } }

        /// <summary>Real seconds of calm after any event before the next may start.</summary>
        public const float QuietSeconds = 90f;
        private float lastEventEnd = -999f;

        /// <summary>
        /// Each night mirrors Lea's night in December 2019 (Docs/NarrativeDesign.md §5, §7). Minutes after 22:00.
        /// Night 1 is deliberately almost normal: one chime, one wrong date.
        /// </summary>
        private static Beat[] NightPlan(int day)
        {
            switch (day)
            {
                case 1: return new[] { new Beat("door_chime", 240, Where.ShopAlone), new Beat("cctv_date", 400, Where.Office) };
                case 2: return new[] { new Beat("knocking", 240, Where.ShopAlone), new Beat("cctv_date", 300, Where.Office), new Beat("radio", 360, Where.NearShop) };
                case 3: return new[] { new Beat("footsteps", 150, Where.ShopAlone), new Beat("reflection", 215, Where.ShopAlone), new Beat("pump_message", 300, Where.NearShop), new Beat("cctv_date", 330, Where.Office) };
                case 4: return new[] { new Beat("watcher", 90, Where.NearShop), new Beat("cctv_date", 250, Where.Office), new Beat("blackout", 300, Where.ShopAlone) };
                case 5: return new[] { new Beat("cctv_date", 240, Where.Office) };   // 03:14 itself is the EndingDirector's
                default: return new[] { new Beat("footsteps", 120, Where.ShopAlone), new Beat("reflection", 180, Where.ShopAlone), new Beat("cctv_figure", 240, Where.ShopAlone) };
            }
        }

        /// <summary>Lea's date for night n (04.12.2019 on night 1 ... 08.12.2019 on night 5).</summary>
        public static string LeaDate(int day) => $"{Mathf.Clamp(3 + day, 4, 8):00}.12.2019";

        private bool NearShop(float radius)
        {
            var rig = ShopHorrorRig.Instance;
            return rig != null && player != null && Vector3.Distance(rig.W(new Vector3(0, 0, -8f)), player.position) < radius;
        }

        private void TrackRaincoat()
        {
            if (raincoatGone) return;
            bool present = false;
            foreach (var c in Customer.All)
                if (c.Profile != null && c.Profile.longCoat && c.Profile.strange) { present = true; raincoatSeen = true; raincoatLook = c.Profile; }
            if (raincoatSeen && !present) { raincoatGone = true; raincoatGoneAt = Time.time; }
        }

        private bool Fire(string key)
        {
            string flag = $"horror_n{Day}_{key}";
            if (fired.Contains(key) || SaveManager.HasFlag(flag)) { fired.Add(key); return false; }
            fired.Add(key);
            SaveManager.SetFlag(flag);
            StartCoroutine(Run(key, false));
            return true;
        }

        /// <summary>Runs an event now regardless of time and conditions (debugging, smoke test). Returns false if unknown.</summary>
        public bool Trigger(string key)
        {
            var routine = Make(key, true);
            if (routine == null) return false;
            fired.Add(key);
            StartCoroutine(Run(key, true));
            return true;
        }

        private IEnumerator Run(string key, bool forced)
        {
            var routine = Make(key, forced);
            if (routine == null) yield break;
            Busy = true; Running = key;
            float t0 = Time.time;
            Debug.Log($"[Horror] {key} (night {Day}, {GameClock.Instance?.TimeString})");
            yield return routine;
            Debug.Log($"[Horror] {key} done after {Time.time - t0:F1}s");
            lastEventEnd = Time.time;
            if (Running == key) { Busy = false; Running = null; }
        }

        private IEnumerator Make(string key, bool forced)
        {
            switch (key)
            {
                case "cctv_date": return CctvDate(forced);
                case "door_chime": return DoorChime();
                case "footsteps": return Footsteps();
                case "cctv_figure": return CctvFigure(forced);
                case "watcher": return Watcher();
                case "reflection": return Reflection();
                case "blackout": return Blackout();
                case "knocking": return Knocking(forced);
                case "pump_message": return PumpMessage();
                case "radio": return RadioBulletin();
                case "walk_home": return WalkHome(forced);
                case "home": return Home(forced);
            }
            return null;
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Floor below p. Starts the ray only 1 m above p so it stays under ceilings.</summary>
        private Vector3 Ground(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 1f, Vector3.down, out var hit, 12f, ~((1 << Customer.NpcLayer) | (1 << Apparition.CctvLayer)), QueryTriggerInteraction.Ignore))
                return hit.point;
            return p;
        }

        private Quaternion FacePlayer(Vector3 from)
        {
            var d = player.position - from; d.y = 0;
            return d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : Quaternion.identity;
        }

        /// <summary>Puts the girl right behind the player (if there is room), gone the instant she is seen.</summary>
        private Apparition SpawnBehind(float distance, float scare)
        {
            var chest = player.position + Vector3.up * 1.2f;
            var back = -player.forward; back.y = 0; back.Normalize();
            float d = distance;
            if (Physics.Raycast(chest, back, out var hit, distance + 0.4f, ~((1 << Customer.NpcLayer) | (1 << Apparition.CctvLayer)), QueryTriggerInteraction.Ignore))
                d = hit.distance - 0.45f;
            if (d < 0.9f) return null;
            var pos = Ground(player.position + back * d);
            var a = Apparition.Spawn(Apparition.GirlProfile(), pos, FacePlayer(pos), NpcMat(), Apparition.Mode.VanishWhenSeen);
            a.seenSeconds = 0.08f; a.lifetime = 8f; a.scare = scare;
            return a;
        }

        private static void Say(string speaker, string line, float seconds = 4f) => HUD.Subtitle(speaker, line, seconds);

        private bool Near(Vector3 p, float r) => player != null && Vector3.Distance(player.position, p) < r;

        // ------------------------------------------------------------------ shop events

        private IEnumerator CctvDate(bool forced)
        {
            var mon = SecurityMonitor.Instance;
            if (mon == null) yield break;
            // two seconds of a date seven years ago. On the last night, the time too.
            string time = Day >= 5 ? "03:14" : null;
            mon.ShowDate(LeaDate(Day), time, 2.2f);
            Fear.Add(0.08f);
            yield return new WaitForSeconds(2.4f);
            if (!forced) HUD.Notify("The date on the CCTV stamp. For a moment it said 2019.");
            Story.Journal.Discover("i_cctv_date");
            yield return new WaitForSeconds(3f);
        }

        private IEnumerator DoorChime()
        {
            var rig = ShopHorrorRig.Instance;
            if (rig == null || rig.Door == null) yield break;
            rig.Door.ForceOpen(2.4f);
            Fear.Add(0.15f);
            yield return new WaitForSeconds(3.5f);
            if (Customer.All.Count == 0) HUD.Notify("The door opened. Nobody came in.");
            Story.Journal.Discover("i_chime");
            yield return new WaitForSeconds(4f);
        }

        private IEnumerator Footsteps()
        {
            for (int i = 0; i < 6; i++)
            {
                var back = -player.forward; back.y = 0; back.Normalize();
                var pos = player.position + back * (3.2f - i * 0.35f);
                SFX.PlayFar(ProceduralAudio.Footstep(i % 4), pos, 0.6f, 9f, 0.85f);
                Fear.Add(0.04f);
                yield return new WaitForSeconds(0.62f);
            }
            yield return new WaitForSeconds(0.4f);
            Fear.Add(0.1f);
            yield return new WaitForSeconds(6f);
        }

        private IEnumerator CctvFigure(bool forced)
        {
            var rig = ShopHorrorRig.Instance;
            var mon = SecurityMonitor.Instance;
            if (rig == null || mon == null) yield break;
            // standing in storage between the racks, back to the camera
            var pos = rig.W(new Vector3(-3.3f, 0.04f, -16.6f)); // just past the bare bulb, so the camera sees her lit
            var a = Apparition.Spawn(Apparition.GirlProfile(), pos, rig.Rot(180f), NpcMat(), Apparition.Mode.CctvOnly);
            a.facePlayer = false; a.lifetime = 0f; a.scare = 0f;
            foreach (var r in a.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mon.HoldCamera(3, 90f);
            yield return new WaitForSeconds(0.6f);
            if (!forced) HUD.Notify("A burst of static from the office.");

            Transform camLager = mon.Cameras != null && mon.Cameras.Length > 3 ? mon.Cameras[3].transform : null;
            float t = 0f, watched = 0f; bool turned = false;
            while (t < 90f && a != null)
            {
                t += Time.deltaTime;
                if (rig.InStorage(player.position))
                {
                    // walked in: nobody here. Something falls off the top shelf.
                    a.Vanish(false);
                    yield return new WaitForSeconds(0.7f);
                    DropBox(rig);
                    Fear.Scare(0.35f);
                    break;
                }
                bool watching = mon.CurrentCamera == 3 && Near(mon.transform.position, 3f) && cam != null && Apparition.IsVisibleTo(cam, mon.transform.position + Vector3.up * 0.38f, 0.05f);
                if (watching)
                {
                    watched += Time.deltaTime;
                    if (watched > 2.5f && !turned && camLager)
                    {
                        // she turns around and looks up into the camera
                        turned = true;
                        var look = camLager.position - a.transform.position; look.y = 0;
                        var target = Quaternion.LookRotation(look);
                        for (float k = 0; k < 1.6f && a != null; k += Time.deltaTime)
                        {
                            a.transform.rotation = Quaternion.Slerp(a.transform.rotation, target, k / 1.6f);
                            yield return null;
                        }
                        if (a != null) a.Body.head.localRotation = Quaternion.Euler(-28f, 0, 0);
                        Fear.Add(0.2f);
                    }
                    if (turned && watched > 6.5f)
                    {
                        mon.Glitch(1.2f);
                        a.Vanish(false);
                        Fear.Scare(0.3f, true, false);
                        yield return new WaitForSeconds(1.5f);
                        DropBox(rig);
                        break;
                    }
                }
                yield return null;
            }
            if (a != null) a.Vanish(false);
            yield return new WaitForSeconds(5f);
        }

        private void DropBox(ShopHorrorRig rig)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "FallenBox";
            box.transform.position = rig.W(new Vector3(-2.2f, 2.55f, -17.5f));
            box.transform.rotation = rig.Rot(12f);
            box.transform.localScale = new Vector3(0.48f, 0.34f, 0.42f);
            var src = GameObject.Find("StockBoxStatic");
            if (src) box.GetComponent<Renderer>().sharedMaterial = src.GetComponent<Renderer>().sharedMaterial;
            var rb = box.AddComponent<Rigidbody>(); rb.mass = 4f;
            rb.linearVelocity = rig.Shop.forward * 1.6f;
            rb.angularVelocity = Random.insideUnitSphere * 3f;
            SFX.PlayFar(ProceduralAudio.BoxFall(), box.transform.position, 1f, 25f);
        }

        private IEnumerator Watcher()
        {
            var rig = ShopHorrorRig.Instance;
            if (rig == null) yield break;
            var look = raincoatLook ?? new CustomerProfile
            {
                name = "Man in the green raincoat", jacket = new Color(0.16f, 0.18f, 0.14f), pants = new Color(0.12f, 0.12f, 0.12f),
                skin = new Color(0.72f, 0.72f, 0.7f), hood = true, longCoat = true, height = 1.9f, strange = true,
            };
            // at the dark edge of the forecourt, by the road, facing the shop
            var pos = Ground(rig.W(new Vector3(-13.2f, 0.5f, 11.5f)));
            var a = Apparition.Spawn(look, pos, rig.Rot(180f), NpcMat(), Apparition.Mode.VanishWhenSeen);
            a.seenSeconds = 3.5f; a.vanishDistance = 12f; a.lifetime = 150f; a.scare = 0.25f; a.stingOnVanish = false;
            while (a != null) yield return null;
            yield return new WaitForSeconds(4f);
        }

        /// <summary>
        /// The reflection: outside the shop front, where the glass should show the player, somebody with the player's
        /// body and fleece copies every step half a second late - and smiles. It stops copying when looked at for a
        /// while, and is gone when the player comes close to the glass. Scripted movement only (ReflectionMimic).
        /// </summary>
        private IEnumerator Reflection()
        {
            var rig = ShopHorrorRig.Instance;
            var player = FindFirstObjectByType<FirstPersonController>();
            if (rig == null || player == null) yield break;
            var a = SpawnReflection(rig, player.transform, NpcMat());
            if (a == null) yield break;
            var mim = a.GetComponent<ReflectionMimic>();
            var cam = Camera.main;
            float t = 0f, seen = 0f;
            Vector3 glass = rig.W(new Vector3(0, 0, ReflectionGlassZ));
            Vector3 n = rig.Rot(0f) * Vector3.forward;
            while (a != null && t < 40f)
            {
                t += Time.deltaTime;
                float toGlass = Mathf.Abs(Vector3.Dot(player.transform.position - glass, n));
                bool visible = cam != null && Apparition.IsVisibleTo(cam, a.transform.position + Vector3.up * 1.4f, 0.1f);
                if (visible) seen += Time.deltaTime;
                if (seen > 2.5f) mim.frozen = true;                 // it has noticed that you noticed
                if (toGlass < 2.2f || seen > 6f) { a.Vanish(seen > 0.5f); break; }
                yield return null;
            }
            if (a != null) a.Vanish(false);
            yield return new WaitForSeconds(3f);
        }

        public const float ReflectionGlassZ = -7.0f;     // the shop front, in station space

        /// <summary>Creates the reflection figure for the player (also used by the developer tests).</summary>
        public static Apparition SpawnReflection(ShopHorrorRig rig, Transform player, Material mat)
        {
            var look = new CustomerProfile { name = "Reflection", model = "reflection", height = 1.76f };
            Vector3 glass = rig.W(new Vector3(0, 0, ReflectionGlassZ));
            Vector3 n = rig.Rot(0f) * Vector3.forward;
            var a = Apparition.Spawn(look, player.position, player.rotation, mat, Apparition.Mode.Manual);
            a.facePlayer = false; a.lifetime = 60f; a.stingOnVanish = true; a.scare = 0.35f;
            var mim = a.gameObject.AddComponent<ReflectionMimic>();
            mim.player = player; mim.planePoint = glass; mim.planeNormal = n;
            var p = mim.Mirror(player.position);
            if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var hit, 6f, ~((1 << Customer.NpcLayer) | (1 << Apparition.CctvLayer)), QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
            a.transform.SetPositionAndRotation(p, Quaternion.Euler(0, mim.MirrorYaw(player.eulerAngles.y), 0));
            return a;
        }

        private IEnumerator Blackout()
        {
            var rig = ShopHorrorRig.Instance;
            if (rig == null) yield break;
            var center = rig.W(new Vector3(0, 2.5f, -11f));
            rig.Door.Locked = true;
            SFX.PlayFar(ProceduralAudio.PowerDown(), center, 1f, 30f);
            rig.SetPower(false);
            Fear.Add(0.25f);

            // she stands outside the front glass, lit by the canopy
            var pos = rig.W(new Vector3(-3.0f, 0f, -5.3f));
            var girl = Apparition.Spawn(Apparition.GirlProfile(), pos, rig.Rot(180f), NpcMat(), Apparition.Mode.Manual);
            girl.lifetime = 0f; girl.scare = 0f;
            yield return new WaitForSeconds(2.5f);
            SFX.PlayFar(ProceduralAudio.GlassTap(), rig.W(new Vector3(-3.0f, 1.4f, -6.95f)), 0.9f, 20f);
            yield return new WaitForSeconds(4.5f);

            // lights stutter back. In the first flash she is right against the glass.
            if (girl != null) girl.transform.position = rig.W(new Vector3(-3.0f, 0f, -6.65f));
            rig.SetPower(true);
            SFX.PlayFar(ProceduralAudio.PowerUp(), center, 0.9f, 30f);
            bool seenClose = cam != null && girl != null && Apparition.IsVisibleTo(cam, girl.transform.position + Vector3.up * 1.4f, 0.05f);
            Fear.Scare(seenClose ? 0.5f : 0.3f, true, seenClose);
            yield return new WaitForSeconds(0.12f);
            rig.SetPower(false);
            if (girl != null) girl.Vanish(false);
            yield return new WaitForSeconds(0.35f);
            for (int i = 0; i < 3; i++)
            {
                rig.SetPower(true); yield return new WaitForSeconds(Random.Range(0.05f, 0.14f));
                rig.SetPower(false); yield return new WaitForSeconds(Random.Range(0.08f, 0.25f));
            }
            rig.SetPower(true);
            SFX.PlayFar(ProceduralAudio.PowerUp(), center, 0.7f, 30f);
            rig.Door.Locked = false;
            yield return new WaitForSeconds(5f);
        }

        private IEnumerator Knocking(bool forced)
        {
            var rig = ShopHorrorRig.Instance;
            if (rig == null) yield break;
            string[] lines =
            {
                "Hallo...?",
                "Machsch bitte uf? Es isch so chalt dusse.",
                "Ich weiss, dass du do bisch. Ich ha di gseh.",
                "Bitte. Nur churz.",
                "Wieso machsch nöd uf?",
            };
            var outside = rig.ExitDoorOutside;
            var inside = rig.ExitDoorInside;
            Debug.Log($"[Horror] knocking: player {Vector3.Distance(player.position, inside):F1} m from the exit door");
            int knocks = 0;
            float t = 0f;
            while (t < 75f)
            {
                if (Near(inside, 2.4f))
                {
                    // you came to the door: it stops. Silence. Then, very close to the steel:
                    yield return new WaitForSeconds(2f);
                    SFX.PlayFar(ProceduralAudio.Whisper(), outside, 0.8f, 8f, 0.9f);
                    Say("???", "Du hesch mi gseh.", 4f);
                    Fear.Scare(0.3f, true, false);
                    break;
                }
                if (t >= knocks * 4.5f)
                {
                    SFX.PlayFar(ProceduralAudio.Knock(), outside, 0.6f + Mathf.Min(0.4f, knocks * 0.06f), 30f, knocks % 2 == 0 ? 1f : 0.92f);
                    if (knocks % 2 == 1 && knocks / 2 < lines.Length)
                    {
                        SFX.PlayFar(ProceduralAudio.Whisper(), outside, 0.45f, 12f);
                        if (Near(inside, 18f)) Say("??? (behind the emergency exit)", lines[knocks / 2], 4f);
                    }
                    if (knocks == 0 && !forced) HUD.Notify("Knocking. From the back of the shop.");
                    Fear.Add(0.05f);
                    knocks++;
                }
                t += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(4f);
        }

        private IEnumerator PumpMessage()
        {
            var pd = PumpDisplay.Find(2);
            if (pd == null) yield break;
            pd.Message("HILF MIR", 22f);
            Fear.Add(0.1f);
            Story.Journal.Discover("i_pump");
            yield return new WaitForSeconds(22f);
            pd.Message("03:14", 6f);
            yield return new WaitForSeconds(1.2f);
            Apparition.WhisperBehind(player, 0.5f);
            yield return new WaitForSeconds(8f);
        }

        private IEnumerator RadioBulletin()
        {
            var radio = Radio.Instance;
            if (radio == null) yield break;
            // a bulletin from Monday, 9 December 2019. Nobody at the station knows why it is on air.
            radio.Broadcast(new[]
            {
                "Radio Rigi. D Nachrichte, am vieri.",
                "D Kantonspolizei Schwyz suecht e nüünzähjährigi Frau us Merlischache.",
                "Sie isch i de Nacht uf hüt, de achti Dezämber, zletscht bi de Tankstell Rigiblick gseh worde.",
                "Sie treit en graue Hoodie und isch möglicherwiis barfuess unterwägs.",
                "Hiiwiis nimmt jede Polizeiposte entgege. ... S Wätter: Räge, bis am Morge.",
            });
            while (radio.Broadcasting) yield return null;
            Fear.Add(0.15f);
            Story.Journal.Discover("i_radio");
            yield return new WaitForSeconds(3f);
        }

        // ------------------------------------------------------------------ after the shift

        private float walkHomeStart = -1f;

        private void WalkHomeTick()
        {
            // "longer_walk" nights: your legs are heavy and the road doesn't end. 20 % slower, and it notices.
            bool longer = Story.DailyChanges.IsActive("longer_walk") && !NearShop(45f);
            var fpc = player.GetComponent<Player.FirstPersonController>();
            if (fpc) fpc.SpeedMultiplier = longer ? 0.8f : 1f;
            if (longer)
            {
                if (walkHomeStart < 0f) walkHomeStart = Time.time;
                string flag = $"longer_walk_noticed_d{Day}";
                if (Time.time - walkHomeStart > 95f && !SaveManager.HasFlag(flag))
                {
                    SaveManager.SetFlag(flag);
                    HUD.Notify("You have been walking for a long time. The Rigiblick sign is still right behind you.");
                    Fear.Add(0.08f);
                }
            }
            if (NearShop(70f)) return;
            if (fired.Contains("walk_home") || SaveManager.HasFlag($"horror_n{Day}_walk_home")) return;
            if (FindLampAhead(30f, 50f, 30f) == null) return;  // keep looking until a lamp lines up ahead
            Fire("walk_home");
        }

        private Light FindLampAhead(float minD, float maxD, float maxAngle)
        {
            if (lamps == null)
            {
                lamps = new List<Light>();
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.name == "Light" && l.transform.parent != null && l.transform.parent.name == "StreetLamp") lamps.Add(l);
            }
            Light best = null; float bestScore = float.MaxValue;
            foreach (var l in lamps)
            {
                if (l == null || !l.enabled) continue;
                var d = l.transform.position - player.position; float h = d.y; d.y = 0;
                float dist = d.magnitude;
                if (dist < minD || dist > maxD) continue;
                float ang = Vector3.Angle(player.forward, d);
                if (ang > maxAngle) continue;
                var foot = Ground(l.transform.position + Vector3.down * 1.5f);
                if (cam != null && maxAngle < 90f && !Apparition.IsVisibleTo(cam, foot + Vector3.up * 1.3f, 0.05f)) continue;
                float score = ang + Mathf.Abs(dist - 40f) * 0.5f;
                if (score < bestScore) { bestScore = score; best = l; }
            }
            return best;
        }

        private IEnumerator WalkHome(bool forced)
        {
            var lamp = forced ? (FindLampAhead(25f, 55f, 180f) ?? FindLampAhead(5f, 400f, 180f)) : FindLampAhead(30f, 50f, 30f);
            if (lamp == null) yield break;
            var pos = Ground(lamp.transform.position + Vector3.down * 1.5f);
            var girl = Apparition.Spawn(Apparition.GirlProfile(), pos, FacePlayer(pos), NpcMat(), Apparition.Mode.Manual);
            girl.lifetime = 0f; girl.scare = 0f;
            Renderer head = null;
            foreach (var r in lamp.transform.parent.GetComponentsInChildren<Renderer>()) if (r.name == "Head") head = r;
            var flicker = lamp.GetComponent<FlickerLight>();

            float t = 0f, seen = 0f; bool noticed = false;
            while (t < 120f)
            {
                t += Time.deltaTime;
                bool visible = cam != null && Apparition.IsVisibleTo(cam, girl.transform.position + Vector3.up * 1.3f, 0.08f);
                if (visible) { seen += Time.deltaTime; if (!noticed) { noticed = true; Fear.Add(0.25f); } }
                if (seen > 4f || Near(girl.transform.position, 22f)) break;
                yield return null;
            }
            if (!noticed && t >= 120f) { girl.Vanish(false); yield break; }

            // the lamp dies, and with it, her
            if (flicker) flicker.enabled = false;
            var off = new MaterialPropertyBlock(); off.SetColor("_EmissionColor", Color.black);
            for (int i = 0; i < 4; i++)
            {
                lamp.enabled = false; if (head) head.SetPropertyBlock(off);
                yield return new WaitForSeconds(Random.Range(0.06f, 0.16f));
                lamp.enabled = true; if (head) head.SetPropertyBlock(new MaterialPropertyBlock());
                yield return new WaitForSeconds(Random.Range(0.05f, 0.2f));
            }
            lamp.enabled = false; if (head) head.SetPropertyBlock(off);
            SFX.PlayFar(ProceduralAudio.PowerDown(), lamp.transform.position, 0.6f, 60f, 1.6f);
            girl.Vanish(false);
            Fear.Scare(0.35f, true, false);
            yield return new WaitForSeconds(3f);
            lamp.enabled = true; if (head) head.SetPropertyBlock(new MaterialPropertyBlock());
            if (flicker) flicker.enabled = true;
            yield return new WaitForSeconds(5f);
            HUD.Notify("Nobody under the lamp. Just the rain.");
        }

        private void ApartmentTick()
        {
            if (Time.time - sceneStart < 20f) return;
            if (!SaveManager.HasFlag($"night{Day}_clockout")) return;
            Fire("home");
        }

        private IEnumerator Home(bool forced)
        {
            float speed = forced ? 0.25f : 1f;
            var door = GameObject.Find("FrontDoor");
            Vector3 doorPos = door ? door.transform.position : new Vector3(0.8f, 1f, 0f);
            Vector3 outside = doorPos + new Vector3(0, 0, -0.5f); // front door is on the south wall, the hallway is -Z

            SFX.PlayFar(ProceduralAudio.Knock(), outside, 0.8f, 20f);
            Fear.Scare(0.2f, false, false);
            yield return new WaitForSeconds(6f * speed);
            SFX.PlayFar(ProceduralAudio.Knock(), outside, 1f, 20f, 0.95f);
            yield return new WaitForSeconds(1.4f * speed);
            SFX.PlayFar(ProceduralAudio.Whisper(), outside, 0.4f, 6f);

            // wait for the player to go to the door (or give up after a while)
            float t = 0f;
            while (t < 30f * speed && !Near(doorPos, 1.8f)) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(4f * speed);

            var tv = FindFirstObjectByType<Television>();
            if (tv) { tv.TurnOnByItself(); Fear.Scare(0.3f, true, true); }
            yield return new WaitForSeconds(2f * speed);
            SpawnFootprints(doorPos);
            yield return new WaitForSeconds(10f * speed);
            if (!NightShift.Phone.MessageDirector.Send("n1_unknown_home"))
                HUD.Notify("Your phone buzzes. Unknown number.");
        }

        private void SpawnFootprints(Vector3 doorPos)
        {
            var mat = new Material(Shader.Find("Standard")) { name = "WetFootprint", color = new Color(0.03f, 0.035f, 0.04f, 1f) };
            mat.SetFloat("_Glossiness", 0.95f);
            var root = new GameObject("WetFootprints").transform;
            for (int i = 0; i < 6; i++)
            {
                bool left = i % 2 == 0;
                var p = new Vector3(doorPos.x + (left ? -0.08f : 0.08f), 0.004f, 0.35f + i * 0.42f);
                var f = GameObject.CreatePrimitive(PrimitiveType.Cube);
                f.name = "Footprint"; f.transform.SetParent(root, false);
                f.transform.position = Ground(p + Vector3.up * 0.3f) + Vector3.up * 0.003f;
                f.transform.localScale = new Vector3(0.075f, 0.004f, 0.16f);
                f.transform.rotation = Quaternion.Euler(0, left ? -4f : 4f, 0);
                f.GetComponent<Renderer>().sharedMaterial = mat;
                if (i == 5)
                {
                    var ex = f.AddComponent<ExamineInteractable>();
                    ex.Configure("footprint", "Look at",
                        "A wet footprint. Bare, and small. Too small to be yours. They come in from the front door and stop here, in the middle of the room. None lead back out.");
                }
            }
        }
    }
}
