using DieDiceDie.Dice;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DieDiceDie.Editor.Dice
{
    [InitializeOnLoad]
    static class DicePlayModeCleanup
    {
        static DicePlayModeCleanup()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorApplication.delayCall += CleanupSpawnedDiceInOpenScenes;
        }

        static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                EditorApplication.delayCall += CleanupSpawnedDiceInOpenScenes;
        }

        static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            EditorApplication.delayCall += CleanupSpawnedDiceInOpenScenes;
        }

        static void CleanupSpawnedDiceInOpenScenes()
        {
            if (Application.isPlaying)
                return;

            foreach (DiceTray tray in Object.FindObjectsByType<DiceTray>(FindObjectsSortMode.None))
            {
                if (tray.DieRoot == null || tray.DieRoot.childCount == 0)
                    continue;

                tray.ClearSpawnedDice();
                EditorSceneManager.MarkSceneDirty(tray.gameObject.scene);
            }
        }
    }
}
