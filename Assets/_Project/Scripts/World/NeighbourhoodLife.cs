using System.Collections.Generic;
using NightShift.Audio;
using NightShift.Horror;
using NightShift.SaveSystem;
using NightShift.Shift;
using NightShift.Story;
using NightShift.UI;
using UnityEngine;

namespace NightShift.World
{
    /// <summary>
    /// The village is not empty - it is asleep. Cars hiss past on Luzernerstrasse (fewer and fewer after
    /// midnight, more again from five), the bus runs until 00:40 and from 05:40, dogs bark behind hedges,
    /// a TV talks through a wall until somebody goes to bed, garage doors rattle for the early shift, and in
    /// the evening a neighbour walks his dog. From night 3, at 03:12, a bus comes that is not in the timetable.
    /// All data (road polyline, stops, spots) is baked by the village builder; vehicles are built at runtime.
    /// </summary>
    public class NeighbourhoodLife : MonoBehaviour
    {
        [SerializeField] private Vector3[] road;            // Luzernerstrasse, road surface, ~4 m spacing
        [SerializeField] private float[] busStops;          // distance along road
        [SerializeField] private Vector3[] dogSpots;
        [SerializeField] private Vector3[] tvSpots;
        [SerializeField] private Vector3[] garageSpots;
        [SerializeField] private Vector3[] walkerPath;

        private float[] cum;
        private float length;
        private readonly List<Vehicle> vehicles = new List<Vehicle>();
        private float nextCar, nextDog, nextGarage;
        private int lastBusSlot = -1;
        private bool ghostBusDone;
        private Transform player;
        private Material paint, glass, lampOn, tail, interior, tyre;
        private Font font;
        private readonly List<AudioSource> tvs = new List<AudioSource>();
        private readonly HashSet<int> dogsPassed = new HashSet<int>();
        private Walker walker;

        public int ActiveVehicles => vehicles.Count;
        public static NeighbourhoodLife Instance { get; private set; }

        private class Vehicle
        {
            public Transform t; public float s, speed, wait; public int dir; public bool bus, ghost;
            public int nextStop; public AudioSource src; public Light beam;
        }

        private void Awake() => Instance = this;

        private void Start()
        {
            if (road == null || road.Length < 2) { enabled = false; return; }
            cum = new float[road.Length];
            for (int i = 1; i < road.Length; i++) cum[i] = cum[i - 1] + Vector3.Distance(road[i - 1], road[i]);
            length = cum[cum.Length - 1];
            var p = GameObject.FindGameObjectWithTag("Player"); if (p) player = p.transform;
            var std = Shader.Find("Standard");
            paint = new Material(std) { name = "CarPaint_Runtime" }; paint.SetFloat("_Glossiness", 0.7f);
            glass = new Material(std) { name = "CarGlass_Runtime", color = new Color(0.04f, 0.05f, 0.06f) }; glass.SetFloat("_Glossiness", 0.9f);
            tyre = new Material(std) { name = "Tyre_Runtime", color = new Color(0.03f, 0.03f, 0.03f) };
            lampOn = Emissive("Headlamp_Runtime", new Color(1f, 0.97f, 0.9f), 2.2f);
            tail = Emissive("Taillamp_Runtime", new Color(0.9f, 0.05f, 0.03f), 1.6f);
            interior = Emissive("BusInterior_Runtime", new Color(0.85f, 0.92f, 0.95f), 0.9f);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (tvSpots != null)
                foreach (var s in tvSpots)
                {
                    var go = new GameObject("TvThroughWall"); go.transform.SetParent(transform, false); go.transform.position = s;
                    var a = go.AddComponent<AudioSource>();
                    a.clip = ProceduralAudio.TvThroughWall(); a.loop = true; a.spatialBlend = 1f; a.volume = 0.32f;
                    a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 2f; a.maxDistance = 16f; a.dopplerLevel = 0f;
                    a.time = Random.value * 3.5f;
                    tvs.Add(a);
                }
            if (walkerPath != null && walkerPath.Length >= 2) walker = new Walker(this, walkerPath);
            nextCar = Time.time + Random.Range(2f, 8f);
            nextDog = Time.time + Random.Range(6f, 20f);
            nextGarage = Time.time + 30f;
        }

