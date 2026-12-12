using UnityEngine;

namespace NightShift.Core
{
    /// <summary>Player settings, cached in memory and persisted in PlayerPrefs. Read every frame freely.</summary>
    public static class GameSettings
    {
        private static bool loaded;
        private static float brightness, grain, fov, sensitivity, volume;

        private static void Ensure()
        {
            if (loaded) return;
            loaded = true;
            brightness = PlayerPrefs.GetFloat("settings.brightness", 1f);
            grain = PlayerPrefs.GetFloat("settings.grain", 0.5f);
            fov = PlayerPrefs.GetFloat("settings.fov", 68f);
            sensitivity = PlayerPrefs.GetFloat("settings.mouseSensitivity", 2f);
            volume = PlayerPrefs.GetFloat("settings.volume", 0.8f);
        }

        public static float Brightness { get { Ensure(); return brightness; } set { Ensure(); brightness = value; PlayerPrefs.SetFloat("settings.brightness", value); } }
        public static float Grain { get { Ensure(); return grain; } set { Ensure(); grain = value; PlayerPrefs.SetFloat("settings.grain", value); } }
        public static float Fov { get { Ensure(); return fov; } set { Ensure(); fov = value; PlayerPrefs.SetFloat("settings.fov", value); } }
        public static float Sensitivity { get { Ensure(); return sensitivity; } set { Ensure(); sensitivity = value; PlayerPrefs.SetFloat("settings.mouseSensitivity", value); } }
        public static float Volume { get { Ensure(); return volume; } set { Ensure(); volume = value; AudioListener.volume = value; PlayerPrefs.SetFloat("settings.volume", value); } }

        // accessibility (read rarely; straight from PlayerPrefs)
        /// <summary>Subtitle / dialogue text scale (0.8 .. 1.6).</summary>
        public static float SubtitleScale { get => PlayerPrefs.GetFloat("settings.subtitleScale", 1f); set => PlayerPrefs.SetFloat("settings.subtitleScale", value); }
        /// <summary>Opacity of the box behind subtitles (0 = none).</summary>
        public static float SubtitleBackground { get => PlayerPrefs.GetFloat("settings.subtitleBg", 0.45f); set => PlayerPrefs.SetFloat("settings.subtitleBg", value); }
        /// <summary>Less head bob, no camera shake.</summary>
        public static bool ReducedMotion { get => PlayerPrefs.GetInt("settings.reducedMotion", 0) == 1; set => PlayerPrefs.SetInt("settings.reducedMotion", value ? 1 : 0); }
        /// <summary>No static bursts, no strobing lights.</summary>
        public static bool ReducedFlashing { get => PlayerPrefs.GetInt("settings.reducedFlashing", 0) == 1; set => PlayerPrefs.SetInt("settings.reducedFlashing", value ? 1 : 0); }
        public static float MusicVolume { get => PlayerPrefs.GetFloat("settings.musicVolume", 1f); set => PlayerPrefs.SetFloat("settings.musicVolume", value); }
        public static float VoiceVolume { get => PlayerPrefs.GetFloat("settings.voiceVolume", 1f); set => PlayerPrefs.SetFloat("settings.voiceVolume", value); }

        /// <summary>Fullscreen (borderless, native resolution) or a window. Default: fullscreen. F11 / Alt+Enter toggle it in game.</summary>
        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt("settings.fullscreen", 1) == 1;
            set { PlayerPrefs.SetInt("settings.fullscreen", value ? 1 : 0); PlayerPrefs.Save(); ApplyDisplay(value); }
        }

        public static void ApplyDisplay(bool full)
        {
            var native = Screen.currentResolution;
            if (full) Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
            else
            {
                int w = Mathf.Min(1600, native.width - 160), h = Mathf.Min(900, native.height - 160);
                Screen.SetResolution(Mathf.Max(800, w), Mathf.Max(450, h), FullScreenMode.Windowed);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitDisplay()
        {
            if (Application.isEditor) return;
            // explicit command-line window settings (the automated tests use them) win over the saved choice
            if (!System.Environment.CommandLine.Contains("-screen-fullscreen")) ApplyDisplay(Fullscreen);
            var go = new GameObject("DisplayHotkeys"); Object.DontDestroyOnLoad(go); go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<DisplayHotkeys>();
        }

        /// <summary>Apply settings that live in engine state (volume, quality). Call once per scene.</summary>
        public static void ApplyEngine()
        {
            AudioListener.volume = Volume;
            if (PlayerPrefs.HasKey("settings.quality")) QualitySettings.SetQualityLevel(PlayerPrefs.GetInt("settings.quality"), true);
        }
    }

    /// <summary>F11 or Alt+Enter switches between fullscreen and a window anywhere in the game.</summary>
    internal class DisplayHotkeys : MonoBehaviour
    {
        void Update()
        {
            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            if (Input.GetKeyDown(KeyCode.F11) || (alt && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))))
                GameSettings.Fullscreen = !GameSettings.Fullscreen;
        }
    }
}