using IAmJanitor.Rendering.Highlighting;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LabSorting.Sorting
{
    // Reusable visuals let previous targets settle while the next target enters.
    // Colliders and gameplay transforms remain untouched.
    public sealed class ItemHoverPresentation : MonoBehaviour
    {
        public const float Scale = 1.06f, Duration = .12f, ReturnDuration = .12f, Width = 2.5f;
        const int PoolLimit = 16;
        static readonly List<ItemHoverPresentation> pool = new List<ItemHoverPresentation>();
        SortItem target;
        Renderer source;
        MeshFilter bodyMesh, rimMesh;
        MeshRenderer body, rim;
        Mesh cachedSource;
        Material rimMaterial;
        MaterialPropertyBlock properties;
        Vector3 anchor;
        bool wasEnabled;
        float began;
        float startScale = 1, currentScale = 1;
        float startOutlineBlend, outlineBlend;
        bool returning;
        static ItemHoverPresentation Find(SortItem item)
        {
            foreach(var presentation in pool)
                if(presentation && presentation.target == item) return presentation;
            return null;
        }
        public static bool IsShowing(SortItem item) => item && Find(item);
        internal static void FinishForRackWave(SortItem item)
        {
            var presentation=Find(item);
            if (presentation) presentation.Release();
        }

        public static bool Show(SortItem item)
        {
            if (!Application.isPlaying || !item || !(item.visual is MeshRenderer)) return false;
            var instance = Find(item);
            if(instance)
            {
                instance.StartTransition(false);
                return true;
            }
            if (!item.visual.enabled) return false;
            var filter = item.visual.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh) return false;
            foreach(var presentation in pool)
                if(presentation && !presentation.target) { instance = presentation; break; }
            if (!instance && pool.Count >= PoolLimit)
            {
                instance = pool[0];
                foreach(var presentation in pool)
                    if(presentation.began < instance.began) instance = presentation;
            }
            if (!instance)
            {
                var template = Resources.Load<Material>("Janitor/HighlightOutline");
                if (!template) return false;
                var go = new GameObject("Item Hover Presentation");
                instance = go.AddComponent<ItemHoverPresentation>();
                instance.Build(template);
                pool.Add(instance);
            }
            instance.Release();
            instance.target = item; instance.source = item.visual; instance.wasEnabled = item.visual.enabled;
            instance.cachedSource = filter.sharedMesh;
            instance.bodyMesh.sharedMesh = filter.sharedMesh;
            instance.rimMesh.sharedMesh = OutlineMeshCache.Acquire(filter.sharedMesh);
            instance.body.sharedMaterials = item.visual.sharedMaterials;
            instance.source.GetPropertyBlock(instance.properties); instance.body.SetPropertyBlock(instance.properties);
            instance.body.lightProbeUsage = item.visual.lightProbeUsage;
            instance.body.reflectionProbeUsage = item.visual.reflectionProbeUsage;
            instance.body.probeAnchor = item.visual.probeAnchor;
            instance.body.renderingLayerMask = item.visual.renderingLayerMask;
            instance.rim.renderingLayerMask = item.visual.renderingLayerMask;
            instance.body.gameObject.layer = instance.rim.gameObject.layer = item.visual.gameObject.layer;
            instance.anchor = item.visual.transform.InverseTransformPoint(new Vector3(item.visual.bounds.center.x,item.visual.bounds.min.y,item.visual.bounds.center.z));
            // The pool stays in the scene, never parented to an item that can be disabled/destroyed.
            instance.began = Time.unscaledTime;
            instance.returning = false;
            instance.startScale = instance.currentScale = 1;
            instance.startOutlineBlend = instance.outlineBlend = 0;
            instance.source.enabled = false;
            instance.body.enabled = instance.rim.enabled = true;
            instance.UpdatePose();
            return true;
        }
        void Build(Material template)
        {
            properties = new MaterialPropertyBlock();
            bodyMesh = new GameObject("Hover Model",typeof(MeshFilter),typeof(MeshRenderer)).GetComponent<MeshFilter>();
            body = bodyMesh.GetComponent<MeshRenderer>();body.transform.SetParent(transform,false);
            rimMesh = new GameObject("Hover Rim",typeof(MeshFilter),typeof(MeshRenderer)).GetComponent<MeshFilter>();
            rim = rimMesh.GetComponent<MeshRenderer>();rim.transform.SetParent(body.transform,false);
            rimMaterial = new Material(template) { name="Shared Hover Rim", hideFlags=HideFlags.DontSave };
            rimMaterial.SetColor("_OutlineColor",SortItem.HoverColor);rimMaterial.SetFloat("_OutlineWidthPixels",Width);
            rimMaterial.SetFloat("_PulseAmount",0);rimMaterial.SetFloat("_OutlineCull",(float)CullMode.Front);
            rimMaterial.SetFloat("_OutlineZTest",(float)CompareFunction.LessEqual);rimMaterial.SetFloat("_OutlineStencilComp",(float)CompareFunction.Always);
            rim.sharedMaterial=rimMaterial;
            body.shadowCastingMode=rim.shadowCastingMode=ShadowCastingMode.Off;
            body.receiveShadows=rim.receiveShadows=false;
            rim.lightProbeUsage=LightProbeUsage.Off;rim.reflectionProbeUsage=ReflectionProbeUsage.Off;
            body.enabled=rim.enabled=false;
        }
        void LateUpdate()
        {
            if (!target) { Release(); return; }
            if (!target.isActiveAndEnabled || target.Moving || target.location==ItemLocation.Hand)
            { target.Highlight(false); Release(); return; }
            if (!target.Hovered && !returning) StartTransition(true);
            UpdatePose();
            if(returning && Time.unscaledTime-began >= ReturnDuration) Release();
        }
        void UpdatePose()
        {
            if (!source) return;
            // Search already lifts/scales 20%; dense rack slots retain their real footprint.
            float end=!returning&&target.location==ItemLocation.Loose&&!target.Searched?Scale:1;
            float t=Mathf.Clamp01((Time.unscaledTime-began)/(returning?ReturnDuration:Duration));
            float scale=currentScale=Mathf.Lerp(startScale,end,1-Mathf.Pow(1-t,3));
            var parent=source.transform;
            body.transform.SetPositionAndRotation(parent.TransformPoint(anchor*(1-scale)),parent.rotation);
            body.transform.localScale=parent.lossyScale*scale;
            // Bunker's smoothstep blend drives both outline opacity and width.
            // Keep its timing separate from the existing cubic scale animation.
            outlineBlend=Mathf.MoveTowards(startOutlineBlend,returning?0:1,t);
            float outlineAmount=outlineBlend*outlineBlend*(3-2*outlineBlend);
            var color=SortItem.HoverColor;
            color.a*=outlineAmount;
            rimMaterial.SetColor("_OutlineColor",color);
            rimMaterial.SetFloat("_OutlineWidthPixels",Width*outlineAmount);
        }
        void StartTransition(bool exit)
        {
            UpdatePose();
            startScale=currentScale;
            startOutlineBlend=outlineBlend;
            returning=exit;
            began=Time.unscaledTime;
            rim.enabled=true;
        }
        public static void Hide(SortItem item)
        {
            var instance=Find(item);
            if(!instance) return;
            if(!item.isActiveAndEnabled || item.Moving || item.location==ItemLocation.Hand)
                instance.Release();
            else if(!instance.returning) instance.StartTransition(true);
        }
        void Release()
        {
            var previous=target;
            if(source)source.enabled=wasEnabled;
            target=null;source=null;
            if(body)body.enabled=false;if(rim)rim.enabled=false;
            if(cachedSource)OutlineMeshCache.Release(cachedSource);cachedSource=null;
            // Rejoin instanced rendering only after the visual has reached rest.
            if(previous)previous.RefreshHoverPresentation();
        }
        void OnDisable(){Release();}
        void OnDestroy(){Release();if(rimMaterial)Destroy(rimMaterial);pool.Remove(this);}
    }
}