        private static Material Emissive(string name, Color c, float k)
        {
            var m = new Material(Shader.Find("Standard")) { name = name, color = c };
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * k);
            return m;
        }

        private static float CarGap(int dm)
        {
            if (dm < 600) return Random.Range(18f, 40f);       // 18–22 h
            if (dm < 720) return Random.Range(35f, 80f);       // 22–00 h
            if (dm < 1020) return Random.Range(90f, 230f);     // 00–05 h: almost nothing
            if (dm < 1080) return Random.Range(35f, 75f);      // 05–06 h: first commuters
            return Random.Range(15f, 35f);
        }

        private void Update()
        {
            int dm = StoryClock.NowDayMinute;
            float now = Time.time;

            // --- traffic
            if (now >= nextCar)
            {
                nextCar = now + CarGap(dm);
                if (vehicles.Count < 5) Spawn(false, false);
            }
            // bus every 30 game minutes until 00:40, again from 05:40; alternating direction
            bool busHours = (dm >= 370 && dm <= 760) || dm >= 1060;
            int slot = dm / 30;
            if (busHours && slot != lastBusSlot && dm % 30 >= 10) { lastBusSlot = slot; Spawn(true, false, slot % 2 == 0 ? 1 : -1); }
            if (!ghostBusDone && StoryClock.Day >= 3 && dm >= 912 && dm < 940 && !SaveManager.HasFlag($"ghost_bus_d{StoryClock.Day}"))
            {
                ghostBusDone = true;
                SaveManager.SetFlag($"ghost_bus_d{StoryClock.Day}");
                Spawn(true, true);
            }
            for (int i = vehicles.Count - 1; i >= 0; i--)
                if (!Drive(vehicles[i], Time.deltaTime)) { Destroy(vehicles[i].t.gameObject); vehicles.RemoveAt(i); }

            // --- dogs: random barks near the player, and the chained one when you walk past
            if (player != null && dogSpots != null && dogSpots.Length > 0)
            {
                if (now >= nextDog)
                {
                    nextDog = now + (dm < 720 ? Random.Range(20f, 60f) : dm < 1020 ? Random.Range(60f, 180f) : Random.Range(25f, 70f));
                    var spot = NearSpot(dogSpots, 25f, 150f);
                    if (spot.HasValue) SFX.PlayFar(ProceduralAudio.DogBark(), spot.Value, 0.55f, 120f, Random.Range(0.85f, 1.15f));
                }
                for (int i = 0; i < dogSpots.Length; i++)
                {
                    if (dogsPassed.Contains(i)) continue;
                    if ((dogSpots[i] - player.position).sqrMagnitude < 10f * 10f)
                    {
                        dogsPassed.Add(i);
                        if (i % 3 == 0) { SFX.PlayFar(ProceduralAudio.DogBark(), dogSpots[i], 0.9f, 60f, 0.8f); Fear.Add(0.02f); }
                    }
                }
            }

            // --- TVs go off one by one (00:00 – 01:10), back on never
            for (int i = 0; i < tvs.Count; i++)
            {
                bool on = dm >= 360 && dm < 720 + (i * 37) % 70;
                if (on && !tvs[i].isPlaying) tvs[i].Play();
                else if (!on && tvs[i].isPlaying) { tvs[i].Stop(); if (player && Vector3.Distance(player.position, tvs[i].transform.position) < 25f) SFX.PlayFar(ProceduralAudio.WindowShut(), tvs[i].transform.position, 0.4f, 25f); }
            }

            // --- garage doors: late returners 22–23 h, early shift 05:30–06:40
            if (now >= nextGarage && garageSpots != null && garageSpots.Length > 0)
            {
                nextGarage = now + Random.Range(40f, 110f);
                if ((dm >= 600 && dm < 660) || (dm >= 1050 && dm < 1120))
                {
                    var spot = NearSpot(garageSpots, 20f, 160f);
                    if (spot.HasValue) SFX.PlayFar(ProceduralAudio.GarageDoor(), spot.Value, 0.6f, 90f);
                }
            }

            walker?.Tick(dm, Time.deltaTime);
        }

