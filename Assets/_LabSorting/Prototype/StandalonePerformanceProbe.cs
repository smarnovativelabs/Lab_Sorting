#if LAB_PC_PROFILE && UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using LabSorting.Player;
using LabSorting.Sorting;
using LabSorting.UI;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LabSorting.Prototype
{
    // Only compiled into the explicitly requested PC diagnostic build.
    [DefaultExecutionOrder(32000)]
    public sealed class StandalonePerformanceProbe : MonoBehaviour
    {
        [Serializable] public class Phase
        {
            public string name,quality;
            public int frames,over33ms,over50ms,over100ms,targetFps;
            public float renderScale;
            public double medianMs,p95Ms,maxMs,batchMs,mainMs,playerMs,renderMs,draws,triangles,gcBytes,gcMaxMs,waitMs,physicsMs,renderLoopMs,renderCompleteMedianMs,renderCompleteP95Ms;
        }
        [Serializable] public class Report
        {
            public string context="Conservative Windows development-player rendering benchmark: explicit Camera.Render with UI to 1280x720, followed by synchronous 1-pixel ReadPixels to ensure GPU completion. D3D11/mobile quality asset; Editor closed. Readback adds overhead and serializes CPU/GPU; these are NOT normal displayed-window or Android FPS. No Deep Profile. Saves/ads/connectivity excluded. CPU markers overlap; -1 unavailable. Frame intervals include FPS cap; startup/load excluded.",gpu,cpu,pipeline;
            public int width,height,items;
            public List<Phase> phases=new List<Phase>();
        }
        struct Sample { public double frame,batch,renderComplete; public long main,player,render,draw,tri,gc,collect,wait,physics,renderLoop; }
        readonly string[] counterNames={"Main Thread","PlayerLoop","Render Thread","Draw Calls Count","Triangles Count","GC Allocated In Frame","GC.Collect","WaitForTargetFPS","Physics.Simulate","RenderLoop.Draw"};
        readonly ProfilerRecorder[] counters=new ProfilerRecorder[10];
        readonly Sample[] samples=new Sample[6000];
        SortingSession session; ItemBatchRenderer batch; FirstLaunchTour tour;
        RenderTexture renderTarget;
        Texture2D completionPixel;
        double renderCompleteMs;
        Report report=new Report(); string output; double deadline;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        static void MobileDefaults(){QualitySettings.SetQualityLevel(0,true);Application.runInBackground=true;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"--lab-profile");
            if(at<0||at+1>=args.Length)return;
            var probe=new GameObject("Standalone performance probe").AddComponent<StandalonePerformanceProbe>();
            probe.output=Path.GetFullPath(args[at+1]);Directory.CreateDirectory(probe.output);
            if(Application.productName!="LabSorting Performance QA")
            {probe.Fail("Expected isolated QA product name; refusing to modify game preferences.");return;}
            probe.deadline=Time.realtimeSinceStartupAsDouble+240;
            probe.StartCoroutine(probe.Guard(probe.Run()));
        }
        void Update(){if(Time.realtimeSinceStartupAsDouble>deadline)Fail("240-second watchdog expired");}
        void LateUpdate()
        {
            if(!renderTarget||!session)return;
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
            var camera=session.player.view;camera.enabled=true;
            camera.Render();camera.enabled=false;
            var previous=RenderTexture.active;RenderTexture.active=renderTarget;
            completionPixel.ReadPixels(new Rect(640,360,1,1),0,0,false);
            RenderTexture.active=previous;
            renderCompleteMs=(System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000d/System.Diagnostics.Stopwatch.Frequency;
        }
        void Status(string value){File.WriteAllText(Path.Combine(output,"status.txt"),value);}
        void Fail(string message){Status("FAILED: "+message);Debug.LogError(message);Application.Quit(2);enabled=false;}
        IEnumerator Guard(IEnumerator routine)
        {
            var stack=new Stack<IEnumerator>();stack.Push(routine);
            while(stack.Count>0)
            {
                bool moved;object value=null;
                try{moved=stack.Peek().MoveNext();if(moved)value=stack.Peek().Current;}
                catch(Exception ex){while(stack.Count>0)(stack.Pop() as IDisposable)?.Dispose();Fail(ex.ToString());yield break;}
                if(!moved){(stack.Pop() as IDisposable)?.Dispose();continue;}
                if(value is IEnumerator nested){stack.Push(nested);continue;}yield return value;
            }
        }
        void OpenCounters()
        {
            var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
            for(int i=0;i<counterNames.Length;i++)foreach(var h in handles)
                if(ProfilerRecorderHandle.GetDescription(h).Name==counterNames[i]){counters[i]=new ProfilerRecorder(h,1,ProfilerRecorderOptions.Default);counters[i].Start();break;}
        }
        long Value(int i)=>counters[i].Valid&&counters[i].Count>0?counters[i].LastValue:-1;
        static double P(IEnumerable<double> values,double p=.5){var a=values.OrderBy(x=>x).ToArray();return a.Length==0?-1:a[Math.Max(0,Math.Min(a.Length-1,(int)Math.Ceiling(a.Length*p)-1))];}
        static double Ms(long ns)=>ns<0?-1:ns/1000000d;
        IEnumerator Measure(string name,float seconds,bool isTour=false)
        {
            Status("MEASURING "+name);int count=0;
            double end=Time.realtimeSinceStartupAsDouble+seconds;
            while(Time.realtimeSinceStartupAsDouble<end&&count<samples.Length&&(!isTour||tour.IsRunning))
            {
                yield return null;
                samples[count++]=new Sample{frame=Time.unscaledDeltaTime*1000,batch=batch.PrepareMilliseconds,renderComplete=renderCompleteMs,
                    main=Value(0),player=Value(1),render=Value(2),draw=Value(3),tri=Value(4),gc=Value(5),collect=Value(6),wait=Value(7),physics=Value(8),renderLoop=Value(9)};
            }
            if(count<30||(isTour&&tour.IsRunning))throw new Exception("Insufficient/unfinished phase "+name);
            var rows=samples.Take(count).ToArray();var rp=(UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            if(!rows.Any(r=>r.batch>0)||P(rows.Select(r=>(double)r.draw))<=0)
                throw new Exception("Rendering validation failed: no measured game draws in "+name);
            report.phases.Add(new Phase{name=name,quality=LabDeviceQuality.Active.ToString(),frames=count,targetFps=Application.targetFrameRate,renderScale=rp.renderScale,
                over33ms=rows.Count(x=>x.frame>33.333),over50ms=rows.Count(x=>x.frame>50),over100ms=rows.Count(x=>x.frame>100),
                medianMs=P(rows.Select(x=>x.frame)),p95Ms=P(rows.Select(x=>x.frame),.95),maxMs=P(rows.Select(x=>x.frame),1),batchMs=P(rows.Select(x=>x.batch)),renderCompleteMedianMs=P(rows.Select(x=>x.renderComplete)),renderCompleteP95Ms=P(rows.Select(x=>x.renderComplete),.95),
                mainMs=P(rows.Select(x=>Ms(x.main))),playerMs=P(rows.Select(x=>Ms(x.player))),renderMs=P(rows.Select(x=>Ms(x.render))),draws=P(rows.Select(x=>(double)x.draw)),triangles=P(rows.Select(x=>(double)x.tri)),gcBytes=P(rows.Select(x=>(double)x.gc)),gcMaxMs=P(rows.Select(x=>Ms(x.collect)),1),waitMs=P(rows.Select(x=>Ms(x.wait))),physicsMs=P(rows.Select(x=>Ms(x.physics))),renderLoopMs=P(rows.Select(x=>Ms(x.renderLoop)))});
            File.WriteAllText(Path.Combine(output,"report.json"),JsonUtility.ToJson(report,true));
            using(var writer=new StreamWriter(Path.Combine(output,name+".csv")))
            {writer.WriteLine("frameMs,batchMs,mainNs,playerNs,renderNs,draws,triangles,gcBytes,gcCollectNs,waitNs,physicsNs,renderLoopNs,renderCompleteMs");foreach(var r in rows)writer.WriteLine(string.Join(",",new[]{r.frame,r.batch,r.main,r.player,r.render,r.draw,r.tri,r.gc,r.collect,r.wait,r.physics,r.renderLoop,r.renderComplete}.Select(x=>x.ToString("R",CultureInfo.InvariantCulture))));}
        }
        IEnumerator Settle(float seconds){double until=Time.realtimeSinceStartupAsDouble+seconds;while(Time.realtimeSinceStartupAsDouble<until)yield return null;}
        IEnumerator Run()
        {
            Status("INITIALIZING");session=FindFirstObjectByType<SortingSession>();
            while(!session||!session.Initialized)yield return null;
            if(session.persistence)throw new Exception("Unsafe fixture: persistence must be disabled");
            batch=session.GetComponent<ItemBatchRenderer>();tour=FindFirstObjectByType<FirstLaunchTour>();
            session.player.SendMessage("OnApplicationFocus",true);session.player.SetNetworkBlocked(false);session.player.SetTutorialBlocked(false);session.player.SetPickTutorialLocked(false);session.player.SetBlocked(false);
            Cursor.lockState=CursorLockMode.None;Cursor.visible=false;
            LabDeviceQuality.Select(LabQuality.High); // This build has a separate QA product/preferences namespace.
            if(QualitySettings.names[QualitySettings.GetQualityLevel()]!="Mobile")throw new Exception("Mobile quality tier was not retained in the build");
            renderTarget=new RenderTexture(1280,720,24);renderTarget.name="Standalone QA Render Target";
            completionPixel=new Texture2D(1,1,TextureFormat.RGB24,false);
            session.player.view.targetTexture=renderTarget;
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(canvas.isRootCanvas&&canvas.renderMode==RenderMode.ScreenSpaceOverlay)
                {canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=session.player.view;canvas.planeDistance=session.player.view.nearClipPlane+.05f;}
            report.gpu=SystemInfo.graphicsDeviceName;report.cpu=SystemInfo.processorType;report.items=session.items.Length;report.width=Screen.width;report.height=Screen.height;report.pipeline=QualitySettings.names[QualitySettings.GetQualityLevel()]+" / "+GraphicsSettings.currentRenderPipeline.name;
            OpenCounters();
            try
            {
                while(ItemBatchRenderer.WarmingUp)yield return null;
                tour.completionKey="LabSorting.PCProfile.Tour";PlayerPrefs.DeleteKey(tour.completionKey);tour.SendMessage("OnApplicationFocus",true);
                if(!tour.BeginTour())throw new Exception("Cannot begin first tour");
                yield return Measure("first-tour",40,true);
                yield return Settle(2);yield return Measure("idle-high",10);
                PlayerPrefs.DeleteKey(tour.completionKey);if(!tour.BeginTour())throw new Exception("Cannot repeat tour");
                yield return Measure("warm-tour",40,true);
                yield return Settle(2);
                var eye=session.player.view.transform.position;
                var item=session.items.Where(i=>i.name=="medicine-bottle-4"&&i.location==ItemLocation.Loose).OrderBy(i=>(i.hitbox.bounds.center-eye).sqrMagnitude).First(i=>{var d=i.hitbox.bounds.center-eye;return d.magnitude<session.reach&&Vector3.Angle(Vector3.ProjectOnPlane(d,Vector3.up),d)<60&&Physics.Raycast(eye,d.normalized,out var h,d.magnitude+.02f,~(1<<2),QueryTriggerInteraction.Ignore)&&h.collider.GetComponentInParent<SortItem>()==i;});
                session.player.look.enabled=false;
                for(int i=0;i<5;i++){session.player.look.SnapToDirection(item.hitbox.bounds.center-session.player.view.transform.position);yield return null;}
                session.enabled=false;
                foreach(var quality in new[]{LabQuality.High,LabQuality.Medium,LabQuality.Low})
                {
                    LabDeviceQuality.Select(quality);
                    foreach(var state in new[]{"off-a","on","off-b"})
                    {item.Highlight(state=="on");yield return Settle(2);yield return Measure(quality.ToString().ToLowerInvariant()+"-hover-"+state,8);}
                }
                item.Highlight(false);session.enabled=true;LabDeviceQuality.Select(LabQuality.High);
                if(!session.TryPick(item))throw new Exception("Pickup failed");
                yield return Settle(2);yield return Measure("held-item",10);
                var previous=RenderTexture.active;RenderTexture.active=renderTarget;
                var screenshot=new Texture2D(1280,720,TextureFormat.RGB24,false);screenshot.ReadPixels(new Rect(0,0,1280,720),0,0);screenshot.Apply();
                File.WriteAllBytes(Path.Combine(output,"gameplay.png"),screenshot.EncodeToPNG());RenderTexture.active=previous;Destroy(screenshot);
                yield return Settle(1);
                Status("COMPLETE");Application.Quit(0);
            }
            finally{foreach(var counter in counters)counter.Dispose();}
        }
    }
}
#endif
