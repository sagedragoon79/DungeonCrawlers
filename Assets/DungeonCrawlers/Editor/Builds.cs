using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace DungeonCrawlers.Editor
{
    /// <summary>Test builds, from the menu or from a script with -executeMethod. Output goes to Builds/.</summary>
    public static class Builds
    {
        [MenuItem("Dungeon Crawlers/Build Windows")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/DungeonCrawlers.exe");

        [MenuItem("Dungeon Crawlers/Build Android")]
        public static void Android() => Build(BuildTarget.Android, "Builds/Android/DungeonCrawlers.apk");

        private static void Build(BuildTarget target, string path)
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = path,
                target = target
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"{target} build failed with {report.summary.totalErrors} errors.");
        }
    }
}
