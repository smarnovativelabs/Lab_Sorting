#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using LabSorting.Sorting;
using LabSorting.Services;
using LabSorting.UI;
namespace LabSorting.Prototype
{
    public static class FirstLaunchFlowChecks
    {
        const string Prefix="LabSorting.FlowTest.";
        static bool backedLanguage,hadLanguage;static string previousLanguage;
        static bool hadConfirmation;static int previousConfirmation;
        static void Check(bool ok,string text){if(!ok)throw new Exception("FIRST FLOW: "+text);Debug.Log("FIRST FLOW PASS: "+text);}
        public static void Cleanup(){foreach(string key in new[]{"Tour","TutorialDone","TutorialPage","GuidedDone","GuidedStep","GuidedToolPage","RackTurnShown.v1"})PlayerPrefs.DeleteKey(Prefix+key);if(backedLanguage){if(hadLanguage)PlayerPrefs.SetString(Services.LabLocalization.PreferenceKey,previousLanguage);else PlayerPrefs.DeleteKey(Services.LabLocalization.PreferenceKey);if(hadConfirmation)PlayerPrefs.SetInt(Services.LabLocalization.ConfirmationKey,previousConfirmation);else PlayerPrefs.DeleteKey(Services.LabLocalization.ConfirmationKey);backedLanguage=false;PlayerPrefs.Save();}}
        public static void Configure()
        {
            var tour=UnityEngine.Object.FindFirstObjectByType<FirstLaunchTour>();tour.autoPlay=true;tour.completionKey=Prefix+"Tour";
            tour.settings.promptForLanguage=true;
            tour.settings.autoTutorial=false;tour.settings.preferencesPrefix=Prefix;
            tour.GetComponent<GuidedTutorial>().preferencesPrefix=Prefix;
            typeof(FirstLaunchTour).GetField("tutorialAfterTour",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(tour,true);
        }
        public static void PrepareLanguage()
        {
            Cleanup();hadLanguage=PlayerPrefs.HasKey(Services.LabLocalization.PreferenceKey);
            previousLanguage=PlayerPrefs.GetString(Services.LabLocalization.PreferenceKey);backedLanguage=true;
            hadConfirmation=PlayerPrefs.HasKey(Services.LabLocalization.ConfirmationKey);previousConfirmation=PlayerPrefs.GetInt(Services.LabLocalization.ConfirmationKey);
            PlayerPrefs.DeleteKey(Services.LabLocalization.PreferenceKey);
            PlayerPrefs.DeleteKey(Services.LabLocalization.ConfirmationKey);
        }
        public static IEnumerator Run()
        {
            var tour=UnityEngine.Object.FindFirstObjectByType<FirstLaunchTour>();var s=tour.session;var g=tour.GetComponent<GuidedTutorial>();var sound=tour.GetComponent<LabSoundscape>();
            tour.SendMessage("OnApplicationFocus",true);sound.SendMessage("OnApplicationFocus",true);s.player.SendMessage("OnApplicationFocus",true);
            yield return CurrentGameplayChecks.Until(()=>tour.settings.GetComponent<LabLanguagePanel>()&&tour.settings.GetComponent<LabLanguagePanel>().IsStartupFlow,"First launch waits for language",30);
            var language=tour.settings.GetComponent<LabLanguagePanel>();
            Check(language.IsOpen&&!tour.IsRunning&&!g.IsRunning&&s.player.blocked,"Language precedes tour, tutorial and gameplay");
            Check(!tour.settings.root.activeSelf&&!tour.settings.IsOpen,"Full Settings stays hidden at startup");
            Check(Services.LabLocalization.Code==Services.LabLocalization.ResolveStartupCode("",Application.systemLanguage),"Device language or English is preselected");
            Check(!language.CloseButton.gameObject.activeSelf,"Startup waits for Apply rather than dismissing silently");
            SortingSmokeChecks.Capture(s,"Logs/Startup-language.png");
            language.SelectOption(5);language.ApplyButton.onClick.Invoke();
            yield return CurrentGameplayChecks.Until(()=>tour.settings.StartupReady,"Apply finishes loading before startup handoff",30);
            Check(Services.LabLocalization.Code=="ar"&&Services.LabLocalization.HasSavedChoice&&!language.IsOpen,"Arabic loaded and saved before tour begins");
            Check(!Services.LabLocalization.NeedsLanguageConfirmation,"First launch confirmation is saved only after successful Apply");
            float deadline=Time.realtimeSinceStartup+8;while(!tour.IsRunning&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(tour.IsRunning&&!g.IsRunning&&s.player.blocked,"Loading hands control to tour before tutorial");
            Check(tour.gameplayUI.alpha==0,"Gameplay panels hidden throughout environment introduction");
            yield return CheckTourLanguages(tour);
            var services=tour.GetComponent<ServicePresentation>();var internet=LabSorting.Services.LabServiceRoot.Instance.internet;
            internet.enabled=false;services.automaticConnectivity=true;
            var status=typeof(LabSorting.Services.InternetConnectivity).GetMethod("SetStatus",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            status.Invoke(internet,new object[]{LabSorting.Services.ConnectivityStatus.Offline});yield return null;
            float frozen=tour.Elapsed;yield return new WaitForSecondsRealtime(.3f);
            Check(services.offlineRoot.activeSelf&&s.player.NetworkBlocked&&Mathf.Approximately(frozen,tour.Elapsed),"Disconnect freezes tour behind mandatory connection gate");
            status.Invoke(internet,new object[]{LabSorting.Services.ConnectivityStatus.Online});
            yield return CurrentGameplayChecks.Until(()=>!services.offlineRoot.activeSelf&&!s.player.NetworkBlocked,"Reconnect UI releases network gate",3);
            Check(!services.offlineRoot.activeSelf&&tour.IsRunning&&s.player.blocked,"Reconnect preserves tour ownership of controls");
            tour.SendMessage("OnApplicationPause",true);sound.SendMessage("OnApplicationPause",true);s.SendMessage("OnApplicationPause",true);
            frozen=tour.Elapsed;yield return new WaitForSecondsRealtime(.25f);
            Check(Mathf.Approximately(frozen,tour.Elapsed)&&!sound.music.isPlaying,"Background freezes tour and pauses music");
            tour.SendMessage("OnApplicationPause",false);sound.SendMessage("OnApplicationPause",false);s.SendMessage("OnApplicationPause",false);
            int music=sound.music.GetInstanceID();float began=Time.realtimeSinceStartup;deadline=began+tour.duration+tour.handoffDuration+8;
            while(tour.IsRunning&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(!tour.IsRunning&&g.IsRunning&&!s.player.blocked,"Tour naturally hands control to tutorial without an extra gate");
            Check(sound.music.GetInstanceID()==music&&sound.music.isPlaying&&sound.music.volume>0&&sound.music.volume<=sound.musicVolume+.01f,"Same quiet music continues through tour handoff");
            Check(!GameObject.Find("Loading Scene Fade")&&!tour.overlay.activeSelf,"No stale fade overlay covers tutorial");
            var item=s.items.Where(i=>i.location==ItemLocation.Loose).OrderBy(i=>(i.transform.position-s.player.transform.position).sqrMagnitude).First();
            Check(s.TryPick(item),"Actual item pickup begins rack lesson");DG.Tweening.DOTween.CompleteAll();yield return new WaitForSecondsRealtime(.3f);
            Check(g.Current==GuidedTutorial.Step.Place,"Tutorial responds to real pickup");
            var rack=MatchingRackGuide.FindRack(s,item.definition);Check(rack&&s.TryPlace(rack),"Actual rack placement completes core sorting lesson");DG.Tweening.DOTween.CompleteAll();yield return new WaitForSecondsRealtime(.2f);
            int cash=s.Cash,search=s.SearchCredits,magnet=s.MagnetCredits,capacity=s.capacity;
            for(int page=0;page<3;page++)
            {
                yield return new WaitForSecondsRealtime(.25f);
                Check(g.Current==GuidedTutorial.Step.Tools&&g.ToolPage==page,"Tool explanation sequence "+page);
                s.SendMessage("OnApplicationPause",true);s.SendMessage("OnApplicationPause",false);g.Begin(false);
                Check(g.Current==GuidedTutorial.Step.Tools&&g.ToolPage==page,"Resume restores the same tool explanation");
                Canvas.ForceUpdateCanvases();yield return CurrentGameplayChecks.Until(()=>g.Mode==GuidedTutorial.HandMode.Tap&&g.hand.gameObject.activeSelf,"Tool explanation points at NEXT",3);Check(g.ToolModalActive&&s.player.TutorialBlocked&&!g.skipButton.gameObject.activeSelf,"Explanation blocks gameplay and hides SKIP"); var menusDuring=g.GetComponent<DesignerMenus>();menusDuring.OpenStore();Check(!menusDuring.IsOpen,"Store cannot interrupt tool explanation"); Check(g.group.transform.Find("ToolExplanationBlocker").GetComponent<UnityEngine.UI.Image>().raycastTarget,"Backdrop consumes other touches");
                var target=page==0?g.searchButton:page==1?g.magnetButton:g.capacityButton;var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,target.position)};UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);Check(hits.Count>0&&hits[0].gameObject.name=="ToolExplanationBlocker","Actual tool tap is intercepted by modal backdrop");pointer.position=RectTransformUtility.WorldToScreenPoint(null,g.gotItButton.transform.position);hits.Clear();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);Check(hits.Count>0&&hits[0].gameObject.transform.IsChildOf(g.gotItButton.transform),"NEXT remains touchable above the blocker"); Check(!g.GetComponent<TaskCardLayout>().card.gameObject.activeSelf,"Task card hidden during tutorial explanation");
                Check(s.Cash==cash&&s.SearchCredits==search&&s.MagnetCredits==magnet&&s.capacity==capacity,"Tool guidance never spends supplies");
                SortingSmokeChecks.Capture(s,"Logs/FirstFlow-Tool-"+page+".png");yield return new WaitForSecondsRealtime(.15f);g.GotIt();g.GotIt();g.gotItButton.onClick.Invoke();Check(page==2?g.Current==GuidedTutorial.Step.Done:g.ToolPage==page+1,"Rapid repeated NEXT advances only one explanation");
            }
            yield return new WaitForSecondsRealtime(5.2f);
            Check(!g.IsRunning&&g.Completed&&tour.Completed&&!s.player.blocked,"Tutorial ends with remembered completion and usable controls");
            Check(s.SortedCount==1&&DesignerCatalog.Complete(s),"Full flow preserves item count and actual sorted progress: "+DesignerCatalog.Describe(s)+", sorted "+s.SortedCount);
            Check(!tour.BeginTour(),"Returning player does not repeat completed tour");
            var menus=g.GetComponent<DesignerMenus>();Check(!menus.pauseRoot.GetComponentsInChildren<UnityEngine.UI.Text>(true).Any(t=>t.text.ToUpperInvariant().Contains("MAIN MENU")),"Pause has no main-menu navigation");
            SortingSmokeChecks.Capture(s,"Logs/FirstFlow-Gameplay.png");
        }
        public static IEnumerator StartSorting()
        {
            var tour = UnityEngine.Object.FindFirstObjectByType<FirstLaunchTour>();
            var session = tour.session;
            LabLanguagePanel language = null;
            yield return CurrentGameplayChecks.Until(() => (language = tour.settings.GetComponent<LabLanguagePanel>()) && language.IsStartupFlow && language.IsOpen,
                "Language selection opens after Main Menu", 60);
            yield return CaptureView("Language");
            language.ApplyButton.onClick.Invoke();
            yield return CurrentGameplayChecks.Until(() => tour.IsRunning, "Tour starts after Apply", 60);
            yield return CaptureView("Tour");
            var tutorial = tour.GetComponent<GuidedTutorial>();
            yield return CurrentGameplayChecks.Until(() => tutorial.IsRunning, "Tour hands control to tutorial", 90);
            yield return CaptureView("GuidedTutorial");
            tutorial.Skip();
            yield return CurrentGameplayChecks.Until(() => session.StartupReady && !session.player.blocked &&
                LabRackRoutes.For(session).Ready, "Gameplay and navigation ready after Skip", 90);

            var menus = tour.GetComponent<DesignerMenus>();
            var settings = tour.settings;
            var progress = tour.GetComponent<ItemsProgressPanel>();
            var supply = tour.GetComponent<SupplyPanel>();
            yield return CaptureView("Gameplay");
            menus.OpenPause();
            Check(menus.pauseRoot.activeSelf, "Pause opens");
            yield return CaptureView("Pause");
            menus.Settings();
            Check(settings.IsOpen, "Settings opens");
            yield return CaptureView("Settings");
            settings.OpenHowToPlay();
            while (settings.IsOpen && settings.ShowingTutorial)
            {
                yield return CaptureView("HowToPlay" + (settings.TutorialPage + 1));
                settings.Next();
            }
            menus.OpenStore();
            Check(menus.storeRoot.activeSelf, "Store opens");
            yield return CaptureView("Store");
            menus.Close();
            progress.Open();
            Check(progress.IsOpen, "Items panel opens");
            yield return CaptureView("Items");
            progress.Close();
            foreach (SupplyKind kind in new[] { SupplyKind.Search, SupplyKind.Magnet, SupplyKind.Slot })
            {
                supply.Open(kind);
                Check(supply.IsOpen, "Offer opens for " + kind);
                yield return CaptureView(kind.ToString());
                supply.Close();
            }
        }

