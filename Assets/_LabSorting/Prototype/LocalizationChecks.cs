#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LabSorting.Services;
using LabSorting.Sorting;
using LabSorting.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
namespace LabSorting.Prototype
{
    public static class LocalizationChecks
    {
        static void Check(bool ok,string message){if(!ok)throw new Exception("LOCALIZATION: "+message);Debug.Log("LOCALIZATION PASS: "+message);}
        public const string StartupTestPrefix="LabSorting.StartupLanguageTest.";
        public static void ConfigureStartup(bool incomplete)
        {
            var settings=UnityEngine.Object.FindFirstObjectByType<SettingsTutorialPanel>();
            settings.promptForLanguage=true;settings.autoTutorial=true;settings.preferencesPrefix=StartupTestPrefix;
            var guided=settings.GetComponent<GuidedTutorial>();guided.preferencesPrefix=StartupTestPrefix;
            PlayerPrefs.SetInt(StartupTestPrefix+"GuidedDone",incomplete?0:1);
            PlayerPrefs.SetInt(StartupTestPrefix+"GuidedStep",(int)GuidedTutorial.Step.Look);
            var tour=settings.GetComponent<FirstLaunchTour>();tour.autoPlay=true;tour.completionKey=StartupTestPrefix+"Tour";
            PlayerPrefs.SetInt(tour.completionKey,1);PlayerPrefs.Save();
        }
        public static void CleanupStartup()
        {
            foreach(string suffix in new[]{"Tour","GuidedDone","GuidedStep","GuidedToolPage","TutorialDone","RackTurnShown.v1"})PlayerPrefs.DeleteKey(StartupTestPrefix+suffix);
        }
        public static IEnumerator StartupScenario(string scenario)
        {
            var settings=UnityEngine.Object.FindFirstObjectByType<SettingsTutorialPanel>();
            yield return CurrentGameplayChecks.Until(()=>settings.StartupReady||(settings.GetComponent<LabLanguagePanel>()&&settings.GetComponent<LabLanguagePanel>().IsStartupFlow),"Startup language decision: "+scenario,30);
            var panel=settings.GetComponent<LabLanguagePanel>();var session=settings.session;
            var guided=settings.GetComponent<GuidedTutorial>();var tour=settings.GetComponent<FirstLaunchTour>();
            if(scenario=="saved"||scenario=="unfinished")
            {
                Check(settings.StartupReady&&!panel.IsOpen&&!settings.IsOpen,"Saved language skips all startup settings: "+scenario);
                Check(LabLocalization.Code=="ar","Selected Arabic survives a real Play Mode restart: "+scenario);
                Check(!LabLocalization.NeedsLanguageConfirmation,"Explicit confirmation survives restart: "+scenario);
                Check(!tour.IsRunning,"Completed intro does not replay: "+scenario);
                Check(scenario=="unfinished"?guided.IsRunning&&guided.Current==GuidedTutorial.Step.Look:!guided.IsRunning,"Tutorial completion/resume state respected: "+scenario);
                settings.SendMessage("OnApplicationPause",true);settings.SendMessage("OnApplicationPause",false);yield return null;
                Check(!panel.IsOpen&&!settings.IsOpen,"Background/resume does not reopen settings: "+scenario);
                yield break;
            }
            Check(panel.IsOpen&&panel.IsStartupFlow&&!settings.StartupReady&&session.player.blocked,"Unconfirmed user is gated: "+scenario);
            Check(!settings.root.activeSelf&&!tour.IsRunning&&!guided.IsRunning,"Only language selection is shown: "+scenario);
            settings.OpenSettings();Check(!settings.IsOpen,"Full Settings cannot interrupt language gate");
            Check(LabLocalization.NeedsLanguageConfirmation,"Saved locale alone cannot bypass confirmation: "+scenario);
            if(scenario.StartsWith("legacy-")||scenario=="apply-retry")
            {
                string expected=scenario=="apply-retry"?"ar":scenario.Substring(7);
                Check(LabLocalization.HasSavedChoice&&LabLocalization.Code==expected,"Upgrade preserves the old language: "+scenario);
                Check(panel.Options[Array.IndexOf(LabLocalization.Codes,expected)].image.color.r>.9f,"Old language is preselected: "+scenario);
            }
            else Check(!LabLocalization.HasSavedChoice,"Missing or invalid language still requires selection: "+scenario);
            if(scenario=="interrupted")
            {
                panel.SelectOption(12);panel.Cancel();
                Check(panel.IsOpen&&!LabLocalization.HasSavedChoice,"Unapplied selection is not saved on close/interruption");yield break;
            }
            if(scenario=="apply-interrupted")
            {
                // Model termination after the locale preference is written, before
                // FinishStartup commits confirmation. A fresh session must retry.
                Check(LabLocalization.Select("ar"),"Partial Apply accepts locale");yield return Wait("ar");
                Check(LabLocalization.HasSavedChoice&&LabLocalization.NeedsLanguageConfirmation&&panel.IsStartupFlow,"Partial Apply does not commit confirmation");yield break;
            }
            int cash=session.Cash,sorted=session.SortedCount,capacity=session.capacity,search=session.SearchCredits,magnet=session.MagnetCredits;
            panel.SelectOption(5);panel.ApplyButton.onClick.Invoke();panel.ApplyButton.onClick.Invoke();
            yield return CurrentGameplayChecks.Until(()=>settings.StartupReady,"Startup Apply handoff: "+scenario,30);
            Check(LabLocalization.Code=="ar"&&LabLocalization.HasSavedChoice&&!LabLocalization.IsLoading,"Apply has loaded and saved Arabic: "+scenario);
            Check(!LabLocalization.NeedsLanguageConfirmation,"Only completed Apply confirms startup selection: "+scenario);
            Check(!panel.IsOpen&&!settings.IsOpen&&!tour.IsRunning&&!guided.IsRunning&&!session.player.blocked,"Returning player continues without replaying onboarding: "+scenario);
            Check(cash==session.Cash&&sorted==session.SortedCount&&capacity==session.capacity&&search==session.SearchCredits&&magnet==session.MagnetCredits,"Language handoff preserves progress and supplies: "+scenario);
            settings.OpenSettings();panel.Show();yield return null;
            Check(panel.IsOpen&&panel.CloseButton.gameObject.activeSelf,"Manual language picker restores its close button");
            panel.Cancel();settings.Close();
        }
        static IEnumerator Wait(string code)
        {
            float until=Time.realtimeSinceStartup+20;while((!LabLocalization.Ready||LabLocalization.IsLoading||LabLocalization.Code!=code)&&Time.realtimeSinceStartup<until)yield return null;
            Check(LabLocalization.Ready&&LabLocalization.Code==code,"Loaded "+code+" actual="+LabLocalization.Code+" ready="+LabLocalization.Ready);yield return CurrentGameplayChecks.Frames();
        }
        public static IEnumerator Layout()
        {
            var session=UnityEngine.Object.FindFirstObjectByType<SortingSession>();while(!session.Initialized)yield return null;
            float until=Time.realtimeSinceStartup+25;while(!LabLocalization.Ready&&Time.realtimeSinceStartup<until)yield return null;
            LabLocalization.Select("en");yield return Wait("en");
            var settings=UnityEngine.Object.FindFirstObjectByType<SettingsTutorialPanel>();settings.OpenSettings();yield return new WaitForSecondsRealtime(.5f);
            var quality=settings.settingsContent.GetComponent<GraphicsQualityPanel>();
            Check(quality&&!settings.settingsContent.transform.Find("Graphics Quality"),"Graphics choices stay inline without an extra panel");
            string qualityKey=LabSorting.Player.LabDeviceQuality.PreferenceKey;
            bool hadQuality=PlayerPrefs.HasKey(qualityKey);int savedQuality=PlayerPrefs.GetInt(qualityKey);
            var previousQuality=LabSorting.Player.LabDeviceQuality.Choice;
            try
            {
                for(int i=0;i<4;i++)
                {
                    var choice=(LabSorting.Player.LabQuality)i;
                    var button=settings.settingsContent.transform.Find("Quality_"+choice).GetComponent<Button>();
                    Check(button.IsInteractable()&&button.gameObject.activeInHierarchy,"Inline quality button visible: "+choice);
                    var point=RectTransformUtility.WorldToScreenPoint(null,button.transform.position);
                    var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
                    Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"Quality button receives taps: "+choice);
                    button.onClick.Invoke();yield return null;
                    Check(LabSorting.Player.LabDeviceQuality.Choice==choice&&PlayerPrefs.GetInt(qualityKey)==i,"Quality applies and saves: "+choice);
                    Check(LabSorting.Player.LabDeviceQuality.Active==(i==0?LabSorting.Player.LabDeviceQuality.Recommended:choice),"Actual quality follows choice: "+choice);
                    Check(button.image.color.r>.9f&&button.image.color.g>.6f,"Selected quality is highlighted: "+choice);
                }
                settings.Close();settings.OpenSettings();yield return null;
                Check(LabSorting.Player.LabDeviceQuality.Choice==LabSorting.Player.LabQuality.High,"Quality survives settings reopen");
                foreach(string name in new[]{"PrivacyPolicy","RestorePurchases"})
                    Check(((RectTransform)settings.settingsContent.transform.Find(name)).rect.height>=44,"Footer retains a 44-unit tap target: "+name);
            }
            finally
            {
                LabSorting.Player.LabDeviceQuality.Select(previousQuality);
                if(hadQuality)PlayerPrefs.SetInt(qualityKey,savedQuality);else PlayerPrefs.DeleteKey(qualityKey);PlayerPrefs.Save();
            }
            var picker=settings.settingsContent.GetComponentInChildren<LanguageDropdown>(true);
            Check(picker.dropdown.interactable,"Settings dropdown is enabled");
            picker.dropdown.Show();yield return new WaitForSecondsRealtime(.3f);
            Check(settings.root.GetComponentsInChildren<Toggle>().Length>0,"Actual dropdown creates clickable language rows");
            var initialList=picker.dropdown.transform.Find("Dropdown List");
            var arabic=initialList.GetComponentsInChildren<Text>().Single(t=>t.text==ArabicSupport.ArabicFixer.Fix(LabLocalization.NativeNames[5],true,false));
            Canvas.ForceUpdateCanvases();
            Check(arabic.cachedTextGenerator.vertexCount>4,"Arabic dropdown option renders actual glyphs");
            var viewport=initialList.GetComponent<ScrollRect>().viewport;
            var arabicCorners=new Vector3[4];arabic.rectTransform.GetWorldCorners(arabicCorners);
            Check(viewport.rect.Contains(viewport.InverseTransformPoint(arabicCorners[0]))&&viewport.rect.Contains(viewport.InverseTransformPoint(arabicCorners[2])),"Arabic is fully visible without scrolling from English");
            SortingSmokeChecks.Capture(session,"Logs/Localization-dropdown.png");picker.dropdown.Hide();yield return new WaitForSecondsRealtime(.3f);
            picker.dropdown.Show();yield return new WaitForSecondsRealtime(.3f);
            var list=picker.dropdown.transform.Find("Dropdown List");
            Check(list,"Dropdown list exists");
            var scroll=list.GetComponent<ScrollRect>();scroll.verticalNormalizedPosition=0;
            yield return null;Canvas.ForceUpdateCanvases();
            var lastOption=list.GetComponentsInChildren<Toggle>().Last();
            Check(lastOption.GetComponentInChildren<Text>().text==LabLocalization.NativeNames[14],"Last language is reachable by scrolling");
            lastOption.isOn=true;yield return Wait("uk");
            Check(picker.dropdown.value==14,"Clicking a dropdown row applies its language");
            picker.dropdown.Hide();LabLocalization.Select("en");yield return Wait("en");yield return new WaitForSecondsRealtime(.3f);
            SortingSmokeChecks.Capture(session,"Logs/Localization-settings.png");
            var panel=settings.GetComponent<LabLanguagePanel>();panel.Show();yield return new WaitForSecondsRealtime(.3f);
            var arabicGrid=panel.Options[5].GetComponentInChildren<Text>();Canvas.ForceUpdateCanvases();
            Check(arabicGrid.cachedTextGenerator.vertexCount>4,"Arabic grid option renders actual glyphs");
            var canvas=settings.GetComponent<Canvas>();var scaler=canvas.GetComponent<CanvasScaler>();
            var camera=session.player.view;var mode=canvas.renderMode;var oldCamera=canvas.worldCamera;float plane=canvas.planeDistance,scale=canvas.scaleFactor;
            bool scalerEnabled=scaler.enabled;var target=camera.targetTexture;
            try
            {
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.01f;scaler.enabled=false;
                foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1600,720),new Vector2Int(1024,768)})
                {
                    var rt=new RenderTexture(size.x,size.y,24);camera.targetTexture=rt;
                    try
                    {
                        canvas.scaleFactor=Mathf.Min(size.x/scaler.referenceResolution.x,size.y/scaler.referenceResolution.y);
                        Canvas.ForceUpdateCanvases();yield return null;yield return new WaitForEndOfFrame();
                        Check(Mathf.Approximately(panel.Card.localScale.x,panel.Card.localScale.y),"No panel stretch "+size);
                        var frame=panel.Card.GetComponent<Image>();Check(frame.preserveAspect,"Panel artwork preserves aspect");
                        foreach(var button in panel.Options.Concat(new[]{panel.CloseButton,panel.ApplyButton}))
                        {
                            var rect=(RectTransform)button.transform;var corners=new Vector3[4];rect.GetWorldCorners(corners);
                            var a=RectTransformUtility.WorldToScreenPoint(camera,corners[0]);var b=RectTransformUtility.WorldToScreenPoint(camera,corners[2]);
                            Check(a.x>=0&&a.y>=0&&b.x<=size.x&&b.y<=size.y,"Button stays on screen "+button.name+" "+size);
                            var point=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));
                            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
                            Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"Button receives raycast "+button.name+" "+size);
                        }
                        camera.Render();var old=RenderTexture.active;RenderTexture.active=rt;var texture=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);
                        texture.ReadPixels(new Rect(0,0,size.x,size.y),0,0);texture.Apply();File.WriteAllBytes("Logs/Localization-layout-"+size.x+".png",texture.EncodeToPNG());UnityEngine.Object.Destroy(texture);RenderTexture.active=old;
                    }
                    finally{camera.targetTexture=target;UnityEngine.Object.Destroy(rt);}
                }
            }
            finally{canvas.renderMode=mode;canvas.worldCamera=oldCamera;canvas.planeDistance=plane;canvas.scaleFactor=scale;scaler.enabled=scalerEnabled;panel.Cancel();settings.Close();}
        }
        public static IEnumerator Run()
        {
            var session=UnityEngine.Object.FindFirstObjectByType<SortingSession>();while(!session.Initialized)yield return null;
            float until=Time.realtimeSinceStartup+30;while(!LabLocalization.Ready&&Time.realtimeSinceStartup<until)yield return null;
            Check(LabLocalization.Ready,"Localization initializes");
            var settings=UnityEngine.Object.FindFirstObjectByType<SettingsTutorialPanel>();var panel=settings.GetComponent<LabLanguagePanel>();
            var picker=settings.settingsContent.GetComponentInChildren<LanguageDropdown>(true);var saved=session.Capture();
            Check(panel&&picker,"Panel and existing dropdown installed");
            yield return CurrentGameplayChecks.Until(()=>settings.StartupReady&&!session.player.blocked,"Settings ready for player input",75);
            settings.OpenSettings();yield return new WaitForSecondsRealtime(.4f);
            Check(settings.IsOpen,"Settings opens");
            var originals=settings.settingsContent.GetComponentsInChildren<Text>(true).Select(t=>t.transform.localScale).ToArray();
            var probe=new GameObject("Localization Probe",typeof(RectTransform),typeof(Text));probe.transform.SetParent(settings.settingsContent.transform,false);
            var label=probe.GetComponent<Text>();label.font=settings.sensitivityLabel.font;label.fontSize=22;label.alignment=TextAnchor.MiddleLeft;label.rectTransform.sizeDelta=new Vector2(600,60);label.text="Collected Items 3 / 10";
            probe.AddComponent<LabLocalizedLabel>();label.color=Color.clear;
            try
            {
                Check(LocalizationSettings.AvailableLocales.Locales.Count==15,"Exactly 15 registered locales");
                Check(LabLocalization.ResolveStartupCode("ar",SystemLanguage.French)=="ar","Saved choice wins over device");
                Check(LabLocalization.ResolveStartupCode("invalid",SystemLanguage.Korean)=="ko","Invalid preference falls back to supported device");
                Check(LabLocalization.ResolveStartupCode("",SystemLanguage.Chinese)=="en","Unsupported device falls back to English");
                for(int i=0;i<LabLocalization.Codes.Length;i++)
                {
                    string code=LabLocalization.Codes[i];picker.dropdown.value=i;picker.dropdown.onValueChanged.Invoke(i);yield return Wait(code);
                    Check(PlayerPrefs.GetString(LabLocalization.PreferenceKey)==code,"Dropdown saves "+code);
                    Check(picker.dropdown.value==i,"Dropdown remains synchronized "+code);
                    Check(label.text.Contains("3 / 10"),"Dynamic counters survive "+code);
                    Check(label.font==LabLocalization.FontFor(code,settings.sensitivityLabel.font),"Font selection "+code);
                    if(code!="en")Check(LabLocalization.Text("SETTINGS")!="SETTINGS","Settings translated "+code);
                    Canvas.ForceUpdateCanvases();
                    foreach(var text in settings.settingsContent.GetComponentsInChildren<Text>().Concat(new[]{settings.title}).Where(t=>t.isActiveAndEnabled&&!string.IsNullOrWhiteSpace(t.text)))
                    {
                        var generation=text.GetGenerationSettings(text.rectTransform.rect.size);
                        generation.resizeTextForBestFit=false;generation.fontSize=text.resizeTextForBestFit?text.resizeTextMinSize:text.fontSize;
                        float height=text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text,generation)/text.pixelsPerUnit;
                        Check(height<=text.rectTransform.rect.height+2,"Settings text fits "+code+" "+text.name);
                        Check(text.cachedTextGenerator.vertexCount>0,"Settings text has visible glyph geometry "+code+" "+text.name+" text="+text.text);
                    }
                    if(code=="ar"||code=="de"||code=="ja")SortingSmokeChecks.Capture(session,"Logs/Localization-settings-"+code+".png");
                    Check(session.racks.Where(r=>r.label).All(r=>code=="en"||r.label.font==LabLocalization.FontFor(code,null)),"World label fonts "+code);
                    Check(session.racks.Where(r=>r.label).All(r=>RackLabelDepth.IsDepthTested(r.label)),"World label depth preserved "+code);
                    var table=LocalizationSettings.StringDatabase.GetTable("LabUI");
                    var face=LabLocalization.FontFor(code,settings.sensitivityLabel.font);
                    if(code!="en")foreach(char glyph in table.Values.Where(e=>!string.IsNullOrEmpty(e.LocalizedValue)).SelectMany(e=>e.LocalizedValue).Where(char.IsLetter).Distinct())
                        if(!face.HasCharacter(glyph))throw new Exception("Font missing "+code+" U+"+((int)glyph).ToString("X4"));
                    Check(true,"All translated letters covered by font "+code);
                    panel.Show();yield return null;Check(panel.IsOpen&&panel.Options.Length==15,"Language grid opens "+code);
                    Check(Mathf.Approximately(panel.Card.localScale.x,panel.Card.localScale.y),"Uniform panel scale "+code);
                    Check(((RectTransform)panel.CloseButton.transform).rect.width>=64,"Large close target");
                    if(code=="en"||code=="ar"||code=="ja"||code=="ko")SortingSmokeChecks.Capture(session,"Logs/Localization-panel-"+code+".png");
                    panel.SelectOption((i+1)%15);panel.CloseButton.onClick.Invoke();
                    Check(!panel.IsOpen&&LabLocalization.Code==code,"Cancel leaves language unchanged "+code);
                }
                panel.Show();panel.SelectOption(5);panel.ApplyButton.onClick.Invoke();yield return Wait("ar");
                Check(!panel.IsOpen&&picker.dropdown.value==5,"Apply updates dropdown and closes panel");
                Check(LabLocalization.Select("fr")&&LabLocalization.Select("ko")&&LabLocalization.Select("ar"),"Rapid choices all accepted");yield return Wait("ar");
                Check(LabLocalization.IsArabic,"Last choice wins during rapid switching");
                label.text="SETTINGS";yield return CurrentGameplayChecks.Frames();
                Check(label.text.Any(c=>c>='\uFE70'&&c<='\uFEFF'),"Arabic letters shaped for display: text="+label.text+" active="+label.gameObject.activeInHierarchy+" code="+LabLocalization.Code+" expected="+LabLocalization.Text("SETTINGS"));
                settings.Close();Check(!session.player.blocked,"Settings close releases player");
                Check(session.Cash==saved.cash&&session.carried.Count==saved.hand.Count,"Language changes preserve gameplay state");
                Check(LabLocalization.Select("es"),"Select persisted language for restart check");yield return Wait("es");
                File.WriteAllText("Logs/Localization-checks.txt","PASS: 15 languages, dropdown, apply/cancel, Arabic shaping, font glyphs, counters, rapid switching and unchanged gameplay state.");
            }
            finally{panel.Cancel();settings.Close();UnityEngine.Object.Destroy(probe);}
        }
    }
}
#endif
