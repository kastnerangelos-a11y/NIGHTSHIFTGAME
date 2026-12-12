using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Verification renders of the imported Blender characters inside Unity (scale, orientation, materials,
    /// retargeted animation). Output: Screenshots/Characters/*.png. Batch (with graphics):
    ///   -executeMethod NightShift.EditorTools.CharacterShots.Capture
    /// </summary>
    public static class CharacterShots
    {
        static readonly string[] Order = { "urs", "bruno", "nico", "kaelin", "selin", "reto", "mirjam", "ulrich", "hana", "dario", "goran", "jasmin", "sandra", "marco", "zgraggen", "walter", "lea", "greycoat", "reflection", "player" };

        [MenuItem("NightShift/Characters/Capture Verification Shots")]
        public static void Capture()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Screenshots/Characters"));
            Directory.CreateDirectory(dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.44f, 0.48f);
            RenderSettings.ambientEquatorColor = new Color(0.3f, 0.3f, 0.32f);
            RenderSettings.ambientGroundColor = new Color(0.15f, 0.15f, 0.16f);
            var key = new GameObject("Key").AddComponent<Light>();
            key.type = LightType.Directional; key.intensity = 1.15f; key.shadows = LightShadows.Soft;
            key.transform.rotation = Quaternion.Euler(35f, 150f, 0f);
            var rim = new GameObject("Rim").AddComponent<Light>();
            rim.type = LightType.Directional; rim.intensity = 0.45f; rim.color = new Color(0.8f, 0.88f, 1f);
            rim.transform.rotation = Quaternion.Euler(20f, -30f, 0f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.localScale = Vector3.one * 4f;
            floor.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Standard")) { color = new Color(0.32f, 0.32f, 0.33f) };
            var cam = new GameObject("Cam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.17f, 0.17f, 0.18f);
            cam.fieldOfView = 30f; cam.nearClipPlane = 0.05f;

            var clips = AssetDatabase.LoadAllAssetsAtPath(CharacterAssets.Dir + "/Anims/NS_Anims.fbx").OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name, c => c);
            void Pose(GameObject go, string clip, float t)
            {
                var a = go.GetComponentInChildren<Animator>();
                if (a && clips.TryGetValue(clip, out var c)) c.SampleAnimation(a.gameObject, t * c.length);
            }
            GameObject Spawn(string id, Vector3 pos, float yaw)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{CharacterAssets.PrefabDir}/{id}.prefab");
                if (!pf) return null;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
                return go;
            }

            // 1) line-up, everybody idle, facing the camera (camera looks along +Z, characters face -Z)
            var lineup = Order.Select((id, i) => Spawn(id, new Vector3((i - 5.5f) * 0.95f, 0, 0), 180f)).Where(g => g).ToList();
            if (lineup.Count > 0)
            {
                var an = lineup[0].GetComponentInChildren<Animator>();
                var hips = an.GetBoneTransform(HumanBodyBones.Hips);
                Debug.Log($"[Characters] before: hips {hips.position}  clips {string.Join(",", clips.Keys)}");
            }
            foreach (var g in lineup) Pose(g, "Idle", 0.1f);
            if (lineup.Count > 0)
            {
                var an = lineup[0].GetComponentInChildren<Animator>();
                Debug.Log($"[Characters] after: hips {an.GetBoneTransform(HumanBodyBones.Hips).position} hand {an.GetBoneTransform(HumanBodyBones.LeftHand).position} root {an.transform.position}");
            }
            SceneShots.Shot(cam, new Vector3(0, 1.0f, -14.5f), Quaternion.Euler(2f, 0, 0), dir, "lineup_front");
            foreach (var g in lineup) g.transform.rotation = Quaternion.Euler(0, 215f, 0);
            SceneShots.Shot(cam, new Vector3(0, 1.0f, -14.5f), Quaternion.Euler(2f, 0, 0), dir, "lineup_threequarter");
            foreach (var g in lineup) g.transform.rotation = Quaternion.Euler(0, 270f, 0);
            SceneShots.Shot(cam, new Vector3(0, 1.0f, -14.5f), Quaternion.Euler(2f, 0, 0), dir, "lineup_side");
            foreach (var g in lineup) Object.DestroyImmediate(g);

            // 2) faces
            foreach (var id in new[] { "sandra", "marco", "walter", "lea", "reto", "kaelin" })
            {
                var g = Spawn(id, Vector3.zero, 160f);
                if (!g) continue;
                Pose(g, "Idle", 0.1f);
                var head = g.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
                var hp = head ? head.position + Vector3.up * 0.06f : new Vector3(0, 1.6f, 0);
                SceneShots.Shot(cam, hp + new Vector3(0, 0.02f, -1.05f), Quaternion.Euler(1f, 0, 0), dir, $"face_{id}");
                Object.DestroyImmediate(g);
            }

            // 3) animation strips (retargeted clips on different bodies)
            void Strip(string id, string clip, float yaw = 120f)
            {
                var ts = new[] { 0f, 0.25f, 0.5f, 0.75f };
                var gs = ts.Select((t, i) => { var g = Spawn(id, new Vector3((i - 1.5f) * 1.1f, 0, 0), yaw); if (g) Pose(g, clip, t); return g; }).ToList();
                SceneShots.Shot(cam, new Vector3(0, 1.0f, -8.5f), Quaternion.Euler(3f, 0, 0), dir, $"anim_{id}_{clip}");
                foreach (var g in gs) if (g) Object.DestroyImmediate(g);
            }
            Strip("sandra", "Walk", 90f);
            Strip("marco", "Talk", 160f);
            Strip("reto", "CarryWalk", 90f);
            Strip("kaelin", "Pay", 160f);
            Strip("jasmin", "Phone", 160f);
            Strip("walter", "Wait", 160f);
            Strip("urs", "PickUp", 120f);
            Strip("nico", "Sit", 120f);
            Debug.Log("[Characters] verification shots written to " + dir);
        }
    }
}
