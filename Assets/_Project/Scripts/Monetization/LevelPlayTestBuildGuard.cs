#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace WobbleBrawl.Monetization
{
    internal sealed class LevelPlayTestBuildGuard : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            const string configPath = "Assets/_Project/Resources/LevelPlayTest.local.json";
            if ((report.summary.options & BuildOptions.Development) == 0 && File.Exists(configPath))
                throw new BuildFailedException("Move the local LevelPlay test config out of Assets before making a release build.");
        }
    }
}
#endif
