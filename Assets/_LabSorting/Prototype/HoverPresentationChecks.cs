#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using LabSorting.Sorting;
using IAmJanitor.Rendering.Highlighting;
namespace LabSorting.Prototype
{
    public static class HoverPresentationChecks
    {
        static void Check(bool ok,string message){if(!ok)throw new Exception("HOVER: "+message);Debug.Log("HOVER PASS: "+message);}
        public static IEnumerator Run()
        {
            var s=UnityEngine.Object.FindFirstObjectByType<SortingSession>();while(!s.Initialized)yield return null;
            s.player.SendMessage("OnApplicationFocus",true);s.player.SetBlocked(false);s.player.SetNetworkBlocked(false);s.player.SetTutorialBlocked(false);
            var saved=s.Capture();bool enabled=s.enabled;s.enabled=false;
            var batch=s.GetComponent<ItemBatchRenderer>();
            try
            {
                foreach(string name in new[]{"medicine-bottle-4","wakie-takie-2","first-aid-box-2","antibiotic-2","antibiotic-1","surgical-gloves-box-2"})
                {
                    var item=s.items.First(i=>i.name==name&&i.location==ItemLocation.Loose);
                    var original=item.transform.localToWorldMatrix;var collider=item.hitbox.bounds;
                    var mesh=item.visual.GetComponent<MeshFilter>().sharedMesh;
                    var prepared=PreparedOutlineMeshes.Find(mesh);
                    Check(prepared&&prepared!=mesh&&prepared.subMeshCount==1,"Prepared mesh exists: "+name);
                    item.Highlight(true);yield return new WaitForSecondsRealtime(.2f);
                    Check(ItemHoverPresentation.IsShowing(item)&&!item.visual.enabled&&!item.outline.enabled,"Exactly one hover presentation: "+name);
                    Check(item.hitbox.bounds==collider&&item.transform.localToWorldMatrix==original,"Collider and root unchanged: "+name);
                    var body=GameObject.Find("Hover Model").GetComponent<Renderer>();
                    Check(Vector3.Distance(body.transform.lossyScale,item.visual.transform.lossyScale*ItemHoverPresentation.Scale)<.001f,"Visual scale is 6%: "+name);
                    for(int n=0;n<10;n++){item.Highlight(false);Check(item.visual.enabled,"Source restored on exit");item.Highlight(true);}
                    item.Highlight(false);batch.RenderNow();
                    Check(!ItemHoverPresentation.IsShowing(item)&&item.visual.enabled,"Original rendering restored: "+name);
                }
                var target=s.items.First(i=>i.location==ItemLocation.Loose&&!i.definition.isRat);
                target.SetSearchHighlight(true);yield return new WaitForSecondsRealtime(.3f);
                target.Highlight(true);yield return new WaitForSecondsRealtime(.2f);
                var hover=GameObject.Find("Hover Model");
                Check(Vector3.Distance(hover.transform.lossyScale,target.visual.transform.lossyScale)<.001f,"Search enlargement is not compounded");
                target.Highlight(false);Check(target.outline.enabled&&target.Searched,"Search outline restored on hover exit");
                target.SetSearchHighlight(false);target.Highlight(true);
                Check(s.TryPick(target),"Hovered item can be picked");target.CompleteMotion();
                Check(!ItemHoverPresentation.IsShowing(target)&&target.visual.enabled,"Pickup resets hover before held rendering");
                var rack=s.racks.First(r=>r.CanAccept(target.definition));
                Check(s.TryPlace(rack),"Picked item can be placed");target.CompleteMotion();
                target.Highlight(true);yield return new WaitForSecondsRealtime(.2f);
                Check(Vector3.Distance(hover.transform.lossyScale,target.visual.transform.lossyScale)<.001f,"Rack items retain authored footprint");
                target.gameObject.SetActive(false);Check(!ItemHoverPresentation.IsShowing(target)&&target.visual.enabled,"Disable releases pooled presentation");target.gameObject.SetActive(true);
                Check(UnityEngine.Object.FindObjectsByType<ItemHoverPresentation>(FindObjectsSortMode.None).Length==1,"One reusable hover owner after repeated targeting");
                Debug.Log("HOVER_PRESENTATION_ALL_PASS");
            }
            finally{foreach(var item in s.items)if(item)item.Highlight(false);s.Restore(saved);s.enabled=enabled;}
        }
    }
}
#endif
