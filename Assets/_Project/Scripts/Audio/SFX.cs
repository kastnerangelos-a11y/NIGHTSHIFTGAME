using UnityEngine;

namespace NightShift.Audio
{
    /// <summary>Tiny pooled one-shot player so interactions never Instantiate audio objects at runtime.</summary>
    public static class SFX
    {
        private const int PoolSize = 8;
        private static AudioSource[] pool;
        private static int next;
        public static float MasterVolume = 1f;

        private static void Ensure()
        {
            if (pool != null && pool[0] != null) return;
            var root = new GameObject("[SFX Pool]");
            Object.DontDestroyOnLoad(root);
            pool = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject("sfx" + i);
                go.transform.SetParent(root.transform);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.maxDistance = 15f;
                pool[i] = s;
            }
        }

        public static void Play(AudioClip clip, Vector3 position, float volume = 1f, float pitchJitter = 0.05f)
        {
            if (clip == null) return;
            Ensure();
            var s = pool[next];
            next = (next + 1) % PoolSize;
            s.transform.position = position;
            s.spatialBlend = 1f;
            s.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            s.PlayOneShot(clip, volume * MasterVolume);
        }

        /// <summary>One-shot with its own source and a custom range (for sounds that must carry, e.g. knocking).</summary>
        public static AudioSource PlayFar(AudioClip clip, Vector3 position, float volume, float maxDistance, float pitch = 1f)
        {
            if (clip == null) return null;
            var go = new GameObject("sfx_far_" + clip.name);
            go.transform.position = position;
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.volume = volume * MasterVolume; s.pitch = pitch;
            s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 1f; s.maxDistance = maxDistance;
            s.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.2f);
            return s;
        }

        /// <summary>Non-positional one-shot (stings, heartbeats, things "in your head").</summary>
        public static void Play2D(AudioClip clip, float volume = 1f)
        {
            if (clip == null) return;
            Ensure();
            var s = pool[next];
            next = (next + 1) % PoolSize;
            s.pitch = 1f;
            s.spatialBlend = 0f;
            s.PlayOneShot(clip, volume * MasterVolume);
            // spatialBlend is reset by the next positional Play on this source
        }
    }
}
