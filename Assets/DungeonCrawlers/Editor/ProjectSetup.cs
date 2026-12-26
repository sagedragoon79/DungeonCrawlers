using System.IO;
using DungeonCrawlers.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DungeonCrawlers.Editor
{
    /// <summary>
    /// Creates the scene, render pipeline assets and player settings. Kept as code so the setup can be
    /// reviewed and repeated. Safe to run again: existing assets are reused.
    /// </summary>
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/DungeonCrawlers/Scenes/Combat.unity";

        private const string SettingsFolder = "Assets/DungeonCrawlers/Settings";
        private const string RendererPath = SettingsFolder + "/Renderer2D.asset";
        private const string PipelinePath = SettingsFolder + "/RenderPipeline.asset";
        private const string MaterialPath = SettingsFolder + "/Sprite.mat";

        [MenuItem("Dungeon Crawlers/Set Up Project")]
        public static void Run()
        {
            Directory.CreateDirectory(SettingsFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();

            SetUpRendering();
            SetUpPlayer();
            SetUpScene();
            AssetDatabase.SaveAssets();
        }

        private static void SetUpRendering()
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(rendererData, RendererPath);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                // Flat sprites gain nothing from these, and both cost battery on a phone.
                pipeline.supportsHDR = false;
                pipeline.msaaSampleCount = 1;
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int level = 0; level < QualitySettings.names.Length; level++)
            {
                QualitySettings.SetQualityLevel(level, false);
                QualitySettings.renderPipeline = pipeline;
            }

            QualitySettings.SetQualityLevel(current, false);

            if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                AssetDatabase.CreateAsset(new Material(shader), MaterialPath);
            }
        }

        private static void SetUpPlayer()
        {
            PlayerSettings.companyName = "Dungeon Crawlers";
            PlayerSettings.productName = "Dungeon Crawlers";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // A placeholder id. Choose the real one before the first store upload: it can never change after that.
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.dungeoncrawlers.prototype");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // Unity has no public API for this one. 1 selects the Input System package.
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            settings.FindProperty("activeInputHandler").intValue = 1;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetUpScene()
        {
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                cameraObject.transform.position = new Vector3(0f, 0f, -10f);
                var camera = cameraObject.GetComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 5.5f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.05f, 0.04f, 0.08f);

                var game = new SerializedObject(new GameObject("Combat").AddComponent<CombatGame>());
                game.FindProperty("_spriteMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
                game.FindProperty("_camera").objectReferenceValue = camera;
                game.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
