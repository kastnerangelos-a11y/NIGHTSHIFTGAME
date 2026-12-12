using System.Collections.Generic;
using UnityEngine;

namespace NightShift.Audio
{
    /// <summary>
    /// Generates placeholder AudioClips in code so the project has sound with zero imported assets.
    /// Clips are cached; replace them with real recordings by assigning clips on the components.
    /// </summary>
    public static partial class ProceduralAudio
    {
        private const int Rate = 44100;
        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        private static AudioClip Make(string name, float seconds, System.Func<int, float, float> sample)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(sample(i, (float)i / Rate), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            Cache[name] = clip;
            return clip;
        }

        // Deterministic noise so clips are stable between runs.
        private static uint seed = 22222;
        private static float Noise()
        {
            seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
            return (seed / (float)uint.MaxValue) * 2f - 1f;
        }

        /// <summary>Loopable filtered noise, sounds like rain on a roof.</summary>
        public static AudioClip Rain()
        {
            float lp = 0f;
            return Make("rain", 6f, (i, t) =>
            {
                lp += (Noise() - lp) * 0.35f;
                float drops = Noise() > 0.9995f ? Noise() * 0.6f : 0f;
                float fade = Mathf.Min(1f, Mathf.Min(t, 6f - t) * 4f); // soften loop seam
                return (lp * 0.35f + drops) * fade;
            });
        }

        /// <summary>50Hz mains hum with harmonics, for fluorescent tubes and fridges.</summary>
        public static AudioClip Hum(float baseHz = 50f, string id = "hum")
        {
            return Make(id + baseHz, 2f, (i, t) =>
                0.25f * Mathf.Sin(2 * Mathf.PI * baseHz * t) +
                0.12f * Mathf.Sin(2 * Mathf.PI * baseHz * 2 * t) +
                0.06f * Mathf.Sin(2 * Mathf.PI * baseHz * 3 * t) + Noise() * 0.01f);
        }

        /// <summary>Short dull thud for footsteps. variant changes pitch/texture.</summary>
        public static AudioClip Footstep(int variant)
        {
            float lp = 0f;
            float f = 70f + variant * 13f;
            return Make("step" + variant, 0.18f, (i, t) =>
            {
                lp += (Noise() - lp) * 0.15f;
                float env = Mathf.Exp(-t * 32f);
                return (lp * 0.9f + Mathf.Sin(2 * Mathf.PI * f * t) * 0.5f) * env;
            });
        }

        public static AudioClip Click()
        {
            return Make("click", 0.06f, (i, t) => (Noise() * 0.6f + Mathf.Sin(2 * Mathf.PI * 1800 * t) * 0.4f) * Mathf.Exp(-t * 90f));
        }

        public static AudioClip DoorCreak()
        {
            return Make("creak", 0.9f, (i, t) =>
            {
                float f = 180f + Mathf.Sin(t * 9f) * 40f + t * 60f;
                float grain = Mathf.Sin(2 * Mathf.PI * f * t) * (0.5f + 0.5f * Mathf.Sin(t * 230f));
                return grain * 0.35f * Mathf.Sin(Mathf.PI * t / 0.9f);
            });
        }

        public static AudioClip Knock()
        {
            return Make("knock", 1.2f, (i, t) =>
            {
                float sum = 0f;
                float[] hits = { 0f, 0.28f, 0.56f };
                foreach (var h in hits)
                {
                    float dt = t - h;
                    if (dt >= 0f) sum += (Mathf.Sin(2 * Mathf.PI * 110 * dt) + Noise() * 0.4f) * Mathf.Exp(-dt * 40f);
                }
                return sum * 0.7f;
            });
        }

        /// <summary>Very low drone used as the base tension layer.</summary>
        public static AudioClip Drone()
        {
            return Make("drone", 8f, (i, t) =>
            {
                float wob = Mathf.Sin(2 * Mathf.PI * 0.125f * t);
                return 0.22f * Mathf.Sin(2 * Mathf.PI * 41f * t + wob * 2f) + 0.1f * Mathf.Sin(2 * Mathf.PI * 61.5f * t);
            });
        }

