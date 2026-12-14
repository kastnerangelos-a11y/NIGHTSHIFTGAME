using System.IO;
using NightShift.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>Renders preview screenshots of generated scenes (batch mode, needs graphics). Output: ../Screenshots.</summary>
    internal static class SceneShotsAccess
    {
        internal static void Shot(Camera cam, Vector3 pos, Quaternion rot, string dir, string name) => SceneShots.Shot(cam, pos, rot, dir, name);
        internal static System.Action Bright() => SceneShots.Bright();
    }

    public static class SceneShots
    {
        [MenuItem("Night Shift/Capture Preview Shots")]
        public static void Capture()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Screenshots"));
            Directory.CreateDirectory(outDir);

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Village.unity");
            var cam = Object.FindFirstObjectByType<Camera>();
            var home = FindSpawn("HomeEntrance");
            if (home)
            {
                Shot(cam, home.position + Vector3.up * 1.7f, home.rotation, outDir, "village_spawn_street");
                Shot(cam, home.position + Vector3.up * 1.7f, home.rotation * Quaternion.Euler(0, 180, 0), outDir, "village_home_door");
                Shot(cam, home.position + Vector3.up * 1.7f, home.rotation * Quaternion.Euler(0, 90, 0), outDir, "village_spawn_left");
                Shot(cam, home.position + Vector3.up * 1.7f, home.rotation * Quaternion.Euler(0, -90, 0), outDir, "village_spawn_right");
                Shot(cam, home.position + Vector3.up * 60f - home.forward * 40f, Quaternion.LookRotation(home.forward + Vector3.down * 0.9f), outDir, "village_aerial");
            }
            var scooter = GameObject.Find("PlayerScooter");
            if (scooter)
            {
                var st = scooter.transform;
                var e1 = st.TransformPoint(new Vector3(-2.2f, 1.5f, 1.6f));
                Shot(cam, e1, Quaternion.LookRotation(st.TransformPoint(new Vector3(0, 0.5f, 0)) - e1), outDir, "scooter_parked");
                var restoreS = Bright();
                Shot(cam, e1, Quaternion.LookRotation(st.TransformPoint(new Vector3(0, 0.5f, 0)) - e1), outDir, "scooter_parked_bright");
                restoreS();
                var e2 = st.TransformPoint(new Vector3(0, 1.55f, -0.25f));
                Shot(cam, e2, st.rotation * Quaternion.Euler(12f, 0, 0), outDir, "scooter_rider_view");
            }
            var gas = GameObject.Find("Rigiblick_Tankstelle");
            if (gas)
            {
                var t = gas.transform;
                var eye = t.TransformPoint(new Vector3(-6f, 1.7f, 24f));
                Shot(cam, eye, Quaternion.LookRotation(t.TransformPoint(new Vector3(0, 2.5f, -2f)) - eye), outDir, "gas_station");
                void In(string name, Vector3 from, Vector3 to)
                {
                    var e = t.TransformPoint(from);
                    Shot(cam, e, Quaternion.LookRotation(t.TransformPoint(to) - e), outDir, name);
                }
                In("ext_shopfront", new Vector3(0.5f, 1.7f, 1.5f), new Vector3(-3f, 0.8f, -6.6f));
                In("ext_shopfront_right", new Vector3(2.5f, 1.7f, -1.0f), new Vector3(6f, 0.8f, -6.6f));
                In("ext_container", new Vector3(6.2f, 1.7f, -8.2f), new Vector3(9.6f, 0.7f, -11f));
                In("ext_pylon_air", new Vector3(8.5f, 1.7f, 1.5f), new Vector3(14f, 1.5f, 3f));
                In("ext_pump_side", new Vector3(0.6f, 1.6f, 3.2f), new Vector3(-3.2f, 1.3f, 3f));
                In("shop_entrance", new Vector3(0.3f, 1.65f, -7.6f), new Vector3(-2f, 1.0f, -13f));
                In("shop_counter_customer", new Vector3(2.5f, 1.65f, -8.0f), new Vector3(6f, 1.1f, -12f));
                In("shop_behind_counter", new Vector3(6.2f, 1.65f, -12.8f), new Vector3(0f, 1.0f, -7.5f));
                In("shop_aisle", new Vector3(-3.7f, 1.65f, -8.0f), new Vector3(-3.7f, 0.8f, -13.5f));
                In("shop_fridges", new Vector3(-5.2f, 1.6f, -7.9f), new Vector3(-7.6f, 1.0f, -12f));
                In("shop_coffee", new Vector3(0.0f, 1.65f, -11.5f), new Vector3(0.1f, 1.0f, -14f));
                In("shop_gate", new Vector3(1.4f, 1.6f, -12.0f), new Vector3(4.4f, 0.9f, -13.5f));
                In("shop_staff_door", new Vector3(4.4f, 1.6f, -11.4f), new Vector3(6.9f, 1.2f, -14.1f));
                In("shop_corridor", new Vector3(7.5f, 1.6f, -14.8f), new Vector3(-0.4f, 1.2f, -14.9f));
                In("shop_storage", new Vector3(1.25f, 1.65f, -15.95f), new Vector3(-6f, 0.6f, -17f));
                In("shop_office", new Vector3(4.2f, 1.6f, -15.95f), new Vector3(7.0f, 0.9f, -17.7f));
                In("shop_office_back", new Vector3(7.2f, 1.6f, -17.4f), new Vector3(3.9f, 1.2f, -15.9f));
                In("shop_timeclock", new Vector3(5.6f, 1.55f, -16.6f), new Vector3(5.85f, 1.35f, -15.7f));
                In("shop_wc", new Vector3(2.2f, 1.6f, -15.9f), new Vector3(3.0f, 0.6f, -17.8f));
                // close-ups, in night lighting and in flat bright light (modelling must hold up without darkness)
                for (int pass = 0; pass < 2; pass++)
                {
                    string sfx = pass == 0 ? "" : "_bright";
                    var restore = pass == 1 ? Bright() : null;
                    In("close_pump" + sfx, new Vector3(-1.3f, 1.6f, 1.0f), new Vector3(-3.2f, 1.1f, 3.0f));
                    In("close_coffee" + sfx, new Vector3(-0.1f, 1.55f, -12.6f), new Vector3(0.1f, 1.1f, -13.9f));
                    In("close_shelf" + sfx, new Vector3(-3.75f, 1.5f, -9.2f), new Vector3(-2.7f, 0.95f, -10.3f));
                    In("close_fridge" + sfx, new Vector3(-6.1f, 1.55f, -10.2f), new Vector3(-7.3f, 1.1f, -11.0f));
                    In("close_fridge_door" + sfx, new Vector3(-6.55f, 1.35f, -9.4f), new Vector3(-7.3f, 0.95f, -10.1f));
                    In("close_products" + sfx, new Vector3(-4.35f, 1.25f, -10.2f), new Vector3(-4.76f, 1.05f, -10.6f));
                    In("close_wallshelf" + sfx, new Vector3(-3.0f, 1.5f, -12.3f), new Vector3(-3.6f, 1.0f, -13.9f));
                    In("close_safe" + sfx, new Vector3(6.1f, 1.25f, -11.9f), new Vector3(7.3f, 0.3f, -11.2f));
                    In("close_till" + sfx, new Vector3(6.0f, 1.6f, -11.7f), new Vector3(5.6f, 1.1f, -10.6f));
                    In("close_counter" + sfx, new Vector3(4.2f, 1.6f, -9.6f), new Vector3(5.6f, 1.0f, -10.6f));
                    In("close_office_desk" + sfx, new Vector3(5.9f, 1.45f, -16.55f), new Vector3(5.9f, 0.85f, -17.7f));
                    restore?.Invoke();
                }
            }
            var pier = GameObject.Find("Schiffstation_Merlischachen");
            if (pier)
            {
                var t = pier.transform;
                var eye = t.TransformPoint(new Vector3(0, 1.7f, -4f));
                Shot(cam, eye, t.rotation, outDir, "lake_pier");
            }

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Apartment.unity");
            cam = Object.FindFirstObjectByType<Camera>();
            var fp = cam.transform.position;
            var baseRot = cam.transform.rotation;
            for (int i = 0; i < 6; i++)
                Shot(cam, fp, baseRot * Quaternion.Euler(10, i * 60, 0), outDir, "apartment_view" + i);
            void A(string name, Vector3 from, Vector3 to) => Shot(cam, from, Quaternion.LookRotation(to - from), outDir, name);
            for (int pass = 0; pass < 2; pass++)
            {
                string sfx = pass == 0 ? "" : "_bright";
                var restore = pass == 1 ? Bright() : null;
                A("apt_entrance_keys" + sfx, new Vector3(0.9f, 1.55f, 1.6f), new Vector3(0.22f, 0.9f, 1.1f));
                A("apt_desk" + sfx, new Vector3(4.6f, 1.45f, 5.4f), new Vector3(5.7f, 0.8f, 5.2f));
                A("apt_bed" + sfx, new Vector3(2.0f, 1.5f, 5.0f), new Vector3(0.6f, 0.4f, 6.3f));
                A("apt_kitchen" + sfx, new Vector3(2.4f, 1.6f, 1.6f), new Vector3(1.6f, 0.9f, 0.2f));
                A("apt_door" + sfx, new Vector3(1.4f, 1.6f, 2.4f), new Vector3(0.8f, 1.1f, 0f));
                A("apt_room_tv" + sfx, new Vector3(3.0f, 1.55f, 6.3f), new Vector3(3.6f, 0.6f, 3.3f));
                A("apt_room_window" + sfx, new Vector3(2.0f, 1.6f, 3.6f), new Vector3(3.2f, 0.9f, 6.9f));
                A("apt_fridge_table" + sfx, new Vector3(2.9f, 1.55f, 1.1f), new Vector3(0.6f, 0.9f, 2.2f));
                A("apt_bathroom" + sfx, new Vector3(3.8f, 1.6f, 0.6f), new Vector3(5.4f, 0.8f, 2.6f));
                restore?.Invoke();
            }
            Debug.Log("[Night Shift] Shots written to " + outDir);
        }

        /// <summary>Flat bright inspection light (ambient + key light, no fog). Returns an undo action.</summary>
        internal static System.Action Bright()
        {
            var mode = RenderSettings.ambientMode; var amb = RenderSettings.ambientLight; var fog = RenderSettings.fog;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.75f, 0.75f, 0.75f);
            RenderSettings.fog = false;
            var key = new GameObject("InspectKey").AddComponent<Light>();
            key.type = LightType.Directional; key.intensity = 0.9f; key.shadows = LightShadows.Soft;
            key.transform.rotation = Quaternion.Euler(50, 30, 0);
            return () => { RenderSettings.ambientMode = mode; RenderSettings.ambientLight = amb; RenderSettings.fog = fog; Object.DestroyImmediate(key.gameObject); };
        }

        private static Transform FindSpawn(string id)
        {
            foreach (var s in Object.FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None)) if (s.id == id) return s.transform;
            return null;
        }

        internal static void Shot(Camera cam, Vector3 pos, Quaternion rot, string dir, string name)
        {
            cam.transform.SetPositionAndRotation(pos, rot);
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }
    }
}
