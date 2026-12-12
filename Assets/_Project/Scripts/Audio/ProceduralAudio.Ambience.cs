using UnityEngine;

namespace NightShift.Audio
{
    /// <summary>
    /// Outdoor and station ambience, generated in code like the rest: seamless wind and roof-rain loops, the far-off
    /// sounds of a village at night (owl, cowbells, a train on the lake line, the church bell), the shop's fridge
    /// compressor, and footsteps for each kind of ground.
    /// </summary>
    public static partial class ProceduralAudio
    {
        /// <summary>A loop without a seam: the clip is generated a little longer and its tail is cross-faded into its
        /// head. Scaled so its loudest sample is <paramref name="peak"/>.</summary>
        private static AudioClip MakeLoop(string name, float seconds, float peak, System.Func<int, float, float> sample)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            int n = Mathf.CeilToInt(seconds * Rate), x = Rate / 2;
            var raw = new float[n + x];
            for (int i = 0; i < raw.Length; i++) raw[i] = sample(i, (float)i / Rate);
            var data = new float[n];
            float max = 1e-4f;
            for (int i = 0; i < n; i++)
            {
                float v = raw[i];
                if (i < x) { float b = (float)i / x; v = raw[i] * Mathf.Sqrt(b) + raw[n + i] * Mathf.Sqrt(1f - b); }
                data[i] = v; max = Mathf.Max(max, Mathf.Abs(v));
            }
            for (int i = 0; i < n; i++) data[i] *= peak / max;
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            Cache[name] = clip;
            return clip;
        }

