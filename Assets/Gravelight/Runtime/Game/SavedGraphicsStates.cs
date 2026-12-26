using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Game
{
    /// <summary>
    /// Keeps Unity from saving graphics states from one start of the game to the next, because a start from saved ones can crash as the
    /// game closes. Unity saves the states it has prepared to one file as it closes, and starts from it the next time. Some sixty states
    /// of this game bear the name of another. Windows' graphics runtime refuses to store those, but has already put their shaders on the
    /// list of what to save. In a start without the file the state that has the name holds the same shaders and keeps them alive; in a
    /// start from the file nobody does, and the save crashes if the game has given one of them back by then (seen 2026-12-26: 14 such
    /// shaders in a start from the file, none in a start without it).
    /// <para>A folder that bears the file's name can neither be read nor written as a file, so every start is one without it. That costs
    /// nothing: the graphics driver has a store of its own (1.28 s of hitches in a whole run against 1.27 s, the first picture after
    /// 3.6 s in both). Unity writes "Error when writing PSO binary data" to its log as it closes, which is meant to be so.</para>
    /// <example><code>
    /// SavedGraphicsStates.Refuse(Application.temporaryCachePath, SavedGraphicsStates.GamesFile);
    /// </code></example>
    /// </summary>
    public static class SavedGraphicsStates
    {
        /// <summary>Unity's name for the file of a built game, in the game's folder for temporary files.</summary>
        public const string GamesFile = "dx12_pso_cache_lib.bin";

        /// <summary>Unity's name for the editor's own, in the same folder: both are named after the company and the product.</summary>
        public const string EditorsFile = "dx12_editor_pso_cache_lib.bin";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Boot()
        {
            if (Application.isEditor || SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D12) return;
            Refuse(Application.temporaryCachePath, GamesFile);
        }

        /// <summary>
        /// Puts a folder where Unity would keep its saved states, in place of any file that is there. False if that cannot be done, for
        /// instance because another copy of the game is reading the file at this moment; it never throws.
        /// </summary>
        public static bool Refuse(string folder, string file)
        {
            string place = Path.Combine(folder, file);
            try
            {
                if (File.Exists(place)) File.Delete(place);
                Directory.CreateDirectory(place);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return false; }
        }
    }
}
