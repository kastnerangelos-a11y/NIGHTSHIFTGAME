using NightShift.Core;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>
    /// CCTV monitor in the office. Low-res render texture fed by a few disabled cameras that are rendered
    /// manually at a few frames per second, cycling every 6 seconds. Grainy, laggy, cheap.
    /// </summary>
    public class SecurityMonitor : MonoBehaviour
    {
        [SerializeField] private Camera[] cameras;
        [SerializeField] private string[] labels;
        [SerializeField] private Renderer screen;
        [SerializeField] private TextMesh overlay;
        [SerializeField] private float fps = 6f;
        [SerializeField] private float cycleSeconds = 6f;

        private RenderTexture rt;
        private int current;
        private float nextFrame, nextCycle, holdUntil, glitchUntil;

        public static SecurityMonitor Instance { get; private set; }
        public int CurrentCamera => current;
        public Camera[] Cameras => cameras;
        private void Awake() => Instance = this;

        /// <summary>Switch to camera i and stay there for seconds (horror: "look at CAM 4").</summary>
        public void HoldCamera(int i, float seconds)
        {
            if (cameras == null || i < 0 || i >= cameras.Length) return;
            current = i; holdUntil = Time.time + seconds; nextCycle = holdUntil; nextFrame = 0f;
            Glitch(0.6f);
        }

        /// <summary>Picture tears and a burst of static from the speaker.</summary>
        public void Glitch(float seconds)
        {
            glitchUntil = Time.time + seconds;
            Audio.SFX.PlayFar(Audio.ProceduralAudio.Static(), transform.position + Vector3.up * 0.4f, 0.6f, 12f, 1.3f);
        }

        private void Start()
        {
            rt = new RenderTexture(320, 240, 16) { filterMode = FilterMode.Point, name = "CCTV" };
            foreach (var c in cameras) { c.enabled = false; c.targetTexture = rt; }
            var m = screen.material;
            m.mainTexture = rt;
            // the screen cube's face maps the render texture rotated by 180 degrees: flip both axes back
            m.mainTextureScale = new Vector2(-1f, -1f);
            m.mainTextureOffset = new Vector2(1f, 1f);
            m.SetTexture("_EmissionMap", rt);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(0.9f, 1f, 0.9f));
            nextCycle = Time.time + cycleSeconds;
        }

        private void OnDestroy() { if (rt) rt.Release(); if (Instance == this) Instance = null; }

        private void Update()
        {
            if (cameras == null || cameras.Length == 0) return;
            if (Time.time >= nextCycle && Time.time >= holdUntil) { current = (current + 1) % cameras.Length; nextCycle = Time.time + cycleSeconds; }
            if (Time.time < nextFrame) return;
            bool glitch = Time.time < glitchUntil;
            nextFrame = Time.time + 1f / (glitch ? fps * 2f : fps);
            // Only bother rendering when the player could plausibly see it (renderer visible to some camera).
            if (!screen.isVisible) return;
            var cam = cameras[current];
            if (glitch)
            {
                // torn picture: random vertical squash / offset of the projection for a frame
                var r = cam.rect; cam.rect = new Rect(0, Random.Range(-0.15f, 0.15f), 1, 1);
                cam.Render();
                cam.rect = r;
            }
            else cam.Render();
            if (overlay)
            {
                string t = GameClock.Instance != null ? GameClock.Instance.TimeString : "--:--";
                string label = labels != null && current < labels.Length ? labels[current] : $"CAM {current + 1}";
                bool old = Time.time < dateOverrideUntil;
                string date = old ? dateOverride : Story.StoryClock.Today.ToString("dd.MM.yyyy");
                if (old && timeOverride != null) t = timeOverride;
                overlay.text = $"{label}   {date}  {t}:{Mathf.FloorToInt(Time.time * 7) % 60:00}  ● REC";
            }
        }

        private string dateOverride, timeOverride;
        private float dateOverrideUntil;

        /// <summary>For a few seconds the stamp shows another date (and optionally time): Lea's week in 2019.</summary>
        public void ShowDate(string date, string time, float seconds)
        {
            dateOverride = date; timeOverride = time; dateOverrideUntil = Time.time + seconds;
            nextFrame = 0f;
        }

        public bool ShowingOldDate => Time.time < dateOverrideUntil;

        /// <summary>True when the player is standing at the monitor looking at the screen.</summary>
        public bool Watched(Camera playerCam, float maxDistance = 2.6f)
        {
            if (playerCam == null || screen == null) return false;
            var p = screen.bounds.center;
            if (Vector3.Distance(playerCam.transform.position, p) > maxDistance) return false;
            var v = playerCam.WorldToViewportPoint(p);
            return v.z > 0 && v.x > 0.2f && v.x < 0.8f && v.y > 0.15f && v.y < 0.85f;
        }
    }
}
