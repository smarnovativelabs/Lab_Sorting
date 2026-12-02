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
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        UnityEngine.Events.UnityAction<UnityEngine.SceneManagement.Scene,UnityEngine.SceneManagement.LoadSceneMode> loaded=(scene,mode)=>PrepareDesignerSession();
        testSceneLoaded=loaded;UnityEngine.SceneManagement.SceneManager.sceneLoaded+=loaded;
        try
        {
            yield return EnterPreparedPlayMode();Application.runInBackground=true;
              // Deterministic connectivity fixture: test transition without an external endpoint.
              yield return null;
              var networkType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Services.InternetConnectivity")).First(t=>t!=null);
              var network=(MonoBehaviour)UnityEngine.Object.FindFirstObjectByType(networkType);Assert.IsNotNull(network);network.enabled=false;
              networkType.GetProperty("IsReady").SetValue(network,true);networkType.GetMethod("SetStatus",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(network,new[]{Enum.Parse(networkType.GetProperty("Status").PropertyType,"Online")});
              var bootMusic=GameObject.Find("Boot Music").GetComponent<AudioSource>();int musicId=bootMusic.GetInstanceID();
              double until=UnityEditor.EditorApplication.timeSinceStartup+60;
            while(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/Lab_Sorting.unity"&&UnityEditor.EditorApplication.timeSinceStartup<until)yield return null;
            Assert.AreEqual("Assets/Scenes/Lab_Sorting.unity",UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
            Assert.AreEqual(1,UnityEngine.SceneManagement.SceneManager.sceneCount,"Boot scene unloaded after automatic transition");
            Assert.IsNotNull(Camera.main,"Designer player camera is available after boot");
              yield return new WaitForSecondsRealtime(.5f);
              double fadeDeadline=EditorApplication.timeSinceStartup+15;while(GameObject.Find("Loading Scene Fade")&&EditorApplication.timeSinceStartup<fadeDeadline)yield return null;Assert.IsNull(GameObject.Find("Loading Scene Fade"),"Transition overlay releases controls within bounded handoff");
              Assert.IsTrue(UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Any(a=>a.GetInstanceID()==musicId&&a.loop),"Original music source continues into gameplay");
              Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a=>a.isActiveAndEnabled),"One active listener after boot");
            yield return new ExitPlayMode();
        }
        finally {UnityEngine.SceneManagement.SceneManager.sceneLoaded-=loaded;}
    }
      [UnityTest,Timeout(180000)] public IEnumerator CompleteFirstLaunchFlow()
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
              var networkType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Services.InternetConnectivity")).First(t=>t!=null);
              var network=(MonoBehaviour)UnityEngine.Object.FindFirstObjectByType(networkType);network.enabled=false;networkType.GetProperty("IsReady").SetValue(network,true);networkType.GetMethod("SetStatus",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(network,new[]{Enum.Parse(networkType.GetProperty("Status").PropertyType,"Online")});
              float deadline=Time.realtimeSinceStartup+45;while(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/Lab_Sorting.unity"&&Time.realtimeSinceStartup<deadline)yield return null;
              Assert.AreEqual("Assets/Scenes/Lab_Sorting.unity",UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
              yield return (IEnumerator)helper.GetMethod("Run").Invoke(null,null);yield return new ExitPlayMode();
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



