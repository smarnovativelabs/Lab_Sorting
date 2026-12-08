using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using LabSorting.UI;

namespace LabSorting.Sorting
{
    public sealed partial class SortingSession
    {
        [Tooltip("Prepare this radius in every direction around the restored player before revealing gameplay.")]
        [Min(3.5f)] public float startupAreaRadius=7f;
        [Min(.1f)] public float backgroundStartupSliceMilliseconds=1f;
        [Min(1)] public int backgroundStartupItemsPerFrame=16;
        public bool CriticalItemsPrepared {get;private set;}
        public bool StartupFullyReady {get;private set;}
        public int PendingStartupItems {get;private set;}
        public int InitialStartupItems {get;private set;}
        public double BackgroundStartupMilliseconds {get;private set;}
        ItemBatchRenderer startupBatch;
        Coroutine backgroundStartup;
        readonly Plane[] startupLivePlanes=new Plane[6];

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering+=PrepareStartupCamera;
            Camera.onPreCull+=PrepareStartupCamera;
            if(StartupReady&&!StartupFullyReady)backgroundStartup=StartCoroutine(PrepareRemainingItems());
        }
        void SuspendStartupPreparation()
        {
            RenderPipelineManager.beginCameraRendering-=PrepareStartupCamera;
            Camera.onPreCull-=PrepareStartupCamera;
            if(backgroundStartup!=null){StopCoroutine(backgroundStartup);backgroundStartup=null;}
            // Do not leave authored renderers suppressed if this component is disabled/unloaded.
            if(items!=null)foreach(var item in items)if(item)item.ReleaseStartupVisibility();
        }
        public void PrepareStartupItem(SortItem item)
        {
            if(!item||item.StartupInitialized)return;
            item.InitializeStartupCore();
            PendingStartupItems=Mathf.Max(0,PendingStartupItems-1);
            if(startupBatch&&startupBatch.session==this)startupBatch.RegisterReadyItem(item);
        }
        static Bounds StartupBounds(SortItem item)=>item.visual?item.visual.bounds:item.hitbox?item.hitbox.bounds:new Bounds(item.transform.position,Vector3.one);

