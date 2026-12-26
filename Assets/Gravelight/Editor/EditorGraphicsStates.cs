using Gravelight.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Refuses the saved graphics states of the editor as the game refuses its own (see <see cref="SavedGraphicsStates"/>): test runs
    /// ended with a crash after every test had passed. And refuses the game's after each Windows build, so that what an older build has
    /// saved on this PC cannot crash the first start of a new one.
    /// </summary>
    public sealed class EditorGraphicsStates : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        [InitializeOnLoadMethod]
        private static void Boot() => SavedGraphicsStates.Refuse(Application.temporaryCachePath, SavedGraphicsStates.EditorsFile);

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platformGroup == BuildTargetGroup.Standalone)
                SavedGraphicsStates.Refuse(Application.temporaryCachePath, SavedGraphicsStates.GamesFile);
        }
    }
}
