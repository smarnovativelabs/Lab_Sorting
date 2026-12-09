using UnityEngine;
using UnityEngine.Rendering;
namespace LabSorting.Sorting
{
    // The ghost and its transient rim share the legal slot, mesh and world matrix.
    public sealed class RackPlacementPreview : MonoBehaviour
    {
        public Material previewMaterial;
        SortingSession session;
        public bool Visible {get;private set;}
        public Pose PreviewPose {get;private set;}
        Material mask, edge;
        MaterialPropertyBlock properties;
        SortRack target;
        SortRack candidate;
        int candidateSlot;
        ItemDefinition candidateType;
        float candidateSince;
        ItemDefinition definition;
        int slot;
        float pulseStart, missedSince = -1f;
        public event System.Action<SortRack> Pulsed;
        public float Strength { get; private set; }
        void Awake(){session=GetComponent<SortingSession>();}
        void LateUpdate()
        {
            Strength=0; Visible=false;
            DrawGhost();
            if (Visible) { missedSince=-1f; return; }
            candidate=null;
            if (missedSince<0f) missedSince=Time.time;
            if (Time.time-missedSince>.12f) target=null;
        }
        void DrawGhost()
        {
            if(!session||!previewMaterial||session.player.blocked)return;
            var item=session.Active;var rack=session.TargetRack;
            if(!item||!rack||item.Moving)return;
            // Smart Place: ghost the carried type PLACE will switch to.
            var type=session.PlaceableType(rack);if(type&&type!=item.definition)item=session.CarriedOf(type);if(!item)return;
            int slot=rack.NextSlot(item.definition);if(slot<0||!item.visual)return;
            var filter=item.visual.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)return;
            PreviewPose=rack.SlotPoseFor(item.definition,slot);Visible=true;
            var relative=item.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            var matrix=Matrix4x4.TRS(PreviewPose.position,PreviewPose.rotation,item.originalScale)*relative;
            for(int i=0;i<filter.sharedMesh.subMeshCount;i++)Graphics.DrawMesh(filter.sharedMesh,matrix,previewMaterial,gameObject.layer,null,i,null,ShadowCastingMode.Off,false);
            DrawPulse(rack,item.definition,slot,filter.sharedMesh,matrix);
        }
        void DrawPulse(SortRack rack, ItemDefinition type, int next, Mesh mesh, Matrix4x4 matrix)
        {
            if (missedSince>=0f && Time.time-missedSince>.12f) target=null;
            if (rack != target || slot != next || type != definition)
            {
                // The aim ray may cross adjacent racks for a few frames during a turn.
                if (rack != candidate || candidateSlot != next || candidateType != type)
                {
                    candidate = rack; candidateSlot = next; candidateType = type;
                    candidateSince = Time.time;
                }
                if (Time.time-candidateSince < .14f) return;
                target = rack; slot = next; definition = type;
                pulseStart = Time.time;
                Pulsed?.Invoke(rack);
            }
            candidate = null;
            float progress = (Time.time - pulseStart) / .58f;
            if (progress >= 1) return;
            if (!mask)
            {
                var shader=Resources.Load<Shader>("LabSlotPulse");
                if (!shader || !shader.isSupported) return;
                mask = new Material(shader);
                edge = new Material(shader) { renderQueue = mask.renderQueue + 1 };
                edge.SetInt("_Compare", (int)CompareFunction.NotEqual);
                edge.SetInt("_Op", (int)StencilOp.Keep);
                edge.SetInt("_Channels", (int)ColorWriteMask.All);
                edge.SetInt("_WriteMask", 0);
                properties = new MaterialPropertyBlock();
            }
            float pulse = Mathf.Sin(progress * Mathf.PI);
            Strength = pulse * (2f - pulse);
            properties.SetVector("_Center", mesh.bounds.center);
            properties.SetColor("_Tint", new Color(1f,.94f,.55f,Strength));
            int layer = gameObject.layer;
            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                properties.SetFloat("_Width", 0);
                Graphics.DrawMesh(mesh,matrix,mask,layer,session.player.view,i,properties,ShadowCastingMode.Off,false);
                properties.SetFloat("_Width", (3f + 4f*Strength) * Screen.height / 720f);
                Graphics.DrawMesh(mesh,matrix,edge,layer,session.player.view,i,properties,ShadowCastingMode.Off,false);
            }
        }

        void OnDisable(){Visible=false; Strength=0; target=null; candidate=null;}
        void OnDestroy(){if(mask)Destroy(mask);if(edge)Destroy(edge);}
    }
}
