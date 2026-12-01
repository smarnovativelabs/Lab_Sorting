using System;
using System.IO;
using LabSorting.Sorting;
using LabSorting.UI;
using LabSorting.Services;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LabSorting.Editor
{
    // Opt-in build fixture: changes only the build's scene copy, never the authored scene.
    public sealed class StandaloneProfileBuild : IProcessSceneWithReport, IPreprocessBuildWithReport
    {
        const string Key="LabSorting.StandaloneProfileBuild";
        public static void VerifyAndroidRestored()
        {
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
                throw new InvalidOperationException("Expected Android after the standalone diagnostic run.");
            EditorUserBuildSettings.selectedBuildTargetGroup=BuildTargetGroup.Android;
            File.WriteAllText("Logs/StandaloneRestoreCheck.txt",
                $"Active target: {EditorUserBuildSettings.activeBuildTarget}\nSelected group: {EditorUserBuildSettings.selectedBuildTargetGroup}\nProduct: {PlayerSettings.productName}\nAndroid backend: {PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)}\n");
        }
        public int callbackOrder=>10000;
        public void OnPreprocessBuild(BuildReport report)
        {
            // The normal service validator reapplies the release app title earlier.
            if(report.summary.platform==BuildTarget.StandaloneWindows64&&SessionState.GetBool(Key,false))
                PlayerSettings.productName="LabSorting Performance QA";
        }
        public void OnProcessScene(Scene scene,BuildReport report)
        {
            if(report==null||report.summary.platform!=BuildTarget.StandaloneWindows64||!SessionState.GetBool(Key,false))return;
            foreach(var root in scene.GetRootGameObjects())
            {
                foreach(var service in root.GetComponentsInChildren<LabServiceRoot>(true))UnityEngine.Object.DestroyImmediate(service.gameObject);
                if(!root)continue;
                foreach(var s in root.GetComponentsInChildren<SortingSession>(true))s.persistence=false;
                foreach(var t in root.GetComponentsInChildren<FirstLaunchTour>(true))t.autoPlay=false;
                foreach(var t in root.GetComponentsInChildren<SettingsTutorialPanel>(true))t.autoTutorial=false;
                foreach(var t in root.GetComponentsInChildren<ServicePresentation>(true)){t.automaticConnectivity=false;t.enabled=false;if(t.offlineRoot)t.offlineRoot.SetActive(false);if(t.loadingRoot)t.loadingRoot.SetActive(false);}
                foreach(var t in root.GetComponentsInChildren<LabCompletionPanel>(true))t.autoShow=false;
            }
        }
        public static void Build()
        {
            const string log="Logs/StandaloneProfileBuild.txt";
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.StandaloneWindows64)
                throw new InvalidOperationException("Switch the active target to Windows before building this diagnostic player.");
            if(SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save scene changes before building.");
            var backend=PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);string product=PlayerSettings.productName;
            var selectedGroup=EditorUserBuildSettings.selectedBuildTargetGroup;
            const string info="Assets/StreamingAssets/build_info";byte[] oldInfo=File.Exists(info)?File.ReadAllBytes(info):null;
            const string qualityPath="ProjectSettings/QualitySettings.asset";byte[] qualitySettings=File.ReadAllBytes(qualityPath);
            File.WriteAllText(log,"BUILDING Windows64 development, Mono; isolated QA product; mobile pipeline at runtime\n");
            try
            {
                SessionState.SetBool(Key,true);PlayerSettings.productName="LabSorting Performance QA";
                EditorUserBuildSettings.selectedBuildTargetGroup=BuildTargetGroup.Standalone;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
                // Mobile is normally stripped from Windows players. Include it only in this build.
                var qualityText=File.ReadAllText(qualityPath);
                var exclusion=new System.Text.RegularExpressions.Regex("    excludedTargetPlatforms:\\r?\\n    - Standalone");
                if(exclusion.Matches(qualityText).Count!=1)throw new InvalidOperationException("Expected one Mobile quality exclusion");
                File.WriteAllText(qualityPath,exclusion.Replace(qualityText,"    excludedTargetPlatforms: []"));
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Directory.CreateDirectory("Builds/WindowsProfile");
                var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Lab_Sorting.unity"},locationPathName="Builds/WindowsProfile/LabSortingProfile.exe",target=BuildTarget.StandaloneWindows64,targetGroup=BuildTargetGroup.Standalone,options=BuildOptions.Development|BuildOptions.DetailedBuildReport,extraScriptingDefines=new[]{"LAB_PC_PROFILE"}});
                File.AppendAllText(log,$"{r.summary.result}: bytes={r.summary.totalSize}, errors={r.summary.totalErrors}, warnings={r.summary.totalWarnings}, duration={r.summary.totalTime}\n");
                foreach(var step in r.steps)foreach(var m in step.messages)if(m.type==LogType.Error||m.type==LogType.Exception)File.AppendAllText(log,m.content+"\n");
            }
            catch(Exception e){File.AppendAllText(log,"FAILED "+e+"\n");}
            finally{SessionState.EraseBool(Key);PlayerSettings.productName=product;PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,backend);EditorUserBuildSettings.selectedBuildTargetGroup=selectedGroup;if(oldInfo!=null)File.WriteAllBytes(info,oldInfo);AssetDatabase.SaveAssets();File.WriteAllBytes(qualityPath,qualitySettings);AssetDatabase.Refresh();}
        }
    }
}
