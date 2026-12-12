using System.Collections;
using NightShift.Core;
using NightShift.Horror;
using NightShift.Shift;
using UnityEngine;

namespace NightShift.Audio
{
    /// <summary>
    /// What the village and the station sound like on a rainy night, mixed around the player:
    ///  - rain and gusting wind outside; inside the shop they turn into a muffled wash and drumming on the roof;
    ///  - far-off life at long, irregular intervals (an owl, cowbells, a dog, a car on the wet road, a train on the
    ///    lake line, a gust in the trees) - and none of it once the player is frightened: the night goes quiet;
    ///  - the church bell striking the hour from the real tower;
    ///  - in the shop, the fridge compressor cutting in and out and the tubes ticking.
    /// Placed in the Village scene by the builder.
    /// </summary>
    public class Soundscape : MonoBehaviour
    {
        public static Soundscape Instance { get; private set; }

        public Vector3 churchPos;
        public bool hasChurch;
        [Range(0f, 1f)] public float rainVolume = 0.5f, windVolume = 0.32f, roofVolume = 0.3f;
        [Tooltip("Seconds between far-off sounds (min, max).")]
        public Vector2 eventGap = new Vector2(16f, 42f);

        /// <summary>0 outside, 1 inside a building: roof overhead and walls around (smoothed).</summary>
        public float Indoors { get; private set; }
        /// <summary>0 under the open sky, 1 under any roof, including the open forecourt canopy (smoothed).</summary>
        public float Covered { get; private set; }
        private float shelterTimer, wantIndoors, wantCovered;
        /// <summary>Far-off sounds played so far, and bell strikes (for the smoke test).</summary>
        public int EventsPlayed { get; private set; }
        public int BellStrikes { get; private set; }
        public bool CompressorOn { get; private set; } = true;

        private AudioSource rain, wind, roof;
        private AudioLowPassFilter rainLp, windLp;
        private Transform listener;
        private float nextEvent, nextTick, compressorTimer, trainCooldown;
        private AmbientLoop fridge; private float fridgeBase, fridgeVol;
        private bool clockHooked;
        private int lastEvent = -1;

        private void Awake()
        {
            Instance = this;
            rain = Loop("Rain", ProceduralAudio.RainOpen(), out rainLp);
            wind = Loop("Wind", ProceduralAudio.Wind(), out windLp);
            roof = Loop("RoofRain", ProceduralAudio.RoofRain(), out _);
            roof.volume = 0f;
        }

        private AudioSource Loop(string name, AudioClip clip, out AudioLowPassFilter lp)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.loop = true; s.spatialBlend = 0f; s.playOnAwake = false; s.volume = 0f; s.priority = 40;
            lp = go.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = 22000f;
            s.time = Random.Range(0f, clip.length * 0.9f);
            s.Play();
            return s;
        }

