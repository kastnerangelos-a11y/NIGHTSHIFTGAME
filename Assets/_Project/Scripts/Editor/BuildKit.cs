using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Helpers for blocking out environments from primitives with saved, procedurally-textured materials.
    /// Built-in Render Pipeline "Standard" shader.
    /// </summary>
    public static class BuildKit
    {
        public const string MatDir = "Assets/_Project/Art/Materials";
        public const string TexDir = "Assets/_Project/Art/Textures";
        private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

        public static Transform Parent;

        public static void ResetCache() { Mats.Clear(); Parent = null; ModelKit.Reset(); PBRKit.ResetCache(); }

        /// <summary>Creates (or reuses) a material with a grimy noise texture so surfaces never look flat.</summary>
        public static Material Mat(string name, Color baseColor, float grime = 0.25f, float smooth = 0.15f, float stains = 0f, Color? emission = null)
        {
            if (Mats.TryGetValue(name, out var m) && m != null) return m;
            string path = $"{MatDir}/M_{name}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.color = Color.white;
            m.mainTexture = GrimeTexture(name, baseColor, grime, stains);
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Metallic", 0f);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            Mats[name] = m;
            return m;
        }

        /// <summary>256px tiling texture: base colour + value noise + vertical water streaks + blotchy stains.</summary>
        public static Texture2D GrimeTexture(string name, Color c, float grime, float stains)
        {
            string path = $"{TexDir}/T_{name}.png";
            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGB24, true);
            var rnd = new System.Random(name.GetHashCode());
            float ox = (float)rnd.NextDouble() * 100f, oy = (float)rnd.NextDouble() * 100f;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                // Tileable noise by sampling on a torus-ish wrap.
                float n = TileNoise(u, v, 4f, ox, oy) * 0.6f + TileNoise(u, v, 16f, ox + 7, oy + 3) * 0.4f;
                float streak = Mathf.PerlinNoise(x * 0.35f + ox, 0.5f) * Mathf.Clamp01(1f - v * 1.3f) ;
                float stain = stains > 0 ? Mathf.SmoothStep(0.55f, 0.75f, TileNoise(u, v, 2f, ox + 31, oy + 17)) * stains : 0f;
                float dark = 1f - grime * (1f - n) - streak * grime * 0.35f;
                var col = c * dark;
                col = Color.Lerp(col, new Color(0.35f, 0.3f, 0.18f) * c.grayscale * 1.2f, stain); // yellow-brown water stain
                col.a = 1f;
                px[y * S + x] = col;
            }
            tex.SetPixels(px);
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static float TileNoise(float u, float v, float freq, float ox, float oy)
        {
            // Blend four samples so edges wrap seamlessly.
            float a = Mathf.PerlinNoise(ox + u * freq, oy + v * freq);
            float b = Mathf.PerlinNoise(ox + (u - 1) * freq, oy + v * freq);
            float c = Mathf.PerlinNoise(ox + u * freq, oy + (v - 1) * freq);
            float d = Mathf.PerlinNoise(ox + (u - 1) * freq, oy + (v - 1) * freq);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        /// <summary>Switches a Standard material to Transparent mode (what the inspector does internally).</summary>
        public static Material MakeTransparent(Material m, float alpha)
        {
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.color = new Color(1f, 1f, 1f, alpha);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Box from centre + size (world units). Static by default for batching/GI.</summary>
        public static GameObject Box(string name, Vector3 center, Vector3 size, Material mat, Transform parent = null, bool isStatic = true, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent != null ? parent : Parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        public static GameObject Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null, Vector3? euler = null, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent != null ? parent : Parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        public static Transform Group(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : Parent, false);
            return go.transform;
        }

        public static Light PointLight(string name, Vector3 pos, Color color, float intensity, float range, Transform parent = null, LightShadows shadows = LightShadows.Soft)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : Parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = range;
            l.shadows = shadows; l.shadowStrength = 0.85f;
            return l;
        }

        /// <summary>
        /// Marks every renderer under root as static (batching/occlusion) unless it belongs to something
        /// that moves or is interactive (Interactable, Rigidbody, ParticleSystem, Light).
        /// </summary>
        public static void MakeStaticRecursive(Transform root)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var go = r.gameObject;
                if (go.GetComponentInParent<Interaction.Interactable>(true) != null) continue;
                if (go.GetComponentInParent<Rigidbody>(true) != null) continue;
                if (go.GetComponentInParent<Story.FamiliarityProp>(true) != null) { GameObjectUtility.SetStaticEditorFlags(go, 0); continue; }
                if (go.GetComponent<ParticleSystem>() != null) continue;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ContributeGI);
            }
        }

        /// <summary>Sets a private [SerializeField] on a component via SerializedObject.</summary>
        public static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[BuildKit] {target.GetType().Name}.{field} not found"); return; }
            switch (value)
            {
                case Object o: p.objectReferenceValue = o; break;
                case float f: p.floatValue = f; break;
                case int i: p.intValue = i; break;
                case bool b: p.boolValue = b; break;
                case string s: p.stringValue = s; break;
                case Color c: p.colorValue = c; break;
                case Vector3 v: p.vector3Value = v; break;
                case Vector2 v2: p.vector2Value = v2; break;
                case string[] strs:
                    p.arraySize = strs.Length;
                    for (int k = 0; k < strs.Length; k++) p.GetArrayElementAtIndex(k).stringValue = strs[k];
                    break;
                case Object[] arr:
                    p.arraySize = arr.Length;
                    for (int k = 0; k < arr.Length; k++) p.GetArrayElementAtIndex(k).objectReferenceValue = arr[k];
                    break;
                case Vector3[] v3s:
                    p.arraySize = v3s.Length;
                    for (int k = 0; k < v3s.Length; k++) p.GetArrayElementAtIndex(k).vector3Value = v3s[k];
                    break;
                case float[] fs:
                    p.arraySize = fs.Length;
                    for (int k = 0; k < fs.Length; k++) p.GetArrayElementAtIndex(k).floatValue = fs[k];
                    break;
                default:
                    Debug.LogWarning($"[BuildKit] Set: unsupported value type {value?.GetType().Name} for {field}");
                    break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
