using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Imports the Blender station props (BlenderSource/scripts/build_props.py → Art/Models/Props/&lt;id&gt;.fbx + .json):
    /// static meshes, axis conversion baked, materials generated from the manifest (colour / smoothness / metallic /
    /// grain normal map / emission) and remapped by name. The scene builders call <see cref="Place"/>; it returns
    /// null when a prop has not been exported yet so the builders can fall back to their code-built mesh.
    /// Batch: -executeMethod NightShift.EditorTools.PropAssets.Build
    /// </summary>
    public static class PropAssets
    {
        public const string Dir = "Assets/_Project/Art/Models/Props";
        const string MatDir = Dir + "/Materials";

        [MenuItem("NightShift/Props/Import Blender Props")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            shapes = null;
            Directory.CreateDirectory(MatDir);
            if (Directory.Exists(Dir + "/Textures"))
                foreach (var p in Directory.GetFiles(Dir + "/Textures", "*.png").Select(x => x.Replace('\\', '/')))
                {
                    var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                    if (ti == null) continue;
                    bool normal = p.EndsWith("_Normal.png");
                    if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.anisoLevel = 4; ti.SaveAndReimport(); }
                }
            var report = new StringBuilder("[Props] import report\n");
            foreach (var fbx in Directory.GetFiles(Dir, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p))
            {
                if (!File.Exists(Path.ChangeExtension(fbx, ".json"))) continue;
                report.AppendLine(Import(fbx));
            }
            AssetDatabase.SaveAssets();
            Debug.Log(report.ToString());
        }

        static string Import(string fbx)
        {
            var man = Json.Parse(File.ReadAllText(Path.ChangeExtension(fbx, ".json"))) as Dictionary<string, object>;
            var mats = man["materials"] as Dictionary<string, object>;
            var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
            imp.globalScale = 1f;
            imp.useFileScale = true;
            imp.bakeAxisConversion = true;
            imp.animationType = ModelImporterAnimationType.None;
            imp.importAnimation = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.addCollider = false;
            imp.isReadable = man.ContainsKey("readable");      // product shapes are stamped into shelf meshes by the shop builder
            imp.meshCompression = ModelImporterMeshCompression.Off;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.CalculateMikk;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
            foreach (var kv in mats)
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), MakeMaterial(kv.Key, kv.Value as Dictionary<string, object>));
            imp.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var holder = new GameObject("probe");
            var inst = Place(Path.GetFileNameWithoutExtension(fbx), holder.transform, Vector3.zero);
            var b =new Bounds(inst.transform.position, Vector3.zero);
            int tris = 0, unmapped = 0;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                b.Encapsulate(r.bounds);
                foreach (var m in r.sharedMaterials) if (m == null || !mats.ContainsKey(m.name)) unmapped++;
                var mf = r.GetComponent<MeshFilter>();
                if (mf && mf.sharedMesh) tris += mf.sharedMesh.triangles.Length / 3;
            }
            string rot = inst.transform.localEulerAngles.ToString("0.#");
            Object.DestroyImmediate(holder);
            return $"  {Path.GetFileNameWithoutExtension(fbx)}: {tris} tris, bounds centre {b.center:0.00} size {b.size:0.00}, root rot {rot}, unmapped {unmapped}";
        }

        /// <summary>Instantiates a Blender prop under parent (local pose); null when the prop is not available.</summary>
        public static GameObject Place(string id, Transform parent, Vector3 localPos, Quaternion? localRot = null, bool isStatic = true)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/{id}.fbx");
            if (model == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = id + "_Mesh";
            // clean holder: builders parent text, colliders and logic to it in ordinary Unity local space
            var holder = new GameObject(id);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localPos;
            holder.transform.localRotation = localRot ?? Quaternion.identity;
            go.transform.SetParent(holder.transform, false);
            go.transform.localPosition = Vector3.zero;
            // keep the importer's axis-conversion rotation; Blender's front (-Y) arrives facing -Z, so turn it to +Z
            go.transform.localRotation = Quaternion.Euler(0, 180f, 0) * model.transform.localRotation;
            foreach (var t in holder.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = isStatic;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            return holder;
        }

        /// <summary>One product shape from Products.fbx in builder space: x across, y up from the base, z depth, front at +z.</summary>
        public class Shape { public Vector3[] v, n; public Vector2[] uv; public int[] t; }
        static Dictionary<string, Shape> shapes;

        /// <summary>Unit product shape by name (Bottle, Can, Cup, Bag, Jug, Cap); null when Products.fbx is not imported.</summary>
        public static Shape GetShape(string name)
        {
            if (shapes == null)
            {
                shapes = new Dictionary<string, Shape>();
                var holder = new GameObject("shapes_probe");
                var inst = Place("Products", holder.transform, Vector3.zero, null, false);
                if (inst != null)
                    foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
                    {
                        var mesh = mf.sharedMesh;
                        if (mesh == null || !mesh.isReadable) continue;
                        var m = holder.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                        var sh = new Shape { v = mesh.vertices, n = mesh.normals, uv = mesh.uv, t = mesh.triangles };
                        for (int i = 0; i < sh.v.Length; i++) { sh.v[i] = m.MultiplyPoint3x4(sh.v[i]); sh.n[i] = m.MultiplyVector(sh.n[i]).normalized; }
                        if (m.determinant < 0) for (int i = 0; i < sh.t.Length; i += 3) { int k = sh.t[i]; sh.t[i] = sh.t[i + 1]; sh.t[i + 1] = k; }
                        shapes[mf.gameObject.name.Replace("_Mesh", "")] = sh;
                    }
                Object.DestroyImmediate(holder);
            }
            return shapes.TryGetValue(name, out var s) ? s : null;
        }

        static Material MakeMaterial(string name, Dictionary<string, object> d)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = Shader.Find("Standard");
            var col = d["color"] as List<object>;
            mat.SetColor("_Color", new Color(F(col[0]), F(col[1]), F(col[2]), 1f).gamma);
            string normal = d.TryGetValue("normal", out var n) ? n as string : null;
            var nrm = string.IsNullOrEmpty(normal) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(normal);
            if (nrm) { mat.SetTexture("_BumpMap", nrm); mat.EnableKeyword("_NORMALMAP"); mat.SetFloat("_BumpScale", 0.6f); }
            else { mat.SetTexture("_BumpMap", null); mat.DisableKeyword("_NORMALMAP"); }
            mat.SetFloat("_Glossiness", Mathf.Clamp01(F(d["smoothness"])) * 0.9f);
            mat.SetFloat("_Metallic", F(d["metallic"]));
            if (d.TryGetValue("emission", out var e) && e is List<object> em)
            {
                var ec = new Color(F(em[0]), F(em[1]), F(em[2])).gamma * 0.7f;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", ec);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else { mat.DisableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", Color.black); }
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static float F(object o) => o is double dd ? (float)dd : o is long l ? l : 0f;

        // minimal JSON reader (objects, arrays, numbers, strings, bools, null)
        static class Json
        {
            public static object Parse(string s) { int i = 0; return Val(s, ref i); }
            static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
            static object Val(string s, ref int i)
            {
                Ws(s, ref i);
                char c = s[i];
                if (c == '{')
                {
                    var d = new Dictionary<string, object>(); i++;
                    while (true)
                    {
                        Ws(s, ref i); if (s[i] == '}') { i++; return d; }
                        string k = Str(s, ref i); Ws(s, ref i); i++; // ':'
                        d[k] = Val(s, ref i); Ws(s, ref i);
                        if (s[i] == ',') i++;
                    }
                }
                if (c == '[')
                {
                    var l = new List<object>(); i++;
                    while (true)
                    {
                        Ws(s, ref i); if (s[i] == ']') { i++; return l; }
                        l.Add(Val(s, ref i)); Ws(s, ref i);
                        if (s[i] == ',') i++;
                    }
                }
                if (c == '"') return Str(s, ref i);
                if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
                if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
                if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
                int st = i;
                while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                var num = s.Substring(st, i - st);
                if (num.IndexOfAny(new[] { '.', 'e', 'E' }) >= 0) return double.Parse(num, System.Globalization.CultureInfo.InvariantCulture);
                return long.Parse(num);
            }
            static string Str(string s, ref int i)
            {
                var sb = new StringBuilder(); i++;
                while (s[i] != '"')
                {
                    if (s[i] == '\\') { i++; char e = s[i]; sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e); }
                    else sb.Append(s[i]);
                    i++;
                }
                i++;
                return sb.ToString();
            }
        }
    }
}