        private void Start()
        {
            var cam = Camera.main; listener = cam ? cam.transform : transform;
            nextEvent = Random.Range(8f, 16f); nextTick = Random.Range(5f, 12f);
            compressorTimer = Random.Range(25f, 50f);
            // the shop's fridge hum is the compressor
            if (ShopZone.Instance)
            {
                float best = 20f * 20f;
                foreach (var a in FindObjectsByType<AmbientLoop>(FindObjectsSortMode.None))
                {
                    if (a.kind != AmbientKind.FridgeHum) continue;
                    float d = (a.transform.position - ShopZone.Instance.transform.position).sqrMagnitude;
                    if (d < best) { best = d; fridge = a; }
                }
                if (fridge) { fridgeBase = fridge.volume; fridgeVol = fridgeBase; }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (clockHooked && GameClock.Instance) GameClock.Instance.MinuteChanged -= OnMinute;
        }

        private void Update()
        {
            if (!clockHooked && GameClock.Instance) { GameClock.Instance.MinuteChanged += OnMinute; clockHooked = true; }
            if (!listener) { var cam = Camera.main; if (!cam) return; listener = cam.transform; }
            float dt = Time.deltaTime, master = SFX.MasterVolume;
            // where the listener stands, read from the real geometry: roof overhead? walls around?
            shelterTimer -= dt;
            if (shelterTimer <= 0f)
            {
                shelterTimer = 0.2f;
                bool covered = NightShift.Weather.Shelter.Covered(listener.position);
                float walls = covered ? NightShift.Weather.Shelter.Enclosure(listener.position) : 0f;
                wantCovered = covered ? 1f : 0f;
                wantIndoors = covered ? Mathf.InverseLerp(0.5f, 0.8f, walls) : 0f;
            }
            float fade = Mathf.Min(dt, 0.04f);                              // a hitch must not make the mix jump
            Indoors = Mathf.MoveTowards(Indoors, wantIndoors, fade / 0.9f);
            Covered = Mathf.MoveTowards(Covered, wantCovered, fade / 0.7f);
            float fear = Fear.Level;
            var weather = NightShift.Weather.RainFollower.Instance;
            float hard = weather ? Mathf.Lerp(0.55f, 1.25f, Mathf.InverseLerp(0.45f, 1.6f, weather.Intensity)) : 1f;

            // rain and wind: full under the open sky; under the canopy the rain around you is a little quieter and the
            // drumming overhead comes in; indoors both turn into a dull wash through the walls
            float cutoff = Mathf.Lerp(22000f, 900f, Indoors);
            rainLp.cutoffFrequency = cutoff; windLp.cutoffFrequency = Mathf.Lerp(22000f, 500f, Indoors);
            rain.volume = rainVolume * hard * Mathf.Lerp(1f, 0.3f, Indoors) * Mathf.Lerp(1f, 0.8f, Covered) * master;
            float gust = 0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 0.05f, 3.1f);
            wind.volume = windVolume * gust * Mathf.Lerp(1f, 0.35f, Indoors) * (1f - 0.6f * Mathf.Clamp01(fear * 1.4f)) * master;
            wind.pitch = 0.92f + 0.16f * Mathf.PerlinNoise(Time.time * 0.03f, 9.7f);
            roof.volume = roofVolume * hard * Mathf.Max(Indoors, Covered * 0.85f) * master;

            // far-off sounds, outside only, and never while the player is afraid
            trainCooldown -= dt;
            nextEvent -= dt * (1f - Indoors);
            if (nextEvent <= 0f)
            {
                nextEvent = Random.Range(eventGap.x, eventGap.y);
                if (fear < 0.45f) PlayDistant();
            }

            // the shop: tubes ticking, compressor cycling
            if (Indoors > 0.5f)
            {
                nextTick -= dt;
                if (nextTick <= 0f)
                {
                    nextTick = Random.Range(7f, 22f);
                    var p = listener.position + new Vector3(Random.Range(-3.5f, 3.5f), 1.1f, Random.Range(-3.5f, 3.5f));
                    SFX.Play(ProceduralAudio.Click(), p, 0.07f, 0.2f);
                }
            }
            if (fridge && fridge.Source)
            {
                compressorTimer -= dt;
                if (compressorTimer <= 0f)
                {
                    CompressorOn = !CompressorOn;
                    compressorTimer = CompressorOn ? Random.Range(45f, 80f) : Random.Range(22f, 40f);
                    SFX.Play(ProceduralAudio.Compressor(CompressorOn), fridge.transform.position, 0.5f);
                }
                fridgeVol = Mathf.MoveTowards(fridgeVol, CompressorOn ? fridgeBase : fridgeBase * 0.12f, dt * fridgeBase * 2.5f);
                fridge.Source.volume = fridgeVol;
            }
        }

        /// <summary>One sound from somewhere out in the dark. Returns what it was (for the smoke test).</summary>
        public string PlayDistant()
        {
            int pick;
            do { pick = Random.Range(0, 6); } while (pick == lastEvent || (pick == 4 && trainCooldown > 0f));
            lastEvent = pick;
            float ang = Random.Range(0f, Mathf.PI * 2f);
            Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            Vector3 at(float dist, float up) => listener.position + dir * dist + Vector3.up * up;
            string what;
            switch (pick)
            {
                case 0: what = "owl"; SFX.PlayFar(ProceduralAudio.Owl(), at(Random.Range(45f, 80f), 9f), 0.75f, 170f, Random.Range(0.94f, 1.03f)); break;
                case 1: what = "cowbells"; SFX.PlayFar(ProceduralAudio.Cowbell(), at(Random.Range(70f, 110f), 12f), 0.6f, 210f, Random.Range(0.92f, 1.06f)); break;
                case 2: what = "dog"; SFX.PlayFar(ProceduralAudio.DogBark(), at(Random.Range(60f, 100f), 2f), 0.6f, 190f, Random.Range(0.85f, 1.05f)); break;
                case 3: what = "car"; SFX.PlayFar(ProceduralAudio.CarPass(), at(Random.Range(55f, 90f), 1f), 0.55f, 180f, Random.Range(0.9f, 1.1f)); break;
                case 4: what = "train"; trainCooldown = 150f; SFX.PlayFar(ProceduralAudio.Train(), at(Random.Range(90f, 130f), 0f), 0.8f, 260f); break;
                default: what = "leaves"; SFX.PlayFar(ProceduralAudio.Leaves(), at(Random.Range(8f, 16f), 5f), 0.5f, 40f, Random.Range(0.9f, 1.1f)); break;
            }
            EventsPlayed++;
            return what;
        }

        private void OnMinute(int hour, int minute)
        {
            if (minute != 0 || !isActiveAndEnabled) return;
            int strikes = hour % 12 == 0 ? 12 : hour % 12;
            StartCoroutine(Strike(strikes));
        }

        /// <summary>Strikes the hour from the church tower (public so the smoke test can ring it).</summary>
        public IEnumerator Strike(int strikes)
        {
            Vector3 at = hasChurch ? churchPos : (listener ? listener.position : transform.position) + new Vector3(180f, 25f, 90f);
            for (int i = 0; i < strikes; i++)
            {
                SFX.PlayFar(ProceduralAudio.ChurchBell(), at, 0.9f, 1300f);
                BellStrikes++;
                yield return new WaitForSeconds(1.85f);
            }
        }
    }
}
