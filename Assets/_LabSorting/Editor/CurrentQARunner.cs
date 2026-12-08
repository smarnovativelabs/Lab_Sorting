using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
namespace LabSorting.Editor
{
    [InitializeOnLoad]
    public sealed class CurrentQARunner : ICallbacks
    {
        static TestRunnerApi api;static string report;
        // Unity keeps test jobs across domain reloads, while our static API reference is reset.
        static readonly System.Reflection.MethodInfo isRunActive=typeof(TestRunnerApi).GetMethod(
            "IsRunActive",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public);
        static CurrentQARunner(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string request="Logs/CurrentQA.request";
            if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||api)return;
            if(isRunActive!=null && (bool)isRunActive.Invoke(null,null))return;
            var lines=File.ReadAllLines(request);File.Delete(request);report=lines[0];
            File.WriteAllText(report+".progress","START "+DateTime.UtcNow.ToString("O")+"\n");
            api=ScriptableObject.CreateInstance<TestRunnerApi>();api.RegisterCallbacks(new CurrentQARunner());
            var filter=new Filter{testMode=TestMode.EditMode,assemblyNames=new[]{"LabSorting.Tests"}};
            if(lines.Length>1)filter.testNames=lines.Skip(1).Where(s=>s.Length>0).ToArray();
            api.Execute(new ExecutionSettings(filter));
        }
        public void RunStarted(ITestAdaptor t){}
        public void TestStarted(ITestAdaptor t){if(!t.IsSuite)File.AppendAllText(report+".progress","RUN "+t.FullName+"\n");}
        public void TestFinished(ITestResultAdaptor r)
        {
            if(r.Test.IsSuite)return;
            File.AppendAllText(report+".progress",r.TestStatus+" "+r.FullName+"\n");
            if(r.TestStatus==TestStatus.Failed)File.AppendAllText(report+".failures",r.FullName+"\n"+r.Message+"\n"+r.StackTrace+"\n");
        }
        public void RunFinished(ITestResultAdaptor r)
        {
            TestRunnerApi.SaveResultToFile(r,report);File.AppendAllText(report+".progress","DONE passed="+r.PassCount+" failed="+r.FailCount+"\n");
            api.UnregisterCallbacks(this);UnityEngine.Object.DestroyImmediate(api);api=null;
        }
    }
}

