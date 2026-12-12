using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace NightShift.EditorTools
{
    /// <summary>Debug helper: renders one shop view with individual post effects disabled, to isolate artefacts.</summary>
    public static class PostFXProbe
    {
        public static void Run()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Screenshots/probe"));
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Village.unity");
            Camera cam = null;
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c.CompareTag("MainCamera")) cam = c;
            var t = GameObject.Find("Rigiblick_Tankstelle").transform;
            var eye = t.TransformPoint(new Vector3(0.3f, 1.65f, -12.5f));
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(t.TransformPoint(new Vector3(0.3f, 2.2f, 0f)) - eye));
            var layer = cam.GetComponent<PostProcessLayer>();
            var prof = RenderingSetup.Profile();
            void Shot(string n) { SceneShotsAccess.Shot(cam, cam.transform.position, cam.transform.rotation, dir, n); }
            Shot("0_all");
            layer.fog.enabled = false; Shot("1_nofog"); layer.fog.enabled = true;
            prof.GetSetting<AmbientOcclusion>().enabled.value = false; Shot("2_noao"); prof.GetSetting<AmbientOcclusion>().enabled.value = true;
            prof.GetSetting<ScreenSpaceReflections>().enabled.value = false; Shot("3_nossr"); prof.GetSetting<ScreenSpaceReflections>().enabled.value = true;
            prof.GetSetting<Bloom>().enabled.value = false; Shot("4_nobloom"); prof.GetSetting<Bloom>().enabled.value = true;
            layer.enabled = false; Shot("5_nolayer"); layer.enabled = true;
            cam.renderingPath = RenderingPath.Forward; Shot("6_forward");
            Debug.Log("[Night Shift] probe done " + dir);
        }
    }
}
