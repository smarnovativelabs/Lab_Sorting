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
            var picker=settings.settingsContent.GetComponentInChildren<LanguageDropdown>(true);
            Check(picker.dropdown.interactable,"Settings dropdown is enabled");
            picker.dropdown.Show();yield return new WaitForSecondsRealtime(.3f);
            Check(settings.root.GetComponentsInChildren<Toggle>().Length>0,"Actual dropdown creates clickable language rows");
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