        private Vector3? NearSpot(Vector3[] spots, float min, float max)
        {
            if (player == null) return null;
            for (int tries = 0; tries < 12; tries++)
            {
                var s = spots[Random.Range(0, spots.Length)];
                float d = Vector3.Distance(s, player.position);
                if (d >= min && d <= max) return s;
            }
            return null;
        }

        // ------------------------------------------------------------------ vehicles

        private void Spawn(bool bus, bool ghost, int dir = 0)
        {
            if (dir == 0) dir = Random.value < 0.5f ? 1 : -1;
            var v = new Vehicle { bus = bus, ghost = ghost, dir = dir, s = dir > 0 ? 0f : length };
            v.speed = bus ? 11f : Random.Range(12.5f, 16.5f);
            v.t = bus ? BuildBus(ghost) : BuildCar();
            v.nextStop = dir > 0 ? 0 : (busStops != null ? busStops.Length - 1 : -1);
            v.src = v.t.gameObject.AddComponent<AudioSource>();
            v.src.clip = ProceduralAudio.TyreHiss(bus); v.src.loop = true; v.src.spatialBlend = 1f;
            v.src.volume = ghost ? 0.25f : bus ? 0.8f : 0.6f; v.src.rolloffMode = AudioRolloffMode.Linear;
            v.src.minDistance = 4f; v.src.maxDistance = bus ? 110f : 90f; v.src.dopplerLevel = 0.6f;
            v.src.time = Random.value * 1.9f; v.src.Play();
            vehicles.Add(v);
            Place(v);
        }

        private bool Drive(Vehicle v, float dt)
        {
            if (v.wait > 0f) { v.wait -= dt; return true; }
            float speed = v.speed;
            if (v.bus && !v.ghost && busStops != null && v.nextStop >= 0 && v.nextStop < busStops.Length)
            {
                float stop = busStops[v.nextStop];
                float ahead = (stop - v.s) * v.dir;
                if (ahead < -1f) v.nextStop += v.dir;
                else if (ahead < 25f) speed = Mathf.Max(1.2f, v.speed * ahead / 25f);
                if (ahead >= -1f && ahead < 0.6f)
                {
                    v.wait = 5f; v.nextStop += v.dir;
                    SFX.PlayFar(ProceduralAudio.BusDoors(), v.t.position, 0.7f, 50f);
                }
            }
            v.s += speed * v.dir * dt;
            if (v.s < -5f || v.s > length + 5f) return false;
            Place(v);
            return true;
        }

        private void Place(Vehicle v)
        {
            float s = Mathf.Clamp(v.s, 0f, length);
            int i = System.Array.BinarySearch(cum, s);
            if (i < 0) i = Mathf.Clamp(~i - 1, 0, road.Length - 2); else i = Mathf.Min(i, road.Length - 2);
            float seg = cum[i + 1] - cum[i];
            float k = seg > 0.001f ? (s - cum[i]) / seg : 0f;
            var pos = Vector3.Lerp(road[i], road[i + 1], k);
            var tan = (road[i + 1] - road[i]); tan.y *= 0.5f; tan.Normalize();
            if (v.dir < 0) tan = -tan;
            var right = new Vector3(tan.z, 0, -tan.x).normalized;
            v.t.SetPositionAndRotation(pos + right * 1.75f, Quaternion.LookRotation(tan));
        }

        private Transform BuildCar()
        {
            var t = new GameObject("PassingCar").transform; t.SetParent(transform, false);
            var colours = new[] { new Color(0.1f, 0.1f, 0.11f), new Color(0.55f, 0.56f, 0.58f), new Color(0.85f, 0.85f, 0.83f), new Color(0.12f, 0.17f, 0.3f), new Color(0.35f, 0.05f, 0.05f), new Color(0.2f, 0.22f, 0.2f) };
            var body = new Material(paint) { color = colours[Random.Range(0, colours.Length)] };
            bool van = Random.value < 0.18f;
            float len = van ? 4.9f : 4.3f, h = van ? 1.25f : 0.75f;
            Part(t, PrimitiveType.Cube, new Vector3(0, 0.3f + h / 2, 0), new Vector3(1.78f, h, len), body);
            Part(t, PrimitiveType.Cube, new Vector3(0, 0.3f + h + 0.3f, van ? 0.2f : -0.2f), new Vector3(1.6f, 0.6f, van ? 3.6f : 2.2f), van ? body : glass);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Part(t, PrimitiveType.Cylinder, new Vector3(x * 0.8f, 0.32f, z * len * 0.32f), new Vector3(0.64f, 0.12f, 0.64f), tyre, new Vector3(0, 0, 90));
            for (int x = -1; x <= 1; x += 2)
            {
                Part(t, PrimitiveType.Cube, new Vector3(x * 0.62f, 0.62f, len / 2 + 0.01f), new Vector3(0.3f, 0.1f, 0.03f), lampOn);
                Part(t, PrimitiveType.Cube, new Vector3(x * 0.68f, 0.7f, -len / 2 - 0.01f), new Vector3(0.25f, 0.12f, 0.03f), tail);
            }
            AddBeam(t, len);
            return t;
        }

