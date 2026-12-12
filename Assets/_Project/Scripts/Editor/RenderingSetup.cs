using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Rendering configuration shared by every scene (Built-in RP + Post Processing Stack v2):
    /// deferred shading (many lamps, screen-space reflections on wet asphalt), HDR, a global post volume with
    /// ambient occlusion, bloom, ACES colour grading and SSR, SMAA, deferred fog, and quality presets.
    /// </summary>
    public static class RenderingSetup
    {
        public const string ProfileDir = "Assets/_Project/Art/PostFX";
        public const string ProfilePath = ProfileDir + "/PP_Night.asset";
        private const string ResourcesPath = "Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset";

        [MenuItem("Night Shift/Apply Rendering Setup")]
        public static void ApplyProjectSettings()
        {
            ConfigureQualityLevels();
            Profile();
            AssetDatabase.SaveAssets();
            Debug.Log("[Night Shift] Rendering setup applied (quality levels + post profile).");
        }

        /// <summary>Adds the post-processing layer + global volume to a camera and switches it to deferred HDR.</summary>
        public static void SetupCamera(Camera cam, bool village)
        {
            cam.renderingPath = RenderingPath.DeferredShading;
            cam.allowHDR = true;
            cam.allowMSAA = false;
            var layer = cam.gameObject.GetComponent<PostProcessLayer>() ?? cam.gameObject.AddComponent<PostProcessLayer>();
            var res = AssetDatabase.LoadAssetAtPath<PostProcessResources>(ResourcesPath);
            if (res == null) Debug.LogWarning("[Night Shift] PostProcessResources not found at " + ResourcesPath);
            else layer.Init(res);
            layer.volumeTrigger = cam.transform;
            layer.volumeLayer = ~0;
            layer.antialiasingMode = PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;
            layer.subpixelMorphologicalAntialiasing.quality = SubpixelMorphologicalAntialiasing.Quality.High;
            layer.fog.enabled = true;          // built-in fog does not reach deferred-shaded surfaces without this
            layer.fog.excludeSkybox = true;
            layer.stopNaNPropagation = true;

            var volGo = new GameObject("PostFX_Volume");
            volGo.transform.SetParent(cam.transform, false);
            var vol = volGo.AddComponent<PostProcessVolume>();
            vol.isGlobal = true;
            vol.priority = 0;
            vol.sharedProfile = Profile();
            var exposure = Profile(village ? "PP_Village" : "PP_Interior", village ? 1.15f : 0.45f);
            var vol2 = volGo.AddComponent<PostProcessVolume>();
            vol2.isGlobal = true; vol2.priority = 1; vol2.sharedProfile = exposure;
        }

        /// <summary>
        /// Dark overcast night sky cubemap (faint orange town glow at the horizon) used as the scene's default
        /// reflection, so glossy surfaces without a nearby probe reflect night, not Unity's grey default.
        /// </summary>
        public static Cubemap NightReflection()
        {
            const string path = ProfileDir + "/NightSkyReflection.cubemap";
            if (!AssetDatabase.IsValidFolder(ProfileDir)) AssetDatabase.CreateFolder("Assets/_Project/Art", "PostFX");
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
            const int S = 64;
            if (cube == null) { cube = new Cubemap(S, TextureFormat.RGBAHalf, true); AssetDatabase.CreateAsset(cube, path); }
            var faces = new[] { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY, CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ };
            foreach (var f in faces)
            {
                var px = new Color[S * S];
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1;
                    Vector3 d;
                    switch (f)
                    {
                        case CubemapFace.PositiveX: d = new Vector3(1, -v, -u); break;
                        case CubemapFace.NegativeX: d = new Vector3(-1, -v, u); break;
                        case CubemapFace.PositiveY: d = new Vector3(u, 1, v); break;
                        case CubemapFace.NegativeY: d = new Vector3(u, -1, -v); break;
                        case CubemapFace.PositiveZ: d = new Vector3(u, -v, 1); break;
                        default: d = new Vector3(-u, -v, -1); break;
                    }
                    d.Normalize();
                    float h = d.y;
                    Color c;
                    if (h > 0) c = Color.Lerp(new Color(0.09f, 0.075f, 0.06f), new Color(0.025f, 0.03f, 0.04f), Mathf.Pow(h, 0.5f));   // clouds lit by town glow
                    else c = Color.Lerp(new Color(0.03f, 0.03f, 0.03f), new Color(0.008f, 0.008f, 0.01f), Mathf.Clamp01(-h * 3f));
                    px[y * S + x] = c;
                }
                cube.SetPixels(px, f);
            }
            cube.Apply(true);
            EditorUtility.SetDirty(cube);
            return cube;
        }

        /// <summary>Base look shared by all scenes.</summary>
        public static PostProcessProfile Profile()
        {
            var p = LoadOrCreate(ProfilePath);
            var ao = Get<AmbientOcclusion>(p);
            ao.enabled.Override(true);
            ao.mode.Override(AmbientOcclusionMode.MultiScaleVolumetricObscurance);
            ao.intensity.Override(1.1f);
            ao.thicknessModifier.Override(1.4f);
            ao.color.Override(Color.black);
            ao.ambientOnly.Override(true);

            var bloom = Get<Bloom>(p);
            bloom.enabled.Override(true);
            bloom.intensity.Override(2.2f);
            bloom.threshold.Override(1.0f);
            bloom.softKnee.Override(0.6f);
            bloom.diffusion.Override(7.5f);
            bloom.color.Override(new Color(1f, 0.95f, 0.88f));
            bloom.fastMode.Override(false);

            var cg = Get<ColorGrading>(p);
            cg.enabled.Override(true);
            cg.gradingMode.Override(GradingMode.HighDefinitionRange);
            cg.tonemapper.Override(Tonemapper.ACES);
            // neutral-warm: the blue night outside comes from the lighting itself; keep artificial light warm and readable
            cg.temperature.Override(2f);
            cg.tint.Override(0f);
            cg.saturation.Override(4f);
            cg.contrast.Override(10f);
            cg.postExposure.Override(0f);
            cg.lift.Override(new Vector4(1.0f, 1.0f, 1.02f, 0.0f));
            cg.gain.Override(new Vector4(1.02f, 1.0f, 0.97f, 0.0f));

            var ssr = Get<ScreenSpaceReflections>(p);
            ssr.enabled.Override(true);
            ssr.preset.Override(ScreenSpaceReflectionPreset.Medium);
            ssr.maximumMarchDistance.Override(80f);
            ssr.distanceFade.Override(0.4f);
            ssr.vignette.Override(0.6f);

            var vig = Get<Vignette>(p);
            vig.enabled.Override(false);
            EditorUtility.SetDirty(p);
            return p;
        }

        /// <summary>Per-scene exposure override.</summary>
        private static PostProcessProfile Profile(string name, float exposure)
        {
            var p = LoadOrCreate($"{ProfileDir}/{name}.asset");
            var cg = Get<ColorGrading>(p);
            cg.enabled.Override(true);
            cg.postExposure.Override(exposure);
            EditorUtility.SetDirty(p);
            return p;
        }

        private static PostProcessProfile LoadOrCreate(string path)
        {
            if (!AssetDatabase.IsValidFolder(ProfileDir)) AssetDatabase.CreateFolder("Assets/_Project/Art", "PostFX");
            var p = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(path);
            if (p == null) { p = ScriptableObject.CreateInstance<PostProcessProfile>(); AssetDatabase.CreateAsset(p, path); }
            return p;
        }

        private static T Get<T>(PostProcessProfile p) where T : PostProcessEffectSettings
        {
            if (p.TryGetSettings<T>(out var s)) return s;
            s = p.AddSettings<T>();
            s.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(s, p);
            return s;
        }

        /// <summary>Low / Medium / High / Ultra presets (shadows, textures, anisotropy, LOD, reflection probes).</summary>
        public static void ConfigureQualityLevels()
        {
            string[] names = QualitySettings.names;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                float t = names.Length == 1 ? 1f : i / (float)(names.Length - 1);   // 0 = lowest preset, 1 = highest
                QualitySettings.shadows = t < 0.15f ? ShadowQuality.HardOnly : ShadowQuality.All;
                QualitySettings.shadowResolution = t < 0.3f ? ShadowResolution.Low : t < 0.6f ? ShadowResolution.Medium : t < 0.9f ? ShadowResolution.High : ShadowResolution.VeryHigh;
                QualitySettings.shadowDistance = Mathf.Lerp(30f, 90f, t);
                QualitySettings.shadowCascades = t < 0.3f ? 0 : t < 0.6f ? 2 : 4;
                QualitySettings.shadowmaskMode = ShadowmaskMode.DistanceShadowmask;
                QualitySettings.globalTextureMipmapLimit = t < 0.2f ? 1 : 0;
                QualitySettings.anisotropicFiltering = t < 0.3f ? AnisotropicFiltering.Enable : AnisotropicFiltering.ForceEnable;
                QualitySettings.lodBias = Mathf.Lerp(0.7f, 2.0f, t);
                QualitySettings.maximumLODLevel = 0;
                QualitySettings.pixelLightCount = Mathf.RoundToInt(Mathf.Lerp(4, 12, t));
                QualitySettings.realtimeReflectionProbes = t >= 0.3f;
                QualitySettings.softParticles = t >= 0.3f;
                QualitySettings.billboardsFaceCameraPosition = true;
                QualitySettings.antiAliasing = 0;                 // deferred: AA comes from SMAA/TAA in the post layer
                QualitySettings.vSyncCount = 1;
                QualitySettings.skinWeights = SkinWeights.FourBones;
            }
            QualitySettings.SetQualityLevel(Mathf.Max(current, names.Length - 2), false);
        }
    }
}
