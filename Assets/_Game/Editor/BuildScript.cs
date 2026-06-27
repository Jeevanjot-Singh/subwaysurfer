#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Headless build entry points invoked by CI (Codemagic) via
    /// <c>-batchmode -quit -executeMethod Game.EditorTools.BuildScript.BuildAndroid</c> (etc.).
    ///
    /// Configuration is read from environment variables so the same script serves every CI
    /// workflow without edits. Scenes come from the project's Build Settings (File → Build Settings
    /// → Scenes In Build) — add at least one scene there (e.g. the Prototype scene) or the build
    /// fails fast with a clear message.
    /// </summary>
    public static class BuildScript
    {
        // ---- Output locations (kept in sync with codemagic.yaml artifact globs) --------------
        private const string AndroidOut = "build/android/app.aab";
        private const string AndroidApkOut = "build/android/app.apk";
        private const string IosOut = "build/ios";       // Xcode project folder
        private const string WebOut = "build/web";

        // ===================================================================================
        // Public CI entry points
        // ===================================================================================

        public static void BuildAndroid()
        {
            ApplyCommonPlayerSettings(BuildTargetGroup.Android, BuildTarget.Android);
            ConfigureAndroidSigning();

            // App Bundle (.aab) for Play Store; flip to APK by setting BUILD_FORMAT=apk.
            bool apk = EnvBool("BUILD_FORMAT_APK", false);
            EditorUserBuildSettings.buildAppBundle = !apk;

            string output = apk ? AndroidApkOut : AndroidOut;
            Run(BuildTarget.Android, BuildTargetGroup.Android, output);
        }

        public static void BuildIos()
        {
            ApplyCommonPlayerSettings(BuildTargetGroup.iOS, BuildTarget.iOS);
            // Signing is handled in Xcode by Codemagic (automatic/manual code signing in the yaml).
            Run(BuildTarget.iOS, BuildTargetGroup.iOS, IosOut);
        }

        public static void BuildWebGL()
        {
            ApplyCommonPlayerSettings(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.dataCaching = true;
            Run(BuildTarget.WebGL, BuildTargetGroup.WebGL, WebOut);
        }

        // ===================================================================================
        // Core build
        // ===================================================================================

        private static void Run(BuildTarget target, BuildTargetGroup group, string outputPath)
        {
            string[] scenes = EnabledScenes();
            if (scenes.Length == 0)
                scenes = new[] { EnsureBootstrapScene() };   // CI-safe: generate a scene if none committed

            EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath)) ?? ".");

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = target,
                targetGroup = group,
                options = EnvBool("DEVELOPMENT_BUILD", false) ? BuildOptions.Development : BuildOptions.None
            };

            Debug.Log($"[BuildScript] Building {target} -> {outputPath} ({scenes.Length} scene(s))");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
                Debug.Log($"[BuildScript] SUCCESS: {summary.totalSize} bytes in {summary.totalTime}.");
            else
                Fail($"Build {summary.result}: {summary.totalErrors} error(s).");
        }

        // ===================================================================================
        // Player settings
        // ===================================================================================

        private static void ApplyCommonPlayerSettings(BuildTargetGroup group, BuildTarget target)
        {
            // Identity / versioning — overridable from CI env, with sane defaults.
            string bundleId = Env("BUNDLE_ID", "com.silverferndigital.subwaysurfer");
            PlayerSettings.SetApplicationIdentifier(group, bundleId);
            PlayerSettings.companyName = Env("COMPANY_NAME", "Silver Fern Digital");
            PlayerSettings.productName = Env("PRODUCT_NAME", "Subway Surfer");

            PlayerSettings.bundleVersion = Env("BUILD_VERSION", "1.0.0");
            int buildNumber = EnvInt("BUILD_NUMBER", 1);   // Codemagic sets $BUILD_NUMBER
            PlayerSettings.Android.bundleVersionCode = buildNumber;
            PlayerSettings.iOS.buildNumber = buildNumber.ToString();

            // arm64 everywhere (spec: iOS arm64, Android arm64-v8a; min iOS 14 / Android API 26).
            if (group == BuildTargetGroup.Android)
            {
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.SetScriptingBackend(group, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
                PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            }
            else if (group == BuildTargetGroup.iOS)
            {
                PlayerSettings.SetScriptingBackend(group, ScriptingImplementation.IL2CPP);
                PlayerSettings.iOS.targetOSVersionString = "14.0";
                PlayerSettings.iOS.appleEnableAutomaticSigning = EnvBool("IOS_AUTOMATIC_SIGNING", false);
                string team = Env("APPLE_TEAM_ID", "");
                if (!string.IsNullOrEmpty(team)) PlayerSettings.iOS.appleDeveloperTeamID = team;
            }
        }

        private static void ConfigureAndroidSigning()
        {
            // Codemagic exposes the uploaded keystore via these env vars (see yaml).
            string keystore = Env("CM_KEYSTORE_PATH", Env("ANDROID_KEYSTORE_PATH", ""));
            if (string.IsNullOrEmpty(keystore) || !File.Exists(keystore))
            {
                Debug.LogWarning("[BuildScript] No keystore found — producing an UNSIGNED Android build (debug-signed).");
                return;
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystore;
            PlayerSettings.Android.keystorePass = Env("CM_KEYSTORE_PASSWORD", Env("ANDROID_KEYSTORE_PASSWORD", ""));
            PlayerSettings.Android.keyaliasName = Env("CM_KEY_ALIAS", Env("ANDROID_KEY_ALIAS", ""));
            PlayerSettings.Android.keyaliasPass = Env("CM_KEY_PASSWORD", Env("ANDROID_KEY_ALIAS_PASSWORD", ""));
        }

        // ===================================================================================
        // Helpers
        // ===================================================================================

        private static string[] EnabledScenes() =>
            EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

        /// <summary>
        /// Creates (once) a playable scene containing the <see cref="Game.BootstrapProto.PrototypeBootstrap"/>
        /// component and registers it in Build Settings. This lets CI build a runnable artifact with no
        /// hand-authored .unity file — the prototype assembles its world from primitives at runtime.
        /// Once you author real scenes and add them to Build Settings, this is skipped.
        /// </summary>
        private static string EnsureBootstrapScene()
        {
            const string dir = "Assets/_Game/Scenes";
            const string path = dir + "/Bootstrap.unity";

            if (!File.Exists(path))
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var go = new GameObject("Bootstrap");
                go.AddComponent<Game.BootstrapProto.PrototypeBootstrap>();
                EditorSceneManager.SaveScene(scene, path);
                AssetDatabase.Refresh();
                Debug.Log($"[BuildScript] Generated bootstrap scene at {path}");
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
            return path;
        }

        private static string Env(string key, string fallback)
        {
            string v = Environment.GetEnvironmentVariable(key);
            return string.IsNullOrEmpty(v) ? fallback : v;
        }

        private static int EnvInt(string key, int fallback) =>
            int.TryParse(Environment.GetEnvironmentVariable(key), out var v) ? v : fallback;

        private static bool EnvBool(string key, bool fallback)
        {
            string v = Environment.GetEnvironmentVariable(key);
            if (string.IsNullOrEmpty(v)) return fallback;
            return v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        private static void Fail(string message)
        {
            Debug.LogError($"[BuildScript] {message}");
            EditorApplication.Exit(1);   // non-zero exit so CI marks the build failed
        }
    }
}
#endif
