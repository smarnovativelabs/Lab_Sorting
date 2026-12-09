using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public class SortingIntegrationTests
{
    [UnityTest, Timeout(180000)] public IEnumerator MainGameplayRackTap()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");
        PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;
        EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();
        Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.RackTapChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);
        yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(180000)] public IEnumerator MainGameplayRackSigns()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");
        PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;
        EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();
        Assert.AreEqual("Assets/Scenes/Lab_Sorting.unity",UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.RackSignReview")).First(t=>t!=null);
        var ready=type.GetMethod("CanStage");
        float deadline=Time.realtimeSinceStartup+75;
        while (!(bool)ready.Invoke(null,null) && Time.realtimeSinceStartup<deadline) yield return null;
        Assert.IsTrue((bool)ready.Invoke(null,null),"Production lab ready for rack sign checks");
        yield return RackSignPreviewTests.CaptureViews(Activator.CreateInstance(type),"Logs/MainRackSigns");
        yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(360000)] public IEnumerator SlotShineOpenLowAndCompletion()
    {
        const string key="LabSorting.GraphicsQuality";
        bool hadQuality=PlayerPrefs.HasKey(key); int previousQuality=PlayerPrefs.GetInt(key);
        testFlowCleanup=()=>{if(hadQuality)PlayerPrefs.SetInt(key,previousQuality);else PlayerPrefs.DeleteKey(key); PlayerPrefs.Save();};
        PlayerPrefs.SetInt(key,1); // LabQuality.Low
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity"); PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;
        EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();
        Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Editor.SlotShineCapture")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);
        yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(600000)] public IEnumerator StartupLanguageScenarios()
    {
        bool hadLanguage=PlayerPrefs.HasKey("Lab.Language");string previousLanguage=PlayerPrefs.GetString("Lab.Language");
        const string confirmationKey="Lab.LanguageSelectionVersion";
        bool hadConfirmation=PlayerPrefs.HasKey(confirmationKey);int previousConfirmation=PlayerPrefs.GetInt(confirmationKey);
        var helper=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.LocalizationChecks")).First(t=>t!=null);
        testFlowCleanup=()=>{helper.GetMethod("CleanupStartup").Invoke(null,null);if(hadLanguage)PlayerPrefs.SetString("Lab.Language",previousLanguage);else PlayerPrefs.DeleteKey("Lab.Language");if(hadConfirmation)PlayerPrefs.SetInt(confirmationKey,previousConfirmation);else PlayerPrefs.DeleteKey(confirmationKey);PlayerPrefs.Save();};
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        foreach(string scenario in new[]{"legacy-en","legacy-ar","saved","unfinished","old","interrupted","retry","apply-interrupted","apply-retry","saved","invalid","missing"})
        {
            if(scenario.StartsWith("legacy-")){PlayerPrefs.SetString("Lab.Language",scenario.Substring(7));PlayerPrefs.DeleteKey(confirmationKey);}
            if(scenario=="old"||scenario=="interrupted"||scenario=="apply-interrupted"){PlayerPrefs.DeleteKey("Lab.Language");PlayerPrefs.DeleteKey(confirmationKey);}
            if(scenario=="missing")PlayerPrefs.DeleteKey("Lab.Language");
            if(scenario=="invalid")PlayerPrefs.SetString("Lab.Language","unsupported-code");
            PlayerPrefs.Save();
            EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
            helper.GetMethod("ConfigureStartup").Invoke(null,new object[]{scenario=="unfinished"});
            yield return EnterPreparedPlayMode();Application.runInBackground=true;
            yield return (IEnumerator)helper.GetMethod("StartupScenario").Invoke(null,new object[]{scenario});
            yield return new ExitPlayMode();
        }
    }
    [UnityTest,Timeout(180000)] public IEnumerator LanguagePanelLayout()
    {
        bool hadLanguage=PlayerPrefs.HasKey("Lab.Language");string previousLanguage=PlayerPrefs.GetString("Lab.Language");
        testFlowCleanup=()=>{if(hadLanguage)PlayerPrefs.SetString("Lab.Language",previousLanguage);else PlayerPrefs.DeleteKey("Lab.Language");PlayerPrefs.Save();};
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.LocalizationChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Layout").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(300000)] public IEnumerator FifteenLanguagesAndSettings()
    {
        bool hadLanguage=PlayerPrefs.HasKey("Lab.Language");string previousLanguage=PlayerPrefs.GetString("Lab.Language");
        testFlowCleanup=()=>{if(hadLanguage)PlayerPrefs.SetString("Lab.Language",previousLanguage);else PlayerPrefs.DeleteKey("Lab.Language");PlayerPrefs.Save();};
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.LocalizationChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        yield return EnterPreparedPlayMode();
        var service=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Services.LabLocalization")).First(t=>t!=null);
        float deadline=Time.realtimeSinceStartup+30;
        while(!(bool)service.GetProperty("Ready").GetValue(null)&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.AreEqual("es",service.GetProperty("Code").GetValue(null),"Saved language survives a fresh play session");
        yield return new ExitPlayMode();
    }

    [UnityTest,Timeout(240000)] public IEnumerator SingleHoverScaleAndLifecycle()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.HoverPresentationChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(240000)] public IEnumerator MobilePolishAndIncrementalBatches()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.MobilePolishChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(360000)] public IEnumerator RackGuidanceUpgrade()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.RackGuidanceChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(240000)] public IEnumerator SmartPlace()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.SmartPlaceChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(240000)] public IEnumerator GameplayTelemetry()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.TelemetryChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(360000)] public IEnumerator IsolatedSettlingPrototype()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.SettlingPrototypeChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(360000)] public IEnumerator RealLabCrowdedDrops()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.CrowdedDropChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(240000)] public IEnumerator ReadableHoverAndSearch()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.VisibilityFeedbackChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(240000)] public IEnumerator DevelopmentPurchaseRecoveryControls()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;yield return null;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.AppleCommerceChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("DebugRun").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(240000)] public IEnumerator AppleCashPurchasesAndRestore()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;yield return null;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.AppleCommerceChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(240000)] public IEnumerator CashSearchAndToastUpdates()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;yield return null;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.CashSearchToastChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(300000)] public IEnumerator RackLabelsHiddenByWalls()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.RackLabelDepthChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(600000)] public IEnumerator HeldItemLandscapeLayouts()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.CarryPresentationChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(600000)] public IEnumerator HeldItemSizing()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.RequestedPolishChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("HeldSizing").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(240000)] public IEnumerator RatPoseAndPresentationCorrections()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.RequestedPolishChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Corrections").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(600000)] public IEnumerator RequestedGameplayPolish()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.RequestedPolishChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(240000)] public IEnumerator RatsPickPlaceThrowSave()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Sorting.RatGameplayChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(240000)] public IEnumerator DesignerMinimumTouch()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.MinimumTouchChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(300000)] public IEnumerator DesignerThumbControls()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.ThumbControlsChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(240000)] public IEnumerator DesignerControlSizesAndWelcome()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.ControlWelcomeChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(180000)] public IEnumerator DesignerCleanupFocus()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.CleanupFocusChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(180000)] public IEnumerator LoadingArtworkRatios()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        var startup=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Services.LabStartup")).First(t=>t!=null);
        startup.GetField("autoLoad").SetValue(UnityEngine.Object.FindFirstObjectByType(startup),false);
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.LoadingAspectChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(180000)] public IEnumerator DesignerTourFrameProfile()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;yield return null;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.TourPerformanceChecks")).First(t=>t!=null);
        var assemblies=AppDomain.CurrentDomain.GetAssemblies();
        var fade=assemblies.Select(a=>a.GetType("LabSorting.UI.LoadingSceneFade")).First(t=>t!=null);
        var settingsType=assemblies.Select(a=>a.GetType("LabSorting.UI.SettingsTutorialPanel")).First(t=>t!=null);
        var settings=UnityEngine.Object.FindFirstObjectByType(settingsType);
        double deadline=EditorApplication.timeSinceStartup+90;
        while(((bool)fade.GetProperty("IsCovering").GetValue(null)||!(bool)settingsType.GetProperty("StartupReady").GetValue(settings))
              &&EditorApplication.timeSinceStartup<deadline)yield return null;
        Assert.IsFalse((bool)fade.GetProperty("IsCovering").GetValue(null),"Loading cover released before profiling the intro");
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(180000)] public IEnumerator DesignerFirstLaunchTour()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        var tourType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.UI.FirstLaunchTour")).First(t=>t!=null);
        var tour=UnityEngine.Object.FindFirstObjectByType(tourType);tourType.GetField("autoPlay").SetValue(tour,true);tourType.GetField("completionKey").SetValue(tour,"LabSorting.TestTour.Done");PlayerPrefs.DeleteKey("LabSorting.TestTour.Done");
        foreach(var name in new[]{"LabSorting.UI.SettingsTutorialPanel","LabSorting.UI.GuidedTutorial"}){var t=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(a=>a!=null);var instance=UnityEngine.Object.FindFirstObjectByType(t);t.GetField("preferencesPrefix").SetValue(instance,"LabSorting.TestTour.");if(name.EndsWith("SettingsTutorialPanel"))t.GetField("autoTutorial").SetValue(instance,true);}
        PlayerPrefs.DeleteKey("LabSorting.TestTour.GuidedDone");PlayerPrefs.DeleteKey("LabSorting.TestTour.GuidedStep");
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.EnvironmentTourChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(240000)] public IEnumerator VisibleStartupImmediateTourSkip()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        var tourType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.UI.FirstLaunchTour")).First(t=>t!=null);
        var tour=UnityEngine.Object.FindFirstObjectByType(tourType);tourType.GetField("autoPlay").SetValue(tour,true);
        const string key="LabSorting.TestVisibleStartup.Done";tourType.GetField("completionKey").SetValue(tour,key);PlayerPrefs.DeleteKey(key);
        testFlowCleanup=()=>{PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();};
        var sessionType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Sorting.SortingSession")).First(t=>t!=null);
        sessionType.GetField("backgroundStartupItemsPerFrame").SetValue(UnityEngine.Object.FindFirstObjectByType(sessionType),4);
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.VisibleStartupChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("EarlySkip").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(180000)] public IEnumerator RewardedAdReturnRecovery()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.RewardReturnChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(300000)] public IEnumerator DesignerServiceExperience()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.ServiceExperienceChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(300000)] public IEnumerator DesignerOffersReplay()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.OffersReplayChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(300000)] public IEnumerator DesignerArtworkUI()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.DesignerUIChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(300000)] public IEnumerator DesignerRapidResume()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.RapidResumeChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(180000)] public IEnumerator MainMenuPersistentServices()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        var startupType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Services.LabStartup")).First(t=>t!=null);
        startupType.GetField("autoLoad").SetValue(UnityEngine.Object.FindFirstObjectByType(startupType),false);
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        UnityEngine.Events.UnityAction<UnityEngine.SceneManagement.Scene,UnityEngine.SceneManagement.LoadSceneMode> loaded=(scene,mode)=>{if(scene.path=="Assets/Scenes/Lab_Sorting.unity")PrepareDesignerSession();};
        testSceneLoaded=loaded;UnityEngine.SceneManagement.SceneManager.sceneLoaded+=loaded;
        try {yield return EnterPreparedPlayMode();Application.runInBackground=true;var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.BootstrapChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();}
        finally {UnityEngine.SceneManagement.SceneManager.sceneLoaded-=loaded;}
    }
    [UnityTest,Timeout(300000)] public IEnumerator DesignerGameplayPolish()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.GameplayPolishChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(300000)] public IEnumerator DesignerSpanishAndRackFeedback()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.SpanishRackChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(300000)] public IEnumerator DesignerServices()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.ServiceChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(300000)] public IEnumerator DesignerLandingFeel()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.LandingFeelChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(300000)] public IEnumerator DesignerFloatingItems()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.FloatingItemChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(300000)] public IEnumerator DesignerFullFlight()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.FullFlightChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(300000)]
    public IEnumerator DesignerDevicePerformance()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.DevicePerformanceChecks")).First(t=>t!=null);yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(180000)]
    public IEnumerator DesignerFrontOnlyDrop()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.FrontDropChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);
        yield return new ExitPlayMode();
    }
    [Test] public void ReviewedRackAndTossSafety()
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Editor.RackReviewChecks")).First(t=>t!=null);
        type.GetMethod("Run").Invoke(null,null);
    }
    [Test] public void ItemShadowsDisabledInScenesAndPrefabs()
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Editor.ItemShadowUpgrade")).First(t=>t!=null);
        type.GetMethod("Validate").Invoke(null,null);
    }
    bool previousEnabled;
    StackTraceLogType previousLogStack;
    EnterPlayModeOptions previousOptions;
    // Automated runs stay on the no-SDK path (unavailable ads/store); normal Editor play uses MAX placeholder ads and
    // the IAP fake store (LabServiceSettings.editorTestServices). SupplyCommerce reads this SessionState key.
    const string SuppressEditorServices="LabSorting.SuppressEditorTestServices";
    [SetUp] public void Setup() { SessionState.SetBool(SuppressEditorServices,true);previousEnabled=EditorSettings.enterPlayModeOptionsEnabled;previousOptions=EditorSettings.enterPlayModeOptions;previousLogStack=Application.GetStackTraceLogType(LogType.Log);Application.SetStackTraceLogType(LogType.Log,StackTraceLogType.None); }
    UnityEngine.Events.UnityAction<UnityEngine.SceneManagement.Scene,UnityEngine.SceneManagement.LoadSceneMode> testSceneLoaded;
    Action testFlowCleanup;
    [UnityTearDown] public IEnumerator Cleanup()
    {
        // NUnit can abort a nested IEnumerator without resuming the parent's finally.
        // Always remove scene hooks here so a failed boot test cannot re-enable the
        // first-run tour or overwrite preference keys in every later test.
        if(testSceneLoaded!=null)UnityEngine.SceneManagement.SceneManager.sceneLoaded-=testSceneLoaded;
        testSceneLoaded=null;
        testFlowCleanup?.Invoke();testFlowCleanup=null;
        if(EditorApplication.isPlaying) yield return new ExitPlayMode();
        EditorSettings.enterPlayModeOptionsEnabled=previousEnabled;EditorSettings.enterPlayModeOptions=previousOptions;
        Application.SetStackTraceLogType(LogType.Log,previousLogStack);
        SessionState.EraseBool(SuppressEditorServices);
    }
    [Test] public void PlayerPrefabHasNoPrototypeDependencies()
    {
        var dependencies=AssetDatabase.GetDependencies("Assets/_LabSorting/Prefabs/Player/LabPlayer.prefab",true);
        Assert.IsFalse(dependencies.Any(p=>p.Contains("/Prototype/")),"Permanent player must not depend on disposable content");
    }
    [UnityTest]
    [Timeout(900000)]
    public IEnumerator CoreSortingAndController()
    {
        EditorSceneManager.OpenScene("Assets/_LabSorting/Prototype/Scenes/SortingTest.unity");
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Sorting.SortingSession")).First(t=>t!=null);
        var session=UnityEngine.Object.FindFirstObjectByType(type);
        type.GetField("persistence").SetValue(session,false);
        var completionType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.UI.LabCompletionPanel")).First(t=>t!=null);
        var completion=UnityEngine.Object.FindFirstObjectByType(completionType);if(completion)completionType.GetField("autoShow").SetValue(completion,false);
        var recoveryType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Sorting.ItemRecovery")).First(t=>t!=null);
        var recovery=UnityEngine.Object.FindFirstObjectByType(recoveryType);if(recovery)recoveryType.GetField("automatic").SetValue(recovery,false);
        var settingsType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.UI.SettingsTutorialPanel")).First(t=>t!=null);
        var settings=UnityEngine.Object.FindFirstObjectByType(settingsType);
        if(settings){settingsType.GetField("autoTutorial").SetValue(settings,false);settingsType.GetField("preferencesPrefix").SetValue(settings,"LabSorting.AutomatedTutorial.");}
        foreach(var key in new[]{"LookSensitivity","Sound","Haptics","TutorialDone","TutorialPage"})PlayerPrefs.DeleteKey("LabSorting.AutomatedTutorial."+key);
        EditorSettings.enterPlayModeOptionsEnabled=true;
        EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();
        var checkType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.SortingSmokeChecks")).First(t=>t!=null);
        Assert.IsNotNull(checkType);
        yield return (IEnumerator)checkType.GetMethod("Run").Invoke(null,null);
        yield return new ExitPlayMode();
    }
    [Test]
    public void PlayerHeightMatchesPrefabAndSavedScene()
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_LabSorting/Prefabs/Player/LabPlayer.prefab");
        AssertDimensions(prefab);
        EditorSceneManager.OpenScene("Assets/_LabSorting/Prototype/Scenes/SortingTest.unity");
        var capsule=UnityEngine.Object.FindObjectsByType<CapsuleCollider>(FindObjectsSortMode.None).Single(c=>c.GetComponents<MonoBehaviour>().Any(m=>m&&m.GetType().Name=="KinematicCharacterMotor"));
        AssertDimensions(capsule.gameObject);
    }
    [UnityTest,Timeout(900000)]
    public IEnumerator StressCatalogPerformance()
    {
        EditorSceneManager.OpenScene("Assets/_LabSorting/Prototype/Scenes/SortingStressTest.unity");
        PrepareDesignerSession();
        var catalogType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.StressCatalog")).First(t=>t!=null);
        var catalog=UnityEngine.Object.FindFirstObjectByType(catalogType);catalogType.GetField("autoStart").SetValue(catalog,false);
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();UnityEngine.Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.StressPerformanceChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);
        yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(1500000)]
    public IEnumerator LongSessionSaveAndMemory()
    {
        EditorSceneManager.OpenScene("Assets/_LabSorting/Prototype/Scenes/SortingStressTest.unity");
        PrepareDesignerSession();
        var catalogType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.StressCatalog")).First(t=>t!=null);
        catalogType.GetField("autoStart").SetValue(UnityEngine.Object.FindFirstObjectByType(catalogType),false);
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.SortingSoakChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);
        yield return new ExitPlayMode();
    }
    [Test] public void IntegrationValidatorDetectsBadContent()
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Editor.IntegrationValidationChecks")).First(t=>t!=null);
        type.GetMethod("Run").Invoke(null,null);
    }
    static EnterPlayMode EnterPreparedPlayMode()
    {
        // Addressables schedules its Editor reset on delayCall when leaving Play Mode.
        // Background test runs do not reliably pump Inspector delay calls. Finish only
        // this pending package reset before starting another session without domain reload.
        var delayed=EditorApplication.delayCall;
        if(delayed!=null)
            foreach(EditorApplication.CallbackFunction callback in delayed.GetInvocationList())
                if(callback.Method.DeclaringType?.FullName=="UnityEngine.AddressableAssets.Addressables"&&
                   callback.Method.Name=="EnableReinitializeAddressablesFlag")
                {EditorApplication.delayCall-=callback;callback();}
        // Reflection-based fixture assignments need prefab overrides as well as
        // scene dirtiness, or scene reload can restore the authored first-run gates.
        var fixtureTypes=new[]{"FirstLaunchTour","SettingsTutorialPanel","GuidedTutorial","ServicePresentation","SortingSession","LabCompletionPanel","ItemRecovery","StressCatalog","LabStartup"};
        foreach(var component in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(component&&fixtureTypes.Contains(component.GetType().Name))
            {
                EditorUtility.SetDirty(component);
                if(PrefabUtility.IsPartOfPrefabInstance(component))PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            }
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return new EnterPlayMode(false);
    }
    static void PrepareDesignerSession()
    {
        var tourType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.UI.FirstLaunchTour")).FirstOrDefault(t=>t!=null);
        if(tourType!=null){var tour=UnityEngine.Object.FindFirstObjectByType(tourType);if(tour)tourType.GetField("autoPlay").SetValue(tour,false);}
        foreach(var pair in new[]{new[]{"LabSorting.UI.ServicePresentation","automaticConnectivity"},new[]{"LabSorting.Sorting.SortingSession","persistence"},new[]{"LabSorting.UI.SettingsTutorialPanel","autoTutorial"},new[]{"LabSorting.UI.LabCompletionPanel","autoShow"},new[]{"LabSorting.Sorting.ItemRecovery","automatic"}})
        {
            var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(pair[0])).First(t=>t!=null);
            var instance=UnityEngine.Object.FindFirstObjectByType(type);if(instance){type.GetField(pair[1]).SetValue(instance,false);if(type.Name=="SettingsTutorialPanel")type.GetField("promptForLanguage").SetValue(instance,false);}
        }
    }
    [UnityTest,Timeout(900000)]
    public IEnumerator DesignerAssetsAndGameplay()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.DesignerGameplayChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);
        yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(600000)]
    public IEnumerator DesignerMaterialFeedback()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.MaterialFeedbackChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);
        yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(600000)]
    public IEnumerator DesignerRackHints()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.RackHintChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);
        yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(600000)]
    public IEnumerator DesignerBulkAndIcons()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.BulkIconChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);
        yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(600000)]
    public IEnumerator DesignerCompactControls()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.CompactControlsChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);
        yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(600000)]
    public IEnumerator DesignerReferenceCorrections()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.ReferenceCorrectionChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);
        yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(600000)]
    public IEnumerator DesignerSoftDropAndRackTargeting()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.SoftInteractionChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Run").Invoke(null,null);
        yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(240000)]
    public IEnumerator DesignerReadabilityTutorial()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        var guidedType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.UI.GuidedTutorial")).First(t=>t!=null);
        var guided=UnityEngine.Object.FindFirstObjectByType(guidedType);
        guidedType.GetField("preferencesPrefix").SetValue(guided,"LabSorting.AutomatedReadability.");
        foreach(var key in new[]{"GuidedStep","GuidedDone","GuidedToolPage","RackTurnShown.v1"})PlayerPrefs.DeleteKey("LabSorting.AutomatedReadability."+key);
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.GuidedTutorialChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod("Readability").Invoke(null,null);
        yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(600000)]
    public IEnumerator DesignerGuidedTutorial()=>RunFullGuidedTutorial("Run");
    [UnityTest,Timeout(600000)]
    public IEnumerator DesignerGuidedTutorialLowFrameRate()=>RunFullGuidedTutorial("RunLowFrameRate");
    IEnumerator RunFullGuidedTutorial(string routine)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");PrepareDesignerSession();
        var guidedType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.UI.GuidedTutorial")).First(t=>t!=null);
        var guided=UnityEngine.Object.FindFirstObjectByType(guidedType);Assert.IsNotNull(guided,"Lab scene has the guided tutorial");
        guidedType.GetField("preferencesPrefix").SetValue(guided,"LabSorting.AutomatedGuided.");
        foreach(var key in new[]{"GuidedStep","GuidedDone","GuidedToolPage","RackTurnShown.v1"})PlayerPrefs.DeleteKey("LabSorting.AutomatedGuided."+key);
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        yield return EnterPreparedPlayMode();Application.runInBackground=true;
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.GuidedTutorialChecks")).First(t=>t!=null);
        yield return (IEnumerator)type.GetMethod(routine).Invoke(null,null);
        yield return new ExitPlayMode();
    }
    [UnityTest,Timeout(180000)]
    public IEnumerator MainMenuAutomaticallyLoadsDesignerScene()
        =>MainMenuStartupRoutine(null);

    [UnityTest,Timeout(240000)]
    public IEnumerator MainMenuPreloadsAndRestoresProgress()
    {
        const string languageKey="Lab.Language";
        string previousLanguage=PlayerPrefs.GetString(languageKey);
        bool hadLanguage=PlayerPrefs.HasKey(languageKey);
        string slot="preloaded-boot-test-"+Guid.NewGuid().ToString("N")+".json";
        string save=System.IO.Path.Combine(Application.persistentDataPath,slot);
        testFlowCleanup=()=>
        {
            if(hadLanguage)PlayerPrefs.SetString(languageKey,previousLanguage);else PlayerPrefs.DeleteKey(languageKey);
            PlayerPrefs.Save();
            foreach(string suffix in new[]{"",".bak",".tmp"})if(System.IO.File.Exists(save+suffix))System.IO.File.Delete(save+suffix);
        };
        PlayerPrefs.SetString(languageKey,"ar");
        var assemblies=AppDomain.CurrentDomain.GetAssemblies();
        var sessionType=assemblies.Select(a=>a.GetType("LabSorting.Sorting.SortingSession")).First(t=>t!=null);
        var localization=assemblies.Select(a=>a.GetType("LabSorting.Services.LabLocalization")).First(t=>t!=null);
        var lodType=assemblies.Select(a=>a.GetType("LabSorting.Sorting.ItemMeshLodMap")).First(t=>t!=null);
        UnityEngine.Object session=null;
        string heldId=null;
        for(int run=0;run<2;run++)
        {
            var routine=MainMenuStartupRoutine(null,configureGameplay:()=>
            {
                session=UnityEngine.Object.FindFirstObjectByType(sessionType);
                sessionType.GetField("saveName").SetValue(session,slot);
                sessionType.GetField("persistence").SetValue(session,true);
            },verifyGameplay:()=>
            {
                Assert.AreEqual(run==1,sessionType.GetProperty("LoadedAtStartup").GetValue(session));
                Assert.AreEqual("ar",localization.GetProperty("Code").GetValue(null));
                var face=localization.GetMethod("FontFor").Invoke(null,new object[]{"ar",null});
                Assert.IsNotNull(face);
                Assert.AreEqual(Resources.Load<Font>("Localization/Fonts/Arabic"),face);
                var cache=lodType.GetField("cached",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
                Assert.IsTrue(cache.GetValue(null) as UnityEngine.Object,"Renderer consumed the preloaded map");
                if(run==0)
                {
                    var items=(Array)sessionType.GetField("items").GetValue(session);
                    var item=items.Cast<object>().First(i=>i.GetType().GetField("location").GetValue(i).ToString()=="Loose"&&
                        !(bool)i.GetType().GetProperty("Moving").GetValue(i));
                    Assert.IsTrue((bool)sessionType.GetMethod("TryPick").Invoke(session,new object[]{item,false,0f}));
                    item.GetType().GetMethod("CompleteMotion").Invoke(item,null);
                    heldId=(string)item.GetType().GetField("id").GetValue(item);
                    sessionType.GetField("capacity").SetValue(session,20);
                    sessionType.GetMethod("Save").Invoke(session,null);
                    Assert.IsTrue((bool)sessionType.GetMethod("FlushSaves").Invoke(session,new object[]{5000}));
                }
                else
                {
                    var held=sessionType.GetProperty("Active").GetValue(session);
                    Assert.IsNotNull(held);
                    Assert.AreEqual(heldId,held.GetType().GetField("id").GetValue(held));
                    Assert.AreEqual(20,sessionType.GetField("capacity").GetValue(session));
                }
            });
            while(routine.MoveNext())yield return routine.Current;
        }
    }
    [UnityTest,Timeout(600000)] public IEnumerator ProfileStartupStages()
    {
        for(int run=1;run<=3;run++)
        {
            var routine=MainMenuStartupRoutine("Logs/StartupProfile/run"+run);
            while(routine.MoveNext())yield return routine.Current;
        }
    }
    [UnityTest,Timeout(1200000)]
    public IEnumerator CompareStartupPreparation()
    {
        // Rotate configurations so each appears early and late in the same Editor process.
        int[] order={0,1,2,3,3,2,1,0,2,0,3,1};
        const string folder="Logs/StartupComparison";
        System.IO.Directory.CreateDirectory(folder);
        for(int i=0;i<order.Length;i++)
        {
            int variant=order[i];
            var routine=MainMenuStartupRoutine(null, variant>=2, (variant%2==0)?4f:8f,
                folder+"/boot-"+i.ToString("D2")+"-v"+variant+".json");
            while(routine.MoveNext())yield return routine.Current;
        }
    }

    IEnumerator MainMenuStartupRoutine(string profile,bool preload=true,float slice=8f,string comparison=null,
        Action configureGameplay=null,Action verifyGameplay=null)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        UnityEngine.Events.UnityAction<UnityEngine.SceneManagement.Scene,UnityEngine.SceneManagement.LoadSceneMode> loaded=(scene,mode)=>
        {
            PrepareDesignerSession();
            if(scene.name=="Lab_Sorting")configureGameplay?.Invoke();
            if(comparison==null)return;
            bool boot=scene.name=="MainMenu";
            var typeName=boot?"LabSorting.Services.LabStartup":"LabSorting.Sorting.SortingSession";
            var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(typeName)).First(t=>t!=null);
            var instance=UnityEngine.Object.FindFirstObjectByType(type);
            type.GetField(boot?"preloadStartupResources":"startupSliceMilliseconds").SetValue(instance,boot?(object)preload:slice);
        };
        testSceneLoaded=loaded;UnityEngine.SceneManagement.SceneManager.sceneLoaded+=loaded;
        var capture=profile==null?null:AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Editor.StartupProfilerCapture")).First(t=>t!=null);
        if(capture!=null){testFlowCleanup=()=>capture.GetMethod("Restore").Invoke(null,null);capture.GetMethod("Begin").Invoke(null,new object[]{profile});}
        var trace=comparison==null?null:AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Services.StartupTrace")).First(t=>t!=null);
        if(trace!=null)
        {
            // Stage timestamps are sufficient here. Continuous CPU recording can stall the Editor parsing its buffer.
            bool recording=UnityEditorInternal.ProfilerDriver.enabled;
            UnityEditorInternal.ProfilerDriver.enabled=false;
            trace.GetField("Enabled").SetValue(null,true);
            testFlowCleanup=()=>
            {
                trace.GetMethod("Stop").Invoke(null,null);
                UnityEditorInternal.ProfilerDriver.enabled=recording;
            };
        }
        try
        {
            yield return EnterPreparedPlayMode();Application.runInBackground=true;
            Assert.IsTrue(EditorApplication.isPlaying,"Startup profiling must enter Play Mode before observing boot objects");
              // Deterministic connectivity fixture: test transition without an external endpoint.
              yield return null;
              var networkType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Services.InternetConnectivity")).First(t=>t!=null);
              var network=(MonoBehaviour)UnityEngine.Object.FindFirstObjectByType(networkType);Assert.IsNotNull(network);network.enabled=false;
              networkType.GetProperty("IsReady").SetValue(network,true);networkType.GetMethod("SetStatus",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(network,new[]{Enum.Parse(networkType.GetProperty("Status").PropertyType,"Online")});
              var bootMusic=GameObject.Find("Boot Music").GetComponent<AudioSource>();int musicId=bootMusic.GetInstanceID();
              var authoredCanvas=GameObject.Find("LoadingCanvas");Assert.IsNotNull(authoredCanvas);int loadingCanvasId=authoredCanvas.GetInstanceID();
              double until=UnityEditor.EditorApplication.timeSinceStartup+60;
            while(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/Lab_Sorting.unity"&&UnityEditor.EditorApplication.timeSinceStartup<until)yield return null;
            Assert.AreEqual("Assets/Scenes/Lab_Sorting.unity",UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
            Assert.AreEqual(1,UnityEngine.SceneManagement.SceneManager.sceneCount,"Boot scene unloaded after automatic transition");
            Assert.IsNotNull(Camera.main,"Designer player camera is available after boot");
            Assert.AreEqual(loadingCanvasId,GameObject.Find("LoadingCanvas").GetInstanceID(),"Original designer canvas survives scene activation");
            Assert.IsNull(GameObject.Find("Loading Scene Fade"),"No second generated loading panel");
            if(profile==null && comparison==null && verifyGameplay==null)ScreenCapture.CaptureScreenshot("Logs/OriginalLoading.png");
              yield return new WaitForSecondsRealtime(.5f);
              double fadeDeadline=EditorApplication.timeSinceStartup+(comparison==null?15:90);
              while(GameObject.Find("LoadingCanvas")&&EditorApplication.timeSinceStartup<fadeDeadline)yield return null;
              if(comparison!=null && GameObject.Find("LoadingCanvas"))
                  System.IO.File.WriteAllText(comparison+".incomplete",(string)trace.GetMethod("Json").Invoke(null,null));
              Assert.IsNull(GameObject.Find("LoadingCanvas"),"Original loading canvas releases after readiness");
              var timing=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.UI.LoadingSceneFade")).First(t=>t!=null);
              yield return null;yield return null;
              Debug.Log("BOOT_TIMING loading_ms="+timing.GetProperty("LastLoadingMilliseconds").GetValue(null)+" controls_ms="+timing.GetProperty("LastControlsReadyMilliseconds").GetValue(null));
              verifyGameplay?.Invoke();
              if(trace!=null)
              {
                  var json=(string)trace.GetMethod("Json").Invoke(null,null);
                  Assert.AreEqual(preload,json.Contains("\"resources.preload\""),"Measured requested preload configuration");
                  Assert.IsTrue(json.Contains("\"controls.ready\""),"Captured first controllable frame");
                  System.IO.File.WriteAllText(comparison,json);
                  testFlowCleanup();testFlowCleanup=null;
              }
              Assert.IsTrue(UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Any(a=>a.GetInstanceID()==musicId&&a.loop),"Original music source continues into gameplay");
              Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a=>a.isActiveAndEnabled),"One active listener after boot");
            if(capture!=null)
            {
                double captureDeadline=EditorApplication.timeSinceStartup+10;
                while(!(bool)capture.GetMethod("HasFinishedFrame").Invoke(null,null)&&EditorApplication.timeSinceStartup<captureDeadline)yield return null;
                capture.GetMethod("Finish").Invoke(null,null);testFlowCleanup=null;
            }
            yield return new ExitPlayMode();
        }
        finally {UnityEngine.SceneManagement.SceneManager.sceneLoaded-=loaded;}
    }
    [UnityTest,Timeout(180000)] public IEnumerator CompleteFirstLaunchFlow() => RunFirstLaunchFlow(false);

    [UnityTest,Timeout(1200000)] public IEnumerator MainMenuThroughFullLabCompletion() => RunFirstLaunchFlow(true);

    [UnityTest,Timeout(360000)] public IEnumerator MainMenuPanelGallery() => RunFirstLaunchFlow(false, true);

    IEnumerator RunFirstLaunchFlow(bool sortEntireLab, bool gallery = false)
      {
          EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
          var helper=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Prototype.FirstLaunchFlowChecks")).First(t=>t!=null);
          testFlowCleanup=()=>helper.GetMethod("Cleanup").Invoke(null,null);
          helper.GetMethod("PrepareLanguage").Invoke(null,null);
          UnityEngine.Events.UnityAction<UnityEngine.SceneManagement.Scene,UnityEngine.SceneManagement.LoadSceneMode> loaded=(scene,mode)=>{if(scene.path=="Assets/Scenes/Lab_Sorting.unity"){PrepareDesignerSession();helper.GetMethod("Configure").Invoke(null,null);}};
          testSceneLoaded=loaded;UnityEngine.SceneManagement.SceneManager.sceneLoaded+=loaded;
          try
          {
              yield return EnterPreparedPlayMode();Application.runInBackground=true;yield return null;
              if (gallery) yield return (IEnumerator)helper.GetMethod("CaptureView").Invoke(null,new object[]{"Loading"});
              var networkType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Services.InternetConnectivity")).First(t=>t!=null);
              var network=(MonoBehaviour)UnityEngine.Object.FindFirstObjectByType(networkType);network.enabled=false;networkType.GetProperty("IsReady").SetValue(network,true);networkType.GetMethod("SetStatus",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(network,new[]{Enum.Parse(networkType.GetProperty("Status").PropertyType,"Online")});
              float deadline=Time.realtimeSinceStartup+45;while(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/Lab_Sorting.unity"&&Time.realtimeSinceStartup<deadline)yield return null;
              Assert.AreEqual("Assets/Scenes/Lab_Sorting.unity",UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
              yield return (IEnumerator)helper.GetMethod(sortEntireLab || gallery ? "StartSorting" : "Run").Invoke(null,null);
              if (gallery) yield return (IEnumerator)helper.GetMethod("CapturePanelGallery").Invoke(null,null);
              if (sortEntireLab) yield return (IEnumerator)helper.GetMethod("FinishLab").Invoke(null,null);
              yield return new ExitPlayMode();
          }
          finally{UnityEngine.SceneManagement.SceneManager.sceneLoaded-=loaded;helper.GetMethod("Cleanup").Invoke(null,null);}
      }
      static void AssertDimensions(GameObject player)
    {
        var capsule=player.GetComponent<CapsuleCollider>();Assert.That(capsule.height,Is.EqualTo(1.7f).Within(.0001f));Assert.That(capsule.center.y,Is.EqualTo(.85f).Within(.0001f));Assert.That(capsule.radius,Is.EqualTo(.3f).Within(.0001f));
        var camera=player.GetComponentInChildren<Camera>(true);Assert.That(player.transform.InverseTransformPoint(camera.transform.position).y,Is.EqualTo(1.6f).Within(.0001f));Assert.That(player.transform.localScale,Is.EqualTo(Vector3.one));
        var motor=player.GetComponents<MonoBehaviour>().Single(m=>m&&m.GetType().Name=="KinematicCharacterMotor");var serialized=new SerializedObject(motor);
        Assert.That(serialized.FindProperty("CapsuleHeight").floatValue,Is.EqualTo(1.7f).Within(.0001f));Assert.That(serialized.FindProperty("CapsuleYOffset").floatValue,Is.EqualTo(.85f).Within(.0001f));
    }
}




// The Unity test runner preserves the editor scene; use an isolated temporary save slot.
public class StagedStartupTests
{
    static Type TypeOf(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);
    static object Read(object o,string name)=>o.GetType().GetProperty(name).GetValue(o);
    static object Field(object o,string name)=>o.GetType().GetField(name).GetValue(o);
    readonly System.Collections.Generic.List<Action> restore=new System.Collections.Generic.List<Action>();
    string savePath,tourKey;
    bool oldOptionsEnabled,oldBackground;EnterPlayModeOptions oldOptions;
    void Set(UnityEngine.Object component,string name,object value)
    {
        var id=GlobalObjectId.GetGlobalObjectIdSlow(component);var field=component.GetType().GetField(name);var previous=field.GetValue(component);
        restore.Add(()=>{var current=GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id);if(current){field.SetValue(current,previous);EditorUtility.SetDirty(current);if(PrefabUtility.IsPartOfPrefabInstance(current))PrefabUtility.RecordPrefabInstancePropertyModifications(current);}});
        field.SetValue(component,value);EditorUtility.SetDirty(component);if(PrefabUtility.IsPartOfPrefabInstance(component))PrefabUtility.RecordPrefabInstancePropertyModifications(component);
    }
    [UnityTest,Timeout(240000)] public IEnumerator FreshAndSavedStartup()
        =>FreshAndSavedStartupRoutine(false);
    [UnityTest,Timeout(360000)] public IEnumerator VisibleAreaFreshAndSavedProgress()
        =>FreshAndSavedStartupRoutine(true);
    IEnumerator FreshAndSavedStartupRoutine(bool visible)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lab_Sorting.unity");
        oldOptionsEnabled=EditorSettings.enterPlayModeOptionsEnabled;oldOptions=EditorSettings.enterPlayModeOptions;oldBackground=Application.runInBackground;
        SessionState.SetBool("LabSorting.SuppressEditorTestServices",true);
        var sessionType=TypeOf("LabSorting.Sorting.SortingSession");var session=UnityEngine.Object.FindFirstObjectByType(sessionType);
        string slot="staged-startup-test-"+Guid.NewGuid().ToString("N")+".json";savePath=System.IO.Path.Combine(Application.persistentDataPath,slot);
        Set(session,"saveName",slot);Set(session,"persistence",true);
        if(visible)Set(session,"backgroundStartupItemsPerFrame",4);
        foreach(var pair in new[]{new[]{"LabSorting.UI.FirstLaunchTour","autoPlay"},new[]{"LabSorting.UI.SettingsTutorialPanel","autoTutorial"},new[]{"LabSorting.UI.SettingsTutorialPanel","promptForLanguage"},new[]{"LabSorting.UI.ServicePresentation","automaticConnectivity"},new[]{"LabSorting.UI.LabCompletionPanel","autoShow"},new[]{"LabSorting.Sorting.ItemRecovery","automatic"}})
        {var owner=UnityEngine.Object.FindFirstObjectByType(TypeOf(pair[0]));if(owner)Set(owner,pair[1],false);}
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        int originalCameraMask=((Camera)Field(Field(session,"player"),"view")).cullingMask;
        string pickedId=null;
        for(int run=0;run<2;run++)
        {
            if(visible&&run==1)
            {
                var tour=UnityEngine.Object.FindFirstObjectByType(TypeOf("LabSorting.UI.FirstLaunchTour"));
                tourKey="LabSorting.VisibleStartupTour."+Guid.NewGuid().ToString("N");
                Set(tour,"autoPlay",true);Set(tour,"completionKey",tourKey);PlayerPrefs.DeleteKey(tourKey);
            }
            // Same Addressables no-domain-reload reset used by the existing integration fixture.
            var delayed=EditorApplication.delayCall;
            if(delayed!=null)foreach(EditorApplication.CallbackFunction callback in delayed.GetInvocationList())
                if(callback.Method.DeclaringType?.FullName=="UnityEngine.AddressableAssets.Addressables"&&callback.Method.Name=="EnableReinitializeAddressablesFlag"){EditorApplication.delayCall-=callback;callback();}
            yield return new EnterPlayMode(false);Application.runInBackground=true;
            session=UnityEngine.Object.FindFirstObjectByType(sessionType);var player=Field(session,"player");
            var fade=TypeOf("LabSorting.UI.LoadingSceneFade");float deadline=Time.realtimeSinceStartup+45;
            while(!(bool)Read(session,"StartupReady")&&Time.realtimeSinceStartup<deadline)
            {
                Assert.IsTrue((bool)Read(player,"StartupBlocked"));Assert.IsTrue((bool)Field(player,"blocked"));
                Assert.IsTrue((bool)fade.GetProperty("IsCovering").GetValue(null));
                if(!(bool)Read(session,"Initialized"))Assert.IsFalse((bool)sessionType.GetMethod("RequestSave").Invoke(session,new object[]{false}),"Partial startup must not overwrite saves");
                yield return null;
            }
            Assert.IsTrue((bool)Read(session,"StartupReady"));
            Assert.AreEqual(run==1,(bool)Read(session,"LoadedAtStartup"));
            while((bool)fade.GetProperty("IsCovering").GetValue(null)&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.IsFalse((bool)fade.GetProperty("IsCovering").GetValue(null));Assert.IsFalse((bool)Read(player,"StartupBlocked"));
            if(run==0)
            {
                // Pickup is a player action. The cover may finish one frame before the first input Update.
                double controlDeadline=EditorApplication.timeSinceStartup+5;
                while((double)fade.GetProperty("LastControlsReadyMilliseconds").GetValue(null)==0
                      &&EditorApplication.timeSinceStartup<controlDeadline)yield return null;
                Assert.IsFalse((bool)Field(player,"blocked"),"Fresh fixture still owns an input gate: network="+
                    Read(player,"NetworkBlocked")+", tutorial="+Read(player,"TutorialBlocked"));
            }
            Assert.AreEqual(1f,(float)Read(session,"StartupProgress"));
            int heldLayer=LayerMask.NameToLayer("HeldItem"),worldMask=heldLayer>=0?~(1<<heldLayer):~0;
            Assert.AreEqual(originalCameraMask&worldMask,((Camera)Field(player,"view")).cullingMask&worldMask,"Startup restores world layers; carried items use their separate overlay camera");
            var renderer=UnityEngine.Object.FindFirstObjectByType(TypeOf("LabSorting.Sorting.ItemBatchRenderer"));Assert.IsTrue((bool)Read(renderer,"StartupPrepared"));
            if(visible)
            {
                var helper=TypeOf("LabSorting.Prototype.VisibleStartupChecks");
                yield return (IEnumerator)helper.GetMethod("Progress").Invoke(null,new object[]{run});
            }
            else if(run==0)
            {
                var item=((Array)Field(session,"items")).Cast<object>().First(i=>Field(i,"location").ToString()=="Loose"&&!(bool)Read(i,"Moving")&&!(bool)Field(Field(i,"definition"),"isRat"));
                Assert.IsTrue((bool)sessionType.GetMethod("TryPick").Invoke(session,new object[]{item,false,0f}),"Prepared items remain pickable: "+Read(session,"Message"));
                item.GetType().GetMethod("CompleteMotion").Invoke(item,null);pickedId=(string)Field(item,"id");
                sessionType.GetField("capacity").SetValue(session,20);sessionType.GetMethod("Save").Invoke(session,null);
            }
            else
            {
                Assert.AreEqual(20,(int)Field(session,"capacity"),"Saved progress survives staged initialization");
                Assert.AreEqual(pickedId,(string)Field(Read(session,"Active"),"id"),"Carried item and active selection survive restart");
            }
            Debug.Log("STAGED_STARTUP_TEST run="+run+" setup_ms="+Read(session,"StartupMilliseconds")+" restore_ms="+Read(session,"StartupRestoreMilliseconds"));
            yield return new ExitPlayMode();
        }
    }
    [Test] public void StartupInputGatePreservesOtherOwners()
    {
        var go=new GameObject("Startup input gate test");
        try
        {
            var player=go.AddComponent(TypeOf("LabSorting.Player.LabPlayerInput"));
            void Gate(string name,bool value)=>player.GetType().GetMethod(name).Invoke(player,new object[]{value});
            Gate("SetStartupBlocked",true);Gate("SetBlocked",true);Gate("SetNetworkBlocked",true);Gate("SetNetworkBlocked",false);Gate("SetStartupBlocked",false);
            Assert.IsTrue((bool)Field(player,"blocked"),"Startup/network completion must retain a modal lock");
            Gate("SetBlocked",false);Assert.IsFalse((bool)Field(player,"blocked"));
            Gate("SetStartupBlocked",true);Gate("SetTutorialBlocked",true);Gate("SetStartupBlocked",false);
            Assert.IsTrue((bool)Field(player,"blocked"));Gate("SetTutorialBlocked",false);Assert.IsFalse((bool)Field(player,"blocked"));
        }
        finally{UnityEngine.Object.DestroyImmediate(go);}
    }
    [UnityTearDown] public IEnumerator Cleanup()
    {
        if(EditorApplication.isPlaying)yield return new ExitPlayMode();
        if(restore.Count>0)
        {
            foreach(var action in restore.AsEnumerable().Reverse())action();restore.Clear();
            EditorSettings.enterPlayModeOptionsEnabled=oldOptionsEnabled;EditorSettings.enterPlayModeOptions=oldOptions;Application.runInBackground=oldBackground;
            SessionState.EraseBool("LabSorting.SuppressEditorTestServices");
        }
        if(savePath!=null)foreach(var suffix in new[]{"",".bak",".tmp"})if(System.IO.File.Exists(savePath+suffix))System.IO.File.Delete(savePath+suffix);
        if(tourKey!=null){PlayerPrefs.DeleteKey(tourKey);PlayerPrefs.Save();}
    }
}
