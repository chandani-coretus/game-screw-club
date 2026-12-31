// Screw Club - helper menu for the developer and testers.
//   Screw Club > Run Rule Tests      the same 18 rule tests as "LevelChecker selftest"
//   Screw Club > Check Levels        validates and solves every level file
//   Screw Club > Play Level...       jump straight into any level
//   Screw Club > Reset Saved Progress

using System.Collections.Generic;
using System.IO;
using System.Text;
using ScrewClub.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ScrewClub.EditorTools
{
    public static class ScrewClubMenu
    {
        public const string StartLevelKey = "ScrewClub.StartLevel";

        [MenuItem("Screw Club/Run Rule Tests", false, 20)]
        public static void RunRuleTests()
        {
            bool ok = RuleTests.RunAll();
            string log = string.Join("\n", RuleTests.LastLog.ToArray());
            if (ok) Debug.Log(log); else Debug.LogError(log);
            EditorUtility.DisplayDialog("Screw Club - Rule Tests", RuleTests.LastLog[RuleTests.LastLog.Count - 1] + "\n\nFull list in the Console.", "OK");
        }

        [MenuItem("Screw Club/Check Levels", false, 21)]
        public static void CheckLevels()
        {
            string dir = "Assets/ScrewClub/Resources/Levels";
            string[] files = Directory.GetFiles(dir, "level_*.json");
            System.Array.Sort(files);
            var sb = new StringBuilder();
            int failed = 0;
            for (int i = 0; i < files.Length; i++)
            {
                string name = Path.GetFileNameWithoutExtension(files[i]);
                EditorUtility.DisplayProgressBar("Screw Club", "Checking " + name, i / (float)files.Length);
                try
                {
                    LevelDef L = LevelDef.FromJson(File.ReadAllText(files[i]));
                    List<string> problems = LevelValidator.Validate(L);
                    SolveResult r = Solver.Solve(PuzzleState.FromLevel(L), 600000, false);
                    if (!r.Solvable) problems.Add(r.Exhaustive ? "cannot be solved" : "not solved within the search limit");
                    if (problems.Count == 0)
                        sb.AppendLine(name + ": OK (" + r.Path.Count + " moves, difficulty " + L.Difficulty.ToString("0.0") + ")");
                    else
                    {
                        failed++;
                        sb.AppendLine(name + ": PROBLEM - " + string.Join("; ", problems.ToArray()));
                    }
                }
                catch (System.Exception e)
                {
                    failed++;
                    sb.AppendLine(name + ": ERROR - " + e.Message);
                }
            }
            EditorUtility.ClearProgressBar();
            string summary = files.Length + " level(s) checked, " + failed + " with problems.";
            if (failed == 0) Debug.Log(summary + "\n" + sb); else Debug.LogError(summary + "\n" + sb);
            EditorUtility.DisplayDialog("Screw Club - Check Levels", summary + "\n\nDetails in the Console. The full report (with difficulty and pictures) comes from Tools/bin/LevelChecker.exe.", "OK");
        }

        [MenuItem("Screw Club/Play Level...", false, 40)]
        public static void PlayLevel()
        {
            EditorWindow.GetWindow<PlayLevelWindow>(true, "Play Level", true);
        }

        [MenuItem("Screw Club/Reset Saved Progress", false, 60)]
        public static void ResetSave()
        {
            string path = Path.Combine(Application.persistentDataPath, "screwclub_save.json");
            if (!EditorUtility.DisplayDialog("Reset saved progress", "Delete the saved progress on this computer?\n\n" + path, "Delete", "Cancel")) return;
            // the backup copy too, otherwise the game would restore the old progress from it
            foreach (string f in new[] { path, path + ".bak", path + ".tmp" }) if (File.Exists(f)) File.Delete(f);
            Debug.Log("Screw Club: saved progress deleted.");
        }

        public static void StartPlayAt(int level)
        {
            if (EditorApplication.isPlaying)
            {
                if (ScrewClub.Game.GameRoot.I != null) ScrewClub.Game.GameRoot.I.PlayLevel(level);
                return;
            }
            EditorPrefs.SetInt(StartLevelKey, level);
            {
                if (EditorSceneManager.GetActiveScene().path != SetupProject.ScenePath && File.Exists(SetupProject.ScenePath))
                {
                    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                    EditorSceneManager.OpenScene(SetupProject.ScenePath);
                }
                EditorApplication.isPlaying = true;
            }
        }
    }

    public sealed class PlayLevelWindow : EditorWindow
    {
        private int _level = 1;

        private void OnGUI()
        {
            minSize = new Vector2(260, 90);
            _level = EditorGUILayout.IntSlider("Level", _level, 1, 300);
            GUILayout.Space(8);
            if (GUILayout.Button("Play", GUILayout.Height(30)))
            {
                ScrewClubMenu.StartPlayAt(_level);
                Close();
            }
        }
    }
}
