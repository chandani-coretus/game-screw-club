// Screw Club - progress and settings, saved on the device only (no backend needed).
// File: Application.persistentDataPath/screwclub_save.json, written safely (temp file + swap).

using System;
using System.IO;
using UnityEngine;

namespace ScrewClub.Services
{
    [Serializable]
    public sealed class PlayerData
    {
        public int version = 2;
        public int nextLevel = 1;            // the level the Play button opens (highest unlocked)
        public int[] stars = new int[300];   // best stars per level (index = level - 1)
        public int[] bestMoves = new int[300];
        public int coins = 50;
        public int wood = 0;
        public int levelsCompleted = 0;

        // settings
        public bool sound = true;
        public bool music = true;
        public bool vibration = true;

        public int quality = -1;             // graphics: -1 = choose automatically, 0 = Low, 1 = High

        // clubhouse: number of upgrades built with logs (see ClubUpgrades)
        public int clubLevel = 0;

        // boosters: a starting gift of 3 Undo, 2 Hints and 1 Extra Hole
        public int undo = 3, hint = 2, extraHole = 1, hammer = 0, removeScrew = 0;
        public int extraTime = 0;            // old saves only (Extra Time was replaced by Remove Screw)

        // stats for future badges (Stage 3)
        public int noUndoWins = 0;
        public int bestCombo = 0;
        public string lastPlayDate = "";
        public int playDayStreak = 0;
        public string firstPlayDate = "";

        // cloud save: when this copy was last written (Unix seconds, UTC)
        public long savedAtUnix = 0;

        public int TotalStars
        {
            get
            {
                int s = 0;
                foreach (int v in stars) s += v;
                return s;
            }
        }
    }

    public sealed class SaveService
    {
        private const string FileName = "screwclub_save.json";
        public PlayerData Data { get; private set; }
        private bool _dirty;

        public string FilePath { get { return Path.Combine(Application.persistentDataPath, FileName); } }
        private string BackupPath { get { return FilePath + ".bak"; } }

        public event Action Changed;

        public void Load()
        {
            Data = null;
            try
            {
                // an interrupted save can leave only the temp file: use it
                if (!File.Exists(FilePath) && File.Exists(FilePath + ".tmp")) File.Move(FilePath + ".tmp", FilePath);
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath);
                    Data = JsonUtility.FromJson<PlayerData>(json);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Screw Club: save file could not be read (kept as .broken). " + e.Message);
                try { File.Copy(FilePath, FilePath + ".broken", true); } catch (Exception) { }
                Data = null;
            }
            if (Data == null && File.Exists(BackupPath))
            {
                // the main file is missing or broken: fall back to the previous good copy
                try
                {
                    Data = JsonUtility.FromJson<PlayerData>(File.ReadAllText(BackupPath));
                    if (Data != null)
                    {
                        Debug.LogWarning("Screw Club: save restored from the backup copy.");
                        // keep the bad main file only as .broken: left in place, the next save would rotate it over the good .bak
                        if (File.Exists(FilePath)) { File.Copy(FilePath, FilePath + ".broken", true); File.Delete(FilePath); }
                        MarkDirty();
                    }
                }
                catch (Exception e) { Debug.LogWarning("Screw Club: backup save could not be read either. " + e.Message); Data = null; }
            }
            if (Data == null) Data = new PlayerData();
            if (Data.stars == null || Data.stars.Length < 300) Data.stars = Resize(Data.stars, 300);
            if (Data.bestMoves == null || Data.bestMoves.Length < 300) Data.bestMoves = Resize(Data.bestMoves, 300);
            if (Data.nextLevel < 1) Data.nextLevel = 1;
            if (Data.version < 2)
            {
                // saves from version 0.1.0: boosters were never usable there, so everyone gets the starting gift
                Data.version = 2;
                Data.undo = 3; Data.hint = 2; Data.extraHole = 1; Data.hammer = 0; Data.removeScrew = 0;
                Data.quality = -1;
                MarkDirty();
            }
            TrackPlayDay();
        }

        private static int[] Resize(int[] a, int n)
        {
            var r = new int[n];
            if (a != null) Array.Copy(a, r, Math.Min(a.Length, n));
            return r;
        }

        private void TrackPlayDay()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (string.IsNullOrEmpty(Data.firstPlayDate)) Data.firstPlayDate = today;
            if (Data.lastPlayDate == today) return;
            DateTime last;
            if (DateTime.TryParse(Data.lastPlayDate, out last) && (DateTime.Now.Date - last.Date).TotalDays <= 1.01) Data.playDayStreak++;
            else Data.playDayStreak = 1;
            Data.lastPlayDate = today;
            MarkDirty();
        }

        public void MarkDirty()
        {
            _dirty = true;
            if (Changed != null) Changed();
        }

        /// <summary>Writes to disk now if anything changed.</summary>
        public void Flush()
        {
            if (!_dirty || Data == null) return;
            try
            {
                Data.savedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                string json = JsonUtility.ToJson(Data, true);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, json);
                if (!File.Exists(FilePath)) File.Move(tmp, FilePath);
                else
                {
                    // swaps in one step and keeps the previous good copy as .bak
                    try { File.Replace(tmp, FilePath, BackupPath); }
                    catch (Exception) { File.Copy(FilePath, BackupPath, true); File.Delete(FilePath); File.Move(tmp, FilePath); } // platforms without Replace
                }
                _dirty = false;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Screw Club: could not save progress. " + e.Message);
            }
        }

        /// <summary>Records a finished level. Returns true if this was the first time it was completed.</summary>
        public bool RecordWin(int levelId, int stars, int moves, int coins, int wood, int levelCount)
        {
            int i = levelId - 1;
            bool first = Data.stars[i] == 0;
            if (stars > Data.stars[i]) Data.stars[i] = stars;
            if (Data.bestMoves[i] == 0 || moves < Data.bestMoves[i]) Data.bestMoves[i] = moves;
            Data.coins += coins;
            Data.wood += wood;
            if (first) Data.levelsCompleted++;
            // Unlock the next level (on the last available level the Play button stays on it).
            if (levelId >= Data.nextLevel) Data.nextLevel = Math.Min(levelId + 1, Math.Max(1, levelCount));
            MarkDirty();
            Flush();
            return first;
        }

        /// <summary>The save file as JSON text (for cloud save).</summary>
        public string ToJson() { return JsonUtility.ToJson(Data, false); }

        /// <summary>Replaces the progress with a cloud copy. Keeps this device's sound/music/vibration settings.</summary>
        public bool AdoptJson(string json)
        {
            PlayerData d;
            try { d = JsonUtility.FromJson<PlayerData>(json); }
            catch (Exception e) { Debug.LogWarning("Screw Club: cloud save could not be read. " + e.Message); return false; }
            if (d == null) return false;
            d.sound = Data.sound; d.music = Data.music; d.vibration = Data.vibration;
            d.quality = Data.quality; // graphics quality belongs to this phone, not to the account
            if (d.stars == null || d.stars.Length < 300) d.stars = Resize(d.stars, 300);
            if (d.bestMoves == null || d.bestMoves.Length < 300) d.bestMoves = Resize(d.bestMoves, 300);
            if (d.nextLevel < 1) d.nextLevel = 1;
            Data = d;
            MarkDirty();
            Flush();
            return true;
        }

        public void ResetAll()
        {
            try { if (File.Exists(BackupPath)) File.Delete(BackupPath); } catch (Exception) { } // a reset must not come back
            Data = new PlayerData();
            MarkDirty();
            Flush();
        }
    }
}
