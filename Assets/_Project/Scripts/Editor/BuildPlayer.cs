using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>Command-line / menu Windows build. Output: ../Builds/Windows/NightShift.exe</summary>
    public static class BuildPlayer
    {
        public static readonly string[] Scenes = { MainMenuBuilder.ScenePath, ApartmentBuilder.ScenePath, Village.VillageBuilder.ScenePath };

        [MenuItem("Night Shift/Build Windows Player")]
        public static void BuildWindows() => Build(false);

        [MenuItem("Night Shift/Build Windows Player (Development)")]
        public static void BuildWindowsDev() => Build(true);

        private static void Build(bool development)
        {
            PlayerSettings.productName = "Night Shift";
            PlayerSettings.companyName = "Night Shift";
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.allowFullscreenSwitch = false;   // Alt+Enter / F11 are handled by GameSettings (saved choice)
            PlayerSettings.resizableWindow = true;
            var options = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = "../Builds/Windows/NightShift.exe",
                target = BuildTarget.StandaloneWindows64,
                options = development ? BuildOptions.Development : BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[Night Shift] Build {report.summary.result}: {report.summary.totalErrors} errors, {report.summary.totalSize / (1024 * 1024)} MB");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