        private Transform BuildBus(bool ghost)
        {
            var t = new GameObject(ghost ? "Bus_NichtEinsteigen" : "Bus").transform; t.SetParent(transform, false);
            var body = new Material(paint) { color = ghost ? new Color(0.55f, 0.58f, 0.6f) : new Color(0.15f, 0.32f, 0.62f) };
            var white = new Material(paint) { color = new Color(0.88f, 0.88f, 0.86f) };
            const float len = 12f;
            Part(t, PrimitiveType.Cube, new Vector3(0, 0.95f, 0), new Vector3(2.5f, 1.3f, len), body);
            Part(t, PrimitiveType.Cube, new Vector3(0, 2.75f, 0), new Vector3(2.5f, 0.5f, len), white);
            for (int x = -1; x <= 1; x += 2) Part(t, PrimitiveType.Cube, new Vector3(x * 1.255f, 2.0f, 0.3f), new Vector3(0.02f, 1.0f, len - 1.2f), interior);
            Part(t, PrimitiveType.Cube, new Vector3(0, 2.0f, len / 2 + 0.01f), new Vector3(2.3f, 1.1f, 0.03f), glass);
            for (int z = -1; z <= 1; z += 2)
            for (int x = -1; x <= 1; x += 2)
                Part(t, PrimitiveType.Cylinder, new Vector3(x * 1.1f, 0.5f, z * 3.8f), new Vector3(1f, 0.15f, 1f), tyre, new Vector3(0, 0, 90));
            for (int x = -1; x <= 1; x += 2)
            {
                Part(t, PrimitiveType.Cube, new Vector3(x * 0.9f, 0.65f, len / 2 + 0.01f), new Vector3(0.35f, 0.15f, 0.03f), lampOn);
                Part(t, PrimitiveType.Cube, new Vector3(x * 1.0f, 0.9f, -len / 2 - 0.01f), new Vector3(0.3f, 0.3f, 0.03f), tail);
            }
            // destination display (front + side)
            Part(t, PrimitiveType.Cube, new Vector3(0, 2.75f, len / 2 + 0.02f), new Vector3(2.0f, 0.32f, 0.02f), new Material(glass));
            Label(t, ghost ? "Do not board" : (Random.value < 0.5f ? "Küssnacht a.R." : "Luzern Bahnhof"), new Vector3(0, 2.75f, len / 2 + 0.04f), Quaternion.Euler(0, 180, 0), 0.09f, new Color(1f, 0.65f, 0.15f));
            var inside = new GameObject("InteriorLight").AddComponent<Light>();
            inside.transform.SetParent(t, false); inside.transform.localPosition = new Vector3(0, 2.3f, 0);
            inside.type = LightType.Point; inside.range = 7f; inside.intensity = ghost ? 0.7f : 1f; inside.color = new Color(0.85f, 0.95f, 1f); inside.shadows = LightShadows.None;
            if (ghost)
            {
                // one passenger at the back, face to the window
                var look = Apparition.GirlProfile();
                var seat = new GameObject("Passenger").transform; seat.SetParent(t, false);
                seat.localPosition = new Vector3(0.8f, 0.55f, -3.5f); seat.localRotation = Quaternion.Euler(0, 90, 0);
                var npcMat = new Material(Shader.Find("Standard")) { color = Color.white };
                var b = NpcBody.Build(seat, look, npcMat);
                b.StandStill();
                if (b.Rigged)
                {
                    // seated: the Sit clip lowers the hips onto a seat ~0.5 m high
                    b.root.localPosition = new Vector3(0f, -0.5f, 0f);
                    b.anim.footIK = false;
                    b.anim.passenger = true;
                    b.anim.Play("Sit", 0f);
                    b.head.localRotation = Quaternion.Euler(6f, 25f, 0f);   // forehead towards the window
                }
                t.gameObject.AddComponent<GhostBusWatcher>();
            }
            else AddBeam(t, len);
            return t;
        }