        // Frusta include the entire interpolated route, not just the camera's authored stops.
        // For each short segment, expand all six middle-pose planes by a conservative bound
        // on translation + rotation. Any item visible between samples is therefore included.
        public List<Plane[]> StartupViews(FirstLaunchTour tour,Bounds world)
        {
            var views=new List<Plane[]>();var camera=player.view;
            if(!camera)return views;
            float aspect=Mathf.Max(camera.aspect,2.4f);
            var projection=Matrix4x4.Perspective(camera.fieldOfView,aspect,camera.nearClipPlane,camera.farClipPlane);
            views.Add(StartupFrustum(projection,camera.transform.position,camera.transform.rotation,.75f));
            if(!tour||!tour.autoPlay||tour.Completed||tour.shots==null)return views;
            for(int i=1;i<tour.shots.Length;i++)
            {
                var a=tour.shots[i-1];var b=tour.shots[i];if(!a||!b)continue;
                float distance=Vector3.Distance(a.position,b.position),angle=Quaternion.Angle(a.rotation,b.rotation);
                int steps=Mathf.Max(1,Mathf.CeilToInt(Mathf.Max(distance,angle/3f)));
                float radius=Mathf.Max(Vector3.Distance(world.center,a.position),Vector3.Distance(world.center,b.position))+world.extents.magnitude;
                float padding=.25f+distance/(2*steps)+2*radius*Mathf.Sin(angle*Mathf.Deg2Rad/(4*steps));
                for(int n=0;n<steps;n++)
                {
                    float u=(n+.5f)/steps;
                    views.Add(StartupFrustum(projection,Vector3.Lerp(a.position,b.position,u),Quaternion.Slerp(a.rotation,b.rotation,u),padding));
                }
            }
            return views;
        }
        static Plane[] StartupFrustum(Matrix4x4 projection,Vector3 position,Quaternion rotation,float padding)
        {
            var view=Matrix4x4.Scale(new Vector3(1,1,-1))*Matrix4x4.TRS(position,rotation,Vector3.one).inverse;
            var planes=GeometryUtility.CalculateFrustumPlanes(projection*view);
            for(int i=0;i<planes.Length;i++)planes[i].distance+=padding;
            return planes;
        }
        IEnumerator PrepareCriticalItems()
        {
            StartupStage="Preparing starting area";
            var bounds=new Bounds[items.Length];var world=new Bounds(player.transform.position,Vector3.zero);
            ResetStartupSlice();
            double work=LabSorting.Services.StartupTrace.Enabled?StartupClock:0;
            for(int i=0;i<items.Length;i++)
            {
                if(items[i]){bounds[i]=StartupBounds(items[i]);world.Encapsulate(bounds[i]);}
                if(StartupSliceExpired){LabSorting.Services.StartupTrace.AddWork("critical",work);yield return null;ResetStartupSlice();work=LabSorting.Services.StartupTrace.Enabled?StartupClock:0;}
            }
            var tour=FindFirstObjectByType<FirstLaunchTour>();
            var views=StartupViews(tour&&tour.session==this?tour:null,world);
            var origin=player.transform.position;float radius=Mathf.Max(reach+2,startupAreaRadius);
            for(int i=0;i<items.Length;i++)
            {
                var item=items[i];if(!item)continue;
                bool needed=!item.visual||item.location==ItemLocation.Hand||item.definition&&item.definition.isRat||
                    (item.hitbox&&item.hitbox.attachedRigidbody&&!item.hitbox.attachedRigidbody.isKinematic)||bounds[i].SqrDistance(origin)<=radius*radius;
                if(!needed)foreach(var planes in views)if(GeometryUtility.TestPlanesAABB(planes,bounds[i])){needed=true;break;}
                if(needed)PrepareStartupItem(item);
                if(StartupSliceExpired){LabSorting.Services.StartupTrace.AddWork("critical",work);yield return null;ResetStartupSlice();work=LabSorting.Services.StartupTrace.Enabled?StartupClock:0;}
            }
            LabSorting.Services.StartupTrace.AddWork("critical",work);
            InitialStartupItems=items.Length-PendingStartupItems;
            Debug.Log($"Lab visible startup: {InitialStartupItems}/{items.Length} ready; {PendingStartupItems} deferred",this);
        }
        IEnumerator PrepareRemainingItems()
        {
            while(LoadingSceneFade.IsCovering)yield return null;
            // Guarantee that the reveal/intro gets a frame before background work starts.
            yield return null;
            double began=StartupClock,slice=StartupClock;int prepared=0;
            foreach(var item in items)
            {
                if(!item||item.StartupInitialized)continue;
                PrepareStartupItem(item);prepared++;
                if(prepared>=Mathf.Max(1,backgroundStartupItemsPerFrame)||StartupClock-slice>=Mathf.Max(.1f,backgroundStartupSliceMilliseconds))
                {yield return null;slice=StartupClock;prepared=0;}
            }
            StartupFullyReady=true;BackgroundStartupMilliseconds=StartupClock-began;backgroundStartup=null;
            Debug.Log($"Lab background startup complete: {BackgroundStartupMilliseconds:F0} ms after reveal; {items.Length} items ready",this);
        }
        void PrepareStartupCamera(ScriptableRenderContext context,Camera camera)=>PrepareStartupCamera(camera);
        void PrepareStartupCamera(Camera camera)
        {
            if(!StartupReady||StartupFullyReady||camera!=player.view)return;
            PrepareVisibleStartupItems(camera);
        }
        // Early Skip, a fast turn, or a teleport cannot expose a pending item. Urgent work is
        // completed before culling/drawing that frame; ordinary distant work stays time sliced.
        public void PrepareVisibleStartupItems(Camera camera)
        {
            if(!Initialized||!camera)return;
            GeometryUtility.CalculateFrustumPlanes(camera,startupLivePlanes);
            for(int i=0;i<6;i++)startupLivePlanes[i].distance+=.75f;
            float radius=Mathf.Max(reach+2,startupAreaRadius);
            foreach(var item in items)
            {
                if(!item||item.StartupInitialized)continue;
                var bounds=StartupBounds(item);
                if(bounds.SqrDistance(player.transform.position)<=radius*radius||GeometryUtility.TestPlanesAABB(startupLivePlanes,bounds))PrepareStartupItem(item);
            }
        }
    }
}