        // Isolate conditional UI states for visual review, without making a purchase or submitting a rating.
        public static IEnumerator CapturePanelGallery()
        {
            var hud = UnityEngine.Object.FindFirstObjectByType<SortingHUD>();
            var session = hud.session;
            var settings = hud.GetComponent<SettingsTutorialPanel>();
            var ui = hud.GetComponent<ServicePresentation>();
            var commerce = LabServiceRoot.Instance.commerce;
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var supply = hud.GetComponent<SupplyPanel>();
            supply.Open(SupplyKind.Cash);
            yield return CaptureView("CashOffer");
            supply.Close();

            settings.OpenSettings();
            var dropdown = settings.settingsContent.GetComponentInChildren<UnityEngine.UI.Dropdown>();
            if (dropdown)
            {
                dropdown.Show();
                yield return CaptureView("LanguageOptions");
                dropdown.Hide();
            }
            var services = hud.GetComponent<ServicesPanel>();
            if (services)
            {
                services.Open();
                yield return CaptureView("Services");
                services.Close();
            }
            settings.Close();

            var internet = LabServiceRoot.Instance.internet;
            var status = typeof(InternetConnectivity).GetMethod("SetStatus", hidden);
            ui.automaticConnectivity = true;
            try
            {
                status.Invoke(internet, new object[] { ConnectivityStatus.Offline });
                yield return CurrentGameplayChecks.Until(() => ui.offlineRoot.activeSelf, "Offline panel opens", 8);
                yield return CaptureView("Offline");
            }
            finally
            {
                status.Invoke(internet, new object[] { ConnectivityStatus.Online });
                ui.automaticConnectivity = false;
            }
            yield return null;
            try
            {
                typeof(SupplyCommerce).GetMethod("BeginPurchase", hidden).Invoke(commerce, null);
                yield return CurrentGameplayChecks.Until(() => ui.loadingRoot.activeSelf, "Purchase loader visible", 8);
                yield return CaptureView("PurchaseLoading");
            }
            finally { typeof(SupplyCommerce).GetField("busy", hidden).SetValue(commerce, false); }
            yield return null;
            var review = hud.GetComponent<LabReviewPrompt>();
            review.root.SetActive(true);
            review.root.transform.SetAsLastSibling();
            try { yield return CaptureView("Review"); }
            finally { review.root.SetActive(false); }

            CommerceDebugPanel.Open(commerce, hud.progress.font);
            yield return CaptureView("CommerceDebug");
            commerce.GetComponent<CommerceDebugPanel>().Hide();

            var item = session.items.First(i => !i.definition.isRat && i.location == ItemLocation.Loose && !i.Moving);
            var tutorial = hud.GetComponent<GuidedTutorial>();
            tutorial.Begin(true);
            foreach (var step in new[] { GuidedTutorial.Step.Look, GuidedTutorial.Step.Pick, GuidedTutorial.Step.Place, GuidedTutorial.Step.Throw, GuidedTutorial.Step.Tools })
            {
                // Display each authored tutorial state, including steps the player can skip.
                if (step == GuidedTutorial.Step.Place)
                {
                    Check(session.TryPick(item), "Pick an item for the placement lesson");
                    item.CompleteMotion();
                }
                tutorial.SendMessage("Enter", step);
                if (step != GuidedTutorial.Step.Tools) yield return CaptureView("Tutorial" + step);
            }
            for (int page = 0; page < 3; page++)
            {
                yield return CaptureView("Tool" + page);
                tutorial.GotIt();
            }
            tutorial.Skip();


            Check(session.Active == item, "Selected item remains in hand after tutorial");
            item.CompleteMotion();
            var collected = hud.inventoryPanel.GetComponent<CollectedDropdown>();
            if (!collected.Expanded) collected.toggle.onClick.Invoke();
            yield return CaptureView("Inventory");
            if (collected.Expanded) collected.toggle.onClick.Invoke();
            var rack = session.racks.First(r => r.name == "Rack 27" && r.CanAccept(item.definition));
            session.player.character.Motor.SetPosition(rack.transform.position - rack.transform.forward * 2.05f + Vector3.up * .03f);
            yield return null;
            session.player.look.SnapToDirection(rack.transform.position + Vector3.up * 1.65f - session.player.view.transform.position);
            var guide = hud.GetComponent<MatchingRackGuide>();
            yield return CurrentGameplayChecks.Until(() => guide.MarkerRack == rack && guide.MarkerVisible && guide.MarkerIsPin,
                "Low-roof rack receives its location pin", 8);
            yield return CaptureView("LowRoofRack");
            Check(session.TryPlace(rack), "Low-roof rack accepts its item");
            item.CompleteMotion();
            // Stage the returning-player notification with a real partial inventory.
            var welcome = hud.GetComponent<WelcomeBackSummary>();
            typeof(WelcomeBackSummary).GetField("pending", hidden).SetValue(welcome, true);
            welcome.SendMessage("OnApplicationFocus", true);
            yield return CurrentGameplayChecks.Until(() => welcome.Shown, "Welcome back summary appears", 15);
            yield return CaptureView("WelcomeBack");
        }

