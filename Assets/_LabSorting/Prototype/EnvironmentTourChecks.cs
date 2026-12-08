#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using LabSorting.UI;
using LabSorting.Sorting;
namespace LabSorting.Prototype
{
    public static class EnvironmentTourChecks
    {
        static void Check(bool ok,string text){if(!ok)throw new Exception("TOUR: "+text);Debug.Log("TOUR PASS: "+text);}
        public static IEnumerator Run()
        {
            var tour=UnityEngine.Object.FindFirstObjectByType<FirstLaunchTour>();var s=tour.session;var guided=tour.GetComponent<GuidedTutorial>();int cash=s.Cash;var playerPosition=s.player.transform.position;int count=s.items.Length;
            try
            {
                // Regression: even a boot that exceeded the loading target must still show the tour.
                typeof(LoadingSceneFade).GetField("began",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).SetValue(null,Time.realtimeSinceStartupAsDouble-10);
                float readyDeadline=Time.realtimeSinceStartup+45;
                while(!tour.IsRunning&&Time.realtimeSinceStartup<readyDeadline)yield return null;
                cash=s.Cash; // Fresh-session economy is assigned during staged initialization.
                Check(tour.IsRunning&&s.player.blocked&&!guided.IsRunning,"First launch automatically starts before tutorial and blocks input");
                Check(tour.brain.enabled&&tour.tourCamera.gameObject.activeSelf&&tour.gameplayUI.alpha==0,"Cinemachine owns camera and gameplay HUD hidden");
                tour.SendMessage("OnApplicationFocus",true);s.player.SetNetworkBlocked(false);var initial=s.player.view.transform.position;yield return new WaitForSecondsRealtime(.7f);Check(Vector3.Distance(initial,s.player.view.transform.position)>.01f,"Live camera advances through the tour");
                // The character's first physics tick resolves its existing spawn overlap with the rack.
                // Measure tour drift after that normal startup correction, not before any physics has run.
                playerPosition=s.player.transform.position;
                tour.SendMessage("OnApplicationPause",true);float elapsed=tour.Elapsed;yield return new WaitForSecondsRealtime(.25f);Check(Mathf.Approximately(elapsed,tour.Elapsed),"Background freezes tour time");tour.SendMessage("OnApplicationPause",false);
                int itemLayer=LayerMask.NameToLayer("SortingItem");int mask=~(1<<itemLayer);Physics.SyncTransforms();
                for(float time=0;time<tour.duration+tour.handoffDuration;time+=.05f)
                {
                    tour.SamplePose(time,out var p,out var q);
                    var hit=Physics.OverlapSphere(p,.14f,mask,QueryTriggerInteraction.Ignore).FirstOrDefault(c=>!c.transform.IsChildOf(s.player.transform));
                    Check(!hit,"Camera clearance at "+time.ToString("F2")+(hit?" hit "+hit.name:""));
                }
                for(int i=0;i<4;i++)
                {
                    float target=i*tour.duration/3+.6f;
                    while(tour.IsRunning&&tour.Elapsed<target)yield return null;
                    if(tour.IsRunning)Capture(tour,"Logs/EnvironmentTour-"+i+".png");
                }
                float deadline=Time.realtimeSinceStartup+20;while(tour.IsRunning&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(!tour.IsRunning&&tour.Completed&&!s.player.blocked,"Natural completion persists once and releases control");
                Check(!tour.brain.enabled&&!tour.tourCamera.gameObject.activeSelf&&s.player.look.enabled,"Cinemachine releases camera to original look rig");
                Check(guided.IsRunning,"Gameplay tutorial begins after tour");
                Check(s.player.view.cullingMask!=0,"World camera is visible after startup and tour");
                yield return null;ScreenCapture.CaptureScreenshot("Logs/TutorialHeadingCentered.png");
                yield return new WaitForSecondsRealtime(.5f);guided.Skip();
                Check(!tour.BeginTour(),"Completed tour does not restart");
                Check(Vector3.Distance(s.player.transform.position,playerPosition)<.1f&&s.Cash==cash&&s.items.Length==count,"Tour leaves player position, wallet and all "+count+" items intact: position "+playerPosition+" -> "+s.player.transform.position+", cash "+cash+" -> "+s.Cash+", items "+count+" -> "+s.items.Length);
                PlayerPrefs.DeleteKey(tour.completionKey);Check(tour.BeginTour(),"Fresh preference allows test skip");yield return new WaitForSecondsRealtime(.3f);
                tour.overlay.transform.Find("SafeArea/Skip").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();tour.Skip();
                while(tour.brain.enabled)yield return null;
                Check(tour.IsRunning&&s.player.blocked&&tour.curtain.alpha>.9f,"Camera switches behind black curtain while input remains blocked");
                deadline=Time.realtimeSinceStartup+10;
                while(tour.IsRunning&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(tour.Completed&&!tour.IsRunning&&!s.player.blocked&&!tour.overlay.activeSelf,"Repeated skip is safe and persists completion");
                PlayerPrefs.DeleteKey(tour.completionKey);Check(tour.BeginTour(),"Interruption fixture starts");tour.enabled=false;
                Check(!tour.Completed&&!tour.IsRunning&&!s.player.blocked&&s.player.look.enabled,"Interrupted component restores control without marking completion");tour.enabled=true;
                s.player.SetBlocked(true);Check(!tour.BeginTour()&&s.player.blocked,"Existing modal input block is preserved");s.player.SetBlocked(false);
            }
            finally{tour.enabled=false;PlayerPrefs.DeleteKey("LabSorting.TestTour.Done");PlayerPrefs.DeleteKey("LabSorting.TestTour.GuidedDone");PlayerPrefs.DeleteKey("LabSorting.TestTour.GuidedStep");PlayerPrefs.Save();}
        }
        static void Capture(FirstLaunchTour tour,string path)
        {
            var canvas=tour.overlay.GetComponent<Canvas>();var mode=canvas.renderMode;var camera=canvas.worldCamera;float plane=canvas.planeDistance;
            try{canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=tour.session.player.view;canvas.planeDistance=tour.session.player.view.nearClipPlane+.02f;SortingSmokeChecks.Capture(tour.session,path);}
            finally{canvas.renderMode=mode;canvas.worldCamera=camera;canvas.planeDistance=plane;}
        }
    }
}
#endif

#if UNITY_EDITOR
namespace LabSorting.Prototype
{
    public static class VisibleStartupChecks
    {
        static SortingSession.Snapshot saved;
        static string pendingId,movedId,placedId;
        static void Check(bool ok,string message){if(!ok)throw new Exception("VISIBLE STARTUP: "+message);Debug.Log("VISIBLE STARTUP PASS: "+message);}
        public static IEnumerator Progress(int run)
        {
            var s=UnityEngine.Object.FindFirstObjectByType<SortingSession>();
            Check(s.Initialized&&s.StartupReady,"Complete logical catalog before reveal");
            Check(s.PendingStartupItems>0&&!s.StartupFullyReady,"Loading releases with distant items still pending");
            var before=s.Capture();
            Check(before.items.Count==s.items.Length,"Saving includes every pending item");
            if(run==0)
            {
                var pending=s.items.First(i=>!i.StartupInitialized&&i.location==ItemLocation.Loose&&!i.Moving&&!i.definition.isRat);
                pendingId=pending.id;
                Check(s.TryPick(pending),"A pending item can be picked immediately after early control release: "+s.Message);
                pending.CompleteMotion();
                Check(pending.StartupInitialized&&s.Active==pending&&!pending.visual.forceRenderingOff,"On-demand initialization reveals the carried item");
                var placed=s.items.First(i=>i!=pending&&i.definition==pending.definition&&i.location==ItemLocation.Loose);
                Check(s.TryPick(placed),"Second item can be picked during background setup");placed.CompleteMotion();
                var rack=s.racks.First(r=>r.CanAccept(placed.definition));
                Check(s.TryPlace(rack),"Placement works during background setup");placed.CompleteMotion();placedId=placed.id;
                var fixture=s.Capture();fixture.cash=4321;fixture.capacity=20;
                Check(s.Restore(fixture),"Wallet, capacity and inventory fixture restored");
                // Stabilize the same legacy floating-item migration that disk loading uses.
                Check(s.RestoreLoadedLayout(s.Capture()),"Existing progress migrations remain valid");
                var moved=s.items.First(i=>!i.StartupInitialized&&i.location==ItemLocation.Loose&&!i.definition.isRat);
                movedId=moved.id;moved.Snap(moved.transform.position,moved.transform.rotation);
                Check(!moved.StartupInitialized,"Logical pose updates do not force distant visual setup");
                saved=s.Capture();s.Save();
                Check(s.PendingStartupItems>0&&s.FlushSaves(),"Complete save is durable before background setup finishes");
                var disk=JsonUtility.FromJson<SortingSession.Snapshot>(System.IO.File.ReadAllText(s.SavePath));
                Check(disk.items.Count==saved.items.Count&&disk.hand.SequenceEqual(saved.hand)&&disk.rewarded.SequenceEqual(saved.rewarded),"Partial-background save preserves full catalog and reward ledger");
                yield break;
            }
            Check(s.LoadedAtStartup&&s.Cash==4321&&s.capacity==20,"Existing wallet and upgrade survive restart");
            Check(s.Active&&s.Active.id==pendingId&&s.Active.StartupInitialized,"Saved active inventory is ready before reveal");
            var actual=s.Capture();var lookup=actual.items.ToDictionary(e=>e.id);
            Check(actual.hand.SequenceEqual(saved.hand)&&actual.rewarded.SequenceEqual(saved.rewarded)&&actual.completedRacks.SequenceEqual(saved.completedRacks),"Hand order, rewards and rack history survive restart");
            foreach(var e in saved.items)
            {
                if(!lookup.TryGetValue(e.id,out var restored)||restored.location!=e.location||restored.rack!=e.rack||restored.slot!=e.slot)throw new Exception("Saved ownership changed: "+e.id);
            }
            Check(true,"Every saved item retains its location, rack and slot");
            Check(lookup[placedId].location==ItemLocation.Rack,"Placed item remains in its rack");
            var expectedMoved=saved.items.First(e=>e.id==movedId);
            Check(Vector3.Distance(lookup[movedId].position,expectedMoved.position)<.02f,"Pending loose item keeps its saved position");
            var savedTour=UnityEngine.Object.FindFirstObjectByType<FirstLaunchTour>();
            float tourDeadline=Time.realtimeSinceStartup+30;
            while(!savedTour.IsRunning&&Time.realtimeSinceStartup<tourDeadline)yield return null;
            Check(savedTour.IsRunning,"An existing save does not suppress an unseen intro");
            savedTour.SendMessage("OnApplicationFocus",true);s.player.SetNetworkBlocked(false);
            savedTour.Skip();savedTour.Skip();tourDeadline=Time.realtimeSinceStartup+15;
            while(savedTour.IsRunning&&Time.realtimeSinceStartup<tourDeadline)yield return null;
            Check(savedTour.Completed&&!savedTour.IsRunning&&!s.player.blocked&&s.player.view.cullingMask!=0,"Saved-progress intro Skip restores controls and world camera");
            Check(s.Active&&s.Active.id==pendingId&&s.Cash==4321,"Skipping the loaded intro retains selected inventory and wallet");
            int pendingBefore=s.PendingStartupItems;
            var hidden=s.items.First(i=>!i.StartupInitialized&&i.location==ItemLocation.Loose);
            var camera=s.player.view;var position=camera.transform.position;var rotation=camera.transform.rotation;
            camera.transform.position=hidden.visual.bounds.center+Vector3.up*2-Vector3.forward*2;
            camera.transform.LookAt(hidden.visual.bounds.center);
            s.PrepareVisibleStartupItems(camera);
            Check(hidden.StartupInitialized&&s.PendingStartupItems<pendingBefore,"A fast turn/teleport prepares newly visible items before drawing");
            camera.transform.SetPositionAndRotation(position,rotation);
            float deadline=Time.realtimeSinceStartup+90;
            while(!s.StartupFullyReady&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(s.StartupFullyReady&&s.PendingStartupItems==0&&s.items.All(i=>i.StartupInitialized),"Background preparation finishes independently of the intro");
            var after=s.Capture();
            Check(after.cash==actual.cash&&after.capacity==actual.capacity&&after.hand.SequenceEqual(actual.hand)&&after.rewarded.SequenceEqual(actual.rewarded),"Background setup cannot reset saved progression");
            s.Save();Check(s.FlushSaves(),"Saving still works after full preparation");
            Debug.Log($"VISIBLE STARTUP TIMING initial={s.InitialStartupItems}/{s.items.Length} startup_ms={s.StartupMilliseconds:F0} background_ms={s.BackgroundStartupMilliseconds:F0}");
        }
        public static IEnumerator EarlySkip()
        {
            var tour=UnityEngine.Object.FindFirstObjectByType<FirstLaunchTour>();var s=tour.session;
            float deadline=Time.realtimeSinceStartup+60;
            while(!tour.IsRunning&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(tour.IsRunning&&s.StartupReady,"First-launch intro starts after visible-area readiness");
            tour.SendMessage("OnApplicationFocus",true);s.player.SetNetworkBlocked(false);
            int pending=s.PendingStartupItems;
            // Independently sample the actual spline more densely than the startup classification.
            var camera=s.player.view;var p=camera.transform.position;var q=camera.transform.rotation;
            for(float t=0;t<tour.duration;t+=.04f)
            {
                tour.SamplePose(t,out var position,out var rotation);camera.transform.SetPositionAndRotation(position,rotation);
                var planes=GeometryUtility.CalculateFrustumPlanes(camera);
                foreach(var item in s.items)if(item.visual&&GeometryUtility.TestPlanesAABB(planes,item.visual.bounds))
                    if(!item.StartupInitialized)throw new Exception("Unprepared intro item "+item.id+" at "+t);
            }
            Check(true,"Dense sampling of the actual intro route finds no unprepared visible items");
            camera.transform.SetPositionAndRotation(p,q);
            tour.Skip();tour.Skip();deadline=Time.realtimeSinceStartup+15;
            while(tour.IsRunning&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(!tour.IsRunning&&tour.Completed&&!s.player.StartupBlocked&&!s.player.blocked,"Immediate repeated Skip releases controls safely");
            var guided=tour.GetComponent<GuidedTutorial>();if(guided&&guided.IsRunning)guided.Skip();
            var itemToPick=s.items.First(i=>i.location==ItemLocation.Loose&&!i.definition.isRat);
            Check(s.TryPick(itemToPick),"Pickup works immediately after Skip");itemToPick.CompleteMotion();
            deadline=Time.realtimeSinceStartup+90;
            while(!s.StartupFullyReady&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(s.StartupFullyReady&&s.Active==itemToPick,"Background work finishes after Skip without replacing inventory");
            Debug.Log($"VISIBLE STARTUP EARLY SKIP pending_at_intro={pending}; initial={s.InitialStartupItems}/{s.items.Length}");
        }
    }
}
#endif
