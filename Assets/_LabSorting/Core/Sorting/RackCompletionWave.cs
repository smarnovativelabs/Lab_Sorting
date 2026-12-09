using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LabSorting.Sorting
{
    public sealed partial class SortingFeedback
    {
        const int DrawLimit = 256;
        struct WavePart
        {
            public SortItem item;
            public Mesh mesh;
            public Material material;
            public int submesh, layer;
            public Matrix4x4 rest;
            public Vector3 centre;
            public float start, headroom;
            public bool instanced;
            public uint renderingLayers;
        }

        readonly List<WavePart> waveParts = new List<WavePart>();
        readonly List<Material> sourceMaterials = new List<Material>();
        readonly Dictionary<Material,Material> instanceMaterials = new Dictionary<Material,Material>();
        readonly Matrix4x4[] waveMatrices = new Matrix4x4[DrawLimit];
        readonly Matrix4x4[] shineMatrices = new Matrix4x4[DrawLimit];
        readonly float[] shinePhases = new float[DrawLimit];
        static readonly int ShinePhase = Shader.PropertyToID("_ShinePhase");
        static readonly int ShineBounds = Shader.PropertyToID("_ShineBounds");
        Material shineMaterial;
        MaterialPropertyBlock shineProperties;
        public int WaveCount { get; private set; }
        public int WaveDraws { get; private set; }
        public bool Waving => waveParts.Count > 0;

        void FloatRack(SortRack rack)
        {
            if (!shineMaterial)
            {
                shineMaterial = Resources.Load<Material>("LabRackShine");
                shineProperties = new MaterialPropertyBlock();
            }
            float start = Time.unscaledTime;
            int count = rack.contents.Length;
            float interval = Mathf.Min(.045f, 1f/Mathf.Max(1,count-1));
            for (int i=0; i<count; i++)
            {
                var item = rack.contents[i];
                if (!item || !item.visual) continue;
                var renderer = item.visual;
                // The hovered shelf item can still be using its pooled visual when the last item lands.
                if (!renderer.enabled) ItemHoverPresentation.FinishForRackWave(item);
                if (!renderer.enabled || !renderer.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) continue;
                var mesh = filter.sharedMesh;
                renderer.GetSharedMaterials(sourceMaterials);
                var part = new WavePart {
                    item=item, mesh=mesh, layer=renderer.gameObject.layer, renderingLayers=renderer.renderingLayerMask,
                    centre=renderer.bounds.center, rest=renderer.localToWorldMatrix,
                    start=start+i*interval, headroom=Headroom(rack,renderer.bounds)
                };
                int added = waveParts.Count;
                for (int m=0; m<Mathf.Min(sourceMaterials.Count,mesh.subMeshCount); m++)
                {
                    var material = sourceMaterials[m];
                    if (!material) continue;
                    part.submesh = m;
                    // These are the same instancing-capable shaders as the lab's normal item batcher.
                    string shader = material.shader.name;
                    part.instanced = SystemInfo.supportsInstancing &&
                        (shader=="Universal Render Pipeline/Lit" || shader=="Universal Render Pipeline/Unlit");
                    if (part.instanced && !instanceMaterials.TryGetValue(material,out part.material))
                    {
                        part.material = new Material(material) { enableInstancing=true };
                        instanceMaterials.Add(material,part.material);
                    }
                    if (!part.instanced) part.material=material;
                    waveParts.Add(part);
                }
                if (waveParts.Count>added) item.BeginRackWave();
            }
            WaveCount++;
        }

        static float Headroom(SortRack rack, Bounds bounds)
        {
            float floor=float.NegativeInfinity, factor=1;
            if (rack.shelves==null) return factor;
            foreach (var shelf in rack.shelves)
            {
                float height=rack.transform.TransformPoint(Vector3.up*shelf.height).y;
                if (height>bounds.min.y+.025f || height<=floor) continue;
                floor=height;
                float ceiling=rack.transform.TransformPoint(Vector3.up*(shelf.height+shelf.clearance)).y;
                factor=Mathf.Clamp01((ceiling-bounds.max.y-.002f)/(.045f+.1f*bounds.extents.y));
            }
            return factor;
        }

        void DrawWaves()
        {
            WaveDraws=0;
            if (!Waving) return;
            float now=Time.unscaledTime;
            int retained=0, count=0, shining=0;
            WavePart group=default;
            for (int i=0; i<waveParts.Count; i++)
            {
                var part=waveParts[i];
                if (!part.item || !part.item.RackWaveActive) continue;
                float t=(now-part.start)/.3f;
                if (t>=1) { part.item.StopCompletionFloat(); continue; }
                waveParts[retained++]=part;
                if (count==DrawLimit || (count>0 && (group.material!=part.material || group.mesh!=part.mesh ||
                    group.submesh!=part.submesh || group.layer!=part.layer || group.renderingLayers!=part.renderingLayers)))
                {
                    SubmitWave(group,count,shining);
                    count=0; shining=0;
                }
                group=part;
                var matrix=part.rest;
                if (t>0)
                {
                    float pulse=Mathf.Pow(Mathf.Sin(t*Mathf.PI),.8f)*part.headroom;
                    matrix=Matrix4x4.TRS(part.centre+Vector3.up*(.045f*pulse),Quaternion.identity,Vector3.one*(1f+.1f*pulse))
                        *Matrix4x4.Translate(-part.centre)*matrix;
                    shineMatrices[shining]=matrix;
                    shinePhases[shining++]=t;
                }
                waveMatrices[count++]=matrix;
            }
            if (count>0) SubmitWave(group,count,shining);
            waveParts.RemoveRange(retained,waveParts.Count-retained);
        }

        void SubmitWave(WavePart group,int count,int shining)
        {
            var parameters=new RenderParams(group.material) { camera=session.player.view, layer=group.layer,
                renderingLayerMask=group.renderingLayers,shadowCastingMode=ShadowCastingMode.Off,
                receiveShadows=false,lightProbeUsage=LightProbeUsage.Off };
            if (group.instanced)
            {
                Graphics.RenderMeshInstanced(parameters,group.mesh,group.submesh,waveMatrices,count);
                WaveDraws++;
            }
            else
            {
                for (int i=0; i<count; i++) Graphics.RenderMesh(parameters,group.mesh,group.submesh,waveMatrices[i]);
                WaveDraws+=count;
            }
            if (shining==0 || !shineMaterial) return;
            var bounds=group.mesh.bounds;
            // The band crosses the item's own geometry, even when a low shelf limits its lift.
            var axis=new Vector3(.52f,1f,.31f);
            float extent=Mathf.Max(.0001f,Vector3.Dot(axis,bounds.extents));
            axis/=2f*extent;
            shineProperties.Clear();
            shineProperties.SetVector(ShineBounds,new Vector4(axis.x,axis.y,axis.z,.5f-Vector3.Dot(axis,bounds.center)));
            parameters.material=shineMaterial;
            parameters.matProps=shineProperties;
            if (SystemInfo.supportsInstancing)
            {
                shineProperties.SetFloatArray(ShinePhase,shinePhases);
                Graphics.RenderMeshInstanced(parameters,group.mesh,group.submesh,shineMatrices,shining);
                WaveDraws++;
            }
            else
            {
                for (int i=0;i<shining;i++)
                {
                    shineProperties.SetFloat(ShinePhase,shinePhases[i]);
                    Graphics.RenderMesh(parameters,group.mesh,group.submesh,shineMatrices[i]);
                }
                WaveDraws+=shining;
            }
        }

        void CancelWaves()
        {
            foreach (var part in waveParts) if (part.item && part.item.RackWaveActive) part.item.StopCompletionFloat();
            waveParts.Clear();
            WaveDraws=0;
        }
    }
}