        /// <summary>Muffled TV static.</summary>
        public static AudioClip Static()
        {
            return Make("static", 3f, (i, t) => Noise() * 0.18f * (0.8f + 0.2f * Mathf.Sin(t * 13f)));
        }

        /// <summary>Barcode scanner beep.</summary>
        public static AudioClip Beep()
        {
            return Make("beep", 0.11f, (i, t) => Mathf.Sin(2 * Mathf.PI * 2700f * t) * 0.35f * Mathf.Min(1f, (0.11f - t) * 60f));
        }

        /// <summary>Two-tone shop door chime (ding-dong).</summary>
        public static AudioClip Chime()
        {
            return Make("chime", 1.6f, (i, t) =>
            {
                float a = Mathf.Sin(2 * Mathf.PI * 1318.5f * t) * Mathf.Exp(-t * 3f);
                float dt = t - 0.42f;
                float b = dt > 0 ? Mathf.Sin(2 * Mathf.PI * 1046.5f * dt) * Mathf.Exp(-dt * 2.5f) : 0f;
                return (a + b) * 0.28f;
            });
        }

        /// <summary>Loopable idling petrol engine.</summary>
        public static AudioClip Engine()
        {
            float lp = 0f;
            return Make("engine", 2f, (i, t) =>
            {
                lp += (Noise() - lp) * 0.08f;
                float firing = Mathf.Sin(2 * Mathf.PI * 28f * t) * 0.35f + Mathf.Sin(2 * Mathf.PI * 56f * t) * 0.2f + Mathf.Sin(2 * Mathf.PI * 84f * t) * 0.08f;
                return (firing * (0.8f + 0.2f * Mathf.Sin(2 * Mathf.PI * 14f * t)) + lp * 0.4f) * 0.6f;
            });
        }

        /// <summary>Pneumatic sliding door.</summary>
        public static AudioClip Whoosh()
        {
            float lp = 0f;
            return Make("whoosh", 0.8f, (i, t) => { lp += (Noise() - lp) * 0.05f; return lp * Mathf.Sin(Mathf.PI * t / 0.8f) * 0.9f; });
        }

