using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NightShift.Characters;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightShift.Core
{
    /// <summary>
    /// Developer-only character gallery. It does not exist in a normal session: it is created only when the player is
    /// started with -nsGallery (interactive) or -nsGalleryShots (renders every character and quits; PNGs go to
    /// &lt;build&gt;/gallery). Shows every prefab in Resources/Characters on a neutral stage.
    ///
    /// Keys: Left/Right character · Up/Down animation · W walk on/off · +/- walk speed · E expression · T talk
    ///       C close-up · A/D orbit · 1 studio / 2 shop / 3 night light · L line-up · F force LOD (auto/0/1/2) · Esc quit
    /// </summary>
    public class DevCharacterGallery : MonoBehaviour
    {
        static readonly string[] Anims = { "Idle", "Talk", "Phone", "Wait", "Browse", "Sit", "PickUp", "PlaceItems", "Pay", "LookAround", "OpenDoor", "Carry" };
        static readonly string[] Faces = { "(rest)", "Smile", "Friendly", "Tired", "Confused", "Nervous", "Surprised", "Concerned", "Annoyed", "Stare", "Grin" };

        List<string> ids = new List<string>();
        int index, animIndex, faceIndex, light = 0, forceLod = -1;
        bool closeUp, walking, lineUp, shots;
        float orbit = 0f, walkSpeed = NpcAnimator.WalkSpeed;
        GameObject current;
        readonly List<GameObject> line = new List<GameObject>();
        Camera cam;
        Light key, fill, rim;
        string outDir, status = "";
        float fpsAvg;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            string cl = System.Environment.CommandLine;
            if (!cl.Contains("-nsGallery")) return;
            Application.runInBackground = true;
            var go = new GameObject("DevCharacterGallery");
            DontDestroyOnLoad(go);
            go.AddComponent<DevCharacterGallery>().shots = cl.Contains("-nsGalleryShots");
        }

        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            // an empty stage instead of the menu scene
            var old = SceneManager.GetActiveScene();
            var stage = SceneManager.CreateScene("CharacterGallery");
            SceneManager.SetActiveScene(stage);
            var op = SceneManager.UnloadSceneAsync(old);
            while (op != null && !op.isDone) yield return null;
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.gameObject.SetActive(false);
            foreach (var c in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.gameObject.SetActive(false);
            foreach (var a in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None)) a.mute = true;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            BuildStage();
            ids = Resources.LoadAll<GameObject>("Characters").Select(p => p.name).OrderBy(n => n).ToList();
            string only = Arg("-nsGalleryOnly");
            if (!string.IsNullOrEmpty(only)) ids = ids.Where(i => only.Split(',').Contains(i)).ToList();
            Debug.Log($"[Gallery] {ids.Count} characters: {string.Join(", ", ids)}");
            Show();
            if (shots) yield return Shots();
        }

        static string Arg(string name)
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }

        void BuildStage()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor"; floor.transform.localScale = Vector3.one * 20f;
            floor.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Standard")) { color = new Color(0.34f, 0.34f, 0.35f) };
            floor.GetComponent<Renderer>().sharedMaterial.SetFloat("_Glossiness", 0.15f);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Backdrop"; wall.transform.position = new Vector3(0, 5f, -14f); wall.transform.localScale = new Vector3(120f, 10f, 0.2f);
            wall.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Standard")) { color = new Color(0.3f, 0.3f, 0.32f) };
            cam = new GameObject("GalleryCamera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f;
            cam.allowHDR = true;
            cam.gameObject.AddComponent<AudioListener>();
            Light L(string n, LightType t) { var l = new GameObject(n).AddComponent<Light>(); l.type = t; l.shadows = LightShadows.Soft; return l; }
            key = L("Key", LightType.Directional); fill = L("Fill", LightType.Directional); rim = L("Rim", LightType.Directional);
            fill.shadows = LightShadows.None; rim.shadows = LightShadows.None;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            SetLight(0);
        }

        void SetLight(int mode)
        {
            light = mode;
            if (mode == 0)       // studio: neutral and bright, nothing hidden
            {
                key.color = new Color(1f, 0.97f, 0.93f); key.intensity = 1.15f; key.transform.rotation = Quaternion.Euler(38f, -30f, 0);
                fill.color = new Color(0.85f, 0.9f, 1f); fill.intensity = 0.45f; fill.transform.rotation = Quaternion.Euler(15f, 35f, 0);
                rim.color = Color.white; rim.intensity = 0.5f; rim.transform.rotation = Quaternion.Euler(35f, 190f, 0);
                RenderSettings.ambientLight = new Color(0.36f, 0.36f, 0.38f);
                cam.backgroundColor = new Color(0.3f, 0.3f, 0.32f);
            }
            else if (mode == 1)  // the shop: cold fluorescent light from above
            {
                key.color = new Color(0.86f, 0.95f, 1f); key.intensity = 0.95f; key.transform.rotation = Quaternion.Euler(72f, -20f, 0);
                fill.color = new Color(0.8f, 0.9f, 1f); fill.intensity = 0.3f; fill.transform.rotation = Quaternion.Euler(60f, 120f, 0);
                rim.color = new Color(0.9f, 1f, 0.95f); rim.intensity = 0.2f; rim.transform.rotation = Quaternion.Euler(50f, 200f, 0);
                RenderSettings.ambientLight = new Color(0.3f, 0.33f, 0.35f);
                cam.backgroundColor = new Color(0.22f, 0.24f, 0.25f);
            }
            else                 // forecourt at night: sodium lamp and a cold fill
            {
                key.color = new Color(1f, 0.72f, 0.4f); key.intensity = 0.7f; key.transform.rotation = Quaternion.Euler(55f, -60f, 0);
                fill.color = new Color(0.45f, 0.55f, 0.8f); fill.intensity = 0.18f; fill.transform.rotation = Quaternion.Euler(25f, 60f, 0);
                rim.color = new Color(0.6f, 0.7f, 1f); rim.intensity = 0.25f; rim.transform.rotation = Quaternion.Euler(30f, 180f, 0);
                RenderSettings.ambientLight = new Color(0.07f, 0.08f, 0.11f);
                cam.backgroundColor = new Color(0.03f, 0.035f, 0.05f);
            }
        }

        GameObject Spawn(string id, Vector3 pos)
        {
            var prefab = Resources.Load<GameObject>("Characters/" + id);
            if (!prefab) return null;
            var go = Instantiate(prefab, pos, Quaternion.Euler(0, 180f, 0));     // facing the camera (which looks along -Z... +Z stage)
            go.name = id;
            var na = go.GetComponentInChildren<NpcAnimator>();
            if (na) na.mover = go.transform;
            var lg = go.GetComponentInChildren<LODGroup>();
            if (lg) lg.ForceLOD(forceLod);
            return go;
        }

        void Show()
        {
            foreach (var g in line) Destroy(g);
            line.Clear();
            if (current) Destroy(current);
            if (ids.Count == 0) return;
            if (lineUp)
            {
                float sp = 0.95f;
                // two staggered rows, so that all of them fit in front of the backdrop
                int perRow = Mathf.Max(1, (ids.Count + 1) / 2);
                for (int i = 0; i < ids.Count; i++)
                {
                    int row = ids.Count > 6 ? i / perRow : 0, col = ids.Count > 6 ? i % perRow : i;
                    int n = ids.Count > 6 ? perRow : ids.Count;
                    line.Add(Spawn(ids[i], new Vector3((col - (n - 1) / 2f) * sp + row * sp * 0.5f, 0, row * 1.3f)));
                }
                current = null;
            }
            else
            {
                current = Spawn(ids[index], Vector3.zero);
                animIndex = 0; faceIndex = 0;
            }
        }

        void PlayAnim()
        {
            var na = current ? current.GetComponentInChildren<NpcAnimator>() : null;
            if (!na) return;
            string a = Anims[animIndex];
            na.StopLoop(0.15f);
            na.SetCarrying(a == "Carry");
            if (a != "Idle" && a != "Carry") na.Play(a);
        }

        void SetFace()
        {
            var f = NpcFace.Find(current ? current.transform : null);
            if (!f) return;
            if (faceIndex == 0) f.Express("", 0f, 0.01f); else f.Express(Faces[faceIndex], 1f, 9999f);
        }

        void Update()
        {
            fpsAvg = Mathf.Lerp(fpsAvg, 1f / Mathf.Max(1e-4f, Time.unscaledDeltaTime), 0.05f);
            if (!shots)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
                if (Input.GetKeyDown(KeyCode.RightArrow)) { index = (index + 1) % ids.Count; lineUp = false; Show(); }
                if (Input.GetKeyDown(KeyCode.LeftArrow)) { index = (index + ids.Count - 1) % ids.Count; lineUp = false; Show(); }
                if (Input.GetKeyDown(KeyCode.DownArrow)) { animIndex = (animIndex + 1) % Anims.Length; PlayAnim(); }
                if (Input.GetKeyDown(KeyCode.UpArrow)) { animIndex = (animIndex + Anims.Length - 1) % Anims.Length; PlayAnim(); }
                if (Input.GetKeyDown(KeyCode.E)) { faceIndex = (faceIndex + 1) % Faces.Length; SetFace(); }
                if (Input.GetKeyDown(KeyCode.T)) { var f = NpcFace.Find(current ? current.transform : null); if (f) f.Speak(4f); }
                if (Input.GetKeyDown(KeyCode.C)) closeUp = !closeUp;
                if (Input.GetKeyDown(KeyCode.W)) walking = !walking;
                if (Input.GetKeyDown(KeyCode.L)) { lineUp = !lineUp; Show(); }
                if (Input.GetKeyDown(KeyCode.Alpha1)) SetLight(0);
                if (Input.GetKeyDown(KeyCode.Alpha2)) SetLight(1);
                if (Input.GetKeyDown(KeyCode.Alpha3)) SetLight(2);
                if (Input.GetKeyDown(KeyCode.F)) { forceLod = forceLod >= 2 ? -1 : forceLod + 1; Show(); }
                if (Input.GetKey(KeyCode.A)) orbit -= 70f * Time.unscaledDeltaTime;
                if (Input.GetKey(KeyCode.D)) orbit += 70f * Time.unscaledDeltaTime;
                if (Input.GetKeyDown(KeyCode.KeypadPlus) || Input.GetKeyDown(KeyCode.Equals)) walkSpeed = Mathf.Min(2f, walkSpeed + 0.15f);
                if (Input.GetKeyDown(KeyCode.KeypadMinus) || Input.GetKeyDown(KeyCode.Minus)) walkSpeed = Mathf.Max(0.5f, walkSpeed - 0.15f);
            }
            if (current && walking)
            {
                // walks across the stage and starts again, so start, steady walk and stop can all be judged
                var t = current.transform;
                t.rotation = Quaternion.Euler(0, 90f, 0);
                t.position += Vector3.right * walkSpeed * Time.deltaTime;
                if (t.position.x > 4f) t.position = new Vector3(-4f, 0, 0);
            }
            else if (current && !walking && current.transform.rotation != Quaternion.Euler(0, 180f, 0) && !shots)
            {
                current.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 180f, 0));
            }
            PlaceCamera();
        }

        void PlaceCamera()
        {
            if (!cam) return;
            if (lineUp && line.Count > 0)
            {
                bool rows = line.Count > 6;
                float w = (rows ? (line.Count + 1) / 2 + 0.5f : line.Count) * 0.95f;
                cam.fieldOfView = 30f;
                float d = (w / 2f + 0.5f) / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / cam.aspect;
                cam.transform.position = new Vector3(rows ? 0.24f : 0, rows ? 2.6f : 1.25f, -Mathf.Min(Mathf.Max(d, 5f), 13.2f));
                cam.transform.LookAt(new Vector3(rows ? 0.24f : 0, 0.95f, rows ? 0.6f : 0));
                return;
            }
            if (!current) return;
            var anim = current.GetComponentInChildren<Animator>();
            Vector3 focus = current.transform.position + Vector3.up * 0.95f;
            float dist = 3.5f; cam.fieldOfView = 30f;
            if (closeUp && anim && anim.isHuman)
            {
                var h = anim.GetBoneTransform(HumanBodyBones.Head);
                if (h) focus = h.position + Vector3.up * 0.07f;
                dist = 1.05f; cam.fieldOfView = 24f;
            }
            Vector3 front = walking ? Vector3.back : -(current.transform.forward);
            front = Vector3.back;
            var dir = Quaternion.Euler(0, orbit, 0) * front;
            cam.transform.position = focus + dir * dist + Vector3.up * (closeUp ? 0f : 0.15f);
            cam.transform.LookAt(focus);
        }

        void OnGUI()
        {
            if (shots) return;
            var st = new GUIStyle(GUI.skin.label) { fontSize = 16 };
            string id = lineUp ? "line-up" : (ids.Count > 0 ? ids[index] : "-");
            GUI.Label(new Rect(12, 8, 1200, 26), $"{id}   anim: {Anims[animIndex]}{(walking ? $" + walk {walkSpeed:0.00} m/s" : "")}   face: {Faces[faceIndex]}   light: {new[] { "studio", "shop", "night" }[light]}   LOD: {(forceLod < 0 ? "auto" : forceLod.ToString())}   {fpsAvg:0} fps", st);
            GUI.Label(new Rect(12, 32, 1200, 26), "←/→ character  ↑/↓ animation  W walk  +/- speed  E expression  T talk  C close-up  A/D orbit  1/2/3 light  L line-up  F LOD  Esc quit", st);
        }

        // ------------------------------------------------------------------ automatic renders

        IEnumerator Snap(string file)
        {
            yield return null; yield return new WaitForEndOfFrame();
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(outDir, file), tex.EncodeToPNG());
            Destroy(tex);
        }

        IEnumerator Shots()
        {
            outDir = Path.Combine(Application.dataPath, "..", "gallery");
            Directory.CreateDirectory(outDir);
            forceLod = 0;
            for (index = 0; index < ids.Count; index++)
            {
                string id = ids[index];
                lineUp = false; walking = false; closeUp = false; orbit = 0f;
                SetLight(0);
                Show();
                yield return new WaitForSeconds(1.2f);
                var anim = current.GetComponentInChildren<Animator>();
                var face = NpcFace.Find(current.transform);
                if (anim && anim.isHuman) { var eyeT = anim.GetBoneTransform(HumanBodyBones.LeftEye); var hd = anim.GetBoneTransform(HumanBodyBones.Head); Debug.Log($"[Gallery] {id}: eye height {(eyeT ? eyeT.position.y : -1f):0.000} m, head joint {hd.position.y:0.000} m, root scale {current.transform.lossyScale.y:0.00}"); }
                Debug.Log($"[Gallery] {id}: humanoid {(anim && anim.isHuman)}, face {(face && face.head ? "ok" : "MISSING")}, " +
                          $"renderers {current.GetComponentsInChildren<SkinnedMeshRenderer>().Length}, LODGroup {(current.GetComponentInChildren<LODGroup>() ? "yes" : "no")}");
                yield return Snap($"{id}_1_front.png");
                orbit = 40f; yield return Snap($"{id}_2_threequarter.png");
                orbit = 180f; yield return Snap($"{id}_3_back.png");
                orbit = 0f; closeUp = true; yield return new WaitForSeconds(0.2f);
                yield return Snap($"{id}_4_face.png");
                if (face) { face.Express("Smile", 1f, 99f); face.Speak(2f); }
                yield return new WaitForSeconds(0.8f);
                orbit = 25f; yield return Snap($"{id}_5_face_talking.png");
                if (face) face.Express("", 0, 0.01f);
                closeUp = false; orbit = 0f;
                SetLight(1); yield return new WaitForSeconds(0.3f); yield return Snap($"{id}_6_shoplight.png");
                SetLight(2); yield return new WaitForSeconds(0.2f); yield return Snap($"{id}_7_night.png");
                SetLight(0);
                // walking, side view
                walking = true; walkSpeed = NpcAnimator.WalkSpeed;
                current.transform.position = new Vector3(-2.2f, 0, 0);
                yield return new WaitForSeconds(1.6f);
                yield return Snap($"{id}_8_walk_a.png");
                yield return new WaitForSeconds(0.27f);
                yield return Snap($"{id}_8_walk_b.png");
                walking = false;
                current.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 180f, 0));
                foreach (var a in new[] { "Talk", "Pay", "Browse" })
                {
                    animIndex = System.Array.IndexOf(Anims, a); PlayAnim();
                    yield return new WaitForSeconds(1.3f);
                    yield return Snap($"{id}_9_{a.ToLowerInvariant()}.png");
                }
            }
            // line-up of the whole cast, and a frame-rate sample with everybody on screen
            lineUp = true; forceLod = 0; Show();
            yield return new WaitForSeconds(1.5f);
            yield return Snap("lineup_all.png");
            SetLight(1); yield return new WaitForSeconds(0.3f); yield return Snap("lineup_all_shoplight.png");
            forceLod = -1; Show();
            yield return new WaitForSeconds(2f);
            float t0 = Time.realtimeSinceStartup; int f0 = Time.frameCount;
            yield return new WaitForSeconds(5f);
            float fps = (Time.frameCount - f0) / (Time.realtimeSinceStartup - t0);
            Debug.Log($"[Gallery] line-up of {ids.Count} characters (LOD auto, {Screen.width}x{Screen.height}): {fps:0.0} fps");
            Debug.Log("[Gallery] DONE");
            Application.Quit();
        }
    }
}
