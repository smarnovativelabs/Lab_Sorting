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
        static Renderer Body(SortItem item)
        {
            var field=typeof(ItemHoverPresentation).GetField("target",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            return UnityEngine.Object.FindObjectsByType<ItemHoverPresentation>(FindObjectsSortMode.None)
                .First(p=>(SortItem)field.GetValue(p)==item).transform.Find("Hover Model").GetComponent<Renderer>();
        }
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
                    item.Highlight(true);
                    var rim=Body(item).transform.Find("Hover Rim").GetComponent<Renderer>();
                    Check(rim.sharedMaterial.GetColor("_OutlineColor").a==0,"Outline begins transparent: "+name);
                    yield return new WaitForSecondsRealtime(.2f);
                    Check(Mathf.Approximately(rim.sharedMaterial.GetColor("_OutlineColor").a,1)&&Mathf.Approximately(rim.sharedMaterial.GetFloat("_OutlineWidthPixels"),ItemHoverPresentation.Width),"Outline reaches full opacity and width: "+name);
                    Check(ItemHoverPresentation.IsShowing(item)&&!item.visual.enabled&&!item.outline.enabled,"Exactly one hover presentation: "+name);
                    Check(item.hitbox.bounds==collider&&item.transform.localToWorldMatrix==original,"Collider and root unchanged: "+name);
                    var body=Body(item);
                    Check(Vector3.Distance(body.transform.lossyScale,item.visual.transform.lossyScale*ItemHoverPresentation.Scale)<.001f,"Visual scale is 6%: "+name);
                    for(int n=0;n<10;n++){item.Highlight(false);Check(!item.visual.enabled&&ItemHoverPresentation.IsShowing(item),"Return retains visual ownership");item.Highlight(true);}
                    item.Highlight(false);
                    Check(rim.enabled&&rim.sharedMaterial.GetColor("_OutlineColor").a>.99f,"Outline stays visible when exit begins");
                    var peak=body.transform.lossyScale;
                    float returnStarted=Time.unscaledTime;
                    yield return new WaitForSecondsRealtime(ItemHoverPresentation.ReturnDuration*.5f);
                    Debug.Log($"HOVER RETURN SAMPLE: {name} elapsed={Time.unscaledTime-returnStarted:F4}s frame={Time.unscaledDeltaTime:F4}s peak={peak.magnitude:F6} current={body.transform.lossyScale.magnitude:F6} rest={item.visual.transform.lossyScale.magnitude:F6}");
                    Check(body.transform.lossyScale.magnitude<peak.magnitude&&body.transform.lossyScale.magnitude>item.visual.transform.lossyScale.magnitude,"Return smoothly approaches rest");
                    float alpha=rim.sharedMaterial.GetColor("_OutlineColor").a;
                    Check(alpha>0&&alpha<1&&Mathf.Approximately(rim.sharedMaterial.GetFloat("_OutlineWidthPixels"),ItemHoverPresentation.Width*alpha),"Outline opacity and width fade together");
                    Check(item.hitbox.bounds==collider&&item.transform.localToWorldMatrix==original,"Return leaves gameplay pose unchanged");
                    yield return new WaitForSecondsRealtime(ItemHoverPresentation.ReturnDuration);
                    batch.RenderNow();
                    Check(!ItemHoverPresentation.IsShowing(item)&&item.visual.enabled,"Original rendering restored: "+name);
                }
                var target=s.items.First(i=>i.location==ItemLocation.Loose&&!i.definition.isRat);
                var other=s.items.First(i=>i!=target&&i.location==ItemLocation.Loose&&!i.definition.isRat);
                target.Highlight(true);yield return new WaitForSecondsRealtime(.2f);
                target.Highlight(false);other.Highlight(true);
                Check(ItemHoverPresentation.IsShowing(target)&&ItemHoverPresentation.IsShowing(other),"Previous target settles alongside new target");
                other.Highlight(false);target.Highlight(true);
                Check(!target.visual.enabled&&ItemHoverPresentation.IsShowing(target),"Reentry resumes the returning visual");
                target.Highlight(false);target.gameObject.SetActive(false);
                Check(!ItemHoverPresentation.IsShowing(target)&&target.visual.enabled,"Disable cancels an in-progress return");
                target.gameObject.SetActive(true);
                yield return new WaitForSecondsRealtime(.2f);
                target.SetSearchHighlight(true);yield return new WaitForSecondsRealtime(.3f);
                target.Highlight(true);yield return new WaitForSecondsRealtime(.2f);
                var hover=Body(target).gameObject;
                Check(Vector3.Distance(hover.transform.lossyScale,target.visual.transform.lossyScale)<.001f,"Search enlargement is not compounded");
                target.Highlight(false);
                yield return new WaitForSecondsRealtime(ItemHoverPresentation.ReturnDuration+.05f);
                Check(target.outline.enabled&&target.Searched,"Search outline restored after hover fade");
                target.SetSearchHighlight(false);target.Highlight(true);
                Check(s.TryPick(target),"Hovered item can be picked");target.CompleteMotion();
                Check(!ItemHoverPresentation.IsShowing(target)&&target.visual.enabled,"Pickup resets hover before held rendering");
                var rack=s.racks.First(r=>r.CanAccept(target.definition));
                Check(s.TryPlace(rack),"Picked item can be placed");target.CompleteMotion();
                target.Highlight(true);yield return new WaitForSecondsRealtime(.2f);
                hover=Body(target).gameObject;
                Check(Vector3.Distance(hover.transform.lossyScale,target.visual.transform.lossyScale)<.001f,"Rack items retain authored footprint");
                target.gameObject.SetActive(false);Check(!ItemHoverPresentation.IsShowing(target)&&target.visual.enabled,"Disable releases pooled presentation");target.gameObject.SetActive(true);
                Check(UnityEngine.Object.FindObjectsByType<ItemHoverPresentation>(FindObjectsSortMode.None).Length<=2,"Visuals reused after repeated targeting");
                Debug.Log("HOVER_PRESENTATION_ALL_PASS");
            }
            finally{foreach(var item in s.items)if(item)item.Highlight(false);s.Restore(saved);s.enabled=enabled;}
        }
    }
}
#endif
