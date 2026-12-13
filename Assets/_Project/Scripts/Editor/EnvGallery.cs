using System.Collections.Generic;
using System.IO;
using System.Linq;
using NightShift.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Developer-only asset gallery: builds Assets/_Project/Scenes/Dev/EnvGallery.unity (never part of the player
    /// build - see BuildPlayer.Scenes) with every imported environment asset set out by category on a neutral
    /// floor, each with a name plate, and renders overview pictures to ../Screenshots/EnvGallery.
    /// Batch (needs graphics): -executeMethod NightShift.EditorTools.EnvGallery.Build
    /// </summary>
    public static class EnvGallery
    {
        public const string ScenePath = "Assets/_Project/Scenes/Dev/EnvGallery.unity";

        [MenuItem("NightShift/Environment/Build Asset Gallery (dev)")]
        public static void Build()
        {
            var a = System.Environment.GetCommandLineArgs();
            int k = System.Array.IndexOf(a, "-nsEnvCats");
            var cats = k >= 0 && k + 1 < a.Length ? new HashSet<string>(a[k + 1].Split(',')) : null;
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.53f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.29f, 0.28f);
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            var key = new GameObject("Key").AddComponent<Light>();
            key.type = LightType.Directional; key.intensity = 1.05f; key.shadows = LightShadows.Soft; key.shadowStrength = 0.7f;
            key.color = new Color(1f, 0.97f, 0.93f);
            key.transform.rotation = Quaternion.Euler(48, -150, 0);
            var fill = new GameObject("Fill").AddComponent<Light>();
            fill.type = LightType.Directional; fill.intensity = 0.35f; fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(30, 40, 0);
            var floorMat = new Material(Shader.Find("Standard")) { color = new Color(0.47f, 0.48f, 0.49f) };
            floorMat.SetFloat("_Glossiness", 0.15f);
            var camGo = new GameObject("GalleryCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 34f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.58f, 0.60f, 0.63f);
            cam.allowHDR = true;

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Screenshots/EnvGallery"));
            Directory.CreateDirectory(outDir);
            var groups = EnvAssets.All.Values.Where(i => EnvAssets.Has(i.id) && (cats == null || cats.Contains(i.category)))
                .GroupBy(i => i.category).OrderBy(g => g.Key).ToList();
            float zRow = 0f;
            int shots = 0, placed = 0;
            foreach (var g in groups)
            {
                var parent = new GameObject(g.Key).transform;
                var items = g.OrderBy(i => i.hang || i.wall ? 1 : 0).ThenBy(i => -i.size.y).ThenBy(i => i.id).ToList();
                // rows of at most ~9 m, tallest first; one picture per row
                int idx = 0, row = 0;
                while (idx < items.Count)
                {
                    float x = 0f, maxH = 0.3f, maxD = 0.3f;
                    var rowItems = new List<(EnvAssets.Info, float)>();
                    while (idx < items.Count && (rowItems.Count == 0 || x + items[idx].size.x < 9f))
                    {
                        var it = items[idx++];
                        rowItems.Add((it, x + it.size.x / 2));
                        x += it.size.x + Mathf.Max(0.25f, it.size.x * 0.25f);
                        maxH = Mathf.Max(maxH, it.size.y); maxD = Mathf.Max(maxD, it.size.z);
                    }
                    float width = x;
                    float standH = Mathf.Max(1.0f, maxH + 0.2f);
                    foreach (var (it, cx) in rowItems)
                    {
                        // wall and ceiling assets hang on a small stand so they are seen as mounted
                        Vector3 pos = new Vector3(cx - width / 2, 0, zRow);
                        if (it.hang) pos.y = standH;
                        else if (it.wall) pos.y = Mathf.Max(0f, -it.lo.y) + (it.lo.y < -0.01f ? 0 : 0.9f);
                        var go = EnvAssets.Place(it.id, parent, pos, Quaternion.Euler(0, 180f, 0), false);   // fronts face the camera (-Z)
                        if (go == null) continue;
                        placed++;
                        if (it.wall || it.hang)
                        {
                            var stand = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            stand.name = "stand"; stand.transform.SetParent(parent, false);
                            if (it.hang) { stand.transform.localPosition = new Vector3(pos.x, standH + 0.02f, zRow); stand.transform.localScale = new Vector3(it.size.x + 0.2f, 0.04f, it.size.z + 0.2f); }
                            else { stand.transform.localPosition = new Vector3(pos.x, (pos.y + it.hi.y) / 2 + 0.05f, zRow + 0.03f); stand.transform.localScale = new Vector3(it.size.x + 0.2f, pos.y + it.hi.y + 0.1f, 0.05f); }
                            stand.GetComponent<Renderer>().sharedMaterial = floorMat;
                        }
                        var label = new GameObject("label").AddComponent<TextMesh>();
                        label.transform.SetParent(parent, false);
                        label.text = it.id; label.fontSize = 48; label.characterSize = Mathf.Clamp(it.size.x * 0.012f, 0.008f, 0.02f);
                        label.anchor = TextAnchor.UpperCenter; label.color = new Color(0.08f, 0.08f, 0.09f);
                        label.transform.localPosition = new Vector3(pos.x, 0.004f, zRow - it.size.z / 2 - 0.06f);
                        label.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    }
                    var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    floor.name = "floor"; floor.transform.SetParent(parent, false);
                    floor.transform.localPosition = new Vector3(0, -0.05f, zRow);
                    floor.transform.localScale = new Vector3(width + 60f, 0.1f, maxD + 60f);
                    floor.GetComponent<Renderer>().sharedMaterial = floorMat;
                    // frame the row
                    float aspect = 16f / 9f;
                    float hfov = 2f * Mathf.Atan(Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2f) * aspect);
                    float topH = Mathf.Max(maxH, rowItems.Any(r => r.Item1.hang) ? standH : 0f);
                    float dist = Mathf.Max((width / 2 + 0.2f) / Mathf.Tan(hfov / 2f), (topH / 2 + 0.25f) / Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2f)) + maxD / 2;
                    var target = new Vector3(0, topH * 0.45f, zRow);
                    var eye = target + new Vector3(0, dist * 0.22f, -dist * 0.98f);
                    string name = $"{g.Key}_{row:00}";
                    SceneShots.Shot(cam, eye, Quaternion.LookRotation(target - eye), outDir, name);
                    floor.SetActive(false);         // each row has its own floor, hide it for the next rows' pictures
                    var keep = floor; keep.SetActive(true);
                    shots++; row++;
                    zRow += maxD + 14f;
                }
            }
            cam.transform.SetPositionAndRotation(new Vector3(0, 1.7f, -8f), Quaternion.identity);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Night Shift] Environment gallery: {placed} assets, {shots} pictures in {outDir}");
        }
    }
}
