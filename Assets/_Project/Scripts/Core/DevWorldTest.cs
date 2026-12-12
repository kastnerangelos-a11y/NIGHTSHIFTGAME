using System.Collections;
using System.Collections.Generic;
using System.IO;
using NightShift.Audio;
using NightShift.Characters;
using NightShift.Horror;
using NightShift.Interaction;
using NightShift.Player;
using NightShift.Shift;
using NightShift.Story;
using NightShift.Weather;
using NightShift.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace NightShift.Core
{
    /// <summary>
    /// Gameplay test of weather, navigation and animation, only active when the player is started with -nsWorldTest.
    /// Unlike the smoke test it measures: rain drops counted inside every room, people watched every frame for leaving
    /// the navmesh, standing inside solid things, crossing closed doors, jumping, snapping round or sliding their feet.
    /// Writes numbers to the log, screenshots and frame sequences to &lt;build&gt;/worldtest.
    /// </summary>
    public class DevWorldTest : MonoBehaviour
    {
        private int failures;
        private string outDir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (!System.Environment.CommandLine.Contains("-nsWorldTest")) return;
            Application.runInBackground = true;
            FirstPersonController.AutomatedRun = true;
            var go = new GameObject("DevWorldTest");
            DontDestroyOnLoad(go);
            go.AddComponent<DevWorldTest>();
        }

        private void Check(bool ok, string what)
        {
            if (!ok) failures++;
            Debug.Log($"[WorldTest] {(ok ? "OK  " : "FAIL")} {what}");
        }
        private static void Note(string what) => Debug.Log("[WorldTest]      " + what);
        private string Shot(string name) => Path.Combine(outDir, name);

        private IEnumerator Go(string scene, string spawn)
        {
            SpawnPoint.Pending = spawn;
            var op = SceneManager.LoadSceneAsync(scene);
            while (op != null && !op.isDone) yield return null;
            yield return null; yield return null;
            Time.timeScale = 1f;
        }

        private IEnumerator Start()
        {
            outDir = Path.Combine(Application.dataPath, "..", "worldtest");
            Directory.CreateDirectory(outDir);
            HorrorDirector.Suspended = true;
            NightShift.UI.DialogueUI.AutoChoose = 0;
            NightShift.UI.DialogueUI.AutoAdvance = 0.3f;
            yield return new WaitForSeconds(3f);
            var menu = NightShift.UI.MainMenu.Instance;
            if (menu != null)
            {
                menu.NewGame();
                if (SaveSystem.SaveManager.HasSave) { yield return null; menu.NewGame(); }
                float t = 0;
                while (SceneManager.GetActiveScene().name != "Apartment" && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            }
            yield return new WaitForSecondsRealtime(8f);
            Time.timeScale = 1f;
            NightShift.UI.HUD.CloseReaderIfOpen();
            string cl = System.Environment.CommandLine;
            bool all = !cl.Contains("-wtOnly");
            if (all || cl.Contains("-wtOnly weather")) yield return ApartmentWeather();
            yield return Go("Village", "ShopOffice");
            yield return new WaitForSecondsRealtime(3f);
            NightShift.UI.HUD.CloseReaderIfOpen();
            if (all || cl.Contains("-wtOnly weather")) yield return ShopWeather();
            if (all || cl.Contains("-wtOnly anim")) yield return Showcase();
            if (all || cl.Contains("-wtOnly nav")) yield return Navigation();
            Debug.Log(failures == 0 ? "[WorldTest] PASS" : $"[WorldTest] FAILED ({failures})");
            Application.Quit(failures == 0 ? 0 : 1);
        }

        // ================================================================== weather

        private static readonly ParticleSystem.Particle[] buf = new ParticleSystem.Particle[20000];

        private static IEnumerable<ParticleSystem> RainSystems()
        {
            foreach (var ps in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                if (ps.name.StartsWith("Rain") || ps.name.Contains("Runoff")) yield return ps;
        }

        /// <summary>How many live rain particles (drops, splashes, runoff) are inside the test volume right now.</summary>
        private static int Census(System.Func<Vector3, bool> inside, out int total)
        {
            int n = 0; total = 0;
            foreach (var ps in RainSystems())
            {
                int c = ps.GetParticles(buf);
                bool world = ps.main.simulationSpace == ParticleSystemSimulationSpace.World;
                total += c;
                for (int i = 0; i < c; i++)
                {
                    var p = world ? buf[i].position : ps.transform.TransformPoint(buf[i].position);
                    if (inside(p)) n++;
                }
            }
            return n;
        }

        private struct Tally { public float mean; public int max, total; }

        private IEnumerator Sample(System.Func<Vector3, bool> inside, float seconds, System.Action<Tally> done)
        {
            int samples = 0, sum = 0, max = 0, tot = 0;
            for (float t = 0; t < seconds; t += 0.1f)
            {
                int c = Census(inside, out int total);
                sum += c; max = Mathf.Max(max, c); tot = Mathf.Max(tot, total); samples++;
                yield return new WaitForSeconds(0.1f);
            }
            done(new Tally { mean = sum / (float)Mathf.Max(1, samples), max = max, total = tot });
        }

        private static void SetRainCollision(bool on)
        {
            foreach (var ps in RainSystems()) { var c = ps.collision; c.enabled = on; }
        }

        private IEnumerator ApartmentWeather()
        {
            var fpc = FindFirstObjectByType<FirstPersonController>();
            Check(fpc != null && SceneManager.GetActiveScene().name == "Apartment", "apartment loaded");
            if (fpc == null) yield break;
            var spots = new List<(string, Vector3, float)>();
            foreach (var sp in FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None)) spots.Add((sp.id, sp.transform.position, sp.transform.eulerAngles.y));
            Tally tally = default;
            foreach (var (id, pos, yaw) in spots)
            {
                fpc.Teleport(pos + Vector3.up * 0.05f, yaw);
                yield return new WaitForSeconds(1.5f);
                var centre = pos;
                bool roofed = Shelter.Covered(centre + Vector3.up * 1.6f);
                // every drop within 6 m of the player that has a roof over it and walls round it is a drop inside the flat
                Vector3 offender = default; bool haveOffender = false;
                System.Func<Vector3, bool> inside = p =>
                {
                    // the flat lies behind its window wall (glass at z = 7, see ApartmentBuilder); beyond it is the street
                    bool isIn = p.z < 6.9f && (p - centre).sqrMagnitude < 36f && p.y < centre.y + 2.6f && Shelter.Indoors(new Vector3(p.x, Mathf.Max(p.y, centre.y + 0.3f), p.z));
                    if (isIn && !haveOffender) { haveOffender = true; offender = p; }
                    return isIn;
                };
                yield return Sample(inside, 2.5f, r => tally = r);
                if (haveOffender) Note($"apartment '{id}': a drop inside at {offender:F2}");
                Check(roofed && tally.max == 0, $"apartment '{id}': rain drops inside the flat: max {tally.max}, mean {tally.mean:F1} (roof over the player: {roofed}); {tally.total} drops alive outside");
            }
            Check(tally.total > 50, $"apartment: it is raining outside the window ({tally.total} drops alive)");
            fpc.Teleport(new Vector3(3.2f, 0.05f, 4.6f), 0f);
            yield return new WaitForSeconds(1.2f);
            ScreenCapture.CaptureScreenshot(Shot("apartment_window_rain.png"));
            yield return new WaitForSeconds(0.5f);
        }

        private IEnumerator ShopWeather()
        {
            var rig = ShopHorrorRig.Instance;
            var fpc = FindFirstObjectByType<FirstPersonController>();
            var scape = Soundscape.Instance;
            Check(rig != null && fpc != null && RainFollower.Instance != null, "shop: rig, player and rain present");
            if (rig == null || fpc == null) yield break;
            if (RainFollower.Instance) RainFollower.Instance.SetIntensity(1.4f);      // a proper shower for the test
            float yaw = rig.Shop.eulerAngles.y;
            System.Func<Vector3, bool> Box(float x0, float x1, float z0, float z1, float y0, float y1) => p =>
            {
                var l = rig.L(p); return l.x > x0 && l.x < x1 && l.z > z0 && l.z < z1 && l.y > y0 && l.y < y1;
            };
            // rooms of the Rigiblick, shop-local (see VillageBackOfHouse.cs for the plan)
            var rooms = new (string name, Vector3 stand, float face, System.Func<Vector3, bool> vol)[]
            {
                ("sales floor", new Vector3(0f, 0.1f, -10.5f), 0f, Box(-7.9f, 7.9f, -13.9f, -7.0f, 0.05f, 2.9f)),
                ("till", new Vector3(5.6f, 0.1f, -12.3f), 0f, Box(3.5f, 7.9f, -13.9f, -10.5f, 0.05f, 2.9f)),
                ("stockroom", new Vector3(-4f, 0.1f, -16.2f), 0f, Box(-7.9f, -0.6f, -17.9f, -14.2f, 0.05f, 2.9f)),
                ("corridor", new Vector3(3f, 0.1f, -14.85f), 90f, Box(-0.4f, 7.9f, -15.5f, -14.2f, 0.05f, 2.9f)),
                ("WC", new Vector3(2.7f, 0.1f, -16.9f), 0f, Box(1.8f, 3.55f, -17.9f, -15.75f, 0.05f, 2.9f)),
                ("office", new Vector3(5.8f, 0.1f, -16.9f), 0f, Box(3.8f, 7.9f, -17.9f, -15.75f, 0.05f, 2.9f)),
                ("under the canopy", new Vector3(1.5f, 0.1f, 2.5f), 180f, Box(-7f, 7f, -1f, 7f, 0.0f, 4.4f)),
            };
            var open = Box(10.5f, 17f, -2f, 8f, 0f, 5f);            // open forecourt beside the canopy: the control, must be wet
            Tally tally = default, ctl = default;

            // --- before: the old behaviour (drops that do not collide with anything), reproduced by switching the collision off
            SetRainCollision(false);
            fpc.Teleport(rig.W(new Vector3(0f, 0.1f, -10.5f)), yaw);
            yield return new WaitForSeconds(3.5f);
            ScreenCapture.CaptureScreenshot(Shot("before_shop_inside.png"));
            yield return new WaitForSeconds(0.4f);
            foreach (var room in rooms)
            {
                fpc.Teleport(rig.W(room.stand), yaw + room.face);
                yield return new WaitForSeconds(2.6f);
                yield return Sample(room.vol, 2f, r => tally = r);
                Note($"BEFORE (no rain collision) {room.name}: drops in the room mean {tally.mean:F0}, max {tally.max}");
                if (room.name == "under the canopy") { ScreenCapture.CaptureScreenshot(Shot("before_canopy.png")); yield return new WaitForSeconds(0.4f); }
            }
            SetRainCollision(true);
            yield return new WaitForSeconds(3.5f);

            // --- after: the game as built
            foreach (var room in rooms)
            {
                fpc.Teleport(rig.W(room.stand), yaw + room.face);
                yield return new WaitForSeconds(2.8f);
                yield return Sample(room.vol, 3f, r => tally = r);
                bool roofed = Shelter.Covered(fpc.transform.position + Vector3.up * 1.6f, out float roofY);
                float walls = Shelter.Enclosure(fpc.transform.position + Vector3.up * 1.6f);
                float ind = scape ? scape.Indoors : -1f, cov = scape ? scape.Covered : -1f;
                Check(tally.max == 0, $"{room.name}: rain drops in the room: max {tally.max}, mean {tally.mean:F2} over 3 s ({tally.total} alive in the world)");
                bool canopy = room.name == "under the canopy";
                Check(roofed, $"{room.name}: roof detected over the player (at {roofY - fpc.transform.position.y:F1} m), walls {walls:P0}");
                if (scape) Check(canopy ? (cov > 0.8f && ind < 0.5f) : ind > 0.85f, $"{room.name}: soundscape indoors {ind:F2}, covered {cov:F2}");
                if (room.name == "sales floor") { fpc.Teleport(rig.W(new Vector3(0f, 0.1f, -11.5f)), yaw); yield return new WaitForSeconds(1.5f); ScreenCapture.CaptureScreenshot(Shot("after_shop_inside.png")); yield return new WaitForSeconds(0.4f); }
                if (canopy) { ScreenCapture.CaptureScreenshot(Shot("after_canopy.png")); yield return new WaitForSeconds(0.4f); }
            }
            // rain still falls outside while you stand inside, and you can see it
            fpc.Teleport(rig.W(new Vector3(0f, 0.1f, -9.0f)), yaw);
            yield return new WaitForSeconds(3f);
            yield return Sample(p => { var l = rig.L(p); return (l.z > -6.5f || Mathf.Abs(l.x) > 8.6f) && l.y < 6f && !Shelter.Covered(p); }, 2f, r => ctl = r);
            Check(ctl.mean > 100, $"standing inside the shop: rain falling outside, in the open: mean {ctl.mean:F0} drops");
            int seen = 0; var cam = Camera.main;
            if (cam)
            {
                var planes = GeometryUtility.CalculateFrustumPlanes(cam);
                var eye = cam.transform.position;
                Census(p =>
                {
                    if (!GeometryUtility.TestPlanesAABB(planes, new Bounds(p, Vector3.one * 0.05f))) return false;
                    foreach (var h in Physics.RaycastAll(eye, p - eye, (p - eye).magnitude, Shelter.SolidMask, QueryTriggerInteraction.Ignore))
                        if (!h.collider.name.Contains("Glass")) return false;
                    seen++; return true;
                }, out _);
            }
            Check(seen > 20, $"standing inside the shop, looking at the door: {seen} rain particles in view through the glass");
            ScreenCapture.CaptureScreenshot(Shot("after_shop_looking_out.png"));
            yield return new WaitForSeconds(0.4f);
            yield return Record("rain_from_inside", 5f, null);

            // outside in the open: wet, and the sound is the outdoor one
            fpc.Teleport(rig.W(new Vector3(13.5f, 0.2f, 3f)), yaw - 90f);
            yield return new WaitForSeconds(3.5f);
            yield return Sample(open, 2.5f, r => ctl = r);
            Check(ctl.mean > 30, $"open forecourt beside the canopy: mean {ctl.mean:F0} drops in a 6.5 x 10 m patch (control: the census sees rain)");
            if (scape) Check(scape.Indoors < 0.1f && scape.Covered < 0.1f, $"open forecourt: soundscape indoors {scape.Indoors:F2}, covered {scape.Covered:F2}");
            ScreenCapture.CaptureScreenshot(Shot("after_open_forecourt.png"));
            yield return new WaitForSeconds(0.4f);
            yield return Record("rain_canopy_edge", 5f, null);

            // walking in through the door: the indoor mix fades in, it does not jump
            if (scape)
            {
                fpc.Teleport(rig.W(new Vector3(0f, 0.1f, 12f)), yaw + 180f);
                yield return new WaitForSeconds(2.5f);
                float worstStep = 0f, last = scape.Indoors, lastC = scape.Covered; string trace = "";
                var pts = new[] { new Vector3(0, 0.1f, 9f), new Vector3(1.5f, 0.1f, 4f), new Vector3(1.2f, 0.1f, -2f), new Vector3(0, 0.1f, -5.5f), new Vector3(0, 0.1f, -8.5f), new Vector3(0, 0.1f, -11f) };
                foreach (var lp in pts)
                {
                    var target = rig.W(lp); float t = 0;
                    while (t < 12f)
                    {
                        var to = target - fpc.transform.position; to.y = 0;
                        if (to.magnitude < 0.3f) break;
                        fpc.ScriptedWish = to.normalized;
                        t += Time.deltaTime;
                        worstStep = Mathf.Max(worstStep, Mathf.Abs(scape.Indoors - last), Mathf.Abs(scape.Covered - lastC));
                        last = scape.Indoors; lastC = scape.Covered;
                        yield return null;
                    }
                    trace += $" z{lp.z:F0}:in{scape.Indoors:F2}/cov{scape.Covered:F2}";
                }
                fpc.ScriptedWish = null;
                yield return new WaitForSeconds(1.5f);
                Check(worstStep < 0.08f && scape.Indoors > 0.85f, $"walking from the road into the shop: largest change of the indoor/covered mix in one frame {worstStep:F3};{trace}");
            }
            if (RainFollower.Instance) RainFollower.Instance.SetIntensity(1f);
        }

        // ================================================================== recording

        private IEnumerator Record(string name, float seconds, System.Action perFrame)
        {
            string dir = Path.Combine(outDir, "rec_" + name);
            Directory.CreateDirectory(dir);
            float scale = Time.timeScale;
            Time.timeScale = 1f;
            Time.captureFramerate = 30;
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            int n = Mathf.RoundToInt(seconds * 30);
            for (int i = 0; i < n; i++)
            {
                perFrame?.Invoke();
                // a minimised window renders no frames: the end of the frame then never comes. Do not wait for ever.
                grabbed = false;
                var grab = StartCoroutine(Grab(tex, Path.Combine(dir, $"f_{i:0000}.jpg")));
                float since = Time.realtimeSinceStartup;
                while (!grabbed && Time.realtimeSinceStartup - since < 5f) yield return null;
                if (!grabbed)
                {
                    StopCoroutine(grab); n = i;
                    Note($"recording {name} stopped after {i} frames: the window is not drawing (minimised?)");
                    break;
                }
            }
            Destroy(tex);
            Time.captureFramerate = 0;
            Time.timeScale = scale;
            Note($"recorded {n} frames -> worldtest/rec_{name}");
        }

        private bool grabbed;
        private IEnumerator Grab(Texture2D tex, string file)
        {
            yield return new WaitForEndOfFrame();
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            File.WriteAllBytes(file, tex.EncodeToJPG(88));
            grabbed = true;
        }

        // ================================================================== people

        private class Track
        {
            public string name; public Vector3 lastPos; public float lastYaw; public bool has;
            public float maxTurn, maxJump, travelled, slide, plantedTime, walkTime, standSlide, standTime, steps;
            public Animator anim; public NpcAnimator na; public Transform[] feet; public Vector3[] footLast = new Vector3[2]; public bool[] planted = new bool[2];
            public float[] footMin = { 99f, 99f };
            public int standNotes; public float allStillT, allCreep, standSteps; public float[] restH = { 9f, 9f }; public Renderer rend; public float seenWalk, support, worstSupport, supportWin, supportWinT, steadyT, stillT, creep;
            public int offMesh, inSolid, throughDoor, throughPlayer, snapTurns;
            public float minPlayer = 99f; public bool reachedCounter, wasInShop, customer; public string stages = "";
        }

        private readonly Dictionary<NpcMover, Track> tracks = new Dictionary<NpcMover, Track>();
        private readonly List<Track> finished = new List<Track>();
        private bool monitoring; private float minPair = 99f; private int maxQueue; private Transform playerT;
        private readonly Collider[] hits = new Collider[16];
        private System.Text.StringBuilder trace; private NpcMover traceMover; private Vector3 traceOrigin, traceDir;

        private void LateUpdate()
        {
            if (!monitoring) return;
            float dt = Time.deltaTime; if (dt < 1e-5f) return;
            maxQueue = Mathf.Max(maxQueue, Customer.QueueLength);
            var all = NpcMover.All;
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i]; if (m == null || m.Agent == null) continue;
                if (!tracks.TryGetValue(m, out var tr))
                {
                    tr = tracks[m] = new Track { name = m.name };
                    tr.anim = m.GetComponentInChildren<Animator>(); tr.na = m.GetComponentInChildren<NpcAnimator>();
                    if (tr.anim && tr.anim.isHuman) tr.feet = new[] { tr.anim.GetBoneTransform(HumanBodyBones.LeftFoot), tr.anim.GetBoneTransform(HumanBodyBones.RightFoot) };
                    tr.rend = m.GetComponentInChildren<SkinnedMeshRenderer>();
                    var captured = tr;
                    if (tr.na) tr.na.Footstep += () => captured.steps++;
                }
                var pos = m.transform.position; float yaw = m.transform.eulerAngles.y;
                float speed = m.Agent.velocity.magnitude;
                if (tr.has)
                {
                    float step = Vector3.ProjectOnPlane(pos - tr.lastPos, Vector3.up).magnitude;
                    tr.travelled += step;
                    if (step > Mathf.Max(0.25f, 3.5f * dt)) tr.maxJump = Mathf.Max(tr.maxJump, step);
                    float dy = Mathf.Abs(Mathf.DeltaAngle(tr.lastYaw, yaw));
                    tr.maxTurn = Mathf.Max(tr.maxTurn, dy / dt);
                    if (dy > 40f) tr.snapTurns++;
                }
                // on the navmesh
                if (!m.Agent.isOnNavMesh || !NavMesh.SamplePosition(pos, out _, 0.35f, NavMesh.AllAreas)) tr.offMesh++;
                // inside something solid (walls, shelves, counters, pumps, cars, closed door leaves)
                int n = Physics.OverlapCapsuleNonAlloc(pos + Vector3.up * 0.45f, pos + Vector3.up * 1.45f, 0.12f, hits, Shelter.SolidMask, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < n; k++)
                {
                    var c = hits[k];
                    if (c is TerrainCollider || c is CharacterController) continue;
                    tr.inSolid++; if (tr.inSolid == 1) Note($"{tr.name} overlaps '{c.name}' at {pos:F2}");
                    break;
                }
                // through a door that is not open
                foreach (var d in AutoDoor.All)
                {
                    var l = d.transform.InverseTransformPoint(pos);
                    if (Mathf.Abs(l.z) < 0.12f && Mathf.Abs(l.x) < 1.1f && d.Open01 < 0.45f) tr.throughDoor++;
                }
                foreach (var d in Door.All)
                    if (d.OpenAmount < 0.45f && d.ClosedBounds.Contains(new Vector3(pos.x, d.ClosedBounds.center.y, pos.z))) tr.throughDoor++;
                // through the player
                if (playerT)
                {
                    float pd = Vector3.ProjectOnPlane(pos - playerT.position, Vector3.up).magnitude;
                    tr.minPlayer = Mathf.Min(tr.minPlayer, pd);
                    if (pd < 0.4f) tr.throughPlayer++;
                }
                for (int j = i + 1; j < all.Count; j++)
                    if (all[j] != null)
                    {
                        float pd2 = Vector3.ProjectOnPlane(pos - all[j].transform.position, Vector3.up).magnitude;
                        if (pd2 < minPair - 0.02f && pd2 < 0.45f)     // who, where, doing what: the report must be able to say
                        {
                            var rg = ShopHorrorRig.Instance; var o = all[j];
                            Note($"  close: {m.name} [{m.State}{(m.GetComponent<Customer>() ? ", " + m.GetComponent<Customer>().Stage : "")}, {m.Agent.velocity.magnitude:F2} m/s] and {o.name} [{o.State}{(o.GetComponent<Customer>() ? ", " + o.GetComponent<Customer>().Stage : "")}, {o.Agent.velocity.magnitude:F2} m/s] {pd2:F2} m apart at shop-local {(rg ? rg.L(pos) : pos):F1}, t={Time.time:F0}");
                        }
                        minPair = Mathf.Min(minPair, pd2);
                    }
                // feet: a foot that is flat on the ground must not move over it
                if (tr.feet != null && tr.feet[0] && tr.anim)
                {
                    // While walking one foot always carries the body. The slower of the two feet over the ground is that
                    // foot; how fast it moves is how much the walk slides. (Bones only move while the figure is drawn.)
                    bool seen = tr.rend == null || tr.rend.isVisible;
                    float yawRate = tr.has ? Mathf.Abs(Mathf.DeltaAngle(tr.lastYaw, yaw)) / dt : 0f;
                    bool walking = speed > 0.5f, standing = speed < 0.03f && !m.Moving && yawRate < 3f;
                    bool steady = speed > m.WalkSpeed * 0.85f && yawRate < 15f;     // straight, at pace: turning feet pivot, that is not sliding
                    float[] v = new float[2];
                    for (int f = 0; f < 2; f++)
                    {
                        var fp = tr.feet[f].position;
                        v[f] = tr.planted[f] ? Vector3.ProjectOnPlane(fp - tr.footLast[f], Vector3.up).magnitude / dt : -1f;
                        tr.footLast[f] = fp; tr.planted[f] = seen;
                        // how high the ankle is when the sole is on the floor: the lowest it gets, walking or standing
                        if (seen) tr.restH[f] = Mathf.Min(tr.restH[f], fp.y - pos.y);
                    }
                    if (seen && v[0] >= 0f && v[1] >= 0f)
                    {
                        if (walking)
                        {
                            float sup = Mathf.Min(v[0], v[1]);
                            tr.support += sup * dt; tr.seenWalk += dt; tr.walkTime += dt;
                            tr.supportWin += sup * dt; tr.supportWinT += dt;
                            if (tr.supportWinT > 1f)
                            {
                                float ws = tr.supportWin / tr.supportWinT;
                                if (ws > 0.3f) { var rg = ShopHorrorRig.Instance; Note($"  slide: {m.name} {ws * 100f:F0} cm/s in the last second [{m.State}, {speed:F2} m/s, turning {yawRate:F0} deg/s, anim {tr.na?.StateName}] at shop-local {(rg ? rg.L(pos) : pos):F1}, t={Time.time:F0}"); }
                                tr.worstSupport = Mathf.Max(tr.worstSupport, ws); tr.supportWin = tr.supportWinT = 0f;
                            }
                            if (steady) { tr.steadyT += dt; if (sup < 0.1f) { tr.stillT += dt; tr.creep += sup * dt; } }
                            if (sup < 0.1f) { tr.allStillT += dt; tr.allCreep += sup * dt; }      // every kind of walking: curves, setting off, braking
                        }
                        else if (standing)
                        {
                            // a foot on the ground must not move; one that is lifted and put down again is taking a step
                            float sl = 0f;
                            for (int f = 0; f < 2; f++)
                            {
                                float h = tr.feet[f].position.y - pos.y;
                                if (h < tr.restH[f] + 0.012f)
                                {
                                    sl += v[f] * 0.5f;
                                    if (v[f] > 0.05f && tr.standNotes++ < 14) Note($"  stand: {m.name} foot {f} moves {v[f] * 100f:F0} cm/s on the floor (height over rest {(h - tr.restH[f]) * 1000f:F0} mm, anim {tr.na?.StateName}, body {tr.na?.GroundSpeed:F2} m/s), t={Time.time:F2}");
                                }
                                else tr.standSteps += dt;
                            }
                            tr.standSlide += sl * dt; tr.standTime += dt;
                        }
                    }
                    if (trace != null && m == traceMover)
                    {
                        var dir = traceDir; var o = traceOrigin;
                        float baseY = tr.anim.transform.position.y;
                        trace.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:F3};{1:F3};{2:F3};{3:F3};{4:F3};{5:F3};{6:F3}",
                            Time.time, Vector3.Dot(pos - o, dir), Vector3.Dot(tr.feet[0].position - o, dir), tr.feet[0].position.y - baseY,
                            Vector3.Dot(tr.feet[1].position - o, dir), tr.feet[1].position.y - baseY, speed));
                    }
                }
                var cu = m.GetComponent<Customer>();
                if (cu)
                {
                    tr.customer = true;
                    if (cu.AtCounter) tr.reachedCounter = true;
                    if (!tr.stages.EndsWith(cu.Stage)) tr.stages += (tr.stages.Length > 0 ? " > " : "") + cu.Stage;
                }
                var rig = ShopHorrorRig.Instance;
                if (rig && rig.InShop(pos)) tr.wasInShop = true;
                tr.lastPos = pos; tr.lastYaw = yaw; tr.has = true;
            }
            // people who are gone: keep their numbers
            List<NpcMover> gone = null;
            foreach (var kv in tracks) if (kv.Key == null) { if (gone == null) gone = new List<NpcMover>(); gone.Add(kv.Key); }
            if (gone != null) foreach (var g in gone) { finished.Add(tracks[g]); tracks.Remove(g); }
        }

        private List<Track> Harvest()
        {
            var list = new List<Track>(finished); list.AddRange(tracks.Values);
            finished.Clear(); tracks.Clear();
            return list;
        }

        private void Report(string scenario, List<Track> list, bool expectCounter)
        {
            foreach (var t in list)
            {
                float slideSpeed = t.seenWalk > 0.2f ? t.support / t.seenWalk : 0f;
                float perStep = t.steps > 2 ? t.travelled / t.steps : 0f;
                Note($"{scenario} | {t.name}: walked {t.travelled:F1} m, {t.steps:F0} steps ({perStep:F2} m/step), supporting foot slides {slideSpeed * 100f:F1} cm/s on average (worst second {t.worstSupport * 100f:F1}) over {t.seenWalk:F1} s walking in view, " +
                     $"standing: feet moved {t.standSlide * 100f:F1} cm in {t.standTime:F0} s, fastest turn {t.maxTurn:F0} deg/s, closest to player {t.minPlayer:F2} m; {t.stages}");
                Check(t.offMesh == 0, $"{scenario} | {t.name}: on the navmesh every frame (off: {t.offMesh})");
                Check(t.inSolid == 0, $"{scenario} | {t.name}: never inside a wall, shelf, counter, pump or car (frames inside: {t.inSolid})");
                Check(t.throughDoor == 0, $"{scenario} | {t.name}: never through a closed door (frames: {t.throughDoor})");
                Check(t.throughPlayer == 0, $"{scenario} | {t.name}: never through the player (frames closer than 0.4 m: {t.throughPlayer})");
                Check(t.maxJump == 0f, $"{scenario} | {t.name}: no teleport (largest jump {t.maxJump:F2} m)");
                Check(t.snapTurns == 0 && t.maxTurn < 260f, $"{scenario} | {t.name}: no snap turns (frames turning >40 deg: {t.snapTurns}, fastest {t.maxTurn:F0} deg/s)");
                if (t.steadyT > 2f)
                {
                    float stillShare = t.stillT / t.steadyT, creep = t.stillT > 0.1f ? t.creep / t.stillT : 9f;
                    Check(stillShare > 0.5f && creep < 0.06f,
                          $"{scenario} | {t.name}: walking straight at pace a foot is planted {stillShare:P0} of the time and creeps {creep * 100f:F1} cm/s while planted (needs >50 % and <6 cm/s; {t.steadyT:F0} s measured)");
                }
                if (t.seenWalk > 2f)
                {
                    float share = t.allStillT / t.seenWalk, creep = t.allStillT > 0.1f ? t.allCreep / t.allStillT : 9f;
                    Check(share > 0.5f && creep < 0.06f,
                          $"{scenario} | {t.name}: in ALL walking (curves, setting off, braking included) a foot is planted {share:P0} of the time and creeps {creep * 100f:F1} cm/s while planted (needs >50 % and <6 cm/s; {t.seenWalk:F0} s measured)");
                }
                if (t.standTime > 2f)
                    Check(t.standSlide / t.standTime < 0.02f, $"{scenario} | {t.name}: standing still the feet on the ground move {t.standSlide / t.standTime * 100f:F1} cm/s on average (needs <2 cm/s; {t.standTime:F0} s measured, {t.standSteps:F1} s of it a foot was lifted for a step)");
                if (expectCounter && t.customer) Check(t.reachedCounter, $"{scenario} | {t.name}: reached the counter");
            }
        }

        private float serveAfter = 2.5f;
        private IEnumerator ServeUntilEmpty(float maxGame)
        {
            var reg = CashRegister.Instance; float t = 0, at = 0;
            while (t < maxGame)
            {
                t += Time.deltaTime;
                if (reg != null && reg.Current != null && reg.Current.AtCounter && !NightShift.UI.DialogueUI.Active)
                {
                    at += Time.deltaTime;
                    if (at > serveAfter) { reg.DebugServeCurrent(); at = 0; }
                }
                else at = 0;
                bool cars = FindObjectsByType<CustomerCar>(FindObjectsSortMode.None).Length > 0;
                if (t > 5f && Customer.All.Count == 0 && !cars) break;
                yield return null;
            }
        }

        private void LookAtNearest(FirstPersonController fpc)
        {
            NpcMover best = null; float bd = 1e9f;
            foreach (var m in NpcMover.All)
            {
                if (m == null || m.GetComponent<Customer>() == null) continue;
                float d = (m.transform.position - fpc.transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = m; }
            }
            if (best) fpc.FaceTowards(best.transform.position + Vector3.up * 1.0f);
        }

        /// <summary>
        /// The walk itself, filmed under the canopy lights: three people at three speeds past a fixed camera (side),
        /// walking away (rear) and towards it (front), then stopping, turning and standing. A trace of both feet is
        /// written next to the frames: in it a planted foot is a flat line.
        /// </summary>
        private IEnumerator Showcase()
        {
            var rig = ShopHorrorRig.Instance; var sp = CustomerSpawner.Instance;
            var fpc = FindFirstObjectByType<FirstPersonController>();
            if (rig == null || sp == null || fpc == null) yield break;
            playerT = fpc.transform;
            float yaw = rig.Shop.eulerAngles.y;
            Vector3 A = rig.W(new Vector3(-6.5f, 0, 7f)), B = rig.W(new Vector3(6.5f, 0, 7f));
            var looks = new List<CustomerProfile>(CustomerSpawner.Schedule(1));
            var cases = new (string name, float speed, int look)[] { ("slow", 0.8f, 2), ("normal", 1.3f, 0), ("fast", 1.75f, 1) };
            monitoring = true;
            foreach (var cs in cases)
            {
                var prof = looks.Count > 0 ? looks[cs.look % looks.Count] : ShopStoryDirector.SandraLook();
                prof.walkSpeed = cs.speed;
                var npc = StoryNpc.Spawn(prof, A, Quaternion.LookRotation(B - A), sp.NpcMaterial, "");
                npc.TalkRadius = 0f;
                yield return null; yield return null;
                // side view
                fpc.Teleport(rig.W(new Vector3(0f, 0.1f, 12.4f)), yaw + 180f);
                yield return new WaitForSeconds(0.6f);
                trace = new System.Text.StringBuilder("t;body;left_x;left_h;right_x;right_h;speed\n");
                traceMover = npc.Mover ?? npc.GetComponent<NpcMover>(); traceOrigin = A; traceDir = (B - A).normalized;
                var walk = StartCoroutine(npc.Walk(new List<Vector3> { B }));
                yield return null;
                if (traceMover == null) traceMover = npc.GetComponent<NpcMover>();
                yield return Record("anim_side_" + cs.name, Mathf.Min(13f / cs.speed, 11f), null);
                yield return walk;
                File.WriteAllText(Shot($"trace_{cs.name}.csv"), trace.ToString());
                Note($"{cs.name}: {FootReport(trace.ToString(), cs.speed)}");
                trace = null;
                // rear view: walking away from the camera
                fpc.Teleport(rig.W(new Vector3(9.3f, 0.1f, 7f)), yaw - 90f);
                yield return new WaitForSeconds(0.4f);
                walk = StartCoroutine(npc.Walk(new List<Vector3> { A }));
                yield return Record("anim_rear_" + cs.name, Mathf.Min(7f / cs.speed, 6f), null);
                yield return walk;
                if (cs.name == "normal")
                {
                    // front view, then: stop, turn to the camera side, stand
                    walk = StartCoroutine(npc.Walk(new List<Vector3> { rig.W(new Vector3(5.5f, 0, 7f)) }));
                    yield return Record("anim_front_normal", 8f, null);
                    yield return walk;
                    fpc.Teleport(rig.W(new Vector3(5.5f, 0.1f, 10.8f)), yaw + 180f);
                    yield return new WaitForSeconds(0.3f);
                    var turn = StartCoroutine(npc.Face(rig.Shop.forward));
                    yield return Record("anim_turn_idle", 7f, null);
                    yield return turn;
                    var back = StartCoroutine(npc.Walk(new List<Vector3> { rig.W(new Vector3(0f, 0, 7f)) }));
                    yield return Record("anim_start_stop", 7f, null);
                    yield return back;
                }
                Destroy(npc.gameObject);
                yield return new WaitForSeconds(0.3f);
            }
            var list = Harvest();
            Report("walk showcase", list, false);
            monitoring = false;
        }

        /// <summary>Reads the trace: how long each foot stands still on the ground per step, and how far it creeps while it does.</summary>
        private static string FootReport(string csv, float speed)
        {
            var rows = csv.Split('\n');
            var t = new List<float>(); var lx = new List<float>(); var rx = new List<float>(); var lh = new List<float>(); var rh = new List<float>(); var sp = new List<float>();
            for (int i = 1; i < rows.Length; i++)
            {
                var c = rows[i].Split(';'); if (c.Length < 7) continue;
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                t.Add(float.Parse(c[0], inv)); lx.Add(float.Parse(c[2], inv)); lh.Add(float.Parse(c[3], inv)); rx.Add(float.Parse(c[4], inv)); rh.Add(float.Parse(c[5], inv)); sp.Add(float.Parse(c[6], inv));
            }
            if (t.Count < 30) return "trace too short";
            float still = 0, total = 0, creep = 0, lift = 0;
            for (int i = 1; i < t.Count; i++)
            {
                float dt = t[i] - t[i - 1]; if (dt <= 0 || sp[i] < speed * 0.85f) continue;      // steady walking only
                total += dt;
                float vl = Mathf.Abs(lx[i] - lx[i - 1]) / dt, vr = Mathf.Abs(rx[i] - rx[i - 1]) / dt;
                float v = Mathf.Min(vl, vr);
                if (v < 0.1f) { still += dt; creep += v * dt; }
                lift = Mathf.Max(lift, Mathf.Abs(lh[i] - rh[i]));
            }
            if (total < 1f) return "no steady walking in the trace";
            return $"steady walking {total:F1} s at {speed:F2} m/s: a foot stands still on the ground (under 10 cm/s) {still / total:P0} of the time, creeping {creep * 100f / Mathf.Max(0.01f, still):F1} cm per second of contact; swing foot lifts {lift * 100f:F0} cm";
        }

        private IEnumerator Navigation()
        {
            var rig = ShopHorrorRig.Instance; var nav = ShopNav.Instance; var sp = CustomerSpawner.Instance;
            var fpc = FindFirstObjectByType<FirstPersonController>();
            var player = FindFirstObjectByType<PlayerInteractor>();
            Check(rig != null && nav != null && sp != null && NavMeshHolder.Instance != null && NavMeshHolder.Instance.Ready, "navmesh loaded in the village scene");
            if (rig == null || nav == null || sp == null || fpc == null) yield break;
            playerT = fpc.transform;
            float yaw = rig.Shop.eulerAngles.y;
            GameClock.Instance.Load(GameClock.Instance.Day, 22 * 60 + 2);
            yield return null;
            var timeClock = FindFirstObjectByType<TimeClock>();
            if (timeClock && player) timeClock.Interact(player);
            NightShift.UI.HUD.CloseReaderIfOpen();
            if (player) player.Controller.SetInputEnabled(true);
            var schedule = CustomerSpawner.Schedule(GameClock.Instance.Day);
            var walkers = new List<int>(); var cars = new List<int>();
            for (int i = 0; i < schedule.Count; i++) { if (schedule[i].byCar) cars.Add(i); else walkers.Add(i); }
            Note($"schedule tonight: {walkers.Count} on foot, {cars.Count} by car");
            int nextWalker = 0;
            System.Action spawnWalker = () =>
            {
                var a = nav.P("WalkSpawn"); var b = nav.P("WalkApproach");
                var prof = walkers.Count > 0 ? schedule[walkers[nextWalker % walkers.Count]] : new CustomerProfile { name = "Extra", basket = new[] { "chocolate" } };
                nextWalker++;
                prof.conversation = "";                                   // no small talk: the test is about walking
                Customer.Spawn(prof, a, Quaternion.LookRotation(Vector3.ProjectOnPlane(b - a, Vector3.up)), sp.NpcMaterial, null);
            };
            int navFails0 = NavLog.Failures.Count;

            // ---------- 1. a busy moment: three people on foot and a car, the player behind the till
            monitoring = true; minPair = 99f; maxQueue = 0; serveAfter = 7f;      // a slow cashier: a line has to form
            spawnWalker(); yield return new WaitForSeconds(2.5f);
            spawnWalker(); yield return new WaitForSeconds(2.5f);
            spawnWalker(); yield return new WaitForSeconds(2.5f);
            spawnWalker();
            if (cars.Count > 0) sp.SpawnIndex(cars[0]);
            // film them walking across the forecourt from the side, then coming in through the door
            fpc.Teleport(rig.W(new Vector3(-10.5f, 0.1f, -3.5f)), yaw + 20f);
            float tw = 0; var doorOut = nav.P("DoorOut");
            while (tw < 90f)
            {
                tw += Time.deltaTime;
                bool near = false;
                foreach (var c in Customer.All) if (c && (c.transform.position - doorOut).magnitude < 17f) near = true;
                if (near) break;
                yield return null;
            }
            yield return Record("walk_side", 8f, () => LookAtNearest(fpc));
            ScreenCapture.CaptureScreenshot(Shot("npc_walk_side.png"));
            fpc.Teleport(rig.W(new Vector3(0.6f, 0.1f, -12.4f)), yaw);
            yield return new WaitForSeconds(0.5f);
            yield return Record("walk_front_door", 9f, () => LookAtNearest(fpc));
            ScreenCapture.CaptureScreenshot(Shot("npc_walk_front.png"));
            fpc.Teleport(rig.W(new Vector3(5.6f, 0.1f, -12.3f)), yaw - 55f);
            Time.timeScale = 2f;
            float tq = 0; bool shotQueue = false;
            StartCoroutine(ServeUntilEmpty(420f));
            while (tq < 420f)
            {
                tq += Time.deltaTime;
                if (!shotQueue && Customer.QueueLength >= 2 && tq > 6f) { shotQueue = true; yield return new WaitForSeconds(2f); ScreenCapture.CaptureScreenshot(Shot("npc_queue.png")); }
                if (tq > 8f && Customer.All.Count == 0 && FindObjectsByType<CustomerCar>(FindObjectsSortMode.None).Length == 0) break;
                yield return null;
            }
            Time.timeScale = 1f;
            var list = Harvest();
            Note($"busy moment: {list.Count} people, longest queue {maxQueue}, closest two people came {minPair:F2} m, took {tq:F0} s");
            Check(list.Count >= 4, $"busy moment: all customers were tracked ({list.Count})");
            Check(maxQueue >= 2, $"busy moment: people queued behind each other (longest line {maxQueue})");
            Check(minPair > 0.35f, $"busy moment: nobody walked through anybody (closest centres {minPair:F2} m)");
            Check(Customer.All.Count == 0, $"busy moment: everybody left again ({Customer.All.Count} still here)");
            Report("busy", list, true);
            serveAfter = 2.5f;

            // ---------- 2. the player stands in the way between the door and the queue
            fpc.Teleport(rig.W(new Vector3(1.2f, 0.1f, -8.6f)), yaw);
            yield return new WaitForSeconds(1.5f);
            minPair = 99f;
            spawnWalker();
            Time.timeScale = 2f;
            yield return ServeUntilEmpty(300f);
            Time.timeScale = 1f;
            list = Harvest();
            Check(list.Count >= 1 && Customer.All.Count == 0, $"player in the way: the customer came and went ({list.Count} tracked)");
            Report("player in the way", list, true);

            // ---------- 3. the sliding door is locked: nobody gets in, nobody walks through the glass
            rig.Door.Locked = true;
            fpc.Teleport(rig.W(new Vector3(3.5f, 0.1f, -10.5f)), yaw - 20f);
            yield return new WaitForSeconds(1.5f);
            int f0 = NavLog.Failures.Count;
            spawnWalker();
            Time.timeScale = 2f;
            float tl = 0; bool shotLocked = false;
            while (tl < 240f)
            {
                tl += Time.deltaTime;
                if (!shotLocked && tl > 10f && Customer.All.Count > 0 && Customer.All[0].Stage == "cannot get in" && Customer.All[0].Mover != null && !Customer.All[0].Mover.Moving)
                {
                    shotLocked = true;
                    fpc.FaceTowards(Customer.All[0].transform.position + Vector3.up);
                    yield return new WaitForSeconds(1f);
                    ScreenCapture.CaptureScreenshot(Shot("npc_locked_door.png"));
                }
                if (tl > 5f && Customer.All.Count == 0) break;
                yield return null;
            }
            Time.timeScale = 1f;
            list = Harvest();
            foreach (var t in list) Check(!t.wasInShop && !t.reachedCounter, $"locked door | {t.name}: stayed outside ({t.stages})");
            Check(list.Count >= 1, $"locked door: a customer came ({list.Count} tracked)");
            Check(NavLog.Failures.Count > f0, $"locked door: the failure was noticed and logged ({NavLog.Failures.Count - f0} entries)");
            Check(Customer.All.Count == 0, "locked door: the customer gave up and left");
            Report("locked door", list, false);
            rig.Door.Locked = false;
            yield return new WaitForSeconds(1f);

            // ---------- 4. staff: in through the front, through the stockroom door (must be opened, not walked through)
            Door storage = null, office = null;
            foreach (var d in Door.All) { if (d.name == "Door_Storage") storage = d; if (d.name == "Door_Office") office = d; }
            var npc = StoryNpc.Spawn(ShopStoryDirector.SandraLook(), nav.P("DoorOut"), rig.Rot(180f), sp.NpcMaterial, "");
            npc.TalkRadius = 0f;
            yield return null;
            fpc.Teleport(rig.W(new Vector3(-2.5f, 0.1f, -9.2f)), yaw + 200f);
            bool storageWasClosed = storage != null && !storage.IsOpen;
            var walk = StartCoroutine(npc.Walk(new List<Vector3> { nav.P("DoorIn"), rig.W(new Vector3(-5.8f, 0, -12.6f)), rig.W(new Vector3(-5.8f, 0, -16.2f)) }));
            yield return Record("staff_stockroom_door", 12f, () => { if (npc) fpc.FaceTowards(npc.transform.position + Vector3.up); });
            yield return walk;
            var endL = rig.L(npc.transform.position);
            Check(endL.z < -14.3f, $"staff: walked into the stockroom (ended at local {endL:F1})");
            Check(storage != null && storageWasClosed && storage.IsOpen, $"staff: the stockroom door was closed ({storageWasClosed}) and has been opened by her ({storage != null && storage.IsOpen})");
            // the office is locked before the shift: she must not get in
            if (office != null && office.IsLocked)
            {
                int f1 = NavLog.Failures.Count;
                Time.timeScale = 2f;
                yield return npc.Walk(new List<Vector3> { rig.W(new Vector3(5.8f, 0, -16.9f)) });
                Time.timeScale = 1f;
                var l2 = rig.L(npc.transform.position);
                bool inOffice = l2.x > 3.8f && l2.z < -15.75f;
                Check(!inOffice, $"staff: locked office door kept her out (stopped at local {l2:F1}, {NavLog.Failures.Count - f1} failures logged)");
            }
            else Note("office door was not locked at this point: locked-room case not run");
            list = Harvest();
            Report("staff", list.FindAll(t => t.name.StartsWith("Sandra") || t.name.Contains("sandra") || !t.name.StartsWith("Neighbour")), false);
            if (npc) Destroy(npc.gameObject);

            // ---------- 5. the neighbour with the dog on his pavement
            NpcMover neighbour = null;
            foreach (var m in NpcMover.All) if (m && m.name.StartsWith("Neighbour")) neighbour = m;
            if (neighbour != null && neighbour.OnNavMesh)
            {
                var np = neighbour.transform.position;
                fpc.Teleport(np + neighbour.transform.right * 4f + Vector3.up * 0.3f, 0f);
                yield return new WaitForSeconds(1f);
                yield return Record("neighbour_walk", 8f, () => { if (neighbour) fpc.FaceTowards(neighbour.transform.position + Vector3.up); });
                Time.timeScale = 3f;
                yield return new WaitForSeconds(60f);
                Time.timeScale = 1f;
                list = Harvest();
                Report("neighbour", list.FindAll(t => t.name.StartsWith("Neighbour")), false);
            }
            else Note($"neighbour: {(neighbour == null ? "not out at this hour" : "no navmesh under his route")}: not tested");
            monitoring = false;

            Note($"navigation log: {NavLog.Failures.Count - navFails0} failures, {NavLog.Recoveries} recoveries in total");
            foreach (var e in NavLog.Failures) Note($"  nav failure @{e.time:F0}s {e.who}: {e.what} at {e.at:F1}");
        }
    }
}
