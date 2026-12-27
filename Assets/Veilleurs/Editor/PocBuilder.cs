using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Veilleurs.Bootstrap;

namespace Veilleurs.Editor
{
    public static class PocBuilder
    {
        public const string ScenePath = "Assets/Veilleurs/Scenes/Poc.unity";

        private const string PanelPath = "Assets/Veilleurs/UI/VeilleursPanel.asset";

        [MenuItem("Veilleurs/Recréer la scène du POC")]
        public static void CreateScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.12f);
            camera.tag = "MainCamera";

            GameObject app = new GameObject("Veilleurs");
            app.AddComponent<UIDocument>().panelSettings = LoadPanel();
            SerializedObject serialized = new SerializedObject(app.AddComponent<VeilleursApp>());
            serialized.FindProperty("_style").objectReferenceValue = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Veilleurs/UI/Veilleurs.uss");
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        public static void Build()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            string output = arguments[Array.IndexOf(arguments, "-sortie") + 1];
            BuildReport report = BuildPipeline.BuildPlayer(new[] { ScenePath }, output, BuildTarget.StandaloneOSX, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException("Error building Player : " + report.summary.result);
            }
        }

        private static PanelSettings LoadPanel()
        {
            PanelSettings panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel != null)
            {
                return panel;
            }

            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Veilleurs/UI/Veilleurs.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1440, 900);
            panel.match = 1;
            AssetDatabase.CreateAsset(panel, PanelPath);
            return panel;
        }
    }
}
