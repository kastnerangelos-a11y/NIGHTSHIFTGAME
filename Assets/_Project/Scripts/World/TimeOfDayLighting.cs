using System.Collections.Generic;
using NightShift.Story;
using UnityEngine;

namespace NightShift.World
{
    /// <summary>
    /// The December night over Merlischachen, driven by the game clock. At 18:00 there is still a little blue
    /// over the lake; it is fully dark by 19:00. The deepest hours are 01:00–04:30. From 05:30 the sky over the
    /// Rigi turns a dirty grey-blue (you walk home in it).
    /// Like many Swiss communes, Merlischachen switches part of its street lighting off at night
    /// ("Nachtabschaltung", 01:00–05:00): every third lamp goes dark, and on nights the walk feels longer, more.
    /// </summary>
    public class TimeOfDayLighting : MonoBehaviour
    {
        [SerializeField] private Light skyGlow;
        [SerializeField] private Camera targetCamera;

        private Color ambSky, ambEq, ambGround, fog;
        private float glow, fogDensity;
        private readonly List<Light> lamps = new List<Light>();
        private readonly List<float> lampBase = new List<float>();
        private readonly List<Renderer> lampHeads = new List<Renderer>();
        private float next;
        private readonly Dictionary<Renderer, Material> headOn = new Dictionary<Renderer, Material>();
        private readonly Dictionary<Material, Material> offMats = new Dictionary<Material, Material>();

        private Material OffMaterial(Material on)
        {
            if (on == null) return null;
            if (offMats.TryGetValue(on, out var m)) return m;
            m = new Material(on) { name = on.name + "_Off" };
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            m.color = new Color(0.35f, 0.35f, 0.35f);
            return offMats[on] = m;
        }

        public static float Darkness { get; private set; } = 1f;
        public static bool LampsReduced { get; private set; }

        private void Start()
        {
            ambSky = RenderSettings.ambientSkyColor; ambEq = RenderSettings.ambientEquatorColor; ambGround = RenderSettings.ambientGroundColor;
            fog = RenderSettings.fogColor; fogDensity = RenderSettings.fogDensity;
            if (skyGlow) glow = skyGlow.intensity;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.transform.parent == null || l.transform.parent.name != "StreetLamp") continue;
                lamps.Add(l); lampBase.Add(l.intensity);
                var head = l.transform.parent.Find("Head");
                lampHeads.Add(head ? head.GetComponent<Renderer>() : null);
            }
            Apply(true);
        }

        private void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 1f;
            Apply(false);
        }

        /// <summary>0 = residual daylight, 1 = deepest night.</summary>
        public static float DarknessAt(int dm)
        {
            if (dm < 360) return 0.55f;                                         // (afternoon, never seen)
            if (dm < 420) return Mathf.Lerp(0.72f, 0.95f, (dm - 360) / 60f);    // 18:00–19:00 dusk ends
            if (dm < 780) return Mathf.Lerp(0.95f, 1f, (dm - 420) / 360f);
            if (dm < 1050) return 1f;                                           // 01:00–05:30
            if (dm < 1170) return Mathf.Lerp(1f, 0.62f, (dm - 1050) / 120f);    // 05:30–07:30 grey dawn
            return 0.62f;
        }

        private void Apply(bool force)
        {
            int dm = StoryClock.NowDayMinute;
            float d = DarknessAt(dm);
            Darkness = d;
            float lift = Mathf.InverseLerp(1f, 0.6f, d);                         // 0 at night, 1 at dawn/dusk
            bool morning = dm > 900;
            var tint = morning ? new Color(0.62f, 0.66f, 0.74f) : new Color(0.32f, 0.4f, 0.6f);
            RenderSettings.ambientSkyColor = Color.Lerp(ambSky, tint * 0.55f, lift);
            RenderSettings.ambientEquatorColor = Color.Lerp(ambEq, tint * 0.4f, lift);
            RenderSettings.ambientGroundColor = Color.Lerp(ambGround, tint * 0.12f, lift);
            RenderSettings.fogColor = Color.Lerp(fog, tint * 0.45f, lift);
            RenderSettings.fogDensity = Mathf.Lerp(fogDensity, fogDensity * (morning ? 1.6f : 0.9f), lift);  // morning mist off the lake
            if (skyGlow) { skyGlow.intensity = Mathf.Lerp(glow, glow * 3.2f, lift); skyGlow.color = Color.Lerp(new Color(0.55f, 0.6f, 0.75f), tint, lift); }
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera) targetCamera.backgroundColor = Color.Lerp(fog, tint * 0.45f, lift);

            bool reduced = dm >= 780 && dm < 1020;
            bool extra = reduced && DailyChanges.IsActive("longer_walk");
            LampsReduced = reduced;
            for (int i = 0; i < lamps.Count; i++)
            {
                if (lamps[i] == null) continue;
                bool off = reduced && (i % 3 == 1 || (extra && i % 3 == 2));
                bool dawnOff = dm >= 1140;                                       // 07:00: lamps off at first light
                bool on = !off && !dawnOff;
                if (lamps[i].enabled != on || force)
                {
                    lamps[i].enabled = on;
                    var h = lampHeads[i];
                    if (h)
                    {
                        if (!headOn.ContainsKey(h)) headOn[h] = h.sharedMaterial;
                        h.sharedMaterial = on ? headOn[h] : OffMaterial(headOn[h]);
                    }
                }
            }
        }
    }
}
