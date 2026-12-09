using Deepspace;
using Fortal.Players;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fortal.Editor
{
    // 2026-12-08 "ทำให้เล่นได้8คน": Tools > Memory Farm > Set Up 8 Players brings the open Memory Farm scene's saved values up to
    // eight players: UWBPlayerSpawner's Player Count (it decides how many tags may play live) and a Start Position for each,
    // and Places 7-8 on the wall's player tags (copies of the inner places, each side spread evenly again), so they can be
    // moved and resized in the Scene view. The game also adds missing tag places and result rows by itself while it runs,
    // so this is only about what the scene keeps. It can be undone (Ctrl+Z); save the scene afterwards. It runs once by
    // itself in each Editor session after it is added, like Match Wall Player Tags To Place 1.
    [InitializeOnLoad]
    public static class MemoryFarmEightPlayersSetup
    {
        const string RanKey = "MemoryFarm.EightPlayersSetup.1";
        const string UndoName = "Set Up 8 Players";

        static MemoryFarmEightPlayersSetup()
        {
            EditorApplication.delayCall += RunOnce;
        }

        static void RunOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(RanKey, false)) return;
            SessionState.SetBool(RanKey, true);
            SetUp(false);
        }

        [MenuItem("Tools/Memory Farm/Set Up 8 Players")]
        static void SetUpFromMenu() => SetUp(true);

        static void SetUp(bool tell)
        {
            bool spawner = SetUpSpawner();
            bool tags = SetUpWallTags();
            if (spawner || tags) Debug.Log("[Memory Farm] The scene is set up for 8 players. Save the scene to keep it.");
            else if (tell) Debug.Log("[Memory Farm] The scene was already set up for 8 players.");
        }

        static bool SetUpSpawner()
        {
            var spawner = Object.FindFirstObjectByType<UWBPlayerSpawner>(FindObjectsInactive.Include);
            if (spawner == null) return false;

            var so = new SerializedObject(spawner);
            var count = so.FindProperty("playerCount");
            var starts = so.FindProperty("startPositions");
            bool changed = false;
            if (count != null && count.intValue < UWBPlayerSpawner.MaximumPlayers)
            {
                count.intValue = UWBPlayerSpawner.MaximumPlayers;
                changed = true;
            }
            // The two new spots sit between the inner and outer pairs of the front row, like the defaults.
            Vector2[] extra = { new(-2.2f, -1.65f), new(2.2f, -1.65f) };
            const int SixPlayers = 6;
            if (starts != null && starts.isArray)
            {
                while (starts.arraySize < UWBPlayerSpawner.MaximumPlayers)
                {
                    int index = starts.arraySize;
                    starts.InsertArrayElementAtIndex(index);
                    int spare = index - SixPlayers;
                    starts.GetArrayElementAtIndex(index).vector2Value =
                        spare >= 0 && spare < extra.Length ? extra[spare] : new Vector2(0f, -1.65f);
                    changed = true;
                }
            }
            if (!changed) return false;

            // ApplyModifiedProperties records its own Undo step.
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(spawner.gameObject.scene);
            return true;
        }

        static bool SetUpWallTags()
        {
            var row = Object.FindFirstObjectByType<WallPlayerTags>(FindObjectsInactive.Include);
            if (row == null || row.PlaceCount >= WallPlayerTags.MostPlayers) return false;

            Undo.RegisterFullObjectHierarchyUndo(row.gameObject, UndoName);
            var added = row.EnsurePlaces(WallPlayerTags.MostPlayers);
            if (added.Count == 0) return false;
            foreach (var place in added) Undo.RegisterCreatedObjectUndo(place, UndoName);
            EditorUtility.SetDirty(row);
            EditorSceneManager.MarkSceneDirty(row.gameObject.scene);
            return true;
        }
    }
}
