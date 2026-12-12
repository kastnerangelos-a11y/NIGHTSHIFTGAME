using UnityEngine;

namespace NightShift.Audio
{
    public enum AmbientKind { Rain, Hum, FridgeHum, Drone, Static }

    /// <summary>Plays a looping spatial (or 2D) ambient sound. Uses a procedural clip if none is assigned.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class AmbientLoop : MonoBehaviour
    {
        public AmbientKind kind = AmbientKind.Hum;
        public AudioClip overrideClip;
        [Range(0, 1)] public float volume = 0.3f;
        [Range(0, 1)] public float spatialBlend = 1f;
        public float maxDistance = 8f;
        public bool playOnStart = true;

        private AudioSource source;
        public AudioSource Source => source;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.clip = overrideClip != null ? overrideClip : Resolve(kind);
            source.loop = true;
            source.volume = volume;
            source.spatialBlend = spatialBlend;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 0.5f;
            source.maxDistance = maxDistance;
            source.playOnAwake = false;
        }

        private void Start()
        {
            if (playOnStart) { source.time = Random.Range(0f, source.clip.length * 0.9f); source.Play(); }
        }

        public static AudioClip Resolve(AmbientKind k)
        {
            switch (k)
            {
                case AmbientKind.Rain: return ProceduralAudio.Rain();
                case AmbientKind.FridgeHum: return ProceduralAudio.Hum(60f, "fridge");
                case AmbientKind.Drone: return ProceduralAudio.Drone();
                case AmbientKind.Static: return ProceduralAudio.Static();
                default: return ProceduralAudio.Hum(50f);
            }
        }
    }
}
