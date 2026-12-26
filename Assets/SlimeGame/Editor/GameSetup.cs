using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlimeMechanics.EditorTools
{
    /// <summary>Applies sprite import settings to the pack art and opens the game scene.</summary>
    public sealed class GameSetup : AssetPostprocessor
    {
        private const string ArtFolder = "Assets/SlimeGame/Resources/Art";
        private const string UiFolder = "Assets/SlimeGame/Resources/UI";
        private const string ScenePath = "Assets/SlimeGame/Scenes/Game.unity";

        private void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(ArtFolder) || assetPath.StartsWith(UiFolder)) Apply((TextureImporter)assetImporter);
        }

        private static void Apply(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }

        [InitializeOnLoadMethod]
        private static void Schedule() => EditorApplication.delayCall += Run;

        private static void Run()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += Run;
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            // The art may have been imported before this class had compiled.
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder, UiFolder }))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (importer.textureType == TextureImporterType.Sprite &&
                    importer.npotScale == TextureImporterNPOTScale.None) continue;
                Apply(importer);
                importer.SaveAndReimport();
            }

            Scene active = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && !active.isDirty) Open();
        }

        [MenuItem("Tools/Loaf/Open Game Scene")]
        private static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
