// Copied only into the isolated build project.
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace RobAndRepeat
{
    public static class MacAlpha
    {
        public static void Build()
        {
            var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
            if (scenes.FirstOrDefault()!="Assets/Scenes/MainMenu.unity")
                throw new BuildFailedException("The main menu must be the first scene.");
            UnityEditor.OSXStandalone.UserBuildSettings.architecture=OSArchitecture.x64ARM64;
            var report=BuildPipeline.BuildPlayer(scenes,"Rob and Repeat.app",BuildTarget.StandaloneOSX,BuildOptions.None);
            if (report.summary.result!=BuildResult.Succeeded) throw new BuildFailedException(report.summary.result.ToString());
        }
    }
}
