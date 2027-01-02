#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Vybora.Editor
{
    /// <summary>
    /// Configures Unity 6 Android PlayerSettings and builds OUTPUT/VYBORA.apk
    /// from either the Editor menu or headless CI command line.
    /// </summary>
    public static class VyboraBuildScript
    {
        public const string PackageName = "com.vybora.drivinggame";
        public const string OutputApkPath = "OUTPUT/VYBORA.apk";

        [MenuItem("VYBORA/Configure Android Project")]
        public static void ConfigureAndroidSettings()
        {
            PlayerSettings.companyName = "VYBORA Studios";
            PlayerSettings.productName = "VYBORA";
            PlayerSettings.bundleVersion = "1.0.0";

            string currentId = PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android);
            if (string.IsNullOrEmpty(currentId) || currentId.Contains("DefaultCompany"))
            {
                PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, PackageName);
            }

            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Apply generated custom app icon matching the exact icon slot count required by Unity Android
            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/vybora_icon_512.png");
            if (icon != null)
            {
                int[] sizes = PlayerSettings.GetIconSizes(UnityEditor.Build.NamedBuildTarget.Android, IconKind.Any);
                int count = sizes != null && sizes.Length > 0 ? sizes.Length : 1;
                var icons = new Texture2D[count];
                for (int i = 0; i < count; i++) icons[i] = icon;
                PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Android, icons, IconKind.Any);
            }

            // Mobile quality tuning
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadowDistance = 55f;
            Debug.Log("[VyboraBuildScript] Android PlayerSettings configured for VYBORA.");
        }

        [MenuItem("VYBORA/Build Android APK")]
        public static void BuildAndroidApk()
        {
            ConfigureAndroidSettings();
            VyboraSceneBuilder.GenerateAllScenes();

            Directory.CreateDirectory("OUTPUT");
            var options = new BuildPlayerOptions
            {
                scenes = new[]
                {
                    "Assets/Scenes/Boot.unity",
                    "Assets/Scenes/MainMenu.unity",
                    "Assets/Scenes/CharacterCreator.unity",
                    "Assets/Scenes/GameWorld.unity",
                    "Assets/Scenes/TestEnvironment.unity"
                },
                locationPathName = OutputApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[VyboraBuildScript] APK built successfully: {OutputApkPath} ({summary.totalSize / (1024 * 1024)} MB)");
            }
            else
            {
                Debug.LogError($"[VyboraBuildScript] Android build failed: {summary.result} ({summary.totalErrors} errors)");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        public static void BuildAndroidFromCI()
        {
            BuildAndroidApk();
        }

        /// <summary>
        /// Pre-Export method for Unity Build Automation (cloud.unity.com).
        /// Configures Android settings and generates all 5 scenes without double-invoking BuildPipeline.
        /// Set Pre-Export Method to: Vybora.Editor.VyboraBuildScript.PrepareForUnityCloudBuild
        /// </summary>
        public static void PrepareForUnityCloudBuild()
        {
            ConfigureAndroidSettings();
            VyboraSceneBuilder.GenerateAllScenes();
            Debug.Log("[VyboraBuildScript] Pre-export setup complete for Unity Build Automation.");
        }
    }
}
#endif
