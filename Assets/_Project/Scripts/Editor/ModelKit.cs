using System.Collections.Generic;
using NightShift.EditorTools.Village;
using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Turns MeshBuilder models into saved mesh assets + scene objects. Identical models (both fuel pumps,
    /// every paper cup) share one mesh asset. Also makes the few material kinds the grime helper can't:
    /// metals and lathe-friendly product materials.
    /// </summary>
    public static class ModelKit
    {
        public const string Dir = "Assets/_Project/Art/Models/Generated";
        private static readonly Dictionary<string, (Mesh mesh, Material[] mats)> Cache = new Dictionary<string, (Mesh, Material[])>();

        public static void Reset() => Cache.Clear();

        private static void EnsureDir()
        {
            if (AssetDatabase.IsValidFolder(Dir)) return;
            string parent = "Assets/_Project/Art/Models";
            if (!AssetDatabase.IsValidFolder(parent)) AssetDatabase.CreateFolder("Assets/_Project/Art", "Models");
            AssetDatabase.CreateFolder(parent, "Generated");
        }

        /// <summary>Builds (once per name) and saves the mesh; later calls with the same name reuse it.</summary>
        public static (Mesh mesh, Material[] mats) Get(string name, System.Action<MeshBuilder> build)
        {
            if (Cache.TryGetValue(name, out var r) && r.mesh != null) return r;
            EnsureDir();
            var mb = new MeshBuilder();
            build(mb);
            var mesh = mb.ToMesh(name, out var mats);
            AssetDatabase.CreateAsset(mesh, $"{Dir}/{name}.asset");
            r = (mesh, mats);
            Cache[name] = r;
            return r;
        }

        /// <summary>Places a model. collider: true = BoxCollider fitted to the mesh bounds.</summary>
        public static GameObject Make(string name, Transform parent, Vector3 localPos, Quaternion localRot, System.Action<MeshBuilder> build, bool collider = true, bool isStatic = true)
        {
            var (mesh, mats) = Get(name, build);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            if (collider) go.AddComponent<BoxCollider>();
            go.isStatic = isStatic;
            return go;
        }

        public static GameObject Make(string name, Transform parent, Vector3 localPos, System.Action<MeshBuilder> build, bool collider = true)
            => Make(name, parent, localPos, Quaternion.identity, build, collider);

        /// <summary>Adds an explicit box collider (local centre/size) to a model.</summary>
        public static BoxCollider Box(GameObject go, Vector3 center, Vector3 size)
        {
            var c = go.AddComponent<BoxCollider>(); c.center = center; c.size = size; return c;
        }

        /// <summary>Metal: grimy base texture + metallic/smoothness. metallic is kept moderate - the night scenes have
        /// no bright reflection probes, fully metallic surfaces would read as black.</summary>
        public static Material Metal(string name, Color c, float smooth = 0.55f, float metallic = 0.6f, float grime = 0.12f)
        {
            var m = BuildKit.Mat(name, c, grime, smooth);
            m.SetFloat("_Metallic", metallic);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Plain material with a near-flat texture (plastics, rubber, painted parts).</summary>
        public static Material Plastic(string name, Color c, float smooth = 0.4f, float grime = 0.06f)
        {
            var m = BuildKit.Mat(name, c, grime, smooth);
            m.enableInstancing = true;
            return m;
        }

        // ------------------------------------------------------------------ common profiles

        public static Vector2[] P(params float[] xy)
        {
            var o = new Vector2[xy.Length / 2];
            for (int i = 0; i < o.Length; i++) o[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return o;
        }

        /// <summary>Lathe start angle that puts the label centre (u = 0.5) on the local +Z side.</summary>
        public const float FrontStart = -Mathf.PI * 0.5f;
    }
}
