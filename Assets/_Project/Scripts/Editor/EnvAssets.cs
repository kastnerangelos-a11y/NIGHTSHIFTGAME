using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NightShift.EditorTools.Village;
using NightShift.World;
using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Imports the Blender environment asset library (BlenderSource/EnvironmentAssets/Python/build_env.py →
    /// Art/Models/Env/&lt;category&gt;/&lt;id&gt;.fbx + .json, materials.json, Textures/) and turns every asset into a prefab
    /// Art/Models/Env/Prefabs/&lt;id&gt;.prefab:
    ///   • prefab space is ordinary Unity space: origin on the floor, +Y up, the asset's front faces +Z,
    ///   • shared Standard materials from the material library (tiling detail maps, atlases, glass, emission),
    ///   • box colliders from the manifest, movable parts as <see cref="EnvPart"/> with their hinge / slide data,
    ///   • a LODGroup when the asset has a decimated LOD1.
    /// The scene builders call <see cref="Place"/>. Batch: -executeMethod NightShift.EditorTools.EnvAssets.Build
    /// </summary>
    public static class EnvAssets
    {
        public const string Dir = "Assets/_Project/Art/Models/Env";
        const string MatDir = Dir + "/Materials";
        const string PrefabDir = Dir + "/Prefabs";

        public class Info
        {
            public string id, name, category, path;
            public Vector3 size;            // Unity axes: x width, y height, z depth
            public Vector3 lo, hi;          // Unity axes, prefab space
            public int tris, lod1;
            public bool wall, hang;
            public List<string> parts = new List<string>();
        }

        static Dictionary<string, Info> infos;
        static Dictionary<string, Material> mats;

        static float F(object o) => o is double d ? (float)d : o is long l ? l : 0f;
        static Vector3 V(object o) { var l = o as List<object>; return l == null ? Vector3.zero : new Vector3(F(l[0]), F(l[1]), F(l[2])); }
        /// <summary>Blender (x right, y back, z up; front -Y) → prefab space (front +Z).</summary>
        static Vector3 P(Vector3 b) => new Vector3(-b.x, b.z, -b.y);
        static Vector3 S(Vector3 b) => new Vector3(Mathf.Abs(b.x), Mathf.Abs(b.z), Mathf.Abs(b.y));

        static IEnumerable<string> Manifests()
        {
            if (!Directory.Exists(Dir)) yield break;
            foreach (var d in Directory.GetDirectories(Dir))
            {
                string n = Path.GetFileName(d);
                if (n == "Materials" || n == "Prefabs" || n == "Textures") continue;
                foreach (var j in Directory.GetFiles(d, "*.json"))
                    if (File.Exists(Path.ChangeExtension(j, ".fbx"))) yield return j.Replace('\\', '/');
            }
        }

        public static Dictionary<string, Info> All
        {
            get
            {
                if (infos != null) return infos;
                infos = new Dictionary<string, Info>();
                foreach (var j in Manifests())
                {
                    if (!(MiniJson.Parse(File.ReadAllText(j)) is Dictionary<string, object> m)) continue;
                    var i = new Info
                    {
                        id = m["id"] as string, name = m["name"] as string, category = m["category"] as string, path = Path.ChangeExtension(j, ".fbx"),
                        tris = (int)F(m["tris"]), lod1 = (int)F(m["lod1"]),
                        wall = m.TryGetValue("wall", out var w) && w is bool wb && wb, hang = m.TryGetValue("hang", out var h) && h is bool hb && hb,
                    };
                    Vector3 lo = V(m["lo"]), hi = V(m["hi"]);
                    i.size = S(hi - lo);
                    i.lo = new Vector3(-hi.x, lo.z, -hi.y);
                    i.hi = new Vector3(-lo.x, hi.z, -lo.y);
                    if (m["parts"] is Dictionary<string, object> pd) i.parts.AddRange(pd.Keys);
                    infos[i.id] = i;
                }
                return infos;
            }
        }

        public static bool Has(string id) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{id}.prefab") != null;
        public static Info Get(string id) => All.TryGetValue(id, out var i) ? i : null;
        public static Vector3 Size(string id) => Get(id)?.size ?? Vector3.zero;

        // ------------------------------------------------------------------------------------------ import

        [MenuItem("NightShift/Environment/Import Blender Environment Assets")]
        public static void Build() => Run(null);

        /// <summary>Batch: re-import only assets whose ids are given with -nsEnvIds a,b,c</summary>
        public static void BuildSome()
        {
            var a = System.Environment.GetCommandLineArgs();
            int k = System.Array.IndexOf(a, "-nsEnvIds");
            Run(k >= 0 && k + 1 < a.Length ? new HashSet<string>(a[k + 1].Split(',')) : null);
        }

        static void Run(HashSet<string> only)
        {
            AssetDatabase.Refresh();
            infos = null;
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(PrefabDir);
            ImportTextures();
            BuildMaterials();
            var report = new StringBuilder("[Env] import report\n");
            int ok = 0, bad = 0, flipped = 0;
            long tris = 0;
            var list = All.Values.OrderBy(i => i.category).ThenBy(i => i.id).ToList();
            // pass 1: importer settings for every model (one reimport each)
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var i in list)
                    if (only == null || only.Contains(i.id)) ConfigureModel(i);
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();
            foreach (var i in list)
            {
                if (only != null && !only.Contains(i.id)) continue;
                string err = MakePrefab(i, out bool yaw);
                if (err == null) { ok++; tris += i.tris; if (yaw) flipped++; }
                else { bad++; report.AppendLine($"  FAILED {i.id}: {err}"); }
            }
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {ok} prefabs written, {bad} failed, {tris} triangles in LOD0, {mats.Count} shared materials, yaw-corrected {flipped}");
            Debug.Log(report.ToString());
            Debug.Log($"[Night Shift] Environment assets imported: {ok} ok, {bad} failed");
        }

        static void ImportTextures()
        {
            string dir = Dir + "/Textures";
            if (!Directory.Exists(dir)) return;
            foreach (var p in Directory.GetFiles(dir, "*.png").Select(x => x.Replace('\\', '/')))
            {
                if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
                string n = Path.GetFileName(p);
                bool normal = n.EndsWith("_Normal.png"), atlas = n.StartsWith("Atlas_");
                var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                var wrap = atlas ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                int size = atlas ? 2048 : 512;
                bool dirty = ti.textureType != type || ti.wrapMode != wrap || ti.maxTextureSize != size || ti.anisoLevel != (atlas ? 8 : 4)
                             || ti.sRGBTexture != !normal || ti.alphaIsTransparency || !ti.mipmapEnabled
                             || ti.textureCompression != (atlas ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed);
                if (!dirty) continue;
                ti.textureType = type;
                ti.wrapMode = wrap;
                ti.maxTextureSize = size;
                ti.anisoLevel = atlas ? 8 : 4;
                ti.sRGBTexture = !normal;
                ti.alphaIsTransparency = false;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.mipmapEnabled = true;
                ti.textureCompression = atlas ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
                ti.SaveAndReimport();
            }
        }

        static void BuildMaterials()
        {
            mats = new Dictionary<string, Material>();
            string file = Dir + "/materials.json";
            if (!File.Exists(file)) return;
            if (!(MiniJson.Parse(File.ReadAllText(file)) is Dictionary<string, object> lib)) return;
            var std = Shader.Find("Standard");
            foreach (var kv in lib)
            {
                var d = kv.Value as Dictionary<string, object>;
                string path = $"{MatDir}/{kv.Key}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) { mat = new Material(std); AssetDatabase.CreateAsset(mat, path); }
                mat.shader = std;
                var c = V(d["color"]);
                string mode = d["mode"] as string;
                float alpha = F(d["alpha"]);
                var albedo = d.TryGetValue("albedo", out var a) ? AssetDatabase.LoadAssetAtPath<Texture2D>(a as string) : null;
                var normal = d.TryGetValue("normal", out var n) ? AssetDatabase.LoadAssetAtPath<Texture2D>(n as string) : null;
                float tile = F(d["tile"]);
                var scale = tile > 0.0001f ? Vector2.one / tile : Vector2.one;
                mat.SetTexture("_MainTex", albedo);
                mat.SetTextureScale("_MainTex", scale);
                if (normal)
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetFloat("_BumpScale", Mathf.Clamp(F(d["normalStrength"]), 0.05f, 3f));
                }
                else { mat.SetTexture("_BumpMap", null); mat.DisableKeyword("_NORMALMAP"); }
                bool smoothAlpha = d.TryGetValue("smoothnessFromAlbedoAlpha", out var sa) && sa is bool sab && sab && albedo;
                if (smoothAlpha)
                {
                    mat.SetFloat("_SmoothnessTextureChannel", 1f);
                    mat.EnableKeyword("_SMOOTHNESS_TEXTURE_CHANNEL_ALBEDO_A");
                    mat.SetFloat("_GlossMapScale", 0.85f);
                }
                else
                {
                    mat.SetFloat("_SmoothnessTextureChannel", 0f);
                    mat.DisableKeyword("_SMOOTHNESS_TEXTURE_CHANNEL_ALBEDO_A");
                }
                mat.SetFloat("_Glossiness", Mathf.Clamp01(F(d["smoothness"])) * 0.92f);
                mat.SetFloat("_Metallic", F(d["metallic"]));
                var col = new Color(c.x, c.y, c.z, 1f).gamma;
                if (mode == "transparent")
                {
                    BuildKit.MakeTransparent(mat, alpha);
                    mat.color = new Color(col.r, col.g, col.b, alpha);
                }
                else
                {
                    mat.SetFloat("_Mode", 0f);
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    mat.SetInt("_ZWrite", 1);
                    mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    mat.DisableKeyword("_ALPHABLEND_ON");
                    mat.DisableKeyword("_ALPHATEST_ON");
                    mat.renderQueue = -1;
                    mat.color = col;
                }
                if (d.TryGetValue("emission", out var e) && e is List<object>)
                {
                    var ev = V(e);
                    bool map = d.TryGetValue("emissionMap", out var em) && em is bool emb && emb && albedo;
                    mat.EnableKeyword("_EMISSION");
                    mat.SetTexture("_EmissionMap", map ? albedo : null);
                    mat.SetColor("_EmissionColor", map ? Color.white * 0.8f : new Color(ev.x, ev.y, ev.z).gamma * 1.4f);
                    if (map) mat.color = new Color(0.12f, 0.12f, 0.12f, 1f);      // a lit display: almost only its own light
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                else
                {
                    mat.DisableKeyword("_EMISSION");
                    mat.SetTexture("_EmissionMap", null);
                    mat.SetColor("_EmissionColor", Color.black);
                }
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
                mats[kv.Key] = mat;
            }
            AssetDatabase.SaveAssets();
        }

        static void ConfigureModel(Info i)
        {
            if (!(AssetImporter.GetAtPath(i.path) is ModelImporter imp)) return;
            imp.globalScale = 1f;
            imp.useFileScale = true;
            imp.bakeAxisConversion = true;
            imp.animationType = ModelImporterAnimationType.None;
            imp.importAnimation = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.importBlendShapes = false;
            imp.addCollider = false;
            imp.isReadable = true;                      // shop shelves are stocked by merging product meshes
            imp.meshCompression = ModelImporterMeshCompression.Off;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.CalculateMikk;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
            if (MiniJson.Parse(File.ReadAllText(Path.ChangeExtension(i.path, ".json"))) is Dictionary<string, object> m && m["materials"] is List<object> names)
                foreach (var o in names)
                    if (o is string s && mats.TryGetValue(s, out var mat))
                        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), s), mat);
            imp.SaveAndReimport();
        }

        static Bounds RenderBounds(GameObject go, Transform space)
        {
            var b = new Bounds();
            bool any = false;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.name.EndsWith("_LOD1")) continue;
                var mb = mf.sharedMesh.bounds;
                var m = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        static string MakePrefab(Info i, out bool yawed)
        {
            yawed = false;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(i.path);
            if (model == null) return "model did not import";
            if (!(MiniJson.Parse(File.ReadAllText(Path.ChangeExtension(i.path, ".json"))) is Dictionary<string, object> man)) return "manifest unreadable";
            var root = new GameObject(i.id);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = "Model";
            inst.transform.SetParent(root.transform, false);
            inst.transform.localPosition = Vector3.zero;
            // the asset's front (-Y in Blender) must face +Z: compare the imported bounds with the manifest
            var want = new Bounds((i.lo + i.hi) / 2, i.hi - i.lo);
            float best = float.MaxValue;
            Quaternion bestRot = inst.transform.localRotation;
            var baseRot = model.transform.localRotation;
            foreach (float yaw in new[] { 180f, 0f })
            {
                inst.transform.localRotation = Quaternion.Euler(0, yaw, 0) * baseRot;
                var b = RenderBounds(inst, root.transform);
                float err = (b.min - want.min).magnitude + (b.max - want.max).magnitude;
                if (err < best - 0.0005f) { best = err; bestRot = inst.transform.localRotation; yawed = yaw == 0f; }
            }
            inst.transform.localRotation = bestRot;
            if (best > 0.03f + 0.02f * want.size.magnitude)
            {
                Object.DestroyImmediate(root);
                return $"imported bounds differ from the manifest by {best:0.000} m";
            }

            var prop = root.AddComponent<EnvProp>();
            prop.id = i.id; prop.size = i.size; prop.wallMounted = i.wall; prop.ceilingMounted = i.hang;
            var byName = new Dictionary<string, Transform>();
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) byName[t.name] = t;
            byName[i.id] = byName.TryGetValue(i.id, out var mainT) ? mainT : inst.transform;
            int unmapped = 0;
            foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !mats.ContainsKey(m.name)) unmapped++;
                    else if (m.renderQueue >= 3000) r.shadowCastingMode = r.sharedMaterials.Length == 1 ? UnityEngine.Rendering.ShadowCastingMode.Off : r.shadowCastingMode;
                }
            }
            // movable parts
            var parts = man["parts"] as Dictionary<string, object> ?? new Dictionary<string, object>();
            foreach (var kv in parts)
            {
                if (!byName.TryGetValue($"{i.id}__{kv.Key}", out var pt)) { Object.DestroyImmediate(root); return $"part {kv.Key} missing in the model"; }
                var d = kv.Value as Dictionary<string, object>;
                var ep = pt.gameObject.AddComponent<EnvPart>();
                ep.partName = kv.Key;
                var axisRoot = P(V(d["axis"])).normalized;
                ep.axis = pt.InverseTransformDirection(root.transform.TransformDirection(axisRoot)).normalized;
                ep.angle = d.TryGetValue("angle", out var an) && an != null ? F(an) : 0f;
                if (d.TryGetValue("slide", out var sl) && sl is List<object>)
                    ep.slide = pt.parent.InverseTransformVector(root.transform.TransformVector(P(V(sl))));
                if (byName.TryGetValue($"{i.id}__{kv.Key}_LOD1", out var pl)) pl.SetParent(pt, true);
            }
            // colliders
            if (man["colliders"] is List<object> cols)
                foreach (var o in cols)
                {
                    var c = o as Dictionary<string, object>;
                    string part = c["part"] as string;
                    Transform host = root.transform;
                    if (part != "main" && byName.TryGetValue($"{i.id}__{part}", out var pt)) host = pt;
                    var bc = host.gameObject.AddComponent<BoxCollider>();
                    var centre = P(V(c["center"]));
                    var size = S(V(c["size"]));
                    bc.center = host.InverseTransformPoint(root.transform.TransformPoint(centre));
                    var ls = host.InverseTransformVector(root.transform.TransformVector(size));
                    bc.size = new Vector3(Mathf.Max(0.01f, Mathf.Abs(ls.x)), Mathf.Max(0.01f, Mathf.Abs(ls.y)), Mathf.Max(0.01f, Mathf.Abs(ls.z)));
                }
            // LOD group
            var lod1 = inst.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.EndsWith("_LOD1")).ToArray();
            if (lod1.Length > 0)
            {
                var lod0 = inst.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.name.EndsWith("_LOD1")).ToArray();
                var covered = new HashSet<string>(lod1.Select(r => r.name.Substring(0, r.name.Length - 5)));
                var low = lod1.Concat(lod0.Where(r => !covered.Contains(r.name))).Cast<Renderer>().ToArray();
                var g = root.AddComponent<LODGroup>();
                g.SetLODs(new[] { new LOD(i.size.magnitude < 0.5f ? 0.16f : 0.30f, lod0.Cast<Renderer>().ToArray()), new LOD(0.006f, low) });
                g.RecalculateBounds();
            }
            string path = $"{PrefabDir}/{i.id}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return unmapped > 0 ? $"{unmapped} material slots without a library material" : null;
        }

        // ------------------------------------------------------------------------------------------ placement

        /// <summary>
        /// Instantiates an environment asset under parent (local pose, front = +Z). Returns null when the asset has not
        /// been built. Static placement marks everything except movable parts as static.
        /// </summary>
        public static GameObject Place(string id, Transform parent, Vector3 localPos, Quaternion? localRot = null, bool isStatic = true)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{id}.prefab");
            if (prefab == null) { Debug.LogWarning($"[Env] asset '{id}' is not imported"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = id;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            if (isStatic) MarkStatic(go.transform);
            return go;
        }

        public static GameObject Place(string id, Transform parent, Vector3 localPos, float yaw, bool isStatic = true)
            => Place(id, parent, localPos, Quaternion.Euler(0, yaw, 0), isStatic);

        /// <summary>Makes movable parts of a placed asset usable by the player (E = open / close). parts = null: all.</summary>
        public static void Usable(GameObject placed, string displayName, string verbOpen = "Open", string verbClose = "Close", params string[] parts)
        {
            if (placed == null) return;
            foreach (var ep in placed.GetComponentsInChildren<EnvPart>(true))
            {
                if (parts != null && parts.Length > 0 && System.Array.IndexOf(parts, ep.partName) < 0) continue;
                if (ep.GetComponent<Collider>() == null) continue;
                var use = ep.gameObject.AddComponent<EnvPartUse>();
                BuildKit.Set(use, "displayName", displayName);
                BuildKit.Set(use, "verbOpen", verbOpen);
                BuildKit.Set(use, "verbClose", verbClose);
            }
        }

        /// <summary>Local position (in parent space of the placed asset's parent) of a point given in asset space.</summary>
        public static Vector3 At(GameObject placed, Vector3 assetLocal) =>
            placed.transform.parent != null ? placed.transform.parent.InverseTransformPoint(placed.transform.TransformPoint(assetLocal)) : placed.transform.TransformPoint(assetLocal);

        static void MarkStatic(Transform t)
        {
            if (t.GetComponent<EnvPart>() != null) return;       // doors and drawers stay movable
            t.gameObject.isStatic = true;
            foreach (Transform c in t) MarkStatic(c);
        }
    }
}