namespace LabSorting.Editor
{
    // Read captured samples after loading, keeping analysis/CSV allocations outside the measured path.
    public static class StartupProfilerCapture
    {
        static bool active,oldEnabled,oldEditor,oldDeep;
        static int first;
        static string prefix;
        static System.Reflection.PropertyInfo frameCountProperty;
        static object oldFrameCount;
        public static void Begin(string output)
        {
            prefix=output;Directory.CreateDirectory(Path.GetDirectoryName(output));
            oldEnabled=UnityEditorInternal.ProfilerDriver.enabled;
            oldEditor=UnityEditorInternal.ProfilerDriver.profileEditor;
            oldDeep=UnityEditorInternal.ProfilerDriver.deepProfiling;
            var settings=typeof(UnityEditorInternal.ProfilerDriver).Assembly.GetType("UnityEditorInternal.ProfilerUserSettings");
            frameCountProperty=settings?.GetProperty("framesCount",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);
            if(frameCountProperty?.CanWrite==true){oldFrameCount=frameCountProperty.GetValue(null);frameCountProperty.SetValue(null,2000);}
            first=UnityEditorInternal.ProfilerDriver.lastFrameIndex+1;
            UnityEditorInternal.ProfilerDriver.profileEditor=false;
            UnityEditorInternal.ProfilerDriver.deepProfiling=false;
            UnityEditorInternal.ProfilerDriver.enabled=true;
            Services.StartupTrace.Enabled=true;active=true;
        }
        public static void Restore()
        {
            if(!active)return;active=false;Services.StartupTrace.Stop();
            UnityEditorInternal.ProfilerDriver.enabled=oldEnabled;
            UnityEditorInternal.ProfilerDriver.profileEditor=oldEditor;
            UnityEditorInternal.ProfilerDriver.deepProfiling=oldDeep;
            if(oldFrameCount!=null&&frameCountProperty?.CanWrite==true)frameCountProperty.SetValue(null,oldFrameCount);
        }
        static string Quote(string value)=>"\""+(value??"").Replace("\"","\"\"")+"\"";
        public static bool HasFinishedFrame()
        {
            int last=UnityEditorInternal.ProfilerDriver.lastFrameIndex;
            for(int frame=last;frame>=Math.Max(UnityEditorInternal.ProfilerDriver.firstFrameIndex,last-100);frame--)
            for(int thread=0;;thread++)
            using(var data=UnityEditorInternal.ProfilerDriver.GetRawFrameDataView(frame,thread))
            {
                if(!data.valid)break;
                if(data.threadName!="Main Thread")continue;
                for(int i=data.sampleCount-1;i>=0;i--)
                {
                    var name=data.GetSampleName(i);
                    if(name=="LabStartup.Trace.loading.hidden")return true;
                    if(name=="LabStartup.Trace.boot.begin")return false;
                }
            }
            return false;
        }
        public static void Finish()
        {
            try
            {
                File.WriteAllText(prefix+"-timeline.json",Services.StartupTrace.Json());
                int last=UnityEditorInternal.ProfilerDriver.lastFrameIndex;
                int available=UnityEditorInternal.ProfilerDriver.firstFrameIndex;
                UnityEditorInternal.ProfilerDriver.enabled=false;
                int beginFrame=-1,endFrame=-1;
                // Enter Play Mode may clear history/reset indices. Locate this run by its
                // actual samples rather than assuming profiler indices match Time.frameCount.
                for(int frame=available;frame<=last;frame++)
                for(int thread=0;;thread++)
                using(var data=UnityEditorInternal.ProfilerDriver.GetRawFrameDataView(frame,thread))
                {
                    if(!data.valid)break;
                    if(data.threadName!="Main Thread")continue;
                    for(int i=0;i<data.sampleCount;i++)
                    {
                        var name=data.GetSampleName(i);
                        if(name=="LabStartup.Trace.boot.begin"){beginFrame=frame;endFrame=-1;}
                        if(name=="LabStartup.Trace.loading.hidden"&&beginFrame>=0)endFrame=frame;
                    }
                }
                var rows=new System.Text.StringBuilder("frame,thread,name,parent,ms,self_ms,calls\n");
                var aggregates=new System.Collections.Generic.Dictionary<string,(double total,double self,int calls)>();
                bool sawBoot=false,sawHidden=false;int frames=0;
                for(int frame=beginFrame;beginFrame>=0&&endFrame>=beginFrame&&frame<=endFrame;frame++)
                {
                    for(int thread=0;;thread++)
                    {
                        using(var data=UnityEditorInternal.ProfilerDriver.GetRawFrameDataView(frame,thread))
                        {
                            if(!data.valid)break;
                            bool main=data.threadName=="Main Thread";
                            if(main)frames++;
                            var ends=new System.Collections.Generic.Stack<int>();var parents=new System.Collections.Generic.Stack<string>();
                            for(int i=0;i<data.sampleCount;i++)
                            {
                                while(ends.Count>0&&i>ends.Peek()){ends.Pop();parents.Pop();}
                                string name=data.GetSampleName(i),parent=parents.Count>0?parents.Peek():"";
                                if(name=="LabStartup.Trace.boot.begin")sawBoot=true;
                                if(name=="LabStartup.Trace.loading.hidden")sawHidden=true;
                                double ms=data.GetSampleTimeMs(i),self=ms;int end=i+data.GetSampleChildrenCountRecursive(i);
                                for(int child=i+1;child<=end;child+=1+data.GetSampleChildrenCountRecursive(child))self-=data.GetSampleTimeMs(child);
                                self=Math.Max(0,self);
                                string key=data.threadName+"\t"+name+"\t"+parent;
                                aggregates.TryGetValue(key,out var a);aggregates[key]=(a.total+ms,a.self+self,a.calls+1);
                                if(ms>=.1||name.StartsWith("LabStartup.Trace."))rows.Append(frame).Append(',').Append(Quote(data.threadName)).Append(',').Append(Quote(name)).Append(',').Append(Quote(parent)).Append(',').Append(ms.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)).Append(',').Append(self.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)).Append(",1\n");
                                if(end>i){ends.Push(end);parents.Push(name);}
                            }
                        }
                    }
                }
                using(var file=File.Create(prefix+"-samples.csv.gz"))
                using(var zip=new System.IO.Compression.GZipStream(file,System.IO.Compression.CompressionLevel.Fastest))
                using(var writer=new StreamWriter(zip))writer.Write(rows.ToString());
                var totals=new System.Text.StringBuilder("thread,name,parent,inclusive_ms,self_ms,calls\n");
                foreach(var pair in aggregates.OrderByDescending(p=>p.Value.self))
                {
                    var names=pair.Key.Split('\t');totals.Append(Quote(names[0])).Append(',').Append(Quote(names[1])).Append(',').Append(Quote(names[2])).Append(',').Append(pair.Value.total.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)).Append(',').Append(pair.Value.self.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)).Append(',').Append(pair.Value.calls).Append('\n');
                }
                File.WriteAllText(prefix+"-cpu.csv",totals.ToString());
                File.WriteAllText(prefix+"-capture.txt",$"Unity {Application.unityVersion}; Editor Play Mode; deep profiling OFF; requested first={first}; available first={available}; last={last}; begin={beginFrame}; end={endFrame}; main frames={frames}; boot marker={sawBoot}; hidden marker={sawHidden}\n");
                if(!sawBoot||!sawHidden)throw new InvalidOperationException("Profiler capture missed a boundary; inspect capture metadata before interpreting timings.");
                Debug.Log("STARTUP_PROFILE_CAPTURE "+prefix+" frames="+frames);
            }
            finally{Restore();}
        }
    }
}