        public static IEnumerator CaptureView(string name) => CaptureGameView(name,"Logs/MainGameplayVerification/Views");

        public static IEnumerator CaptureGameView(string name,string directory)
        {
            yield return new WaitForSecondsRealtime(.5f);
            System.IO.Directory.CreateDirectory(directory);
            // Read the composited Game View. ScreenCapture also services the small Camera
            // preview in the Inspector, which can have a different render-target size.
            var type = typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.GameView");
            var view = UnityEditor.EditorWindow.GetWindow(type);
            view.Focus();
            var field = type.GetField("m_RenderTexture", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            RenderTexture frame = null;
            float deadline = Time.realtimeSinceStartup + 10f;
            do
            {
                view.Repaint();
                yield return null;
                frame = field?.GetValue(view) as RenderTexture;
                if (frame && frame.IsCreated() && frame.width == Screen.width && frame.height == Screen.height) break;
            } while (Time.realtimeSinceStartup < deadline);
            if (!frame || !frame.IsCreated() || frame.width != Screen.width || frame.height != Screen.height)
                throw new Exception("Missing full-size Game View for " + name);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(frame.width, frame.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = frame;
                pixels.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0);
                if (SystemInfo.graphicsUVStartsAtTop)
                {
                    var rows = pixels.GetPixels32();
                    var buffer = new Color32[frame.width];
                    for (int row = 0; row < frame.height / 2; row++)
                    {
                        int top = row * frame.width;
                        int bottom = (frame.height - row - 1) * frame.width;
                        Array.Copy(rows, top, buffer, 0, buffer.Length);
                        Array.Copy(rows, bottom, rows, top, buffer.Length);
                        Array.Copy(buffer, 0, rows, bottom, buffer.Length);
                    }
                    pixels.SetPixels32(rows);
                }
                pixels.Apply();
                System.IO.File.WriteAllBytes(directory + "/" + name + ".png", pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.Destroy(pixels);
            }
        }

        public static IEnumerator FinishLab()
        {
            var guide = UnityEngine.Object.FindFirstObjectByType<MatchingRackGuide>();
            var session = guide.session;
            var panel = UnityEngine.Object.FindFirstObjectByType<LabCompletionPanel>();
            Check(!session.persistence && session.SortedCount == 0, "Fresh lab ready for sorting");
            panel.autoShow = true;
            bool inspectedArrow = false;
            int placements = 0;
            foreach (var group in session.items.Where(item => item.location == ItemLocation.Loose).GroupBy(item => item.definition).ToArray())
            {
                var rack = session.racks.FirstOrDefault(r => r.Type == group.Key && r.CanAccept(group.Key)) ?? session.racks.First(r => r.CanAccept(group.Key));
                foreach (var item in group)
                {
                    if (item.Moving) yield return CurrentGameplayChecks.Until(() => !item.Moving, "Loose item settles", 12);
                    if (!session.TryPick(item)) throw new Exception("Pickup failed for " + item.id + ": " + session.Message);
                    item.CompleteMotion();
                    if (!inspectedArrow && !item.definition.isRat)
                    {
                        rack = MatchingRackGuide.FindRack(session, item.definition) ?? rack;
                        var feet = rack.transform.position - rack.transform.forward * 2.85f + Vector3.up * .03f;
                        session.player.character.Motor.SetPosition(feet);
                        yield return new WaitForSecondsRealtime(.3f);
                        session.player.look.SnapToDirection(rack.transform.position + Vector3.up * 1.65f - session.player.view.transform.position);
                        var host = guide.label.transform.parent;
                        yield return CurrentGameplayChecks.Until(() => guide.MarkerVisible && guide.MarkerIsPin &&
                            guide.MarkerRack == rack && host.Find("Animated rack arrow"), "Main scene supplies the pin and arrow", 6);
                        var arrow = host.Find("Animated rack arrow").GetComponent<TutorialRackArrow>();
                        Canvas.ForceUpdateCanvases();
                        Check(arrow.enabled && !arrow.raycastTarget && arrow.rectTransform.rect.width > 92, "Large arrow is visible and passes touches through");
                        var uiCamera = arrow.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : arrow.canvas.worldCamera;
                        float minGap = float.PositiveInfinity, maxGap = 0;
                        float until = Time.unscaledTime + 1.4f;
                        do
                        {
                            yield return null;
                            Vector2 tip = RectTransformUtility.WorldToScreenPoint(uiCamera, arrow.rectTransform.position);
                            var pin = guide.MarkerScreenRect;
                            if (!arrow.enabled || !guide.MarkerIsPin || Mathf.Abs(tip.x - pin.center.x) >= 1 || tip.y <= pin.yMax)
                                throw new Exception("Main gameplay arrow lost alignment with its rack pin");
                            float gap = tip.y - pin.yMax;
                            minGap = Mathf.Min(minGap, gap);
                            maxGap = Mathf.Max(maxGap, gap);
                        } while (Time.unscaledTime < until);
                        Check(maxGap - minGap > 2, "The arrow moves vertically above the stationary pin");
                        yield return CaptureView("RackArrow");
                        inspectedArrow = true;
                    }
                    if (!session.TryPlace(rack)) throw new Exception("Placement failed for " + item.id + ": " + session.Message);
                    // Advance repeated flights to their callbacks; let the final landing run in real time.
                    if (session.SortedCount != session.items.Length) item.CompleteMotion();
                    if (++placements % 10 == 0) yield return null;
                }
                Check(rack.IsFull, "Full rack for " + group.Key.displayName);
            }
            Check(inspectedArrow && session.SortedCount == session.items.Length && session.carried.Count == 0,
                "All " + session.items.Length + " scene items sorted using pickup and placement");
            yield return CurrentGameplayChecks.Until(() => panel.IsOpen, "Final landing opens the lab completion panel", 90);
            Check(session.player.blocked && !guide.MarkerVisible && !guide.OutlinedRack &&
                !guide.label.transform.parent.Find("Animated rack arrow").GetComponent<TutorialRackArrow>().enabled,
                "Completed lab releases guidance and the summary owns input");
            yield return CaptureView("CompletedLab");
            panel.ContinueExploring();
            Check(!session.player.blocked && !panel.IsOpen && session.CompletionAcknowledged, "Keep Exploring returns control after completion");
            panel.OpenReplayConfirmation();
            Check(panel.ConfirmingReplay, "Replay requires confirmation");
            yield return CaptureView("Replay");
        }

        static IEnumerator CheckTourLanguages(FirstLaunchTour tour)
        {
            // Test the real tour labels, including the heading omitted from the original catalog.
            yield return new WaitForSecondsRealtime(.7f);
            tour.SendMessage("OnApplicationPause",true);
            var title=tour.overlay.transform.Find("SafeArea/Title").GetComponent<UnityEngine.UI.Text>();
            var skip=tour.overlay.transform.Find("SafeArea/Skip").GetComponentInChildren<UnityEngine.UI.Text>();
            try
            {
                foreach(string code in Services.LabLocalization.Codes)
                {
                    Check(Services.LabLocalization.Select(code),"Tour accepts language "+code);
                    yield return CurrentGameplayChecks.Until(()=>Services.LabLocalization.Code==code&&!Services.LabLocalization.IsLoading,"Tour language loads "+code,20);
                    yield return null;yield return null;Canvas.ForceUpdateCanvases();
                    foreach(var pair in new[]{(title,"LAB SORTING"),(skip,"SKIP")})
                    {
                        string expected=Services.LabLocalization.Text(pair.Item2);
                        Check(code=="en"||expected!=pair.Item2,"Tour translation exists "+code+" "+pair.Item2);
                        if(code=="ar")expected=Services.LabArabic.Shape(expected);
                        Check(pair.Item1.text==expected,"Real tour label updates "+code+" "+pair.Item2);
                        Check(pair.Item1.cachedTextGenerator.vertexCount>4,"Tour label renders glyphs "+code+" "+pair.Item2);
                        int points=pair.Item1.resizeTextForBestFit?pair.Item1.cachedTextGenerator.fontSizeUsedForBestFit:pair.Item1.fontSize;
                        Check(TextFit.Width(pair.Item1,pair.Item1.text,points)<=pair.Item1.rectTransform.rect.width+1,"Tour text fits horizontally "+code+" "+pair.Item2);
                    }
                    if(code=="uk"||code=="ar")
                    {
                        var canvas=tour.overlay.GetComponent<Canvas>();var mode=canvas.renderMode;var camera=canvas.worldCamera;float plane=canvas.planeDistance;
                        try{canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=tour.session.player.view;canvas.planeDistance=canvas.worldCamera.nearClipPlane+.01f;SortingSmokeChecks.Capture(tour.session,"Logs/Tour-heading-"+code+".png");}
                        finally{canvas.renderMode=mode;canvas.worldCamera=camera;canvas.planeDistance=plane;}
                    }
                }
            }
            finally{tour.SendMessage("OnApplicationPause",false);}
            Services.LabLocalization.Select("ar");
            yield return CurrentGameplayChecks.Until(()=>Services.LabLocalization.Code=="ar"&&!Services.LabLocalization.IsLoading,"Restore tutorial language",20);
        }
    }
}
#endif
