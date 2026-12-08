using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LabSorting.Services
{
    // Janitor connectivity probe/retry flow with Lab Sorting's mandatory online gate.
    public sealed class LabStartup : MonoBehaviour
    {
        public string gameplayScenePath="Assets/Scenes/Lab_Sorting.unity";
        public Text loadingLabel;
        public Image loadingFill;
        public bool autoLoad=true;
        public bool preloadStartupResources=true;
        public GameObject connectionRoot;
        public Text connectionMessage;
        public void RetryConnection(){LabTelemetry.Event("internet_retry","boot");if(connectivity)connectivity.CheckNow();}
        public bool Loading {get;private set;}
        public string Error {get;private set;}
        static InternetConnectivity connectivity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRuntime(){connectivity=null;}

        IEnumerator Start()
        {
            if(!autoLoad)yield break;
            LabSorting.UI.LoadingSceneFade.BeginLoading();
            if(!Application.CanStreamedLevelBeLoaded(gameplayScenePath))
            {
                Error="Gameplay scene is not included in Build Settings.";
                if(loadingLabel)loadingLabel.text="Unable to load the lab.";
                Debug.LogError(Error,this);yield break;
            }
            Loading=true;
            LabSorting.UI.LoadingSceneFade.Preserve(this);
            // Queue dependencies before the scene operation can pause at its activation gate.
            if(preloadStartupResources)
            {
                StartupTrace.Mark("resources.preload");
                LabSorting.Sorting.ItemMeshLodMap.Preload();
                LabLocalization.PreloadStartupFont();
            }
            // Read the scene while connectivity is being checked; activation still requires Online.
            StartupTrace.Mark("scene.request.begin");
            var load=SceneManager.LoadSceneAsync(gameplayScenePath,LoadSceneMode.Single);
            if(load==null)yield break;
            StartupTrace.Mark("scene.requested");load.completed+=_=>StartupTrace.Mark("scene.operation_complete");
            load.allowSceneActivation=false;
            if(loadingLabel)loadingLabel.text="Checking connection…";
            if(!connectivity)connectivity=FindFirstObjectByType<InternetConnectivity>();
            if(!connectivity)
            {
                var owner=new GameObject("Lab Connectivity");
                DontDestroyOnLoad(owner);
                connectivity=owner.AddComponent<InternetConnectivity>();
                yield return connectivity.InitializeRoutine();
            }
            bool waiting=false;
            while(!connectivity||!connectivity.IsReady||connectivity.Status!=ConnectivityStatus.Online)
            {
                StartupTrace.Observe(load);
                if(!waiting){waiting=true;LabTelemetry.Event("internet_gate_shown","boot");}
                if(connectionRoot)connectionRoot.SetActive(true);
                if(connectionMessage)connectionMessage.text=connectivity&&connectivity.Status==ConnectivityStatus.Offline?"Internet is required to play.\nReconnect, then tap RETRY.":"Checking internet connection...\nPlease wait or tap RETRY.";
                SetLoadingProgress(Mathf.Clamp01(load.progress/.9f)*.8f);
                yield return null;
            }
            StartupTrace.Mark("connection.ready");
            if(connectionRoot)connectionRoot.SetActive(false);if(waiting)LabTelemetry.Event("internet_restored","boot");
            // Boot precedes the gameplay localization owner; use the saved language without delaying loading.
            if(loadingLabel)loadingLabel.text="Loading lab…";
            float displayed=loadingFill?loadingFill.fillAmount/.8f:0;
            while(!load.isDone)
            {
                StartupTrace.Observe(load);
                displayed=Mathf.MoveTowards(displayed,Mathf.Clamp01(load.progress/.9f),Time.unscaledDeltaTime*2f);
                SetLoadingProgress(displayed*.8f);
                if(loadingLabel)loadingLabel.text=("Loading lab… ")+Mathf.RoundToInt(displayed*80)+"%";
                if(load.progress>=.9f){if(loadingLabel)loadingLabel.text="Preparing lab…";StartupTrace.Mark("activation.release");load.allowSceneActivation=true;while(!load.isDone)yield return null;yield break;}
                yield return null;
            }
        }
        public void SetLoadingProgress(float progress)
        {
            if(!loadingFill)return;
            // Crop a fixed-size image: never squeeze its end caps at low progress.
            loadingFill.enabled=true;
            loadingFill.type=Image.Type.Filled;
            loadingFill.fillMethod=Image.FillMethod.Horizontal;
            loadingFill.fillOrigin=0;
            loadingFill.fillAmount=Mathf.Clamp01(progress);
        }
    }

    // Opt-in diagnostics; no timers, collections or profiler samples are produced unless enabled.
    public static class StartupTrace
    {
        [System.Serializable] public sealed class Point {public string name;public double ms;public int frame;}
        [System.Serializable] public sealed class Cpu {public string name;public double ms;public int calls;}
        [System.Serializable] public sealed class Report {public string unity;public bool editor;public Point[] points;public Cpu[] cpu;}
        public static bool Enabled;
        static double began;
        static readonly System.Collections.Generic.List<Point> points=new System.Collections.Generic.List<Point>();
        static readonly System.Collections.Generic.Dictionary<string,Cpu> cpu=new System.Collections.Generic.Dictionary<string,Cpu>();
        public static double Clock=>System.Diagnostics.Stopwatch.GetTimestamp()*1000.0/System.Diagnostics.Stopwatch.Frequency;
        public static void Begin()
        {
            if(!Enabled)return;
            points.Clear();cpu.Clear();began=Clock;
            SceneManager.sceneLoaded-=SceneLoaded;SceneManager.sceneLoaded+=SceneLoaded;Mark("boot.begin");
        }
        static void SceneLoaded(Scene scene,LoadSceneMode mode){if(scene.name=="Lab_Sorting"){Mark("scene.loaded");SceneManager.sceneLoaded-=SceneLoaded;}}
        public static void Observe(AsyncOperation operation)
        {
            if(!Enabled||operation.progress<.9f)return;
            foreach(var point in points)if(point.name=="scene.read90")return;
            Mark("scene.read90");
        }
        public static void Mark(string name)
        {
            if(!Enabled)return;
            points.Add(new Point{name=name,ms=Clock-began,frame=Time.frameCount});
            UnityEngine.Profiling.Profiler.BeginSample("LabStartup.Trace."+name);UnityEngine.Profiling.Profiler.EndSample();
        }
        public static void AddCpu(string name,double milliseconds)
        {
            if(!Enabled)return;
            if(!cpu.TryGetValue(name,out var entry))cpu[name]=entry=new Cpu{name=name};entry.ms+=milliseconds;entry.calls++;
        }
        public static void AddWork(string name,double start){if(Enabled)AddCpu(name,Clock-start);}
        public static string Json()=>JsonUtility.ToJson(new Report{unity=Application.unityVersion,editor=Application.isEditor,points=points.ToArray(),cpu=new System.Collections.Generic.List<Cpu>(cpu.Values).ToArray()},true);
        public static void Stop(){Enabled=false;SceneManager.sceneLoaded-=SceneLoaded;}
    }
}
