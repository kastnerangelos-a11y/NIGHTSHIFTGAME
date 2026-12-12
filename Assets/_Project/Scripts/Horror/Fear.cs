using NightShift.Audio;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Horror
{
    /// <summary>
    /// The player's fear level (0..1). Scares push it up, it bleeds off slowly when nothing happens.
    /// Drives a heartbeat you can hear, a closing vignette, a little camera tremor and FOV kicks on scares.
    /// Lives on the player; static Instance so horror scripts can call Fear.Scare(...) without references.
    /// </summary>
    public class Fear : MonoBehaviour
    {
        public static Fear Instance { get; private set; }

        [SerializeField] private float decayPerSecond = 0.018f;
        [SerializeField] private float baseFov = 68f;

        public float Value { get; private set; }
        public static float Level => Instance != null ? Instance.Value : 0f;

        private AudioSource heart;
        private Camera cam;
        private float fovKick, shake;

        private void Awake()
        {
            Instance = this;
            cam = GetComponentInChildren<Camera>();
            if (cam) baseFov = cam.fieldOfView;
            heart = gameObject.AddComponent<AudioSource>();
            heart.clip = ProceduralAudio.Heartbeat();
            heart.loop = true; heart.playOnAwake = false; heart.spatialBlend = 0f; heart.volume = 0f;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Raise fear without any effect (slow dread).</summary>
        public static void Add(float amount)
        {
            if (Instance == null) return;
            Instance.Value = Mathf.Clamp01(Instance.Value + amount);
        }

        /// <summary>A proper scare: fear up, sting, static flash, FOV punch and tremor.</summary>
        public static void Scare(float amount, bool sting = true, bool flash = true)
        {
            Add(amount);
            if (sting) SFX.Play2D(ProceduralAudio.Sting(), 0.55f + amount * 0.4f);
            if (flash) HUD.Flash(0.25f + amount * 0.3f, 0.35f + amount * 0.4f);
            Core.ScreenFX.Kick = Mathf.Max(Core.ScreenFX.Kick, 0.012f * Mathf.Clamp01(amount * 2f));
            if (Instance != null) { Instance.fovKick = -7f * Mathf.Clamp01(amount * 2f); Instance.shake = 0.6f + amount; }
        }

        private void Update()
        {
            Value = Mathf.Max(0f, Value - decayPerSecond * Time.deltaTime * (Value > 0.6f ? 0.6f : 1f));

            // heartbeat: audible from ~0.15, faster and louder with fear
            float hv = Mathf.Clamp01((Value - 0.12f) / 0.88f);
            heart.volume = Mathf.Lerp(heart.volume, hv * 0.75f * SFX.MasterVolume, Time.deltaTime * 3f);
            heart.pitch = 0.95f + Value * 0.85f;
            if (heart.volume > 0.01f && !heart.isPlaying) heart.Play();
            else if (heart.volume <= 0.01f && heart.isPlaying) heart.Stop();

            HUD.SetFear(Value);

            if (cam)
            {
                fovKick = Mathf.Lerp(fovKick, 0f, Time.deltaTime * 2.5f);
                cam.fieldOfView = Core.GameSettings.Fov + fovKick - Value * 3f;
                shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime);
                float tremor = shake * 0.8f + Mathf.Max(0f, Value - 0.5f) * 0.6f;
                cam.transform.localRotation = tremor > 0.001f
                    ? Quaternion.Euler((Mathf.PerlinNoise(Time.time * 9f, 0f) - 0.5f) * tremor, (Mathf.PerlinNoise(0f, Time.time * 9f) - 0.5f) * tremor, 0f)
                    : Quaternion.identity;
            }
        }
    }
}
