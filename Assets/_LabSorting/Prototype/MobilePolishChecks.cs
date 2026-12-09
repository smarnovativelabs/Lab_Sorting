#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using LabSorting.Sorting;
using LabSorting.UI;
using IAmJanitor.Rendering.Highlighting;
namespace LabSorting.Prototype
{
    public static class MobilePolishChecks
    {
        static void Check(bool ok,string message){if(!ok)throw new Exception("MOBILE POLISH: "+message);Debug.Log("MOBILE POLISH PASS: "+message);}
        public static IEnumerator Run()
        {
            var s=UnityEngine.Object.FindFirstObjectByType<SortingSession>();
            yield return CurrentGameplayChecks.Until(()=>s.StartupFullyReady && !s.player.blocked,"Gameplay and item batches ready",60);
            s.player.SendMessage("OnApplicationFocus",true);s.player.SetBlocked(false);
            var saved=s.Capture();var batch=s.GetComponent<ItemBatchRenderer>();
            var rack=s.racks.First(r=>r.SizeBased&&!r.ratsOnly);var routes=LabRackRoutes.For(s);
            Check(routes.bakedData&&routes.Ready,"Designer navigation is baked and immediately ready");
            float until=Time.realtimeSinceStartup+10;while(ItemBatchRenderer.WarmingUp&&Time.realtimeSinceStartup<until)yield return null;
            try
            {
                var view=s.player.view;var rotation=view.transform.rotation;
                try
                {
                    for(int angle=0;angle<360;angle+=60)
                    {
                        view.transform.rotation=Quaternion.AngleAxis(angle,Vector3.up)*rotation;
                        batch.coalesceUnshadowedBatches=false;batch.MarkDirty();batch.RenderNow();
                        int drawn=batch.DrawnInstances,mid=batch.MidInstances,far=batch.FarInstances,submissions=batch.SubmittedBatches;
                        batch.coalesceUnshadowedBatches=true;batch.MarkDirty();batch.RenderNow();
                        Check(batch.DrawnInstances==drawn&&batch.MidInstances==mid&&batch.FarInstances==far,"Merged batches preserve visibility and LOD at "+angle+" degrees");
                        Check(batch.SubmittedBatches<=submissions,"Merged batches do not increase submissions at "+angle+" degrees");
                    }
                }
                finally{view.transform.rotation=rotation;batch.coalesceUnshadowedBatches=true;batch.MarkDirty();}
                foreach(var type in s.items.Select(i=>i.definition).Distinct().Where(t=>!t.isRat))
                {
                    rack.readablePlacement=false;int before=rack.CapacityFor(type);rack.readablePlacement=true;
                    Check(rack.CapacityFor(type)==before,"Placement preserves capacity: "+type.id);
                    var poses=new System.Collections.Generic.HashSet<Vector3>();
                    for(int i=0;i<before;i++)Check(poses.Add(rack.SlotPoseFor(type,i).position),"Unique shelf slot "+type.id+"/"+i);
                }
                var item=s.items.First(i=>i.location==ItemLocation.Loose&&!i.Hovered&&!i.Searched&&!i.definition.isRat&&i.visual is MeshRenderer);
                batch.RenderNow();Check(item.visual.forceRenderingOff,"Fixture item is instanced");int count=batch.BatchedItems;
                item.Highlight(true);batch.RenderNow();
                Check(batch.LastUpdatedSources==1&&batch.LastRebuiltGroups<=1,"One hover updates only one source and its former group");
                Check(batch.BatchedItems==count-1&&!item.visual.forceRenderingOff,"Hovered item switches to direct rendering exactly once");
                item.Highlight(false);
                yield return CurrentGameplayChecks.Until(()=>!ItemHoverPresentation.IsShowing(item),"Hover return animation finishes");
                batch.RenderNow();Check(batch.BatchedItems==count&&item.visual.forceRenderingOff,"Leaving hover returns the instance");
                item.gameObject.SetActive(false);batch.RenderNow();Check(batch.BatchedItems==count-1,"Disabled item removed from instance buffers");
                item.gameObject.SetActive(true);batch.RenderNow();Check(batch.BatchedItems==count,"Re-enabled item restored without duplicates");
                var body=rack.GetComponentsInChildren<Renderer>(true).Where(rack.IsFrameRenderer).ToArray();var materials=body.Select(r=>r.sharedMaterials).ToArray();
                rack.Preview(item.definition);
                Check(body.Select((r,i)=>r.sharedMaterials.SequenceEqual(materials[i])).All(x=>x),"Targeting preserves shelf materials");
                var outline=rack.GetComponent<ObjectHighlight>();Check(outline&&outline.IsHighlighted&&!outline.IsThroughWallHighlighted,"Target rim is visible and depth-tested");
                rack.Preview(null);
                Check(s.TryPick(item),"Pick succeeds");item.CompleteMotion();
                yield return null;yield return new WaitForEndOfFrame();
                var carry=s.hand.GetComponent<LabSorting.Player.CarryPresentation>();
                Check(carry.OverlayActive,"Held model still uses its clipping-safe overlay");
                Check(carry.heldFillIntensity==0&&!s.player.view.GetComponentsInChildren<Light>(true).Any(l=>l.name=="Held Item Camera"&&l.enabled),"Held presentation does not add an overexposing close-range light");
                Check(s.TryPlace(rack),"Readable placement succeeds");item.CompleteMotion();
                var expected=rack.SlotPose(item.slot);Check(Vector3.Distance(item.transform.position,expected.position)<.001f,"Placed item reaches its readable slot");
                var snapshot=s.Capture();Check(s.Restore(snapshot),"Save snapshot restores with new shelf ordering");
                Check(item.rack==rack&&item.location==ItemLocation.Rack&&Vector3.Distance(item.transform.position,expected.position)<.001f,"Restore preserves item identity and slot pose");
                var hud=UnityEngine.Object.FindFirstObjectByType<SortingHUD>();hud.RenderSortedProgress(1);Check(!hud.progress.text.Contains("0.0%"),"First success never displays zero percent");
                batch.MarkDirty();batch.RenderNow();Check(batch.BatchedItems+batch.FallbackItems==s.items.Length,"Full invalidation preserves catalog accounting");
                Debug.Log("MOBILE_POLISH_ALL_PASS");
            }
            finally{rack.Preview(null);s.Restore(saved);s.InitializeSaveCache();batch.MarkDirty();}
        }
    }
}
#endif
