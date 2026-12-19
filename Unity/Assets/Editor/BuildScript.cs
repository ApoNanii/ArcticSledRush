#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ArcticSledRush.Editor
{
    public static class BuildScript
    {
        public static void ConfigureMobileAndSharedSettings()
        {
            PlayerSettings.companyName = "ArcticStudio";
            PlayerSettings.productName = "Arctic Sled Rush";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // App Icon
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art2D/Icons/app_icon_1024.png");
            if (icon != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { icon }, IconKind.Any);
                PlayerSettings.SetIcons(NamedBuildTarget.iOS, new[] { icon }, IconKind.Any);
            }

            // Android ready-to-build configuration (APK / AAB)
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.arcticsledrush.game");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.bundleVersionCode = 1;

            // iOS ready-to-build configuration (Xcode)
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.arcticsledrush.game");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = "14.0";
            PlayerSettings.iOS.buildNumber = "1";

            // WebGL Release Optimization (Section 13 & 14)
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.template = "PROJECT:ArcticResponsive";
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
        }

        [MenuItem("ArcticSledRush/2. Build WebGL to Deploy")]
        public static void BuildWebGL()
        {
            ArcticProjectBuilder.BuildProjectAndScene();
            ConfigureMobileAndSharedSettings();

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string deployDir = Path.Combine(projectRoot, "Deploy");
            Directory.CreateDirectory(deployDir);

            string[] scenes = { "Assets/Scenes/Main.unity" };
            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = deployDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            Debug.Log($"[BuildScript] Building WebGL to: {deployDir}");
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[BuildScript] WebGL Build FAILED: {summary.result} ({summary.totalErrors} errors)");
                EditorApplication.Exit(1);
                return;
            }

            // Copy Cloudflare _headers file into /Deploy
            string headersSrc = Path.Combine(Application.dataPath, "WebGLTemplates", "ArcticResponsive", "_headers");
            if (File.Exists(headersSrc))
                File.Copy(headersSrc, Path.Combine(deployDir, "_headers"), true);

            // Verify every file is under Cloudflare Pages 25 MB limit
            long maxBytes = 25L * 1024L * 1024L;
            bool overLimit = false;
            foreach (string f in Directory.GetFiles(deployDir, "*", SearchOption.AllDirectories))
            {
                long sz = new FileInfo(f).Length;
                double mb = sz / (1024.0 * 1024.0);
                Debug.Log($"[BuildScript] Output: {Path.GetRelativePath(deployDir, f)} ({mb:0.00} MB)");
                if (sz >= maxBytes)
                {
                    Debug.LogError($"[BuildScript] FILE EXCEEDS 25MB CLOUDFLARE LIMIT: {f} ({mb:0.00} MB)");
                    overLimit = true;
                }
            }

            Debug.Log($"[BuildScript] WebGL Build SUCCEEDED! Total size: {summary.totalSize / (1024f * 1024f):0.00} MB | Over25MB={overLimit}");
        }

        [MenuItem("ArcticSledRush/3. Build Android APK to Releases")]
        public static void BuildAndroidAPK()
        {
            BuildAndroidInternal(buildAppBundle: false);
        }

        [MenuItem("ArcticSledRush/4. Build Android AAB to Releases")]
        public static void BuildAndroidAAB()
        {
            BuildAndroidInternal(buildAppBundle: true);
        }

        private static void BuildAndroidInternal(bool buildAppBundle)
        {
            ArcticProjectBuilder.BuildProjectAndScene();
            ConfigureMobileAndSharedSettings();

            EditorUserBuildSettings.buildAppBundle = buildAppBundle;
            PlayerSettings.Android.useCustomKeystore = false; // Debug-signed APK ready to install on any Android device

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string releasesDir = Path.Combine(projectRoot, "Releases");
            Directory.CreateDirectory(releasesDir);

            string ext = buildAppBundle ? "aab" : "apk";
            string outPath = Path.Combine(releasesDir, $"ArcticSledRush.{ext}");

            string[] scenes = { "Assets/Scenes/Main.unity" };
            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            Debug.Log($"[BuildScript] Building Android {ext.ToUpper()} to: {outPath}");
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[BuildScript] Android Build FAILED: {summary.result} ({summary.totalErrors} errors)");
                EditorApplication.Exit(1);
                return;
            }

            long sz = File.Exists(outPath) ? new FileInfo(outPath).Length : 0;
            double mb = sz / (1024.0 * 1024.0);
            Debug.Log($"[BuildScript] Android {ext.ToUpper()} SUCCEEDED! Output: {outPath} ({mb:0.00} MB) | UnderGitHub100MB={mb < 95.0}");
        }
    }
}
#endif