        /// <summary>One-shot scaled to a peak (the partial sums below are easier to write unnormalised).</summary>
        private static AudioClip MakePeak(string name, float seconds, float peak, System.Func<int, float, float> sample)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            float max = 1e-4f;
            for (int i = 0; i < n; i++) { data[i] = sample(i, (float)i / Rate); max = Mathf.Max(max, Mathf.Abs(data[i])); }
            int fade = Rate / 100;
            for (int i = 0; i < n; i++) data[i] *= peak / max * Mathf.Min(1f, (n - 1 - i) / (float)fade);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            Cache[name] = clip;
            return clip;
        }

        /// <summary>Wind over open ground: low rushing noise that swells and thins in slow gusts (loops).</summary>
        public static AudioClip Wind()
        {
            float lp = 0f, lp2 = 0f;
            const float len = 14f;
            return MakeLoop("wind", len, 0.6f, (i, t) =>
            {
                float w = 2 * Mathf.PI * t / len;
                float gust = 0.5f + 0.28f * Mathf.Sin(w) + 0.15f * Mathf.Sin(3 * w + 1.3f) + 0.07f * Mathf.Sin(7 * w + 0.4f);
                float k = 0.012f + 0.05f * gust;
                lp += (Noise() - lp) * k; lp2 += (lp - lp2) * k * 1.6f;
                return lp2 * (0.35f + gust);
            });
        }

        /// <summary>Rain heard from inside, drumming on a flat roof and the canopy (loops).</summary>
        public static AudioClip RoofRain()
        {
            float lp = 0f, lp2 = 0f, tick = 0f;
            return MakeLoop("roofrain", 8f, 0.55f, (i, t) =>
            {
                float nz = Noise();
                lp += (nz - lp) * 0.12f; lp2 += (lp - lp2) * 0.02f;
                if (Noise() > 0.9965f) tick = 0.5f + 0.5f * Mathf.Abs(Noise());
                tick *= 0.993f;
                return (lp - lp2) * 0.8f + tick * lp * 2.2f;
            });
        }

        /// <summary>Rain falling in the open: a wide hiss with single heavy drops (loops, replaces the old clip's seam).</summary>
        public static AudioClip RainOpen()
        {
            float lp = 0f, lp2 = 0f;
            return MakeLoop("rainopen", 9f, 0.5f, (i, t) =>
            {
                float nz = Noise();
                lp += (nz - lp) * 0.4f; lp2 += (lp - lp2) * 0.05f;
                float drop = Noise() > 0.9993f ? Noise() * 0.9f : 0f;
                return (lp - lp2 * 0.6f) * 0.5f + drop;
            });
        }

        /// <summary>A tawny owl: one long hoot, a pause, then the wavering answer.</summary>
        public static AudioClip Owl()
        {
            return MakePeak("owl", 2.9f, 0.5f, (i, t) =>
            {
                float s = 0f;
                void Hoot(float at, float dur, float hz, float wobble)
                {
                    float dt = t - at; if (dt < 0f || dt > dur) return;
                    float env = Mathf.Pow(Mathf.Sin(Mathf.PI * dt / dur), 0.7f);
                    float f = hz - 25f * dt / dur + wobble * Mathf.Sin(2 * Mathf.PI * 9f * dt);
                    s += (Mathf.Sin(2 * Mathf.PI * f * dt) + 0.12f * Mathf.Sin(4 * Mathf.PI * f * dt)) * env;
                }
                Hoot(0f, 0.7f, 392f, 0f); Hoot(1.25f, 0.22f, 380f, 0f); Hoot(1.6f, 1.1f, 388f, 14f);
                return s;
            });
        }

        /// <summary>Cowbells from a meadow somewhere up the slope: a few irregular clanks.</summary>
        public static AudioClip Cowbell()
        {
            float[] at = { 0f, 0.38f, 0.95f, 1.2f, 2.05f, 2.9f }, amp = { 1f, 0.5f, 0.8f, 0.35f, 0.9f, 0.4f };
            float[] hz = { 537f, 802f, 1213f, 1741f }, w = { 1f, 0.7f, 0.45f, 0.25f };
            return MakePeak("cowbell", 3.8f, 0.45f, (i, t) =>
            {
                float s = 0f;
                for (int k = 0; k < at.Length; k++)
                {
                    float dt = t - at[k]; if (dt < 0f) continue;
                    float e = Mathf.Exp(-dt * 7.5f) * amp[k];
                    if (e < 0.001f) continue;
                    for (int p = 0; p < hz.Length; p++) s += Mathf.Sin(2 * Mathf.PI * hz[p] * (1f + 0.004f * k) * dt) * w[p] * e;
                }
                return s;
            });
        }

        /// <summary>One strike of the village church bell: a low bell with its hum note, minor third and long decay.</summary>
        public static AudioClip ChurchBell()
        {
            float[] ratio = { 0.5f, 1f, 1.19f, 1.5f, 2f, 2.51f, 3.01f, 4.1f }, w = { 0.55f, 0.6f, 0.5f, 0.22f, 0.5f, 0.18f, 0.14f, 0.08f };
            const float f0 = 233f;
            return MakePeak("churchbell", 7f, 0.7f, (i, t) =>
            {
                float s = 0f;
                for (int p = 0; p < ratio.Length; p++)
                {
                    float f = f0 * ratio[p], e = Mathf.Exp(-t * (0.35f + 0.55f * ratio[p]));
                    s += (Mathf.Sin(2 * Mathf.PI * f * t) + 0.6f * Mathf.Sin(2 * Mathf.PI * f * 1.0035f * t + 1f)) * w[p] * e;
                }
                float clapper = t < 0.03f ? Noise() * (1f - t / 0.03f) * 0.8f : 0f;
                return s + clapper;
            });
        }

        /// <summary>A train on the line along the lake, heard from the village: rumble and rail joints, coming and going.</summary>
        public static AudioClip Train()
        {
            float lp = 0f, lp2 = 0f;
            return MakePeak("train", 12f, 0.5f, (i, t) =>
            {
                lp += (Noise() - lp) * 0.06f; lp2 += (lp - lp2) * 0.03f;
                float x = (t - 6f) / 2.6f, env = 1f / (1f + x * x * x * x);
                float beat = t % 0.64f, clack = 0f;
                if (beat < 0.05f) clack = Mathf.Exp(-beat * 90f);
                else if (beat > 0.13f && beat < 0.18f) clack = Mathf.Exp(-(beat - 0.13f) * 90f) * 0.8f;
                float whine = Mathf.Sin(2 * Mathf.PI * (310f - x * 14f) * t) * 0.02f;
                return (lp2 * 5f + clack * lp * 2.5f + whine) * env * Mathf.Min(1f, t * 1.5f);
            });
        }

        /// <summary>A gust going through wet leaves.</summary>
        public static AudioClip Leaves()
        {
            float lp = 0f;
            return MakePeak("leaves", 3.6f, 0.4f, (i, t) =>
            {
                float nz = Noise(); lp += (nz - lp) * 0.25f;
                float env = Mathf.Pow(Mathf.Sin(Mathf.PI * t / 3.6f), 2f);
                float flutter = 0.6f + 0.4f * Mathf.Sin(t * 23f) * Mathf.Sin(t * 7.3f);
                return (nz - lp) * env * flutter;
            });
        }

        /// <summary>The fridge compressor kicking in (a thump and a shudder) or cutting out (a rattle dying away).</summary>
        public static AudioClip Compressor(bool start)
        {
            return MakePeak(start ? "compstart" : "compstop", 0.7f, 0.6f, (i, t) =>
            {
                if (start) return Mathf.Sin(2 * Mathf.PI * 58f * t) * Mathf.Exp(-t * 9f) + Noise() * 0.25f * Mathf.Exp(-t * 30f) + Mathf.Sin(2 * Mathf.PI * 119f * t) * 0.3f * Mathf.Exp(-t * 5f);
                float shake = Mathf.Abs(Mathf.Sin(t * 60f)) > 0.8f ? 1f : 0.2f;
                return (Mathf.Sin(2 * Mathf.PI * 60f * t) * 0.7f + Noise() * 0.3f) * shake * Mathf.Exp(-t * 8f);
            });
        }

        public enum Ground { Indoor, Asphalt, Gravel, Grass, Tile }

        /// <summary>A footstep on the given ground (four variants each). Indoor is the old dull thud.</summary>
        public static AudioClip Step(Ground g, int variant)
        {
            variant &= 3;
            switch (g)
            {
                case Ground.Asphalt:
                {   // hard, short, a little grit and the wet smack of a rainy night
                    float lp = 0f;
                    return MakePeak("stepAsphalt" + variant, 0.2f, 0.75f, (i, t) =>
                    {
                        float nz = Noise(); lp += (nz - lp) * 0.3f;
                        float thud = Mathf.Sin(2 * Mathf.PI * (96f + 9f * variant) * t) * Mathf.Exp(-t * 42f);
                        float grit = (nz - lp) * Mathf.Exp(-t * 60f) * 0.5f;
                        float wet = t > 0.03f ? lp * Mathf.Exp(-(t - 0.03f) * 38f) * 0.55f : 0f;
                        return thud * 0.8f + grit + wet;
                    });
                }
                case Ground.Gravel:
                {   // a crunch: many small stones shifting one after the other
                    float lp = 0f; uint s0 = (uint)(977 + variant * 131);
                    var at = new float[9]; var am = new float[9];
                    for (int k = 0; k < at.Length; k++) { s0 = s0 * 1664525u + 1013904223u; at[k] = (s0 >> 8) % 1000 / 1000f * 0.17f; s0 = s0 * 1664525u + 1013904223u; am[k] = 0.4f + (s0 >> 8) % 1000 / 1000f * 0.6f; }
                    return MakePeak("stepGravel" + variant, 0.32f, 0.7f, (i, t) =>
                    {
                        float nz = Noise(); lp += (nz - lp) * 0.2f;
                        float s = 0f;
                        for (int k = 0; k < at.Length; k++) { float dt = t - at[k]; if (dt >= 0f) s += Mathf.Exp(-dt * 85f) * am[k]; }
                        return (nz - lp) * s * 0.5f + Mathf.Sin(2 * Mathf.PI * 80f * t) * Mathf.Exp(-t * 35f) * 0.35f;
                    });
                }
                case Ground.Grass:
                {   // soft and wet: a brush through the blades, a small squelch
                    float lp = 0f, lp2 = 0f;
                    return MakePeak("stepGrass" + variant, 0.28f, 0.5f, (i, t) =>
                    {
                        lp += (Noise() - lp) * (0.16f + 0.02f * variant); lp2 += (lp - lp2) * 0.3f;
                        float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(1f, t / 0.26f)), 1.5f);
                        float f = 170f - 260f * t;
                        float squelch = Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 24f) * 0.3f;
                        return lp2 * env * 1.6f + squelch;
                    });
                }
                case Ground.Tile:
                    return MakePeak("stepTile" + variant, 0.18f, 0.7f, (i, t) =>
                        Noise() * Mathf.Exp(-t * 170f) * 0.55f
                        + Mathf.Sin(2 * Mathf.PI * (236f + 17f * variant) * t) * Mathf.Exp(-t * 48f) * 0.6f
                        + Mathf.Sin(2 * Mathf.PI * 1380f * t) * Mathf.Exp(-t * 75f) * 0.07f);
                default:
                    return Footstep(variant);
            }
        }
    }
}
