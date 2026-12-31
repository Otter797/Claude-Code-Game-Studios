using Gravelight.Config;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Raid
{
    /// <summary>The raid session's map choice: the stash is shared, the player picks where to raid.</summary>
    public sealed partial class RaidSession
    {
        /// <summary>The name of the map this scene is ("Ashford Manor"), or the scene's name when it is not in the list.</summary>
        public string CurrentMapName
        {
            get
            {
                int i = MapIndex();
                return i >= 0 ? _config.Maps[i].DisplayName : SceneManager.GetActiveScene().name;
            }
        }

        /// <summary>The scenes of all the maps, in the order in which the stash screen offers them.</summary>
        public string[] MapScenes => _config != null && _config.Maps != null ? System.Array.ConvertAll(_config.Maps, m => m.SceneName) : new string[0];

        /// <summary>The map the stash screen offers to travel to, or null when there is no other loadable map.</summary>
        public MapEntry? NextMap
        {
            get
            {
                if (_config == null || _config.Maps == null || _config.Maps.Length < 2) return null;
                int current = MapIndex();
                for (int step = 1; step < _config.Maps.Length; step++)
                {
                    MapEntry candidate = _config.Maps[((current < 0 ? 0 : current) + step) % _config.Maps.Length];
                    if (!string.IsNullOrEmpty(candidate.SceneName) && Application.CanStreamedLevelBeLoaded(candidate.SceneName)) return candidate;
                }
                return null;
            }
        }

        /// <summary>Leaves for the next map (stash phase only). The stash is saved first and loads again there.</summary>
        public bool TravelToNextMap()
        {
            MapEntry? next = NextMap;
            if (CurrentPhase != Phase.Stash || next == null) return false;
            Save();
            Time.timeScale = 1f;
            SceneManager.LoadScene(next.Value.SceneName);
            return true;
        }

        private int MapIndex()
        {
            if (_config == null || _config.Maps == null) return -1;
            string scene = SceneManager.GetActiveScene().name;
            for (int i = 0; i < _config.Maps.Length; i++)
                if (_config.Maps[i].SceneName == scene) return i;
            return -1;
        }
    }
}