        /// <summary>Wet mop strokes.</summary>
        public static AudioClip Scrub()
        {
            float lp = 0f;
            return Make("scrub", 2.4f, (i, t) => { lp += (Noise() - lp) * 0.3f; return lp * 0.5f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 5.5f)), 2f); });
        }

        /// <summary>Cash drawer: mechanical clack and a small bell.</summary>
        public static AudioClip Till()
        {
            return Make("till", 0.9f, (i, t) =>
                (Noise() * 0.7f * Mathf.Exp(-t * 60f)) + Mathf.Sin(2 * Mathf.PI * 2200f * t) * 0.2f * Mathf.Exp(-t * 6f) + Mathf.Sin(2 * Mathf.PI * 3300f * t) * 0.08f * Mathf.Exp(-t * 8f));
        }

        public static AudioClip Chew()
        {
            return Make("chew", 1.4f, (i, t) => Noise() * 0.3f * Mathf.Max(0f, Mathf.Sin(t * 14f)) * Mathf.Exp(-t * 1.2f));
        }

        // ------------------------------------------------------------------ horror (Phase 5)

        /// <summary>One loopable "lub-dub" heartbeat cycle (1 s). Pitch it up for a faster pulse.</summary>
        public static AudioClip Heartbeat()
        {
            return Make("heartbeat", 1f, (i, t) =>
            {
                float s = 0f;
                float a = t - 0.02f, b = t - 0.30f;
                if (a > 0) s += Mathf.Sin(2 * Mathf.PI * 52f * a) * Mathf.Exp(-a * 22f);
                if (b > 0) s += Mathf.Sin(2 * Mathf.PI * 44f * b) * Mathf.Exp(-b * 26f) * 0.7f;
                return s * 0.9f;
            });
        }

        /// <summary>Scare sting: dissonant cluster swelling out of noise, then a hard cut.</summary>
        public static AudioClip Sting()
        {
            float lp = 0f;
            return Make("sting", 2.6f, (i, t) =>
            {
                lp += (Noise() - lp) * 0.2f;
                float swell = Mathf.Clamp01(t / 0.12f) * Mathf.Exp(-t * 1.3f);
                float cluster = Mathf.Sin(2 * Mathf.PI * 233f * t) + Mathf.Sin(2 * Mathf.PI * 247f * t) * 0.8f +
                                Mathf.Sin(2 * Mathf.PI * 349f * t) * 0.6f + Mathf.Sin(2 * Mathf.PI * 466f * t + Mathf.Sin(t * 31f)) * 0.5f;
                float hit = Mathf.Sin(2 * Mathf.PI * 38f * t) * Mathf.Exp(-t * 4f) * 1.4f;
                return (cluster * 0.16f + lp * 0.5f) * swell + hit * 0.5f;
            });
        }

        /// <summary>Breathy, unintelligible whisper: band-limited noise with syllable-like bursts.</summary>
        public static AudioClip Whisper()
        {
            float lp = 0f, hp = 0f, prev = 0f;
            return Make("whisper", 2.6f, (i, t) =>
            {
                float n = Noise();
                lp += (n - lp) * 0.45f;
                hp = lp - prev; prev = lp;      // crude band-pass around the "s/sh" region
                float syll = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 11.3f + Mathf.Sin(t * 3.1f) * 2f)), 3f);
                float env = Mathf.Sin(Mathf.PI * t / 2.6f);
                return (hp * 1.6f + lp * 0.15f) * syll * env * 0.8f;
            });
        }

        /// <summary>Mains dropping out: hum sliding down to nothing with a relay clack.</summary>
        public static AudioClip PowerDown()
        {
            float phase = 0f;
            return Make("powerdown", 1.8f, (i, t) =>
            {
                float f = 100f * Mathf.Exp(-t * 1.6f) + 8f;
                phase += 2 * Mathf.PI * f / Rate;
                float clack = t < 0.05f ? Noise() * Mathf.Exp(-t * 80f) * 1.2f : 0f;
                return Mathf.Sin(phase) * 0.35f * Mathf.Exp(-t * 1.2f) + clack;
            });
        }

        /// <summary>Lights coming back: relay clack and a tube ballast tick.</summary>
        public static AudioClip PowerUp()
        {
            return Make("powerup", 0.7f, (i, t) =>
            {
                float s = t < 0.04f ? Noise() * Mathf.Exp(-t * 90f) : 0f;
                float dt = t - 0.25f;
                if (dt > 0) s += (Noise() * 0.5f + Mathf.Sin(2 * Mathf.PI * 100f * dt) * 0.3f) * Mathf.Exp(-dt * 25f);
                return s;
            });
        }

        /// <summary>Fingernail tapping on glass, three times.</summary>
        public static AudioClip GlassTap()
        {
            return Make("glasstap", 1.3f, (i, t) =>
            {
                float s = 0f;
                foreach (var h in new[] { 0f, 0.36f, 0.72f })
                {
                    float dt = t - h;
                    if (dt >= 0f) s += (Mathf.Sin(2 * Mathf.PI * 2900f * dt) * 0.5f + Mathf.Sin(2 * Mathf.PI * 4300f * dt) * 0.3f + Noise() * 0.3f) * Mathf.Exp(-dt * 70f);
                }
                return s * 0.6f;
            });
        }

        /// <summary>A cardboard box falling off a shelf: scrape, thud, settle.</summary>
        public static AudioClip BoxFall()
        {
            float lp = 0f;
            return Make("boxfall", 1.0f, (i, t) =>
            {
                lp += (Noise() - lp) * 0.12f;
                float scrape = t < 0.15f ? lp * 0.4f : 0f;
                float dt = t - 0.32f;
                float thud = dt > 0 ? (lp * 1.2f + Mathf.Sin(2 * Mathf.PI * 65f * dt)) * Mathf.Exp(-dt * 18f) : 0f;
                float d2 = t - 0.52f;
                float settle = d2 > 0 ? lp * 0.4f * Mathf.Exp(-d2 * 30f) : 0f;
                return scrape + thud * 0.8f + settle;
            });
        }

        /// <summary>Short radio station ident: three soft tones over hiss.</summary>
        public static AudioClip RadioJingle()
        {
            return Make("radiojingle", 1.6f, (i, t) =>
            {
                float s = Noise() * 0.03f;
                float[] f = { 784f, 659f, 988f };
                for (int k = 0; k < 3; k++)
                {
                    float dt = t - k * 0.32f;
                    if (dt > 0) s += Mathf.Sin(2 * Mathf.PI * f[k] * dt) * 0.22f * Mathf.Exp(-dt * 3.5f);
                }
                return s;
            });
        }

        // ------------------------------------------------------------------ daily life (3.0)

        /// <summary>Phone vibrating twice on a hard surface.</summary>
        public static AudioClip PhoneBuzz()
        {
            return Make("phonebuzz", 0.9f, (i, t) =>
            {
                bool on = t < 0.32f || (t > 0.48f && t < 0.8f);
                if (!on) return 0f;
                float buzz = Mathf.Sin(2 * Mathf.PI * 165f * t) * 0.5f + Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 165f * t)) * 0.25f;
                return buzz * 0.35f * (0.7f + 0.3f * Mathf.Sin(t * 60f));
            });
        }

        /// <summary>Soft UI tap.</summary>
        public static AudioClip PhoneTap() => Make("phonetap", 0.04f, (i, t) => Mathf.Sin(2 * Mathf.PI * 2200f * t) * 0.18f * Mathf.Exp(-t * 140f));

        /// <summary>Keyring jingle.</summary>
        public static AudioClip Keys()
        {
            return Make("keys", 0.7f, (i, t) =>
            {
                float s = 0f;
                for (int k = 0; k < 6; k++)
                {
                    float dt = t - k * 0.09f - (k % 2) * 0.03f;
                    if (dt > 0) s += Mathf.Sin(2 * Mathf.PI * (3100f + k * 530f) * dt) * Mathf.Exp(-dt * 38f) * 0.18f;
                }
                return s + Noise() * 0.01f * Mathf.Exp(-t * 6f);
            });
        }

        /// <summary>Fabric rustle (getting dressed).</summary>
        public static AudioClip Cloth()
        {
            float lp = 0f;
            return Make("cloth", 1.6f, (i, t) => { lp += (Noise() - lp) * 0.12f; return lp * 0.6f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 4.2f)), 3f) * Mathf.Sin(Mathf.PI * t / 1.6f); });
        }

        /// <summary>Running tap water.</summary>
        public static AudioClip Water()
        {
            float lp = 0f;
            return Make("water", 2.2f, (i, t) => { lp += (Noise() - lp) * 0.5f; return lp * 0.25f * Mathf.Min(1f, t * 8f) * Mathf.Min(1f, (2.2f - t) * 4f); });
        }

        /// <summary>A dog barking twice, far away.</summary>
        public static AudioClip DogBark()
        {
            return Make("dogbark", 1.3f, (i, t) =>
            {
                float s = 0f;
                foreach (var h in new[] { 0f, 0.42f })
                {
                    float dt = t - h;
                    if (dt < 0 || dt > 0.22f) continue;
                    float f = 420f - dt * 900f;
                    float env = Mathf.Sin(Mathf.PI * dt / 0.22f);
                    s += (Mathf.Sin(2 * Mathf.PI * f * dt) * 0.6f + Mathf.Sin(2 * Mathf.PI * f * 2.02f * dt) * 0.3f + Noise() * 0.25f) * env;
                }
                return s * 0.5f;
            });
        }

        /// <summary>Roller garage door rattling down.</summary>
        public static AudioClip GarageDoor()
        {
            float lp = 0f;
            return Make("garage", 3.2f, (i, t) =>
            {
                lp += (Noise() - lp) * 0.2f;
                float rattle = Mathf.Abs(Mathf.Sin(t * 70f)) > 0.92f ? Noise() * 0.5f : 0f;
                float end = t > 2.9f ? Mathf.Exp(-(t - 2.9f) * 30f) * Mathf.Sin(2 * Mathf.PI * 90f * t) : 0f;
                return (lp * 0.25f + rattle * 0.35f) * Mathf.Min(1f, t * 3f) * (t < 2.9f ? 1f : 0f) + end * 0.8f;
            });
        }

        /// <summary>A car passing on wet asphalt: tyre hiss swelling and fading.</summary>
        public static AudioClip CarPass()
        {
            float lp = 0f, lp2 = 0f;
            return Make("carpass", 6f, (i, t) =>
            {
                lp += (Noise() - lp) * 0.3f; lp2 += (lp - lp2) * 0.1f;
                float x = (t - 3f) / 1.1f;
                float env = 1f / (1f + x * x);
                float engine = Mathf.Sin(2 * Mathf.PI * (38f - x * 6f) * t) * 0.15f;
                return (lp * 0.35f + lp2 * 0.4f + engine) * env;
            });
        }

        /// <summary>Loopable tyre hiss on wet asphalt + low engine hum, for moving vehicles (3D, loops).</summary>
        public static AudioClip TyreHiss(bool bus = false)
        {
            float lp = 0f, lp2 = 0f;
            float hum = bus ? 52f : 34f;
            return Make(bus ? "busloop" : "tyreloop", 2f, (i, t) =>
            {
                lp += (Noise() - lp) * 0.35f; lp2 += (lp - lp2) * 0.08f;
                float engine = Mathf.Sin(2 * Mathf.PI * hum * t) * (bus ? 0.3f : 0.14f) + Mathf.Sin(2 * Mathf.PI * hum * 2f * t) * 0.06f;
                return lp * 0.3f + lp2 * 0.45f + engine;
            });
        }

        /// <summary>Bus air brakes / doors: a hiss and a clunk.</summary>
        public static AudioClip BusDoors()
        {
            return Make("busdoors", 1.6f, (i, t) =>
            {
                float hiss = t < 0.7f ? Noise() * 0.35f * Mathf.Exp(-t * 3f) : 0f;
                float clunk = t > 1.1f ? (Mathf.Sin(2 * Mathf.PI * 80f * t) + Noise() * 0.4f) * Mathf.Exp(-(t - 1.1f) * 25f) : 0f;
                return hiss + clunk * 0.6f;
            });
        }

        /// <summary>Distant TV through a wall: muffled voices and a laugh track.</summary>
        public static AudioClip TvThroughWall()
        {
            float lp = 0f;
            var voice = Voice();
            var data = new float[voice.samples];
            voice.GetData(data, 0);
            return Make("tvwall", 4f, (i, t) =>
            {
                float v = data[i % data.Length];
                lp += (v - lp) * 0.08f;
                float laugh = (t > 2.4f && t < 3.2f) ? Noise() * 0.12f * Mathf.Sin(Mathf.PI * (t - 2.4f) / 0.8f) : 0f;
                return lp * 2.2f + laugh;
            });
        }

        /// <summary>Window being pulled shut and the handle turned.</summary>
        public static AudioClip WindowShut()
        {
            return Make("windowshut", 0.8f, (i, t) =>
            {
                float thud = t > 0.35f ? (Mathf.Sin(2 * Mathf.PI * 120f * t) + Noise() * 0.5f) * Mathf.Exp(-(t - 0.35f) * 30f) : 0f;
                float handle = t > 0.6f ? Noise() * 0.4f * Mathf.Exp(-(t - 0.6f) * 60f) : 0f;
                float slide = t < 0.35f ? Noise() * 0.05f : 0f;
                return thud * 0.6f + handle + slide;
            });
        }

        /// <summary>Muffled spoken-voice texture (unintelligible newsreader), loopable.</summary>
        public static AudioClip Voice()
        {
            float lp = 0f, phase = 0f;
            return Make("voice", 4f, (i, t) =>
            {
                lp += (Noise() - lp) * 0.25f;
                float pitch = 118f + Mathf.Sin(t * 2.3f) * 12f + Mathf.Sin(t * 7.1f) * 5f;
                phase += 2 * Mathf.PI * pitch / Rate;
                float buzz = Mathf.Sin(phase) + 0.5f * Mathf.Sin(phase * 2f) + 0.3f * Mathf.Sin(phase * 3f);
                float syll = Mathf.Max(0f, Mathf.Sin(t * 13f + Mathf.Sin(t * 4f) * 1.5f)) * (Mathf.Sin(t * 1.7f) > -0.6f ? 1f : 0.1f);
                return (buzz * 0.12f + lp * 0.15f) * syll + Noise() * 0.02f;
            });
        }
    }
}
