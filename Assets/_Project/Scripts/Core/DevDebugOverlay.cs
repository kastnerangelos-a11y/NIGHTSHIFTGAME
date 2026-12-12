using System.Collections.Generic;
using NightShift.Audio;
using NightShift.Characters;
using NightShift.Interaction;
using NightShift.Shift;
using NightShift.Weather;
using NightShift.World;
using UnityEngine;
using UnityEngine.AI;

namespace NightShift.Core
{
    /// <summary>
    /// Developer view of navigation, collision, weather shelter and animation. Exists only in the editor or when the
    /// game is started with -nsDebug; F9 switches it on and off. A normal release run never creates it.
    ///   green lines  navmesh edges near the player       yellow  planned paths of walking people
    ///   cyan         agent capsules                       red     blocked / failed destinations and locked doors
    ///   white boxes  colliders near the player            blue    roof found over the player (rain shelter)
    /// </summary>
    public class DevDebugOverlay : MonoBehaviour
    {
        private bool on = true;
        private Material mat;
        private Vector3[] navVerts; private int[] navIdx; private float navAge = 99f;
        private readonly Collider[] near = new Collider[64];
        private GUIStyle style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (!Application.isEditor && !System.Environment.CommandLine.Contains("-nsDebug")) return;
            if (!System.Environment.CommandLine.Contains("-nsDebug")) return;       // in the editor too: only when asked for
            var go = new GameObject("DevDebugOverlay");
            DontDestroyOnLoad(go);
            go.AddComponent<DevDebugOverlay>();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F9)) on = !on;
        }

        private void OnEnable() => Camera.onPostRender += Draw;
        private void OnDisable() => Camera.onPostRender -= Draw;

        private static void Line(Vector3 a, Vector3 b) { GL.Vertex(a); GL.Vertex(b); }

        private static void WireBox(Bounds b)
        {
            Vector3 c = b.center, e = b.extents;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1 : 1, sz = (i & 2) == 0 ? -1 : 1;
                Line(c + new Vector3(sx * e.x, -e.y, sz * e.z), c + new Vector3(sx * e.x, e.y, sz * e.z));
            }
            for (int y = -1; y <= 1; y += 2)
            {
                Line(c + new Vector3(-e.x, y * e.y, -e.z), c + new Vector3(e.x, y * e.y, -e.z));
                Line(c + new Vector3(e.x, y * e.y, -e.z), c + new Vector3(e.x, y * e.y, e.z));
                Line(c + new Vector3(e.x, y * e.y, e.z), c + new Vector3(-e.x, y * e.y, e.z));
                Line(c + new Vector3(-e.x, y * e.y, e.z), c + new Vector3(-e.x, y * e.y, -e.z));
            }
        }

        private static void Ring(Vector3 c, float r)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f, b = (i + 1) / 12f * Mathf.PI * 2f;
                Line(c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r, c + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * r);
            }
        }

        private void Draw(Camera cam)
        {
            if (!on || cam != Camera.main) return;
            if (mat == null)
            {
                mat = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
                mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
                mat.SetInt("_ZWrite", 0);
            }
            var eye = cam.transform.position;
            navAge += Time.unscaledDeltaTime;
            if (navAge > 2f) { navAge = 0f; var tri = NavMesh.CalculateTriangulation(); navVerts = tri.vertices; navIdx = tri.indices; }   // carving changes it
            mat.SetPass(0);
            GL.Begin(GL.LINES);
            // navmesh
            GL.Color(new Color(0.2f, 1f, 0.3f, 0.55f));
            if (navIdx != null)
                for (int i = 0; i + 2 < navIdx.Length; i += 3)
                {
                    Vector3 a = navVerts[navIdx[i]], b = navVerts[navIdx[i + 1]], c = navVerts[navIdx[i + 2]];
                    if ((a - eye).sqrMagnitude > 30f * 30f) continue;
                    var up = Vector3.up * 0.04f;
                    Line(a + up, b + up); Line(b + up, c + up); Line(c + up, a + up);
                }
            // baked regions
            GL.Color(new Color(0.2f, 1f, 0.3f, 0.9f));
            if (NavMeshHolder.Instance != null && NavMeshHolder.Instance.regions != null)
                foreach (var r in NavMeshHolder.Instance.regions) WireBox(r);
            // people: capsule, path, goal
            foreach (var m in NpcMover.All)
            {
                if (m == null || m.Agent == null) continue;
                var p = m.transform.position;
                GL.Color(Color.cyan);
                Ring(p + Vector3.up * 0.05f, m.Agent.radius); Ring(p + Vector3.up * m.Agent.height, m.Agent.radius);
                Line(p, p + Vector3.up * m.Agent.height);
                bool bad = m.Last == NpcMover.Result.NoPath || m.Last == NpcMover.Result.Blocked;
                GL.Color(bad ? Color.red : Color.yellow);
                if (m.Agent.isOnNavMesh && m.Agent.hasPath)
                {
                    var cs = m.Agent.path.corners;
                    for (int i = 0; i + 1 < cs.Length; i++) Line(cs[i] + Vector3.up * 0.1f, cs[i + 1] + Vector3.up * 0.1f);
                }
                if (m.Moving || bad) { Ring(m.Goal + Vector3.up * 0.08f, 0.18f); Line(m.Goal, m.Goal + Vector3.up * 0.6f); }
            }
            // failed destinations of the last minute
            GL.Color(Color.red);
            foreach (var f in NavLog.Failures) if (Time.time - f.time < 60f) { Ring(f.at + Vector3.up * 0.1f, 0.3f); Line(f.at, f.at + Vector3.up * 1.2f); }
            // doors: red while they are shut to the navmesh
            foreach (var d in Door.All) { GL.Color(d.IsLocked ? Color.red : new Color(1f, 0.6f, 0.1f)); WireBox(d.ClosedBounds); }
            foreach (var d in AutoDoor.All) { GL.Color(d.Locked ? Color.red : new Color(1f, 0.6f, 0.1f)); Ring(d.transform.position + Vector3.up * 0.05f, 1.2f); }
            // colliders near the player
            GL.Color(new Color(1f, 1f, 1f, 0.45f));
            int n = Physics.OverlapSphereNonAlloc(eye, 7f, near, Shelter.SolidMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (near[i] is TerrainCollider || near[i] is CharacterController) continue;
                if (near[i].bounds.size.sqrMagnitude > 40f * 40f) continue;
                WireBox(near[i].bounds);
            }
            // shelter: the roof the rain stops at
            if (Shelter.Covered(eye, out float roofY))
            {
                GL.Color(new Color(0.3f, 0.6f, 1f));
                var top = new Vector3(eye.x, roofY, eye.z);
                Line(eye + cam.transform.forward * 0.5f, top); Ring(top - Vector3.up * 0.02f, 0.5f);
            }
            GL.End();
        }

        private void OnGUI()
        {
            if (!on) return;
            var cam = Camera.main; if (cam == null) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true };
            var eye = cam.transform.position;
            bool roof = Shelter.Covered(eye, out float roofY);
            float walls = Shelter.Enclosure(eye);
            var scape = Soundscape.Instance; var rain = RainFollower.Instance;
            string s = $"<b>DEV (F9)</b>  roof: {(roof ? $"yes, {roofY - eye.y:F1} m above" : "none")}   walls: {walls:P0}   indoors: {Shelter.Indoors(eye)}\n" +
                       $"sound mix indoors {(scape ? scape.Indoors : 0):F2} covered {(scape ? scape.Covered : 0):F2}   " +
                       $"rain {(rain ? rain.Intensity : 0):F2} wind {(rain ? rain.Wind.magnitude : 0):F1} m/s   " +
                       $"navmesh {(NavMeshHolder.Instance != null && NavMeshHolder.Instance.Ready ? "loaded" : "MISSING")}   nav failures {NavLog.Failures.Count} recoveries {NavLog.Recoveries}";
            GUI.color = Color.black; GUI.Label(new Rect(11, 11, 1200, 60), s, style);
            GUI.color = Color.white; GUI.Label(new Rect(10, 10, 1200, 60), s, style);
            foreach (var m in NpcMover.All)
            {
                if (m == null || m.Agent == null) continue;
                var w = m.transform.position + Vector3.up * 2.05f;
                if ((w - eye).sqrMagnitude > 35f * 35f) continue;
                var sp = cam.WorldToScreenPoint(w);
                if (sp.z < 0.2f) continue;
                var na = m.GetComponentInChildren<NpcAnimator>();
                var cu = m.GetComponent<Customer>();
                string t = $"{m.name}\n{(cu ? cu.Stage + " | " : "")}{m.State}\n{m.Agent.velocity.magnitude:F2} m/s  anim {(na ? na.StateName : "-")} {(na ? na.GroundSpeed : 0):F2}  turn {(na ? na.TurnRate : 0):F0}";
                var r = new Rect(sp.x - 110, Screen.height - sp.y - 48, 220, 54);
                GUI.color = Color.black; GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), t, style);
                GUI.color = m.Last == NpcMover.Result.Blocked || m.Last == NpcMover.Result.NoPath ? new Color(1f, 0.5f, 0.4f) : Color.white;
                GUI.Label(r, t, style);
            }
            GUI.color = Color.white;
        }
    }
}
