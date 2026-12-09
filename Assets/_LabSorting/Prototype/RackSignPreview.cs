#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using LabSorting.Sorting;
using LabSorting.UI;
using UnityEngine;

namespace LabSorting.Prototype
{
    public sealed class RackSignPreview : MonoBehaviour
    {
        public bool Ready => Review != null;
        public RackSignReview Review { get; private set; }

        IEnumerator Start()
        {
            var bootstrap = GetComponent<RackArrowPreview>();
            while (!bootstrap.Staged) yield return null;
            Review = new RackSignReview();
        }
    }

    // Positions the player and populates two real racks. All signage is owned by gameplay.
    public sealed class RackSignReview
    {
        readonly SortingSession session;
        readonly MatchingRackGuide guide;
        readonly SortRack[] racks;
        readonly SortItem[] held = new SortItem[2];

        public static bool CanStage()
        {
            var s = UnityEngine.Object.FindFirstObjectByType<SortingSession>();
            return s && s.StartupReady && !s.player.blocked && LabRackRoutes.For(s).Ready;
        }

        public RackSignReview()
        {
            guide = UnityEngine.Object.FindFirstObjectByType<MatchingRackGuide>();
            session = guide.session;
            var open = session.racks.First(r => r.name == "Rack 6");
            var low = session.racks.First(r => r.name == "Rack 27");
            var bandage = session.Active ? session.Active : Pick("Spool Bandage");
            bandage.CompleteMotion();
            Place(bandage, open);
            var box = Pick("Purple Antibiotic Box");
            Place(box, low);
            held[0] = Pick(bandage.definition.displayName);
            held[1] = Pick(box.definition.displayName);
            racks = new[] {open,low};
            SetView(false,false);
        }

        SortItem Pick(string name)
        {
            var item = session.items.First(i => i.definition.displayName == name && i.location == ItemLocation.Loose && !i.Moving && !i.PickLocked);
            if (!session.TryPick(item)) throw new InvalidOperationException("Preview could not pick " + name);
            item.CompleteMotion();
            return item;
        }

        void Place(SortItem item, SortRack rack)
        {
            if (!session.TryPlace(rack)) throw new InvalidOperationException("Could not stage " + rack.name);
            item.CompleteMotion();
        }

        public void SetView(bool lowRoof, bool far)
        {
            int index = lowRoof ? 1 : 0;
            session.Select(session.carried.IndexOf(held[index]));
            var rack = racks[index].transform;
            Vector3 feet = rack.position - rack.forward * 2.25f + Vector3.up * .03f;
            if (far) feet = FarView(rack);
            session.player.character.Motor.SetPosition(feet);
            session.player.look.SnapToDirection(rack.position + Vector3.up * 1.48f - session.player.view.transform.position);
            session.RefreshTarget();
        }

        static Vector3 FarView(Transform rack)
        {
            // The lower aisle has another rack in front of it. Check the full width of the sign.
            int mask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("SortingItem","HeldItem");
            foreach (float distance in new[] {4.6f,4f,3.5f,3.1f})
            foreach (float angle in new[] {0f,18f,-18f,32f,-32f})
            {
                Vector3 feet = rack.position + Quaternion.AngleAxis(angle,Vector3.up) * -rack.forward * distance + Vector3.up * .03f;
                Vector3 eye = feet + Vector3.up * 1.52f;
                bool visible = true;
                foreach (float x in new[] {-.69f,0f,.69f})
                    if (Physics.Linecast(eye,rack.TransformPoint(new Vector3(x,1.76f,-.43f)),mask,QueryTriggerInteraction.Ignore)) visible = false;
                if (visible && !Physics.CheckCapsule(feet+Vector3.up*.4f,eye,.23f,mask,QueryTriggerInteraction.Ignore)) return feet;
            }
            return rack.position - rack.forward * 3.1f + Vector3.up * .03f;
        }

        public bool CorrectBorder(bool lowRoof)
        {
            var expected = racks[lowRoof ? 1 : 0];
            if (guide.MarkerRack != expected || expected.Type != session.Active.definition) return false;
            foreach (var rack in session.racks)
            {
                var faces = rack.GetComponentsInChildren<RackSignFace>(true);
                if (faces.Length != (rack.ratsOnly ? 3 : 1) || faces.Any(face => face.Highlighted != (rack == expected)))
                    return false;
            }
            return true;
        }
    }
}
#endif
