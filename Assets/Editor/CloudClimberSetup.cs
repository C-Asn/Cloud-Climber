using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class CloudClimberSetup
{
    static CloudClimberSetup() { EditorApplication.delayCall += () => EnsureScene(); }
    static void EnsureScene(bool explicitAction = false)
    {
        const string path = "Assets/Scenes/CloudClimber.unity";
        if (File.Exists(path) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        // Do not replace a user's open scene. Create and save the generated scene additively.
        Directory.CreateDirectory("Assets/Scenes");
        var previous = EditorSceneManager.GetActiveScene();
        bool untitled = string.IsNullOrEmpty(previous.path);
        if (untitled && !Application.isBatchMode && !explicitAction) return;
        if (untitled && !Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            throw new System.OperationCanceledException("Scene creation cancelled; your current scene is preserved.");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, untitled ? NewSceneMode.Single : NewSceneMode.Additive);
        var cameraObject = new GameObject("Camera");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, scene);
        var camera = cameraObject.AddComponent<Camera>(); camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.1f,.15f,.2f); cameraObject.AddComponent<AudioListener>();
        EditorSceneManager.SaveScene(scene, path);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        if (!untitled && previous.IsValid()) EditorSceneManager.CloseScene(scene, true);
        PlayerSettings.companyName = "Cloud Climber Studio";
        PlayerSettings.productName = "Cloud Climber";
        PlayerSettings.defaultScreenWidth = 540; PlayerSettings.defaultScreenHeight = 960;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.cloudclimber.adventure");
        AssetDatabase.Refresh();
    }
    [MenuItem("Cloud Climber/Open Game Scene")]
    public static void Open() { EnsureScene(true); if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene("Assets/Scenes/CloudClimber.unity"); }
    [MenuItem("Cloud Climber/Build Windows")]
    public static void Windows()
    {
        EnsureScene(true); Directory.CreateDirectory("Builds/Windows");
        PlayerSettings.defaultScreenWidth = 720; PlayerSettings.defaultScreenHeight = 960;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/CloudClimber.unity" }, "Builds/Windows/CloudClimber.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new System.Exception("Windows build failed: " + report.summary.result);
        if (!Application.isBatchMode) EditorUtility.RevealInFinder("Builds/Windows/CloudClimber.exe");
    }
    [MenuItem("Cloud Climber/Build Android APK")]
    public static void Android()
    {
        EnsureScene(true); Directory.CreateDirectory("Builds/Android");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.cloudclimber.adventure");
        EditorUserBuildSettings.buildAppBundle = false;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/CloudClimber.unity" }, "Builds/Android/CloudClimber.apk", BuildTarget.Android, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new System.Exception("Android build failed: " + report.summary.result);
        if (!Application.isBatchMode) EditorUtility.RevealInFinder("Builds/Android/CloudClimber.apk");
    }
}
