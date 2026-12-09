#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using LabSorting.Sorting;
using LabSorting.UI;
using IAmJanitor.Rendering.Highlighting;
namespace LabSorting.Prototype
{
    public static class RackGuidanceChecks
    {
        const string Folder="Logs/RackPinReview";
        static void Check(bool ok,string text){File.AppendAllText(Folder+"/checks.txt",(ok?"PASS ":"FAIL ")+text+"\n");if(!ok)throw new Exception("RACK PIN: "+text);}
        static void Count(SortRack rack,int count)=>typeof(SortRack).GetField("<Count>k__BackingField",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(rack,count);
        static IEnumerator Wait(){yield return new WaitForSecondsRealtime(.55f);yield return new WaitForEndOfFrame();}
        static IEnumerator Capture(string name){yield return new WaitForEndOfFrame();ShotGate.Capture(Folder+"/"+name+".png");yield return new WaitForSecondsRealtime(.15f);}
        static IEnumerator LookAway(SortingSession s)
        {
            s.player.look.SnapToDirection(Vector3.up+Vector3.forward*.1f);yield return Wait();s.RefreshTarget();
        }
        static IEnumerator Aim(SortingSession s,SortRack rack,float distance=2.4f)
        {
            var p=rack.transform.position-rack.transform.forward*distance;p.y=rack.transform.position.y+.03f;s.player.character.Motor.SetPosition(p);
            yield return new WaitForSecondsRealtime(.2f);
            for(int n=0;n<4;n++){s.player.look.SnapToDirection(rack.transform.position+Vector3.up*1.05f-s.player.view.transform.position);yield return null;}
            s.RefreshTarget();yield return Wait();
        }
        static void Presentation(MatchingRackGuide guide,SortingSession s,string label)
        {
            Check(!guide.label.gameObject.activeSelf&&guide.label.text.Length==0,label+": no caption");
            Check(guide.MarkerVisible,label+": marker visible");
            var rect=guide.MarkerScreenRect;
            Check(rect.width>0&&rect.height>0&&Screen.safeArea.Contains(rect.min)&&Screen.safeArea.Contains(rect.max),label+": marker inside screen");
            var carry=s.hand.GetComponent<LabSorting.Player.CarryPresentation>();
            Check(!rect.Overlaps(carry.HeldScreenRect),label+": held item unobstructed");
            if(guide.MarkerIsPin)
            {
                var pin=UnityEngine.Object.FindFirstObjectByType<RackLocationPin>();
                var mesh=pin&&pin.canvasRenderer?pin.canvasRenderer.GetMesh():null;
                Check(mesh&&mesh.vertexCount>0,label+": pin has rendered mesh");
                var screen=s.player.view.WorldToScreenPoint(guide.MarkerWorldPoint);
                Check(Vector2.Distance(new Vector2(rect.center.x,rect.yMin),screen)<2,label+": pin tip anchored to rack world point");
            }
        }
        // The pin's rack (and only that rack) gets a contrasting rim that stays visible through walls.
        static void Outlined(MatchingRackGuide guide,SortRack rack,string label)
        {
            if(!rack){Check(!guide.OutlinedRack,label+": no rack outline");return;}
            var highlight=rack.GetComponent<ObjectHighlight>();
            // Static batching must not leave the rim on the scene's combined mesh (drawn at the world origin).
            var body=rack.GetComponentsInChildren<MeshRenderer>(true).First(rack.IsFrameRenderer);
            var effects=rack.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.StartsWith("__QuickOutline")).ToArray();
            var rims=effects.Where(r=>r.name!="__QuickOutlineContrast").ToArray();
            Check(effects.Where(r=>r.name=="__QuickOutlineContrast").All(r=>!r.enabled),label+": dark border is depth-tested and disabled for through-wall guidance");
            Check(rims.Length>0&&rims.All(r=>r.enabled&&Vector3.Distance(r.bounds.center,body.bounds.center)<.25f&&r.sharedMaterials.Length<=2),label+": outline drawn on the rack body mesh ("+body.bounds.center+" vs "+string.Join(";",rims.Select(r=>r.name+" en="+r.enabled+" "+r.bounds.center+" m="+r.sharedMaterials.Length))+")");
            Check(guide.OutlinedRack==rack&&highlight&&highlight.IsThroughWallHighlighted,label+": guided rack has through-wall outline");
            Check(UnityEngine.Object.FindObjectsByType<ObjectHighlight>(FindObjectsSortMode.None).Count(h=>h.IsHighlighted)==1,label+": exactly one rack outlined");
            Check(rack.contents.All(i=>!i||!i.GetComponentsInChildren<Renderer>(true).Any(r=>r.name.StartsWith("__QuickOutline"))),label+": rack contents not outlined");
        }
        public static IEnumerator Run()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
            Directory.CreateDirectory(Folder);File.WriteAllText(Folder+"/checks.txt","");
            var s=UnityEngine.Object.FindFirstObjectByType<SortingSession>();
            yield return CurrentGameplayChecks.Until(()=>s.StartupFullyReady && !s.player.blocked,"Gameplay and item batches ready",60);
            var saved=s.Capture();var all=s.racks;bool persistence=s.persistence;s.persistence=false;
            var gates=UnityEngine.Object.FindObjectsByType<ServicePresentation>(FindObjectsSortMode.None);var gateStates=gates.Select(g=>g.enabled).ToArray();foreach(var gate in gates)gate.enabled=false;
            var sizes=UnityEngine.Object.FindFirstObjectByType<ControlSizes>();float size=sizes.ActionScale;
            var safe=UnityEngine.Object.FindFirstObjectByType<SortingHUD>().GetComponentInChildren<SafeAreaPanel>();bool safeEnabled=safe.enabled;
            GameObject obstacle=null,unreachable=null;
            try
            {
                s.player.SetNetworkBlocked(false);s.player.SetTutorialBlocked(false);s.player.SetBlocked(false);s.player.SetPickTutorialLocked(false);
                var held=s.items.First(i=>i.definition.displayName=="Microscope Big"&&i.location==ItemLocation.Loose);Check(s.TryPick(held),"Pickup");held.CompleteMotion();
                var routes=LabRackRoutes.For(s);Check(routes.Ready,"Navigation ready");yield return LookAway(s);
                var candidates=all.Where(r=>r.CanAccept(held.definition)&&Mathf.Abs(r.transform.position.y-s.player.transform.position.y)<1&&routes.Route(s.player.transform.position,r,out _,out _))
                    .OrderBy(r=>(r.transform.position-s.player.transform.position).sqrMagnitude).Take(3).ToArray();Check(candidates.Length==3,"Three reachable racks");
                var a=candidates[0];var b=candidates[1];var c=candidates[2];s.racks=candidates;
                // While the type has no rack yet, every empty rack is open: aim and distance pick the guide.
                yield return Aim(s,c);Check(s.TargetRack==c,"Actually aiming at an empty rack");
                Check(MatchingRackGuide.FindRack(s,held.definition)==c,"Valid aim picks the guided empty rack");
                var guide=UnityEngine.Object.FindFirstObjectByType<MatchingRackGuide>();Check(guide.GuidedRack==c,"Live marker follows aimed rack");
                yield return Aim(s,b);yield return LookAway(s);
                Check(MatchingRackGuide.FindRack(s,held.definition,a)==b,"Walking much closer updates old recommendation");
                var stable=MatchingRackGuide.FindRack(s,held.definition);s.player.character.Motor.SetPosition(s.player.transform.position+Vector3.right*.03f);
                Check(MatchingRackGuide.FindRack(s,held.definition,stable)==stable,"Small movement keeps stable recommendation");
                // Once a type has a home rack, no other rack takes it until that rack is full.
                {var item=s.items.First(i=>i!=held&&i.definition==held.definition&&i.location==ItemLocation.Loose);int slot=a.Add(item);Check(slot>=0,"Home rack takes the first item");var pose=a.SlotPose(slot);item.Snap(pose.position,pose.rotation);}
                Check(!b.CanAccept(held.definition)&&!c.CanAccept(held.definition)&&c.HomeFor(held.definition)==a,"Empty racks refuse a type that already has a home rack");
                Check(MatchingRackGuide.FindRack(s,held.definition)==a,"Guide points to the home rack");
                yield return Aim(s,c);Check(s.TargetRack==c&&MatchingRackGuide.FindRack(s,held.definition)==a,"Aiming at an empty rack keeps the guide on the home rack");
                Check(!s.TryPlace(c)&&c.Count==0&&s.Message.Contains("already has a rack"),"Empty rack refuses the item with a hint: "+s.Message);
                var wrong=s.items.First(i=>i.location==ItemLocation.Loose&&i.definition!=held.definition&&!i.definition.isRat&&c.CanAccept(i.definition));c.Add(wrong);wrong.Snap(c.SlotPose(0).position,c.SlotPose(0).rotation);
                Check(!c.CanAccept(held.definition),"Rack holding another type refuses");
                Count(a,a.Capacity);Check(MatchingRackGuide.FindRack(s,held.definition)==b,"A full home rack opens the nearest empty rack");
                s.racks=new[]{a,c};Check(!MatchingRackGuide.FindRack(s,held.definition),"No eligible destination returns none");s.racks=candidates;Count(a,1);
                unreachable=new GameObject("Unreachable rack check");unreachable.transform.position=new Vector3(1000,0,1000);var isolated=unreachable.AddComponent<SortRack>();isolated.slots=new[]{unreachable.transform};isolated.Initialize();
                s.racks=new[]{isolated};yield return LookAway(s);Check(!MatchingRackGuide.FindRack(s,held.definition),"Disconnected destination skipped");UnityEngine.Object.Destroy(unreachable);unreachable=null;
                s.racks=all;s.Restore(saved);
                {
                    // An older save with one type split over two racks is merged into one on load.
                    var split=s.Capture();var type=held.definition;var ids=s.items.Where(i=>i.definition==type).Select(i=>i.id).ToList();
                    var entries=split.items.Where(e=>ids.Contains(e.id)).ToList();int n=entries.Count;
                    Check(n==a.CapacityFor(type)&&entries.All(e=>e.location==ItemLocation.Loose),"Fixture: whole "+type.displayName+" set loose, sized to one rack ("+n+")");
                    for(int i=0;i<n;i++){entries[i].location=ItemLocation.Rack;entries[i].rack=i<n-2?a.id:b.id;entries[i].slot=i<n-2?i:i-(n-2);}
                    int cashBefore=split.cash,completedBefore=split.completedRacks.Count;
                    Check(s.RestoreLoadedLayout(split),"Split save loads");
                    Check(s.LastLoadMerged==2&&a.Count==n&&a.IsFull&&b.Count==0&&!b.Type,"Split type merged into the fuller rack, other rack freed");
                    Check(s.Cash==cashBefore+SortingSession.RackBonus&&s.CompletedRackCount==completedBefore+1,"Merged full rack counts as completed with its bonus");
                    Check(s.Message.StartsWith("Racks organized"),"Player is told the racks were organized");
                    Check(b.label&&!b.label.text.Contains("ANY ITEM")&&!b.label.text.Contains("CUALQUIER")&&(b.label.text.Contains("NEW ITEM")||b.label.text.Contains("NUEVO")),"Freed rack label says new item: "+(b.label?b.label.text:"none"));
                    s.Restore(saved);
                }
                Check(s.TryPick(held),"Reset presentation fixture");held.CompleteMotion();
                yield return Aim(s,a);Check(guide.GuidedRack==a&&guide.MarkerIsPin,"Visible aimed rack uses location pin");Presentation(guide,s,"Normal view");Outlined(guide,null,"Aimed rack keeps its green feedback");yield return Capture("01-visible-pin");
                yield return Aim(s,a,.95f);Check(guide.MarkerIsPin,"Nearby rack still uses attached pin");Presentation(guide,s,"Close view");yield return Capture("02-close-pin");
                yield return Aim(s,b);Check(guide.GuidedRack==b&&guide.MarkerIsPin,"Hovering another rack moves pin to that rack");yield return Capture("03-alternate-rack");
                var oldYaw=s.player.look.Yaw;s.player.look.SetYawPitch(new Vector2(oldYaw+180,-45));yield return Wait();s.RefreshTarget();yield return Wait();
                Check(guide.MarkerVisible&&!guide.MarkerIsPin,"Off-screen destination uses directional arrow");Presentation(guide,s,"Off-screen");Outlined(guide,guide.GuidedRack,"Off-screen");yield return Capture("04-offscreen-arrow");
                yield return Aim(s,a);
                obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);obstacle.name="Rack pin occlusion check";var eye=s.player.view.transform;
                obstacle.transform.SetPositionAndRotation(eye.position+eye.forward*.6f,eye.rotation);obstacle.transform.localScale=new Vector3(8,8,.1f);Physics.SyncTransforms();yield return Wait();
                Check(!guide.MarkerVisible&&guide.MarkerOccluded,"Wall does not show a pin through geometry");Outlined(guide,guide.GuidedRack,"Behind wall");yield return Capture("05-occluded");UnityEngine.Object.Destroy(obstacle);obstacle=null;yield return Wait();
                var upper=all.FirstOrDefault(r=>Mathf.Abs(r.transform.position.y-s.player.transform.position.y)>1.8f&&r.CanAccept(held.definition)&&routes.Route(s.player.transform.position,r,out _,out _));
                Check(upper,"Reachable upstairs rack exists");s.racks=new[]{upper};guide.enabled=false;guide.enabled=true;yield return LookAway(s);yield return Wait();Check(guide.GuidedRack==upper&&guide.MarkerVisible&&!guide.MarkerIsPin,"Other floor keeps route arrow rather than false visible pin");Outlined(guide,upper,"Other floor keeps the rack rim");yield return Capture("06-upstairs-route");s.racks=all;
                foreach(int width in new[]{1280,1440,1560,1600,1680,1152,960})
                {
                    yield return (IEnumerator)typeof(ThumbControlsChecks).GetMethod("Resize",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{width,720});
                    sizes.Apply(sizes.JoystickScale,1.15f);yield return Aim(s,a);Presentation(guide,s,"Layout "+width);yield return Capture("layout-"+width);
                }
                safe.enabled=false;safe.ApplySample(new Rect(60,25,Screen.width-120,Screen.height-25),new Vector2Int(Screen.width,Screen.height));Canvas.ForceUpdateCanvases();yield return Wait();Presentation(guide,s,"Inset UI");yield return Capture("07-safe-area");
                s.player.SetBlocked(true);yield return Wait();Check(!guide.MarkerVisible,"Pause hides marker");Check(!guide.OutlinedRack,"Pause hides outline");s.player.SetBlocked(false);
                foreach(var rack in all){var feedback=rack.GetComponent<RackTargetFeedback>();if(feedback&&feedback.SurfaceCount>0&&rack.GetComponent<ObjectHighlight>())Check(feedback.SurfaceCount==rack.GetComponentsInChildren<Renderer>(true).Count(rack.IsFrameRenderer),rack.name+": aim feedback ignores outline proxies");}
                File.AppendAllText(Folder+"/checks.txt","DONE\n");
            }
            finally
            {
                if(obstacle)UnityEngine.Object.Destroy(obstacle);if(unreachable)UnityEngine.Object.Destroy(unreachable);
                safe.enabled=safeEnabled;safe.Apply();sizes.Apply(sizes.JoystickScale,size);s.racks=all;foreach(var item in s.items)if(item.Moving||item.Presenting)item.CompleteMotion();s.Restore(saved);s.persistence=persistence;
                for(int i=0;i<gates.Length;i++)gates[i].enabled=gateStates[i];
                typeof(ThumbControlsChecks).GetMethod("RestoreGameView",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,null);
            }
        }
    }
}
#endif
