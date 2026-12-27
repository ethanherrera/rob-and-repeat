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
            var options=new BuildPlayerOptions
            {
                scenes=scenes, locationPathName="Rob and Repeat.app",
                target=BuildTarget.StandaloneOSX, options=BuildOptions.None
            };
            var report=BuildPipeline.BuildPlayer(options);
            if (report.summary.result!=BuildResult.Succeeded) throw new BuildFailedException(report.summary.result.ToString());
        }
    }
}