        private void AddBeam(Transform t, float len)
        {
            var l = new GameObject("Beam").AddComponent<Light>();
            l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(0, 0.7f, len / 2 + 0.3f); l.transform.localRotation = Quaternion.Euler(8, 0, 0);
            l.type = LightType.Spot; l.spotAngle = 70f; l.range = 32f; l.intensity = 2.2f; l.color = new Color(1f, 0.96f, 0.88f); l.shadows = LightShadows.None;
        }

        private static GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material m, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        private void Label(Transform parent, string text, Vector3 pos, Quaternion rot, float size, Color c)
        {
            var go = new GameObject("Display"); go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text; tm.font = font; tm.fontSize = 48; tm.characterSize = size * 0.25f; tm.anchor = TextAnchor.MiddleCenter; tm.color = c;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        /// <summary>The bus that is not in the timetable: it slows down next to you. Nobody gets on or off.</summary>
        private class GhostBusWatcher : MonoBehaviour
        {
            private bool noticed;
            private void Update()
            {
                var cam = Camera.main;
                if (noticed || cam == null) return;
                if (Vector3.Distance(cam.transform.position, transform.position) < 35f && Apparition.IsVisibleTo(cam, transform.position + Vector3.up * 2f, 0.05f))
                {
                    noticed = true;
                    SaveManager.SetFlag($"saw_ghost_bus_d{StoryClock.Day}");
                    Fear.Add(0.15f);
                    HUD.Notify("A bus. At 03:12. \"Nicht einsteigen.\" The only passenger has her forehead against the window.");
                }
            }
        }

        // ------------------------------------------------------------------ the neighbour with the dog

        private class Walker
        {
            private readonly NeighbourhoodLife life;
            private readonly Vector3[] path;
            private readonly float[] cum;
            private Transform root, dog;
            private NpcBody body;
            private float s, dir = 1f, phase;
            private bool greeted;

            public Walker(NeighbourhoodLife life, Vector3[] path)
            {
                this.life = life; this.path = path;
                cum = new float[path.Length];
                for (int i = 1; i < path.Length; i++) cum[i] = cum[i - 1] + Vector3.Distance(path[i - 1], path[i]);
            }

            private void Build()
            {
                root = new GameObject("Neighbour_WithDog").transform; root.SetParent(life.transform, false);
                var look = new CustomerProfile { name = "Herr Bühler", jacket = new Color(0.25f, 0.3f, 0.22f), pants = new Color(0.2f, 0.2f, 0.22f), hair = new Color(0.6f, 0.6f, 0.58f), height = 1.72f, cap = true };
                var m = new Material(Shader.Find("Standard")) { color = Color.white };
                body = NpcBody.Build(root, look, m);
                dog = new GameObject("Dog").transform; dog.SetParent(root, false); dog.localPosition = new Vector3(0.5f, 0, 1.2f);
                var fur = new Material(Shader.Find("Standard")) { color = new Color(0.35f, 0.25f, 0.15f) };
                Part(dog, PrimitiveType.Cube, new Vector3(0, 0.38f, 0), new Vector3(0.28f, 0.26f, 0.7f), fur);
                Part(dog, PrimitiveType.Cube, new Vector3(0, 0.52f, 0.42f), new Vector3(0.2f, 0.2f, 0.26f), fur);
                for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) Part(dog, PrimitiveType.Cube, new Vector3(x * 0.1f, 0.13f, z * 0.25f), new Vector3(0.07f, 0.26f, 0.07f), fur);
            }

            public void Tick(int dm, float dt)
            {
                bool out_ = (dm >= 380 && dm < 650) || dm >= 1075;    // ~18:20–22:50 and from 05:55
                if (!out_) { if (root) root.gameObject.SetActive(false); greeted = false; return; }
                if (root == null) Build();
                if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
                if (mover == null)
                {
                    root.position = path[0];
                    mover = NpcMover.Attach(root.gameObject, 1.05f, 1.72f, body.root, 4f);
                }
                if (mover.OnNavMesh)
                {
                    // on the navmesh: walk the sidewalk waypoints as planned paths (round obstacles, never through them)
                    if (!patrolling) life.StartCoroutine(Patrol());
                    phase += dt * 6.5f;
                    if (!body.Rigged && body.armR) body.armR.localRotation = Quaternion.Euler(-30f, 0, 0);
                    if (dog) dog.localPosition = new Vector3(0.5f, mover.Agent.velocity.magnitude > 0.2f ? Mathf.Abs(Mathf.Sin(phase * 1.6f)) * 0.03f : 0f, 1.2f + Mathf.Sin(phase * 0.3f) * 0.2f);
                    Greet(dm);
                    return;
                }
                float len = cum[cum.Length - 1];
                s += dir * 1.05f * dt;
                if (s > len) { s = len; dir = -1f; } else if (s < 0) { s = 0; dir = 1f; }
                int i = 0; while (i < path.Length - 2 && cum[i + 1] < s) i++;
                float k = Mathf.InverseLerp(cum[i], cum[i + 1], s);
                var pos = Vector3.Lerp(path[i], path[i + 1], k);
                var tan = (path[i + 1] - path[i]) * dir; tan.y = 0;
                if (tan.sqrMagnitude > 0.001f) root.SetPositionAndRotation(pos, Quaternion.Slerp(root.rotation, Quaternion.LookRotation(tan), dt * 4f));
                else root.position = pos;
                phase += dt * 6.5f;
                float sw = Mathf.Sin(phase) * 22f;
                if (body.legL) body.legL.localRotation = Quaternion.Euler(sw, 0, 0);
                if (body.legR) body.legR.localRotation = Quaternion.Euler(-sw, 0, 0);
                if (body.armL) body.armL.localRotation = Quaternion.Euler(-sw * 0.6f, 0, 0);
                if (body.armR) body.armR.localRotation = Quaternion.Euler(-30f, 0, 0);   // holding the lead
                if (dog) dog.localPosition = new Vector3(0.5f, Mathf.Abs(Mathf.Sin(phase * 1.6f)) * 0.03f, 1.2f + Mathf.Sin(phase * 0.3f) * 0.2f);

                Greet(dm);
            }

            private NpcMover mover;
            private bool patrolling;
            private int wp;

            private System.Collections.IEnumerator Patrol()
            {
                patrolling = true;
                int step = 1; int failures = 0;
                while (root != null && root.gameObject.activeInHierarchy && mover != null && mover.OnNavMesh)
                {
                    int next = wp + step;
                    if (next < 0 || next >= path.Length) { step = -step; yield return new WaitForSeconds(Random.Range(3f, 7f)); continue; }   // stands a while at the end, the dog sniffs
                    bool end = next == 0 || next == path.Length - 1;
                    yield return mover.GoTo(path[next], end ? 0.3f : 0.7f, end);
                    if (mover.Last == NpcMover.Result.Reached) { wp = next; failures = 0; }
                    else
                    {
                        failures++;
                        if (failures >= 3) { step = -step; failures = 0; }       // way ahead is shut: turn round and walk back
                        yield return new WaitForSeconds(2f);
                    }
                }
                patrolling = false;
            }

            private void Greet(int dm)
            {
                if (!greeted && life.player && Vector3.Distance(life.player.position, root.position) < 3.2f)
                {
                    greeted = true;
                    bool morning = dm > 900;
                    int night = StoryClock.Day;
                    string line = morning ? "\"Guete Morge. Scho fertig?\" The dog sniffs your shoes."
                        : night >= 3 ? "\"N'Abig.\" He doesn't stop. \"Sie händ wieder Liecht gha, die ganz Nacht.\" (Your light was on again. All night.)"
                        : "\"Guete Abig. Wieder uf d'Nachtschicht?\" The dog wags at you.";
                    HUD.Notify(line);
                    SaveManager.SetFlag($"met_neighbour_d{night}");
                }
            }
        }
    }
}
