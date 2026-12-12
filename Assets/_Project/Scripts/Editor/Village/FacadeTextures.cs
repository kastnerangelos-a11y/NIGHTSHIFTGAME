using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools.Village
{
    public enum FacadeStyle { PlasterWhite, PlasterCream, ApartmentBlock, Timber }

    /// <summary>
    /// Generates tiling facade textures: one tile = one window bay (3.2 m) x one storey (2.9 m).
    /// Variants: shutters open (dark window), shutters closed, and "lit" (emissive window).
    /// </summary>
    public static class FacadeTextures
    {
        public const float BayWidth = 3.2f, StoreyHeight = 2.9f;
        private const int W = 256, Hh = 232; // keeps the 3.2 : 2.9 aspect
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        public static void ResetCache() => Cache.Clear();

        private struct StyleDef
        {
            public Color wall, shutter, frame;
            public bool shutters, timber, wideWindow;
        }

        private static StyleDef Def(FacadeStyle s)
        {
            switch (s)
            {
                case FacadeStyle.PlasterCream: return new StyleDef { wall = new Color(0.78f, 0.72f, 0.58f), shutter = new Color(0.45f, 0.16f, 0.12f), frame = new Color(0.85f, 0.84f, 0.8f), shutters = true };
                case FacadeStyle.ApartmentBlock: return new StyleDef { wall = new Color(0.62f, 0.6f, 0.55f), shutter = new Color(0.45f, 0.46f, 0.45f), frame = new Color(0.55f, 0.4f, 0.28f), wideWindow = true };
                case FacadeStyle.Timber: return new StyleDef { wall = new Color(0.32f, 0.21f, 0.13f), shutter = new Color(0.2f, 0.35f, 0.22f), frame = new Color(0.82f, 0.8f, 0.74f), shutters = true, timber = true };
                default: return new StyleDef { wall = new Color(0.82f, 0.81f, 0.77f), shutter = new Color(0.17f, 0.33f, 0.2f), frame = new Color(0.88f, 0.87f, 0.83f), shutters = true };
            }
        }

        /// <summary>variant: 0 = open/dark, 1 = shutters closed, 2 = lit window.</summary>
        public static Material Get(FacadeStyle style, int variant)
        {
            string key = style + "_" + variant;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            string matPath = $"{BuildKit.MatDir}/M_Facade_{key}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, matPath); }

            var def = Def(style);
            var albedo = new Color[W * Hh];
            var emission = variant == 2 ? new Color[W * Hh] : null;
            Paint(def, variant, albedo, emission, style.GetHashCode() * 31 + variant);
            m.mainTexture = Save($"T_Facade_{key}", albedo, true);
            m.SetFloat("_Glossiness", style == FacadeStyle.Timber ? 0.12f : 0.08f);
            if (emission != null)
            {
                m.EnableKeyword("_EMISSION");
                m.SetTexture("_EmissionMap", Save($"T_Facade_{key}_E", emission, false));
                m.SetColor("_EmissionColor", new Color(1.3f, 0.9f, 0.5f));
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else m.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
            Cache[key] = m;
            return m;
        }

        private static void Paint(StyleDef d, int variant, Color[] px, Color[] em, int seed)
        {
            var rnd = new System.Random(seed);
            float ox = (float)rnd.NextDouble() * 50f;
            // window rectangle in pixels
            int winW = d.wideWindow ? 120 : 70, winH = d.timber ? 92 : 104;
            int wx0 = (W - winW) / 2, wy0 = 70, wx1 = wx0 + winW, wy1 = wy0 + winH;
            int shutterW = winW / 2 + 4;

            for (int y = 0; y < Hh; y++)
            for (int x = 0; x < W; x++)
            {
                float n = Mathf.PerlinNoise(ox + x * 0.05f, y * 0.05f) * 0.6f + Mathf.PerlinNoise(ox + x * 0.2f, y * 0.2f) * 0.4f;
                Color c = d.wall * (0.82f + 0.25f * n);
                if (d.timber)
                {
                    // horizontal planks with dark joints and grain
                    int plank = y % 22;
                    c *= plank == 0 ? 0.45f : (0.85f + 0.2f * Mathf.PerlinNoise(ox + x * 0.02f, y * 0.9f));
                }
                // rain streaks below the window sill
                if (x > wx0 - 4 && x < wx1 + 4 && y < wy0 && y > wy0 - 60) c *= 1f - 0.18f * Mathf.PerlinNoise(x * 0.4f, 3f) * (1f - (wy0 - y) / 60f);
                // grime toward the bottom of each storey
                c *= Mathf.Lerp(0.88f, 1f, Mathf.Clamp01(y / 40f));

                bool inWin = x >= wx0 && x < wx1 && y >= wy0 && y < wy1;
                bool lit = false;
                if (inWin)
                {
                    bool frame = x < wx0 + 6 || x >= wx1 - 6 || y < wy0 + 6 || y >= wy1 - 6 || Mathf.Abs(x - (wx0 + wx1) / 2) < 3 || Mathf.Abs(y - (wy0 + wy1) / 2 - 10) < 2;
                    if (variant == 1 && d.shutters)
                    {
                        c = d.shutter * (((y - wy0) % 8 < 2) ? 0.55f : 0.95f); // closed louvred shutters
                        if (Mathf.Abs(x - (wx0 + wx1) / 2) < 2) c *= 0.4f;
                    }
                    else if (variant == 1 && !d.shutters)
                    {
                        c = d.shutter * (((y - wy0) % 6 < 1) ? 0.6f : 0.9f); // roller shutter down
                    }
                    else if (frame) c = d.frame * 0.9f;
                    else
                    {
                        lit = variant == 2;
                        c = lit ? new Color(0.95f, 0.75f, 0.45f) : new Color(0.06f, 0.07f, 0.09f) + new Color(0.05f, 0.06f, 0.07f) * ((x + y) % 23 / 23f);
                        // curtain on one side
                        if (x < wx0 + winW * 0.3f) c = lit ? new Color(0.8f, 0.55f, 0.3f) : c * 1.6f;
                    }
                }
                // open shutters either side of the window
                if (d.shutters && variant != 1 && y >= wy0 - 2 && y < wy1 + 2 && ((x >= wx0 - shutterW && x < wx0 - 2) || (x >= wx1 + 2 && x < wx1 + shutterW)))
                    c = d.shutter * (((y - wy0) % 8 < 2) ? 0.55f : 0.95f) * (0.9f + 0.1f * n);
                // roller-shutter box above apartment windows
                if (d.wideWindow && y >= wy1 && y < wy1 + 10 && x >= wx0 - 4 && x < wx1 + 4) c = d.wall * 0.7f;
                // sill
                if (y >= wy0 - 6 && y < wy0 && x >= wx0 - 8 && x < wx1 + 8) c = new Color(0.55f, 0.55f, 0.53f);
                c.a = 1f;
                px[y * W + x] = c;
                if (em != null) em[y * W + x] = lit ? Color.white * (0.8f + 0.2f * n) : Color.black;
            }
        }

        private static Texture2D Save(string name, Color[] px, bool sRGB)
        {
            string path = $"{BuildKit.TexDir}/{name}.png";
            var tex = new Texture2D(W, Hh, TextureFormat.RGB24, false);
            tex.SetPixels(px); tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp != null && (imp.sRGBTexture != sRGB || imp.wrapMode != TextureWrapMode.Repeat))
            {
                imp.sRGBTexture = sRGB; imp.wrapMode = TextureWrapMode.Repeat; imp.anisoLevel = 4;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
