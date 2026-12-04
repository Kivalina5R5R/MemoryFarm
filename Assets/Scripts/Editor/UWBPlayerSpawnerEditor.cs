using Fortal.Players;
using UnityEditor;
using UnityEngine;

namespace Fortal.Editor
{
    // The spawner's Inspector, with a button that adds a player in Simulation while the game runs.
    [CustomEditor(typeof(UWBPlayerSpawner))]
    public sealed class UWBPlayerSpawnerEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var spawner = (UWBPlayerSpawner)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Simulation: Join Mid-Game", EditorStyles.boldLabel);
            if (!Application.isPlaying || !spawner.IsStandaloneSimulationMode)
            {
                EditorGUILayout.HelpBox("กด Play ในโหมด Simulation เพื่อใช้ปุ่มเพิ่มผู้เล่นระหว่างเกม", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField("Players", $"{spawner.SpawnedPlayers.Count} / {spawner.MaxPlayers}");
            using (new EditorGUI.DisabledScope(!spawner.CanAddSimulatedPlayer))
            {
                if (GUILayout.Button("+ Add Player (เพิ่มผู้เล่น)", GUILayout.Height(30f))) spawner.AddSimulatedPlayer();
            }
        }
    }
}
