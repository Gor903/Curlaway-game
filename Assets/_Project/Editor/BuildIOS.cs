using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace Curlaway.Editor
{
    // Exports the Xcode project; the macOS job in .github/workflows/ios.yml signs it and uploads to TestFlight.
    public static class BuildIOS
    {
        const string Tag = "[Curlaway]";
        public const string OutputDirectory = ".artifacts/builds/ios";
        // TestFlight refuses a build number it has seen; CI passes its run number.
        const string EnvBuildNumber = "CURLAWAY_IOS_BUILD";

        public static void CIExport()
        {
            bool ok = Export();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Export()
        {
            Apply();

            List<string> problems = Verify();
            if (problems.Count > 0)
            {
                Debug.LogError($"{Tag} BUILD REFUSED — {problems.Count} preflight problem(s):\n  - " +
                               string.Join("\n  - ", problems));
                return false;
            }

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = ReleaseSettings.ScenePaths,
                locationPathName = OutputDirectory,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"{Tag} Build FAILED: {report.summary.result}, {report.summary.totalErrors} error(s)");
                return false;
            }

            return DeclareEncryption();
        }

        static void Apply()
        {
            NamedBuildTarget ios = NamedBuildTarget.iOS;
            PlayerSettings.companyName = ReleaseSettings.CompanyName;
            PlayerSettings.productName = ReleaseSettings.ProductName;
            PlayerSettings.SetApplicationIdentifier(ios, ReleaseSettings.ApplicationId);
            PlayerSettings.bundleVersion = ReleaseSettings.VersionName;

            string number = Environment.GetEnvironmentVariable(EnvBuildNumber);
            if (!string.IsNullOrEmpty(number)) PlayerSettings.iOS.buildNumber = number;

            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetScriptingBackend(ios, ScriptingImplementation.IL2CPP);
            EditorUserBuildSettings.development = false;

            // Unity cuts every size from the one opaque 1024 px picture.
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(ReleaseSettings.IconPath);
            if (icon != null)
                foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(ios))
                {
                    PlatformIcon[] slots = PlayerSettings.GetPlatformIcons(ios, kind);
                    foreach (PlatformIcon slot in slots) slot.SetTextures(icon);
                    PlayerSettings.SetPlatformIcons(ios, kind, slots);
                }

            AssetDatabase.SaveAssets();
        }

        static List<string> Verify()
        {
            var problems = new List<string>();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
                problems.Add($"Editor scripts are compiled for {EditorUserBuildSettings.activeBuildTarget}; " +
                             "launch Unity with -buildTarget iOS.");

            // Test IDs in a store build would serve no paid ads and break AdMob policy.
            if (!AdIdsBuildStep.HasLiveIds(Curlaway.Ads.AdIds.Ios))
                problems.Add("AdMob iOS IDs are not set: " + string.Join(", ", Curlaway.Ads.AdIds.Ios.RequiredVars) +
                             " must all be in the environment.");

            if (!File.Exists(ReleaseSettings.IconPath))
                problems.Add($"Icon source missing at {ReleaseSettings.IconPath}.");

            foreach (string path in ReleaseSettings.ScenePaths)
                if (!File.Exists(path)) problems.Add($"Scene missing at {path}.");

            return problems;
        }

        // The game only uses the system's HTTPS; without this key every TestFlight upload waits for an answer by hand.
        static bool DeclareEncryption()
        {
#if UNITY_IOS
            string path = Path.Combine(OutputDirectory, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(path);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(path);
            return true;
#else
            return false;
#endif
        }
    }
}
