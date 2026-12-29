// Screw Club - loads level files (Resources/Levels/level_###.json). Levels are data, not code:
// add or edit a file and the game picks it up; no code changes needed.

using System.Collections.Generic;
using ScrewClub.Core;
using UnityEngine;

namespace ScrewClub.Services
{
    public sealed class LevelRepository
    {
        private readonly Dictionary<int, LevelDef> _cache = new Dictionary<int, LevelDef>();
        private int _count = -1;

        /// <summary>Number of consecutive levels available from level 1.</summary>
        public int Count
        {
            get
            {
                if (_count < 0)
                {
                    var ids = new HashSet<string>();
                    foreach (TextAsset t in Resources.LoadAll<TextAsset>("Levels")) ids.Add(t.name);
                    int n = 0;
                    while (ids.Contains(FileName(n + 1))) n++;
                    _count = n;
                }
                return _count;
            }
        }

        public static string FileName(int id) { return "level_" + id.ToString("000"); }

        public LevelDef Load(int id)
        {
            LevelDef L;
            if (_cache.TryGetValue(id, out L)) return L;
            TextAsset t = Resources.Load<TextAsset>("Levels/" + FileName(id));
            if (t == null)
            {
                Debug.LogError("Screw Club: level file missing: Resources/Levels/" + FileName(id) + ".json");
                return null;
            }
            try
            {
                L = LevelDef.FromJson(t.text);
            }
            catch (System.Exception e)
            {
                Debug.LogError("Screw Club: level " + id + " could not be read: " + e.Message);
                return null;
            }
            _cache[id] = L;
            return L;
        }
    }
}
