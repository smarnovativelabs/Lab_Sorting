using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using LabSorting.Sorting;
namespace LabSorting.UI
{
    public sealed class LabRackRoutes:MonoBehaviour
    {
        public NavMeshData bakedData;
        NavMeshData data;NavMeshDataInstance instance;NavMeshPath path;AsyncOperation building;
        bool ownsData;
        readonly Vector3[] corners=new Vector3[256];
        void Awake(){path=new NavMeshPath();if(bakedData){data=bakedData;instance=NavMesh.AddNavMeshData(data);}}
        public bool Ready=>instance.valid;
        public static LabRackRoutes For(SortingSession session)
        {
            var routes=session.GetComponent<LabRackRoutes>();if(!routes)routes=session.gameObject.AddComponent<LabRackRoutes>();
            if(!routes.data&&routes.building==null)routes.Build(session);return routes;
        }
        void Build(SortingSession session)
        {
            var sources=new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources((Transform)null,~((1<<2)|LayerMask.GetMask("SortingItem","HeldItem")),NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);
            sources.RemoveAll(s=>!s.component||s.component.GetComponentInParent<SortItem>()||s.component.transform.IsChildOf(session.player.transform)||(s.component is Collider c&&c.isTrigger));
            if(sources.Count==0)return;
            var bounds=new Bounds(session.player.transform.position,Vector3.one);
            foreach(var source in sources)if(source.component is Collider c)bounds.Encapsulate(c.bounds);bounds.Expand(4);
            var settings=NavMesh.GetSettingsByIndex(0);settings.agentRadius=.25f;settings.agentHeight=1.6f;settings.agentClimb=.35f;settings.agentSlope=50;
            data=new NavMeshData(settings.agentTypeID);ownsData=true;
            building=NavMeshBuilder.UpdateNavMeshDataAsync(data,settings,sources,bounds);
            building.completed+=_=>{if(this&&data)instance=NavMesh.AddNavMeshData(data);building=null;};
        }
        public bool Route(Vector3 from,SortRack rack,out float distance,out Vector3 waypoint)
        {
            distance=float.PositiveInfinity;waypoint=rack.transform.position;
            if(!Ready||!NavMesh.SamplePosition(from,out var start,1.5f,NavMesh.AllAreas))return false;
            for(int side=-1;side<=1;side+=2)
            {
                var approach=rack.transform.TransformPoint(new Vector3(0,0,side*.9f));
                if(!NavMesh.SamplePosition(approach,out var target,1.2f,NavMesh.AllAreas)||Mathf.Abs(target.position.y-approach.y)>1.1f)continue;
                if(!NavMesh.CalculatePath(start.position,target.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)continue;
                int count=path.GetCornersNonAlloc(corners);
                // Extremely complex paths must not be silently truncated.
                var points=count==corners.Length?path.corners:corners;if(points!=corners)count=points.Length;
                float length=0;for(int i=1;i<count;i++)length+=Vector3.Distance(points[i-1],points[i]);
                if(length>=distance)continue;distance=length;waypoint=target.position;
                for(int i=1;i<count;i++)if(Vector3.Distance(from,points[i])>1){waypoint=points[i];break;}
            }
            return !float.IsInfinity(distance);
        }
        void OnDestroy(){if(instance.valid)instance.Remove();if(ownsData&&data){NavMeshBuilder.Cancel(data);Destroy(data);}}
    }
}
