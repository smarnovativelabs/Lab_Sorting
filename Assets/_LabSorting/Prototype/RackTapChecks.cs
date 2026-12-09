#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LabSorting.Player;
using LabSorting.Sorting;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LabSorting.Prototype
{
    public static class RackTapChecks
    {
        static void Check(bool condition,string message)
        {
            if (!condition) throw new Exception("Rack tap: "+message);
            Debug.Log("RACK TAP PASS: "+message);
        }

        static PointerEventData Press(Vector2 position,out GameObject handler)
        {
            var e = new PointerEventData(EventSystem.current) { position=position, pointerId=51 };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(e,hits);
            handler = hits.Count == 0 ? null : ExecuteEvents.GetEventHandler<IPointerDownHandler>(hits[0].gameObject);
            Check(handler && handler.TryGetComponent<LabTouchArea>(out var area) && !area.movement,"Touch lands in the camera area");
            ExecuteEvents.Execute(handler,e,ExecuteEvents.pointerDownHandler);
            return e;
        }

        static void Tap(Vector2 position)
        {
            var e=Press(position,out var handler);
            ExecuteEvents.Execute(handler,e,ExecuteEvents.pointerUpHandler);
        }

        public static IEnumerator Run()
        {
            yield return CurrentGameplayChecks.Until(RackSignReview.CanStage,"Lab ready for rack taps",75);
            var s=UnityEngine.Object.FindFirstObjectByType<SortingSession>();
            var review=new RackSignReview();
            var open=s.racks.First(r=>r.name=="Rack 6");
            var low=s.racks.First(r=>r.name=="Rack 27");
            var ghost=s.GetComponent<RackPlacementPreview>();
            var view=s.player.view;
            // Synthetic pointer events do not give the Game View OS focus.
            s.player.SendMessage("OnApplicationFocus",true);
            var extra=s.items.First(i=>i.definition==open.Type && i.location==ItemLocation.Loose && !i.Moving);
            Check(s.TryPick(extra),"Carry a second bandage");
            extra.CompleteMotion();
            var box=s.carried.First(i=>i.definition==low.Type);
            s.Select(s.carried.IndexOf(box));
            yield return new WaitForSecondsRealtime(.45f);
            Check(s.TargetRack==open && ghost.Visible && s.Active==box,"Bandage slot is previewed with the box selected");
            Vector2 slot=view.WorldToScreenPoint(ghost.PreviewPose.position);
            int initial=open.Count;
            var hold=Press(slot,out var cameraArea);
            yield return new WaitForSecondsRealtime(.34f);
            ExecuteEvents.Execute(cameraArea,hold,ExecuteEvents.pointerUpHandler);
            Check(open.Count==initial,"Holding the rack does not place");
            var swipe=Press(slot,out cameraArea);
            swipe.delta=new Vector2(Screen.height*.06f,0);
            swipe.position+=swipe.delta;
            ExecuteEvents.Execute(cameraArea,swipe,ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(cameraArea,swipe,ExecuteEvents.pointerUpHandler);
            Check(open.Count==initial,"A swipe does not place");
            Check(s.player.LastLookInputTime==Time.unscaledTime,"The swipe reaches the camera look input");
            yield return null;
            review.SetView(false,false);
            s.Select(s.carried.IndexOf(box));
            yield return new WaitForSecondsRealtime(.4f);
            slot=view.WorldToScreenPoint(ghost.PreviewPose.position);
            Tap(slot);
            Check(open.Count==initial+2 && s.carried.Count==1 && s.Active==box,"One slot tap places both bandages and keeps the selected box");
            yield return new WaitForSecondsRealtime(.5f);
            review.SetView(true,true);
            yield return new WaitForSecondsRealtime(.35f);
            int boxes=low.Count;
            s.TapAt(view.WorldToScreenPoint(low.transform.position+Vector3.up*1.4f));
            Check(low.Count==boxes,"A far rack does not receive an item");
            review.SetView(true,false);
            yield return new WaitForSecondsRealtime(.4f);
            Check(s.TargetRack==low && ghost.Visible,"Low-roof rack shows the box slot");
            slot=view.WorldToScreenPoint(ghost.PreviewPose.position);
            var obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                obstacle.transform.position=Vector3.Lerp(view.transform.position,ghost.PreviewPose.position,.5f);
                obstacle.transform.localScale=Vector3.one*.12f;
                Physics.SyncTransforms();
                Tap(slot);
                Check(low.Count==boxes && s.Active==box,"Foreground geometry blocks the tap");
            }
            finally { obstacle.SetActive(false); UnityEngine.Object.Destroy(obstacle); }
            Physics.SyncTransforms();
            Tap(slot);
            Check(low.Count==boxes+1 && s.carried.Count==0,"Low-roof rack accepts the box on tap");
            yield return new WaitForSecondsRealtime(.6f);
            s.player.look.SnapToDirection(box.visual.bounds.center-view.transform.position);
            yield return new WaitForSecondsRealtime(.25f);
            Tap(view.WorldToScreenPoint(box.visual.bounds.center));
            Check(s.carried.Count==1 && s.Active.definition==low.Type && low.Count==boxes,"Empty-hand tap still picks an item");
        }
    }
}
#endif
