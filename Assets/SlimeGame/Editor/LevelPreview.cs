using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlimeMechanics.EditorTools
{
    /// <summary>
    /// Shows a level in the Scene and Game views while not playing. The preview objects are never
    /// saved; the game builds its own when you press Play.
    /// </summary>
    [InitializeOnLoad]
    public static class LevelPreview
    {
        private const string RootName = "Level preview (not saved)";
        private const string LevelKey = "loaf.previewLevel";

        static LevelPreview()
        {
            EditorApplication.playModeStateChanged += HandlePlayMode;
            EditorSceneManager.sceneOpened += (scene, mode) => EditorApplication.delayCall += Rebuild;
            EditorApplication.delayCall += Rebuild;
        }

        [MenuItem("Tools/Loaf/Preview Level 1")] private static void One() => Select(0);
        [MenuItem("Tools/Loaf/Preview Level 2")] private static void Two() => Select(1);
        [MenuItem("Tools/Loaf/Preview Level 3")] private static void Three() => Select(2);

        private static void Select(int level)
        {
            SessionState.SetInt(LevelKey, level);
            Rebuild();
            SceneView view = SceneView.lastActiveSceneView;
            if (view == null) return;
            view.in2DMode = true;
            view.LookAt(new Vector3(12f, 5f, 0f), Quaternion.identity, 9f);
        }

        private static void HandlePlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) Remove();
            else if (change == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Rebuild;
        }

        private static void Remove()
        {
            foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
                if (go != null && go.name == RootName) Object.DestroyImmediate(go);
        }

        private static void Rebuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += Rebuild;
                return;
            }

            Remove();
            if (SceneManager.GetActiveScene().name != "Game") return;

            var root = new GameObject(RootName);
            var world = new GameWorld(new Level(Levels.All[SessionState.GetInt(LevelKey, 0)]));
            root.AddComponent<LevelView>().Show(world);
            Art.Spawn("Slime", root.transform, Art.Load("matte_idle_0", 128f, new Vector2(0.5f, 4f / 112f)),
                new Vector2(world.X, world.Y), 10);
            Art.Spawn("Eyes", root.transform, Art.Load("eyes", 128f, new Vector2(0.5f, 4f / 112f)),
                new Vector2(world.X, world.Y), 11);

            var camera = new GameObject("PreviewCamera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.transform.position = new Vector3(9f, 5f, -10f);
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.white;

            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                child.gameObject.hideFlags = HideFlags.DontSave;
        }
    }
}
