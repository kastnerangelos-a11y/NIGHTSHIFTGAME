using UnityEngine;

namespace NightShift.Weather
{
    /// <summary>
    /// Keeps a world-space rain emitter above the player so rain falls everywhere without simulating the whole map.
    /// The drops themselves collide with the world (set up by the builder): they die on roofs, the canopy, cars and
    /// the ground, and splash where they land - so it never rains under anything solid, whatever the player does.
    /// This component adds what changes over time: how hard it rains, and the wind that slants it.
    /// </summary>
    public class RainFollower : MonoBehaviour
    {
        public static RainFollower Instance { get; private set; }

        [SerializeField] private Transform target;
        [SerializeField] private float height = 14f;
        [SerializeField] private float leadDistance = 3f;     // emit slightly ahead of where the player looks
        [SerializeField] private ParticleSystem rain;
        [SerializeField] private float baseRate = 2500f;
        [SerializeField] private float fallSpeed = 9f;
        [Tooltip("Wind speed in m/s at calm and in a gust.")]
        [SerializeField] private Vector2 windRange = new Vector2(0.4f, 2.6f);

        /// <summary>0 = dry, 1 = steady rain, up to 2 = downpour (set by weather changes; drifts slowly on its own).</summary>
        public float Intensity { get; private set; } = 1f;
        /// <summary>Current wind in world space, m/s (shared with the soundscape so gusts are heard and seen together).</summary>
        public Vector3 Wind { get; private set; }
        public ParticleSystem Rain => rain;

        [SerializeField] private float coveredLead = 12f;
        private float lead = 3f, coverTimer;
        private bool covered;
        private Camera cam;
        private float baseIntensity = 1f, windAngle;

        private static readonly int RainGlobal = Shader.PropertyToID("_NSRain");
        private void Awake() { Instance = this; windAngle = Random.Range(0f, 360f); }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Start()
        {
            if (target == null)
            {
                var p = GameObject.FindWithTag("Player");
                if (p) target = p.transform;
            }
            cam = Camera.main;
            if (rain == null) rain = GetComponent<ParticleSystem>();
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float t = Time.time;
            // rain comes in waves: drizzle, steady, heavy - minutes apart, never switching abruptly
            float wave = Mathf.PerlinNoise(t * 0.011f, 7.3f);                       // 0..1
            Intensity = baseIntensity * Mathf.Lerp(0.45f, 1.6f, Mathf.SmoothStep(0f, 1f, wave));
            // wind: direction wanders, strength gusts
            windAngle += (Mathf.PerlinNoise(t * 0.02f, 21.7f) - 0.5f) * 14f * Time.deltaTime;
            float gust = Mathf.PerlinNoise(t * 0.05f, 3.1f);                         // same curve the soundscape uses for wind volume
            float speed = Mathf.Lerp(windRange.x, windRange.y, gust * gust) * Mathf.Lerp(0.7f, 1.2f, wave);
            Wind = Quaternion.Euler(0f, windAngle, 0f) * Vector3.forward * speed;

            Shader.SetGlobalFloat(RainGlobal, Intensity);                              // how wet the window panes are (RainGlass.shader)
            if (rain != null)
            {
                var em = rain.emission; em.rateOverTime = baseRate * Intensity;
                var vel = rain.velocityOverLifetime;
                vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = Wind.x; vel.y = 0f; vel.z = Wind.z;
            }
            Vector3 fwd = cam != null ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized : Vector3.zero;
            // under a roof the rain you can see is the rain in front of you, out through the windows and past the canopy edge:
            // the field of drops moves that way instead of being wasted on the roof overhead
            coverTimer -= Time.deltaTime;
            if (coverTimer <= 0f) { coverTimer = 0.25f; covered = Shelter.Covered(target.position + Vector3.up * 1.6f); }
            lead = Mathf.MoveTowards(lead, covered ? coveredLead : leadDistance, 6f * Time.deltaTime);
            // start the drops upwind so the slanted rain still lands around the player
            transform.position = target.position + Vector3.up * height + fwd * lead - Wind * (height / fallSpeed);
        }

        /// <summary>0 = dry, 1 = normal rain, 2 = downpour.</summary>
        public void SetIntensity(float k) => baseIntensity = Mathf.Max(0f, k);
    }
}
