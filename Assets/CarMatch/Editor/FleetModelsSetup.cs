using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CarMatch.EditorChecks
{
    // Fills Board View > Fleet Models from the locally imported Star Sparrow package.
    internal static class FleetModelsSetup
    {
        const string Source = "Assets/StarSparrow/";
        const string ShaderPath = "Assets/CarMatch/Shaders/Fleet3D.shader";
        static readonly int[] Models = { 16, 21, 17, 9, 40 };

        [MenuItem("Car Match/Use Star Sparrow 3D models")]
        static void Assign()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Car Match", "Stop Play mode first.", "OK");
                return;
            }
            var board = Object.FindAnyObjectByType<BoardView>();
            if (board == null)
            {
                EditorUtility.DisplayDialog("Car Match", "Open the scene that contains Board View.", "OK");
                return;
            }
            var data = new SerializedObject(board);
            SerializedProperty hulls = data.FindProperty("fleetModels.hulls");
            SerializedProperty paints = data.FindProperty("fleetModels.paints");
            hulls.arraySize = paints.arraySize = Models.Length;
            int found = 0;
            for (int i = 0; i < Models.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Source + "Prefabs/Examples/StarSparrow" + Models[i] + ".prefab");
                var filter = prefab != null ? prefab.GetComponent<MeshFilter>() : null;
                hulls.GetArrayElementAtIndex(i).objectReferenceValue = filter != null ? filter.sharedMesh : null;
                paints.GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Texture2D>(Source + "Legacy/Standard/Textures/StarSparrow_" + (CarColor)i + ".png");
                if (filter != null) found++;
            }
            data.FindProperty("fleetModels.shader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            data.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(board.gameObject.scene);
            EditorSceneManager.SaveScene(board.gameObject.scene);
            Debug.Log(found == Models.Length
                ? "Star Sparrow: five 3D hulls assigned to Board View."
                : "Star Sparrow: " + found + "/5 hulls found. Import the package into Assets/StarSparrow; missing slots use sprites.", board);
        }
    }
}
