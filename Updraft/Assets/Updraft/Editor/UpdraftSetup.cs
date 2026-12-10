using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Updraft.Editor
{
    // One-click (or batch-mode) project setup: TMP resources, the Main scene with camera, 2D light,
    // post-processing volume and the Game object, build settings and booth player settings.
    // Batch: Unity.exe -batchmode -projectPath Updraft -executeMethod Updraft.Editor.UpdraftSetup.Build -quit
    public static class UpdraftSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string ProfilePath = "Assets/Settings/UpdraftVolume.asset";

        [MenuItem("Updraft/Rebuild Main Scene")]
        public static void Build()
        {
            ImportTmpEssentials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 10;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Tuning.LayerSky[0];
            camGo.transform.position = new Vector3(0, 8, -10);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;

            var volume = new GameObject("Global Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = BuildProfile();

            new GameObject("Game").AddComponent<Game>();

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = "Updraft";
            PlayerSettings.productName = "UPDRAFT";
            PlayerSettings.runInBackground = true;   // keep the crowd socket alive if the window loses focus
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            AssetDatabase.SaveAssets();
            Debug.Log("UPDRAFT: Main scene built at " + ScenePath);
        }

        // Batch: ... -executeMethod Updraft.Editor.UpdraftSetup.BuildWindows -quit  -> Builds/Windows/UPDRAFT.exe
        [MenuItem("Updraft/Build Windows Player")]
        public static void BuildWindows()
        {
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;   // booth relay is plain http on the LAN
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Windows/UPDRAFT.exe",
                target = BuildTarget.StandaloneWindows64,
            });
            Debug.Log($"UPDRAFT: build {report.summary.result}, {report.summary.totalErrors} errors");
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        // Batch: ... -buildTarget WebGL -executeMethod Updraft.Editor.UpdraftSetup.BuildWebGL -quit
        // Writes straight into the relay's web root, so `dotnet run` serves the game at /play.
        [MenuItem("Updraft/Build WebGL (into relay/wwwroot/play)")]
        public static void BuildWebGL()
        {
            PlayerSettings.productName = "UPDRAFT";   // the page title; a build from a renamed project copy kept its folder name
            PlayerSettings.WebGL.template = "PROJECT:Updraft";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = false;   // the relay sends Content-Encoding: gzip itself
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;   // booth relay is plain http on the LAN
            PlayerSettings.runInBackground = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ArgAfter("-webglOut") ?? "../relay/wwwroot/play",
                target = BuildTarget.WebGL,
            });
            Debug.Log($"UPDRAFT: WebGL build {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize / 1048576f:F1} MB");
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static string ArgAfter(string flag)
        {
            var args = System.Environment.GetCommandLineArgs();
            var i = System.Array.IndexOf(args, flag);
            return i >= 0 && i < args.Length - 1 ? args[i + 1] : null;
        }

        static VolumeProfile BuildProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }
            foreach (var c in profile.components.ToList()) { profile.Remove(c.GetType()); Object.DestroyImmediate(c, true); }

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.9f);
            bloom.threshold.Override(0.8f);
            bloom.scatter.Override(0.65f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.28f);
            vignette.smoothness.Override(0.5f);
            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(12f);
            color.contrast.Override(8f);

            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // TMP Essential Resources are committed under Assets/TextMesh Pro (batch-mode ImportPackage doesn't finish before -quit).
        static void ImportTmpEssentials()
        {
            if (!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
                Debug.LogError("UPDRAFT: TMP Essential Resources missing. Window > TextMeshPro > Import TMP Essential Resources.");
        }
    }
}
