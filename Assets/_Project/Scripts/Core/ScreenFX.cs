using UnityEngine;

namespace NightShift.Core
{
    /// <summary>
    /// Camera post effect (built-in pipeline): brightness setting, night grade, vignette, film grain,
    /// and fear-driven chromatic aberration. The shader reference is serialized so it ships in builds.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [ExecuteAlways]
    public class ScreenFX : MonoBehaviour
    {
        [SerializeField] private Shader shader;
        [SerializeField] private Color shadowTint = new Color(0.92f, 0.97f, 1.0f);
        [SerializeField, Range(0, 1)] private float vignette = 0.5f;

        /// <summary>Extra aberration kick (scares); decays by itself.</summary>
        public static float Kick;

        private Material mat;

        private void OnDisable() { if (mat) DestroyImmediate(mat); }

        private void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (shader == null || !shader.isSupported) { Graphics.Blit(src, dst); return; }
            if (mat == null) mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            float fear = Application.isPlaying ? Horror.Fear.Level : 0f;
            if (Application.isPlaying) Kick = Mathf.MoveTowards(Kick, 0f, Time.unscaledDeltaTime * 0.03f);
            mat.SetFloat("_Brightness", GameSettings.Brightness);
            mat.SetFloat("_Grain", GameSettings.Grain);
            mat.SetFloat("_Vignette", vignette);
            mat.SetFloat("_Fear", fear);
            mat.SetFloat("_Aberration", Kick);
            mat.SetFloat("_Time01", Time.unscaledTime % 10f * 0.1f);
            mat.SetColor("_Tint", shadowTint);
            Graphics.Blit(src, dst, mat);
        }
    }
}
