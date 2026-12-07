using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ClayClimb.EditorTools
{
    /// <summary>
    /// A Windows game the person can double-click: the whole Korean way up, in the order of the build list.
    /// Run in two batch passes (scenes first, then the player) so the rebuilt scenes are saved before they are packed.
    /// </summary>
    static class PlayBuild
    {
        const string Out = "D:/Unity/Builds/ClayClimb/ClayClimb.exe";

        /// <summary>Pass 1: every scene of the way rebuilt from the current scripts and models.</summary>
        public static void RebuildScenes() => BridgeSceneBuilder.BuildJourney();

        /// <summary>Pass 2: the Windows player, in a window that can be resized (Alt+Enter for full screen).</summary>
        [MenuItem("ClayClimb/Build Windows game")]
        public static void BuildWindows()
        {
            PlayerSettings.productName = "Let's Go Summit";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Debug.Log("[PlayBuild] scenes: " + string.Join(", ", scenes));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes, locationPathName = Out,
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.None,
            });
            var s = report.summary;
            Debug.Log($"[PlayBuild] {s.result} size={s.totalSize / 1048576} MB errors={s.totalErrors} time={s.totalTime}");
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
