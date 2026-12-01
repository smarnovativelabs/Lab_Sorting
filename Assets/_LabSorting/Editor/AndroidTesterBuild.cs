using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace LabSorting.Editor
{
    public static class AndroidTesterBuild
    {
        public static void Build()
        {
            string output = "Builds/Android/LabSorting-LocalizationQA-" + DateTime.Now.ToString("yyyyMMdd") + ".apk";
            const string log = "Logs/AndroidLocalizationTesterBuild.txt";
            Directory.CreateDirectory("Builds/Android");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Android target required.");
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
                throw new BuildFailedException("Expected the project's Android IL2CPP backend.");
            if (PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Contains("LAB_PC_PROFILE"))
                throw new BuildFailedException("PC profiling must not be included in the device build.");

            bool signing = PlayerSettings.Android.useCustomKeystore;
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            bool export = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            bool split = PlayerSettings.Android.splitApplicationBinary;
            bool perArchitecture = PlayerSettings.Android.buildApkPerCpuArchitecture;
            var group = EditorUserBuildSettings.selectedBuildTargetGroup;
            var addressables = AddressableAssetSettingsDefaultObject.Settings;
            if (!addressables) throw new BuildFailedException("Localization Addressables settings missing.");
            var addressablesBuild = addressables.BuildAddressablesWithPlayerBuild;
            BuildReport report = null;
            try
            {
                EditorUserBuildSettings.selectedBuildTargetGroup = BuildTargetGroup.Android;
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                PlayerSettings.Android.splitApplicationBinary = false;
                PlayerSettings.Android.buildApkPerCpuArchitecture = false;
                if (signing && (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) ||
                    string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass)))
                    PlayerSettings.Android.useCustomKeystore = false;
                File.WriteAllText(log, "BUILDING\nNon-development IL2CPP APK; normal services and gameplay; signing=" +
                    (PlayerSettings.Android.useCustomKeystore ? "configured custom key" : "Android debug key") + "\n");
                // Always rebuild the offline locale and string-table bundles for this candidate.
                AddressableAssetSettings.BuildPlayerContent(out var content);
                if (content == null || !string.IsNullOrEmpty(content.Error))
                    throw new BuildFailedException("Localization content build failed: " + content?.Error);
                File.AppendAllText(log, "Localization content built successfully.\n");
                addressables.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.DoNotBuildWithPlayer;
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Lab_Sorting.unity" },
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    locationPathName = output,
                    options = BuildOptions.DetailedBuildReport
                });
                File.AppendAllText(log, $"{report.summary.result}: bytes={report.summary.totalSize}, errors={report.summary.totalErrors}, warnings={report.summary.totalWarnings}, duration={report.summary.totalTime}\n");
                foreach (var step in report.steps)
                    foreach (var message in step.messages)
                        if (message.type == LogType.Error || message.type == LogType.Exception)
                            File.AppendAllText(log, message.content + "\n");
            }
            catch (Exception ex)
            {
                File.AppendAllText(log, "FAILED: " + ex.Message + "\n");
                throw;
            }
            finally
            {
                PlayerSettings.Android.useCustomKeystore = signing;
                PlayerSettings.Android.splitApplicationBinary = split;
                PlayerSettings.Android.buildApkPerCpuArchitecture = perArchitecture;
                EditorUserBuildSettings.buildAppBundle = bundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = export;
                EditorUserBuildSettings.selectedBuildTargetGroup = group;
                addressables.BuildAddressablesWithPlayerBuild = addressablesBuild;
                AssetDatabase.SaveAssets();
            }
            if (report == null || report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Device APK build failed; see " + log);
        }
    }
}
