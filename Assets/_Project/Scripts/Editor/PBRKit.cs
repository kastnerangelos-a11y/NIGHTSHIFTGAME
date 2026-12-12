using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Procedural PBR material library (Built-in RP, Standard shader, metallic workflow).
    /// Each surface is generated as a seamless height field + albedo + smoothness, then saved as
    ///   T_PBR_{name}_A.png  (RGB albedo, A = smoothness)  and  T_PBR_{name}_N.png  (tangent-space normal map).
    /// Albedo is mostly neutral where a surface comes in several colours (plaster, paint, shutters):
    /// the material colour tints it, so one texture set serves many materials.
    /// Textures are regenerated only when the generator version changes.
    /// </summary>
    public static class PBRKit
    {
        public const int Version = 4;
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, (Texture2D a, Texture2D n)> TexCache = new Dictionary<string, (Texture2D, Texture2D)>();
        public static void ResetCache() { Cache.Clear(); TexCache.Clear(); }

        public delegate void Gen(float u, float v, out Color albedo, out float height, out float smooth);

        /// <summary>Surface definitions: generator, resolution, normal strength.</summary>
        private static (Gen gen, int size, float bump) Def(string surface)
        {
            switch (surface)
            {
                case "Asphalt": return (Asphalt, 1024, 0.55f);
                case "AsphaltFine": return (AsphaltFine, 512, 0.5f);
                case "Plaster": return (Plaster, 512, 0.85f);
                case "PlasterSmooth": return (PlasterSmooth, 256, 0.8f);
                case "RoofTiles": return (RoofTiles, 512, 2.2f);
                case "RoofEternit": return (RoofEternit, 512, 1.6f);
                case "Concrete": return (Concrete, 512, 1.0f);
                case "Granite": return (Granite, 256, 0.8f);
                case "Gravel": return (Gravel, 512, 2.0f);
                case "Pavers": return (Pavers, 512, 1.6f);
                case "WoodPlanks": return (WoodPlanks, 512, 1.6f);
                case "WoodGrain": return (WoodGrain, 256, 0.7f);
                case "Louvre": return (Louvre, 256, 2.4f);
                case "PaintedMetal": return (PaintedMetal, 256, 0.5f);
                case "Brushed": return (Brushed, 256, 0.35f);
                case "Plastic": return (PlasticTex, 256, 0.3f);
                case "Fabric": return (Fabric, 256, 1.4f);
                case "CeramicTiles": return (CeramicTiles, 512, 1.4f);
                case "Brick": return (Brick, 512, 2.0f);
                case "Grass": return (Grass, 512, 1.0f);
                case "Bark": return (Bark, 256, 1.8f);
                case "Hedge": return (Hedge, 512, 2.2f);
                case "Soil": return (Soil, 512, 1.6f);
                case "Glass": return (GlassTex, 128, 0.15f);
                case "Rubber": return (Rubber, 256, 0.8f);
                default: throw new ArgumentException("Unknown PBR surface " + surface);
            }
        }

        /// <summary>
        /// Material named M_{name} using the given surface. tint multiplies the albedo; tiling = texture repeats per UV unit;
        /// smoothScale scales the smoothness channel; metallic is uniform.
        /// </summary>
        public static Material Get(string name, string surface, Color tint, float tiling = 1f, float smoothScale = 1f, float metallic = 0f, float bumpScale = 1f, Color? emission = null)
        {
            if (Cache.TryGetValue(name, out var m) && m != null) return m;
            string path = $"{BuildKit.MatDir}/M_{name}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("Standard");
            var (a, n) = Textures(surface);
            var def = Def(surface);
            m.SetFloat("_Mode", 0f);
            m.renderQueue = -1;
            m.color = tint;
            m.mainTexture = a;
            m.mainTextureScale = new Vector2(tiling, tiling);
            m.SetTexture("_BumpMap", n);
            m.SetFloat("_BumpScale", def.bump * bumpScale);
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_SmoothnessTextureChannel", 1f);
            m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            m.SetFloat("_GlossMapScale", smoothScale);
            m.SetFloat("_Glossiness", smoothScale);
            m.SetFloat("_Metallic", metallic);
            m.enableInstancing = true;
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            EditorUtility.SetDirty(m);
            Cache[name] = m;
            return m;
        }

        /// <summary>Upgrades an existing material in place to a PBR surface (keeps its name and every renderer that uses it).</summary>
        public static void Upgrade(Material m, string surface, Color tint, float tiling = 1f, float smoothScale = 1f, float metallic = 0f, float bumpScale = 1f)
        {
            if (m == null) return;
            var (a, n) = Textures(surface);
            var def = Def(surface);
            m.color = tint;
            m.mainTexture = a;
            m.mainTextureScale = new Vector2(tiling, tiling);
            m.SetTexture("_BumpMap", n);
            m.SetFloat("_BumpScale", def.bump * bumpScale);
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_SmoothnessTextureChannel", 1f);
            m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            m.SetFloat("_GlossMapScale", smoothScale);
            m.SetFloat("_Metallic", metallic);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
        }

        /// <summary>Per-surface revision: raise it to regenerate one surface without touching the others.</summary>
        private static int Rev(string surface) => surface == "Asphalt" || surface == "AsphaltFine" ? 2 : surface == "Grass" ? 1 : 0;

        public static (Texture2D albedo, Texture2D normal) Textures(string surface)
        {
            if (TexCache.TryGetValue(surface, out var t) && t.a && t.n) return t;
            string aPath = $"{BuildKit.TexDir}/PBR/T_PBR_{surface}_A.png", nPath = $"{BuildKit.TexDir}/PBR/T_PBR_{surface}_N.png";
            string stamp = $"{BuildKit.TexDir}/PBR/{surface}.v{Version}" + (Def(surface).size != 512 ? $"s{Def(surface).size}" : "") + (Rev(surface) > 0 ? $"r{Rev(surface)}" : "");
            System.IO.Directory.CreateDirectory(System.IO.Path.GetFullPath($"{BuildKit.TexDir}/PBR"));
            bool fresh = System.IO.File.Exists(aPath) && System.IO.File.Exists(nPath) && System.IO.File.Exists(stamp);
            if (!fresh)
            {
                var (gen, S, bump) = Def(surface);
                var alb = new Color[S * S];
                var h = new float[S * S];
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    gen((x + 0.5f) / S, (y + 0.5f) / S, out var c, out var hh, out var sm);
                    c.a = Mathf.Clamp01(sm);
                    alb[y * S + x] = c; h[y * S + x] = hh;
                }
                // cavity darkening (baked micro-occlusion) from the height field
                var ao = new Color[S * S];
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float c0 = h[y * S + x], avg = 0f;
                    for (int k = 0; k < 8; k++)
                    {
                        int dx = (k % 3) - 1, dy = (k / 3) - 1; if (k == 4) { dx = 1; dy = 1; }
                        avg += h[((y + dy * 2 + S) % S) * S + (x + dx * 2 + S) % S];
                    }
                    avg /= 8f;
                    float cav = Mathf.Clamp01(1f - Mathf.Max(0f, avg - c0) * 6f);
                    var col = alb[y * S + x];
                    float a = col.a;
                    col *= Mathf.Lerp(0.55f, 1f, cav); col.a = a;
                    ao[y * S + x] = col;
                }
                // normal from height (Sobel, wraps for seamless tiling); height units = fraction of a texel width * S
                var nrm = new Color[S * S];
                float strength = 4f;
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float H(int dx, int dy) => h[((y + dy + S) % S) * S + (x + dx + S) % S];
                    float gx = (H(1, -1) + 2 * H(1, 0) + H(1, 1)) - (H(-1, -1) + 2 * H(-1, 0) + H(-1, 1));
                    float gy = (H(-1, 1) + 2 * H(0, 1) + H(1, 1)) - (H(-1, -1) + 2 * H(0, -1) + H(1, -1));
                    var n = new Vector3(-gx * strength, -gy * strength, 1f).normalized;
                    nrm[y * S + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
                WritePng(aPath, ao, S, true);
                WritePng(nPath, nrm, S, false);
                foreach (var old in System.IO.Directory.GetFiles(System.IO.Path.GetFullPath($"{BuildKit.TexDir}/PBR"), surface + ".v*")) System.IO.File.Delete(old);
                System.IO.File.WriteAllText(stamp, "generated");
                AssetDatabase.ImportAsset(aPath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(nPath, ImportAssetOptions.ForceUpdate);
            }
            ConfigureImporter(aPath, false);
            ConfigureImporter(nPath, true);
            t = (AssetDatabase.LoadAssetAtPath<Texture2D>(aPath), AssetDatabase.LoadAssetAtPath<Texture2D>(nPath));
            TexCache[surface] = t;
            return t;
        }

        /// <summary>Greyscale macro-variation texture (around 0.5, for the Standard shader's x2 detail slot): patched
        /// repairs, darker wheel-path bands, wet streaks, broad tonal drift. 512 px, seamless.</summary>
        public static Texture2D MacroTexture(string name)
        {
            string path = $"{BuildKit.TexDir}/PBR/T_{name}_v{Version}b.png";
            if (!System.IO.File.Exists(path))
            {
                const int S = 512;
                var px = new Color[S * S];
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
                    float g = 0.5f + (Fbm(u, v, 3, 4, 71) - 0.5f) * 0.14f;
                    // rectangular repair patches (cut-and-filled asphalt), slightly darker and smoother edged
                    float pid; float f1 = Worley(u, v, 4, 72, out float f2, out pid, 0.6f);
                    if (pid > 0.78f) { float cx = Mathf.Abs(Mathf.Repeat(u * 4f, 1f) - 0.5f), cy = Mathf.Abs(Mathf.Repeat(v * 4f, 1f) - 0.5f); if (cx < 0.26f && cy < 0.18f) g -= 0.045f; }
                    // tar-sealed crack lines
                    float cr = Worley(u, v, 6, 73, out float c2, out _);
                    g -= (1f - Smooth01(0f, 0.02f, c2 - cr)) * Smooth01(0.6f, 0.75f, Fbm(u, v, 2, 2, 74)) * 0.08f;
                    // darker wet streaks
                    g -= Smooth01(0.55f, 0.85f, Fbm(u * 0.5f + v * 0.5f, v, 2, 3, 75)) * 0.05f;
                    px[y * S + x] = new Color(g, g, g, 1f);
                }
                WritePng(path, px, S, false);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            ConfigureImporter(path, false);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void WritePng(string path, Color[] px, int S, bool alpha)
        {
            var tex = new Texture2D(S, S, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
            tex.SetPixels(px); tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void ConfigureImporter(string path, bool normal)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) { AssetDatabase.ImportAsset(path); imp = AssetImporter.GetAtPath(path) as TextureImporter; }
            if (imp == null) return;
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            bool dirty = imp.textureType != type || imp.wrapMode != TextureWrapMode.Repeat || imp.anisoLevel != 8 || !imp.mipmapEnabled
                         || (!normal && (!imp.sRGBTexture || imp.alphaSource != TextureImporterAlphaSource.FromInput || imp.alphaIsTransparency));
            if (!dirty) return;
            imp.textureType = type;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.anisoLevel = 8;
            imp.mipmapEnabled = true;
            imp.filterMode = FilterMode.Trilinear;
            if (!normal) { imp.sRGBTexture = true; imp.alphaSource = TextureImporterAlphaSource.FromInput; imp.alphaIsTransparency = false; }
            imp.SaveAndReimport();
        }

        // ================================================================== noise (all periodic on the unit square)

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777215f;
            }
        }

        private static int Wrap(int i, int p) => ((i % p) + p) % p;

        /// <summary>Periodic value noise, period = cells across the tile, 0..1.</summary>
        public static float VNoise(float u, float v, int cells, int seed)
        {
            float x = u * cells, y = v * cells;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(Wrap(x0, cells), Wrap(y0, cells), seed), b = Hash(Wrap(x0 + 1, cells), Wrap(y0, cells), seed);
            float c = Hash(Wrap(x0, cells), Wrap(y0 + 1, cells), seed), d = Hash(Wrap(x0 + 1, cells), Wrap(y0 + 1, cells), seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        public static float Fbm(float u, float v, int cells, int octaves, int seed, float gain = 0.5f)
        {
            float sum = 0, amp = 1, norm = 0;
            for (int i = 0; i < octaves; i++) { sum += VNoise(u, v, cells, seed + i * 17) * amp; norm += amp; amp *= gain; cells *= 2; }
            return sum / norm;
        }

        /// <summary>Periodic Worley noise: f1, f2 (in cell units) and a stable random id of the nearest cell.</summary>
        public static float Worley(float u, float v, int cells, int seed, out float f2, out float id, float jitter = 0.9f)
        {
            float x = u * cells, y = v * cells;
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float f1 = 9f; f2 = 9f; id = 0f;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int cx = xi + dx, cy = yi + dy, wx = Wrap(cx, cells), wy = Wrap(cy, cells);
                float px = cx + 0.5f + (Hash(wx, wy, seed) - 0.5f) * jitter, py = cy + 0.5f + (Hash(wx, wy, seed + 1) - 0.5f) * jitter;
                float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                if (d < f1) { f2 = f1; f1 = d; id = Hash(wx, wy, seed + 2); }
                else if (d < f2) f2 = d;
            }
            return f1;
        }

        private static Color Grey(float g) => new Color(g, g, g);
        private static float Smooth01(float e0, float e1, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(e0, e1, x));

        // ================================================================== surfaces
        // One texture tile is assumed to cover the real-world size given in each comment; materials set tiling to match.

        /// <summary>Wet road asphalt, tile ≈ 3 m: aggregate, binder, hairline cracks, tar-sealed joints, puddles.</summary>
        private static void Asphalt(float u, float v, out Color c, out float h, out float s)
        {
            // rolled asphalt: fine chippings pressed flat into dark binder; a few pale stones; hairline cracks; damp film in the hollows
            float f1 = Worley(u, v, 230, 11, out var f2, out var id);
            float stone = 1f - Smooth01(0.2f, 0.55f, f1);
            float grain = Fbm(u, v, 128, 3, 12);
            float large = Fbm(u, v, 5, 4, 13);
            float crackW = Worley(u, v, 4, 14, out var cf2, out _);
            float crack = (1f - Smooth01(0.0f, 0.012f, cf2 - crackW)) * Smooth01(0.6f, 0.72f, Fbm(u, v, 3, 2, 15));
            float wet = Smooth01(0.6f, 0.9f, Fbm(u, v, 3, 4, 16) * 0.7f + large * 0.3f);   // few, broad, soft-edged damp areas
            float pale = id > 0.93f ? 0.09f : 0f;
            float g = 0.075f + 0.025f * large + stone * (0.018f + id * 0.045f + pale) + (grain - 0.5f) * 0.025f;
            g *= 1f - crack * 0.45f;
            g *= 1f - wet * 0.16f;
            c = new Color(g, g * 0.995f, g * 1.03f);
            h = stone * 0.2f + grain * 0.12f - crack * 0.5f;
            h = Mathf.Lerp(h, 0.14f, wet * 0.75f);       // the damp film fills the texture
            s = Mathf.Lerp(0.36f + stone * 0.1f - crack * 0.2f, 0.9f, wet);
        }

        /// <summary>Sidewalk / footway asphalt (finer, lighter), tile ~ 2 m.</summary>
        private static void AsphaltFine(float u, float v, out Color c, out float h, out float s)
        {
            float f1 = Worley(u, v, 240, 21, out _, out var id);
            float stone = 1f - Smooth01(0.2f, 0.55f, f1);
            float grain = Fbm(u, v, 96, 3, 24);
            float large = Fbm(u, v, 4, 3, 22);
            float wet = Smooth01(0.6f, 0.9f, Fbm(u, v, 3, 4, 23));
            float g = 0.13f + 0.04f * large + stone * (0.015f + id * 0.05f) + (grain - 0.5f) * 0.03f;
            g *= 1f - wet * 0.14f;
            c = new Color(g * 1.01f, g, g * 0.985f);
            h = stone * 0.18f + grain * 0.1f;
            h = Mathf.Lerp(h, 0.1f, wet * 0.7f);
            s = Mathf.Lerp(0.3f, 0.82f, wet);
        }

        /// <summary>Swiss scratch-coat render (Abrieb / Rauputz), neutral near-white, tile ≈ 1.5 m.</summary>
        private static void Plaster(float u, float v, out Color c, out float h, out float s)
        {
            float f1 = Worley(u, v, 110, 31, out var f2, out var id);
            float grain = 1f - Smooth01(0.05f, 0.42f, f1);
            float fine = Fbm(u, v, 96, 2, 32);
            float blotch = Fbm(u, v, 3, 4, 33);
            float streak = Fbm(u * 1f, v * 0.15f, 24, 2, 34) * (1f - v) * 0.5f; // weathering runs down
            float g = 0.86f * (0.9f + 0.1f * blotch) - streak * 0.08f - (1f - grain) * 0.03f;
            c = new Color(g, g * 0.985f, g * 0.96f);
            h = grain * 0.5f + fine * 0.25f;
            s = 0.07f + grain * 0.04f;
        }

        private static void PlasterSmooth(float u, float v, out Color c, out float h, out float s)
        {
            float fine = Fbm(u, v, 32, 4, 41);
            float g = 0.85f * (0.94f + 0.06f * Fbm(u, v, 4, 3, 42));
            c = Grey(g);
            h = fine * 0.2f;
            s = 0.12f;
        }

        /// <summary>Beaver-tail clay roof tiles (Biberschwanz), 6 columns x 8 rows per tile ≈ 1.1 x 1.2 m.</summary>
        private static void RoofTiles(float u, float v, out Color c, out float h, out float s)
        {
            const int cols = 6, rows = 8;
            float y = v * rows; int row = Mathf.FloorToInt(y); float ty = y - row;
            float x = u * cols + (row % 2 == 1 ? 0.5f : 0f); int col = Mathf.FloorToInt(x); float tx = x - col;
            int wc = Wrap(col, cols), wr = Wrap(row, rows);
            float rid = Hash(wc, wr, 51), rid2 = Hash(wc, wr, 52);
            // rounded lower edge: the tile's visible area ends in a semicircle-ish curve at the bottom
            float dx = (tx - 0.5f) * 2f;
            float edge = 0.18f * dx * dx;               // bottom edge rises toward the sides
            bool gap = tx < 0.035f || tx > 0.965f;
            float inTile = ty - edge;
            float shade;
            if (gap) { h = 0.0f; shade = 0.25f; }
            else if (inTile < 0f)
            {
                // we're seeing the tile of the row below (its top part, shadowed)
                h = 0.05f; shade = 0.45f;
            }
            else
            {
                h = 0.25f + inTile * 0.35f + Fbm(u, v, 64, 2, 53) * 0.05f;
                h -= (1f - Smooth01(0f, 0.08f, inTile)) * 0.05f;  // bevel at the edge
                shade = 0.85f + 0.15f * Smooth01(0f, 0.3f, inTile);
            }
            var baseC = Color.Lerp(new Color(0.46f, 0.19f, 0.12f), new Color(0.38f, 0.17f, 0.12f), rid);
            baseC = Color.Lerp(baseC, new Color(0.3f, 0.2f, 0.16f), rid2 * 0.4f);
            float moss = Smooth01(0.62f, 0.75f, Fbm(u, v, 6, 4, 54)) * Smooth01(0.3f, 0f, inTile + 0.05f);
            baseC = Color.Lerp(baseC, new Color(0.16f, 0.17f, 0.1f), moss * 0.7f);
            float dirt = Fbm(u, v, 16, 3, 55);
            c = baseC * shade * (0.85f + 0.25f * dirt);
            s = 0.28f + 0.1f * dirt - moss * 0.15f;   // wet glaze
        }

        /// <summary>Corrugated fibre-cement (Eternit), ribs running down the slope (v), tile ≈ 1.2 m.</summary>
        private static void RoofEternit(float u, float v, out Color c, out float h, out float s)
        {
            float rib = Mathf.Sin(u * Mathf.PI * 2f * 7f) * 0.5f + 0.5f;
            float overlap = Mathf.Repeat(v * 2f, 1f);
            float lap = Smooth01(0.96f, 1f, overlap);
            float dirt = Fbm(u, v, 8, 4, 61);
            float lichen = Smooth01(0.66f, 0.76f, Fbm(u, v, 10, 3, 62));
            float g = 0.26f + 0.06f * dirt - lap * 0.08f;
            c = Color.Lerp(new Color(g, g * 1.01f, g * 1.03f), new Color(0.28f, 0.3f, 0.22f), lichen * 0.5f);
            h = rib * 0.5f - lap * 0.25f + dirt * 0.05f;
            s = 0.3f - lichen * 0.15f;
        }

        /// <summary>Cast concrete, tile ≈ 2 m: blotches, pores, faint formwork joints.</summary>
        private static void Concrete(float u, float v, out Color c, out float h, out float s)
        {
            float blotch = Fbm(u, v, 4, 5, 71);
            float pores = Worley(u, v, 90, 72, out _, out var pid);
            float pore = pid > 0.82f ? 1f - Smooth01(0.0f, 0.18f, pores) : 0f;
            float joint = 1f - Smooth01(0.0f, 0.004f, Mathf.Min(Mathf.Abs(v - 0.5f), Mathf.Min(v, 1 - v)));
            float g = 0.44f + 0.1f * (blotch - 0.5f) - pore * 0.15f - joint * 0.06f;
            float water = Fbm(u * 1f, v * 0.2f, 16, 2, 73) * (1f - v);
            g -= water * 0.05f;
            c = new Color(g, g * 0.99f, g * 0.96f);
            h = blotch * 0.15f - pore * 0.6f - joint * 0.3f + Fbm(u, v, 64, 2, 74) * 0.1f;
            s = 0.18f + 0.1f * blotch;
        }

        /// <summary>Granite (curbs, sills, steps), tile ≈ 0.6 m.</summary>
        private static void Granite(float u, float v, out Color c, out float h, out float s)
        {
            float f1 = Worley(u, v, 70, 81, out _, out var id);
            float speck = id;
            float g = 0.42f + (speck - 0.5f) * 0.3f;
            if (speck > 0.9f) g = 0.12f;
            if (speck < 0.08f) g = 0.75f;
            c = new Color(g, g * 0.98f, g * 0.97f);
            h = Fbm(u, v, 32, 3, 82) * 0.15f;
            s = 0.35f + speck * 0.1f;
        }

        /// <summary>Loose gravel, tile ≈ 1 m.</summary>
        private static void Gravel(float u, float v, out Color c, out float h, out float s)
        {
            float f1 = Worley(u, v, 34, 91, out var f2, out var id);
            float stone = Smooth01(0.0f, 0.08f, f2 - f1);
            float dome = 1f - Mathf.Clamp01(f1 / 0.7f);
            var baseC = Color.Lerp(new Color(0.42f, 0.4f, 0.36f), new Color(0.28f, 0.27f, 0.25f), id);
            if (id > 0.85f) baseC = new Color(0.55f, 0.52f, 0.46f);
            c = Color.Lerp(new Color(0.1f, 0.09f, 0.08f), baseC * (0.8f + 0.3f * dome), stone);
            h = stone * (0.3f + dome * 0.6f);
            s = 0.15f + stone * 0.25f;  // wet stones
        }

        /// <summary>Concrete pavers 30 x 30 cm laid on a grid, tile = 6 x 6 pavers ≈ 1.8 m.</summary>
        private static void Pavers(float u, float v, out Color c, out float h, out float s)
        {
            const int n = 6;
            float x = u * n, y = v * n; int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            float e = Mathf.Min(Mathf.Min(fx, 1 - fx), Mathf.Min(fy, 1 - fy));
            float bevel = Smooth01(0.0f, 0.06f, e);
            float id = Hash(Wrap(ix, n), Wrap(iy, n), 101);
            float g = (0.36f + id * 0.08f) * (0.85f + 0.2f * Fbm(u, v, 24, 3, 102));
            float joint = e < 0.02f ? 1f : 0f;
            c = joint > 0 ? Grey(0.1f) : Grey(g * Mathf.Lerp(0.7f, 1f, bevel));
            h = joint > 0 ? 0f : 0.2f + bevel * 0.3f + Fbm(u, v, 48, 2, 103) * 0.05f;
            s = joint > 0 ? 0.6f : 0.25f;
        }

        /// <summary>Horizontal timber cladding boards (chalets, sheds), 8 boards per tile ≈ 1.6 m; neutral-brown, tint for stain.</summary>
        private static void WoodPlanks(float u, float v, out Color c, out float h, out float s)
        {
            const int boards = 8;
            float y = v * boards; int b = Mathf.FloorToInt(y); float fy = y - b;
            float id = Hash(Wrap(b, boards), 0, 111);
            float grain = Fbm(u * 1f + id, v * 1f, 4, 2, 112) ;
            float rings = Mathf.Sin((u * 30f + VNoise(u, v, 8, 113 + b) * 6f + id * 10f) * Mathf.PI) * 0.5f + 0.5f;
            float lines = Fbm(u, v, 128, 2, 114);
            float groove = 1f - Smooth01(0.0f, 0.06f, Mathf.Min(fy, 1 - fy));
            float g = 0.55f + 0.15f * id + 0.1f * rings * grain - lines * 0.08f;
            c = new Color(g * 1.0f, g * 0.78f, g * 0.55f) * (1f - groove * 0.6f);
            h = (1f - groove) * 0.5f + rings * 0.05f + lines * 0.05f;
            s = 0.18f + 0.08f * rings;
        }

        /// <summary>Planed wood grain without joints (furniture, doors), tile ≈ 1 m.</summary>
        private static void WoodGrain(float u, float v, out Color c, out float h, out float s)
        {
            float warp = Fbm(u, v, 4, 3, 121);
            float rings = Mathf.Sin((u * 24f + warp * 5f) * Mathf.PI) * 0.5f + 0.5f;
            float fibres = Fbm(u, v * 0.1f, 64, 2, 122);
            float g = 0.6f + rings * 0.12f - fibres * 0.1f;
            c = new Color(g, g * 0.75f, g * 0.5f);
            h = rings * 0.08f + fibres * 0.1f;
            s = 0.35f + rings * 0.05f;
        }

        /// <summary>Louvred shutter leaf, mapped 0..1 over the whole leaf; neutral light paint (tint for green / oxblood).</summary>
        private static void Louvre(float u, float v, out Color c, out float h, out float s)
        {
            float frameW = 0.09f;
            bool frame = u < frameW || u > 1 - frameW || v < 0.05f || v > 0.95f || Mathf.Abs(v - 0.5f) < 0.02f;
            float paint = Fbm(u, v, 16, 3, 131);
            if (frame)
            {
                float e = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                h = 0.8f - (1f - Smooth01(0f, 0.02f, e)) * 0.3f;
                c = Grey(0.8f * (0.92f + 0.08f * paint));
            }
            else
            {
                float slat = Mathf.Repeat(v * 22f, 1f);
                h = 0.15f + slat * 0.5f;                 // each slat tilts outward at its bottom
                float shade = slat < 0.12f ? 0.35f : 0.75f + 0.25f * slat;
                c = Grey(0.8f * shade * (0.92f + 0.08f * paint));
            }
            float chip = Smooth01(0.8f, 0.85f, Fbm(u, v, 24, 3, 132));
            c = Color.Lerp(c, new Color(0.35f, 0.3f, 0.25f), chip * 0.6f);
            s = 0.35f - chip * 0.2f;
        }

        private static void PaintedMetal(float u, float v, out Color c, out float h, out float s)
        {
            float orange = Fbm(u, v, 48, 2, 141);
            float scratch = Smooth01(0.985f, 1f, Mathf.Sin((u * 40f + v * 7f + Fbm(u, v, 8, 2, 142) * 3f) * Mathf.PI)) * Smooth01(0.6f, 0.7f, Fbm(u, v, 4, 2, 143));
            c = Grey(0.8f - scratch * 0.2f);
            h = orange * 0.1f - scratch * 0.2f;
            s = 0.55f - scratch * 0.2f;
        }

        private static void Brushed(float u, float v, out Color c, out float h, out float s)
        {
            float lines = Fbm(u * 0.02f, v, 256, 2, 151);
            float smudge = Fbm(u, v, 6, 3, 152);
            c = Grey(0.75f + lines * 0.1f);
            h = lines * 0.2f;
            s = 0.62f + lines * 0.1f - smudge * 0.15f;
        }

        private static void PlasticTex(float u, float v, out Color c, out float h, out float s)
        {
            float stip = Fbm(u, v, 128, 2, 161);
            float wear = Fbm(u, v, 4, 3, 162);
            c = Grey(0.82f + stip * 0.04f);
            h = stip * 0.2f;
            s = 0.45f - wear * 0.1f - stip * 0.1f;
        }

        /// <summary>Woven fabric (upholstery, jackets, curtains), tile ≈ 0.2 m.</summary>
        private static void Fabric(float u, float v, out Color c, out float h, out float s)
        {
            const float n = 48f;
            float wx = Mathf.Sin(u * n * Mathf.PI * 2f), wy = Mathf.Sin(v * n * Mathf.PI * 2f);
            bool over = ((Mathf.FloorToInt(u * n * 2) + Mathf.FloorToInt(v * n * 2)) & 1) == 0;
            float th = over ? Mathf.Abs(wx) : Mathf.Abs(wy);
            float fuzz = Fbm(u, v, 128, 2, 171);
            c = Grey(0.7f + th * 0.15f + fuzz * 0.1f);
            h = th * 0.5f + fuzz * 0.1f;
            s = 0.08f;
        }

        /// <summary>Glazed ceramic tiles 20 x 20 cm with grout, tile = 5 x 5 ≈ 1 m; neutral white.</summary>
        private static void CeramicTiles(float u, float v, out Color c, out float h, out float s)
        {
            const int n = 5;
            float x = u * n, y = v * n; int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            float e = Mathf.Min(Mathf.Min(fx, 1 - fx), Mathf.Min(fy, 1 - fy));
            float id = Hash(Wrap(ix, n), Wrap(iy, n), 181);
            bool grout = e < 0.025f;
            if (grout) { c = Grey(0.45f * (0.8f + 0.3f * Fbm(u, v, 64, 2, 182))); h = 0f; s = 0.15f; return; }
            float bevel = Smooth01(0.025f, 0.07f, e);
            c = Grey((0.9f - id * 0.05f) * Mathf.Lerp(0.85f, 1f, bevel));
            h = 0.3f + bevel * 0.2f + Fbm(u, v, 16, 2, 183) * 0.02f;
            s = 0.88f - Fbm(u, v, 8, 2, 184) * 0.15f;
        }

        /// <summary>Red brick, running bond, tile = 4 x 12 courses ≈ 1 x 0.8 m.</summary>
        private static void Brick(float u, float v, out Color c, out float h, out float s)
        {
            const int cols = 4, rows = 12;
            float y = v * rows; int r = Mathf.FloorToInt(y); float fy = y - r;
            float x = u * cols + (r % 2) * 0.5f; int cI = Mathf.FloorToInt(x); float fx = x - cI;
            bool mortar = fy < 0.1f || fx < 0.035f;
            float id = Hash(Wrap(cI, cols), Wrap(r, rows), 191);
            if (mortar) { c = Grey(0.5f * (0.8f + 0.3f * Fbm(u, v, 64, 2, 192))); h = 0.0f; s = 0.08f; return; }
            c = Color.Lerp(new Color(0.48f, 0.2f, 0.13f), new Color(0.35f, 0.15f, 0.1f), id) * (0.85f + 0.25f * Fbm(u, v, 32, 3, 193));
            h = 0.4f + Fbm(u, v, 48, 3, 194) * 0.15f;
            s = 0.12f;
        }

        /// <summary>Wet mown grass seen from above, tile ≈ 2 m.</summary>
        private static void Grass(float u, float v, out Color c, out float h, out float s)
        {
            // December lawn: short blades in two directions, moss and clover patches, yellowed tufts, bare damp soil showing through
            float blades = Fbm(u, v * 0.35f, 150, 2, 201) * 0.6f + Fbm(u * 0.35f + v * 0.2f, v, 150, 2, 204) * 0.4f;
            float clump = Fbm(u, v, 9, 4, 202);
            float dry = Smooth01(0.56f, 0.74f, Fbm(u, v, 5, 3, 203));
            float moss = Smooth01(0.6f, 0.72f, Fbm(u, v, 7, 3, 205));
            float bare = Smooth01(0.7f, 0.8f, Fbm(u, v, 6, 4, 206)) * (1f - moss);
            float cl = Worley(u, v, 26, 207, out _, out var cid);
            float clover = cid > 0.8f ? 1f - Smooth01(0.1f, 0.45f, cl) : 0f;
            var g = Color.Lerp(new Color(0.085f, 0.15f, 0.055f), new Color(0.16f, 0.24f, 0.08f), clump);
            g = Color.Lerp(g, new Color(0.27f, 0.25f, 0.12f), dry * 0.55f);
            g = Color.Lerp(g, new Color(0.1f, 0.17f, 0.045f), moss * 0.7f);
            g = Color.Lerp(g, new Color(0.07f, 0.17f, 0.07f), clover * 0.6f);
            g = Color.Lerp(g, new Color(0.11f, 0.085f, 0.06f), bare * 0.75f);
            c = g * (0.8f + blades * 0.36f);
            h = blades * 0.4f * (1f - bare * 0.7f) + clump * 0.25f + clover * 0.1f;
            s = Mathf.Lerp(0.22f + blades * 0.1f, 0.5f, bare);
        }

        /// <summary>Furrowed bark, neutral grey-brown (tinted per species); u runs around the trunk, v along it.</summary>
        private static void Bark(float u, float v, out Color c, out float h, out float s)
        {
            float ridge = Worley(u * 1f, v * 0.25f, 14, 221, out var f2, out var id);
            float furrow = Smooth01(0.0f, 0.12f, f2 - ridge);
            float fine = Fbm(u, v * 0.3f, 64, 3, 222);
            float lichen = Smooth01(0.68f, 0.78f, Fbm(u, v, 6, 3, 223));
            float g = 0.1f + furrow * (0.1f + id * 0.08f) + (fine - 0.5f) * 0.06f;
            c = new Color(g * 1.05f, g * 0.95f, g * 0.84f);
            c = Color.Lerp(c, new Color(0.2f, 0.24f, 0.16f), lichen * 0.5f);
            h = furrow * 0.7f + fine * 0.2f;
            s = 0.18f + furrow * 0.12f;
        }

        /// <summary>Clipped hedge / dense foliage seen from the side: small overlapping leaf scales with dark gaps, tile ~ 1 m.</summary>
        private static void Hedge(float u, float v, out Color c, out float h, out float s)
        {
            float f1 = Worley(u, v, 46, 231, out var f2, out var id);
            float g1 = Worley(u + 0.37f, v + 0.61f, 70, 232, out _, out var id2);
            float leaf = 1f - Smooth01(0.1f, 0.75f, f1), small = 1f - Smooth01(0.1f, 0.8f, g1);
            float gap = Smooth01(0.0f, 0.1f, f2 - f1);
            float depth = Fbm(u, v, 10, 3, 233);
            float lum = Mathf.Lerp(0.05f, 0.3f, Mathf.Max(leaf * gap, small * 0.7f)) * (0.55f + depth * 0.7f);
            var hue = Color.Lerp(new Color(0.6f, 1f, 0.45f), new Color(0.9f, 1f, 0.5f), id * 0.6f + id2 * 0.4f);
            c = hue * lum;
            h = Mathf.Max(leaf * gap, small * 0.6f) * 0.8f + depth * 0.2f;
            s = 0.2f + leaf * 0.25f;   // damp leaves
        }

        private static void Soil(float u, float v, out Color c, out float h, out float s)
        {
            float clod = Worley(u, v, 40, 211, out var f2, out var id);
            float lump = Smooth01(0f, 0.1f, f2 - clod);
            float n = Fbm(u, v, 16, 4, 212);
            c = new Color(0.2f, 0.15f, 0.1f) * (0.7f + 0.4f * n + lump * 0.2f);
            h = lump * 0.4f + n * 0.3f;
            s = 0.3f + 0.1f * n;
        }

        private static void GlassTex(float u, float v, out Color c, out float h, out float s)
        {
            float smear = Fbm(u, v, 4, 4, 221);
            c = Grey(0.9f);
            h = smear * 0.05f;
            s = 0.96f - smear * 0.08f;
        }

        private static void Rubber(float u, float v, out Color c, out float h, out float s)
        {
            float n = Fbm(u, v, 64, 3, 231);
            c = Grey(0.12f + n * 0.04f);
            h = n * 0.3f;
            s = 0.25f;
        }
    }
}
