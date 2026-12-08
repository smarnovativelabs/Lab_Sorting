using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using LabSorting.Sorting;
using LabSorting.Services;
namespace LabSorting.UI
{
    // Retain the authored boot canvas across scene activation; never introduce a second loading design.
    public sealed class LoadingSceneFade:MonoBehaviour
    {
        static LoadingSceneFade instance;
        static double began;
        static bool timing;
        public const float TargetSeconds=4f;
        public static bool IsCovering=>instance;
        public static double ElapsedMilliseconds=>timing?(Time.realtimeSinceStartupAsDouble-began)*1000:0;
        public static double LastLoadingMilliseconds {get;private set;}
        public static double LastControlsReadyMilliseconds {get;private set;}
        CanvasGroup group;
        LabStartup boot;
        SortingSession session;
        bool revealing;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRuntime(){instance=null;began=0;timing=false;LastLoadingMilliseconds=LastControlsReadyMilliseconds=0;}
        public static void BeginLoading(){began=Time.realtimeSinceStartupAsDouble;timing=true;LastLoadingMilliseconds=LastControlsReadyMilliseconds=0;StartupTrace.Begin();}
        public static void RecordControlsReady()
        {
            if(!timing||IsCovering||LastControlsReadyMilliseconds>0)return;
            LastControlsReadyMilliseconds=ElapsedMilliseconds;
            StartupTrace.Mark("controls.ready");
            Debug.Log($"Lab controls ready from boot: {LastControlsReadyMilliseconds:F0} ms (includes connection/language/intro waits)");
        }
        public static void Preserve(LabStartup startup)
        {
            if(instance)return;
            var canvas=startup.loadingLabel?startup.loadingLabel.GetComponentInParent<Canvas>():null;
            if(!canvas)return;
            canvas=canvas.rootCanvas;
            DontDestroyOnLoad(canvas.transform.root.gameObject);
            DontDestroyOnLoad(startup.transform.root.gameObject);
            instance=canvas.gameObject.AddComponent<LoadingSceneFade>();instance.boot=startup;
            instance.group=canvas.GetComponent<CanvasGroup>();if(!instance.group)instance.group=canvas.gameObject.AddComponent<CanvasGroup>();
            instance.group.alpha=1;instance.group.blocksRaycasts=true;canvas.sortingOrder=2000;
            if(!canvas.GetComponent<GraphicRaycaster>())canvas.gameObject.AddComponent<GraphicRaycaster>();
        }
        public static void EnsureForGameplay(SortingSession session)
        {
            if(!instance)
            {
                // Direct gameplay entry is an Editor/test path, with no boot artwork to replace.
                BeginLoading();instance=new GameObject("Startup readiness").AddComponent<LoadingSceneFade>();
            }
            var fade=instance;fade.session=session;
            if(fade.boot){var listener=fade.boot.GetComponent<AudioListener>();if(listener)listener.enabled=false;}
            if(!fade.revealing){fade.revealing=true;fade.StartCoroutine(fade.Reveal());}
        }
        void Update()
        {
            if(!session||!boot)return;
            boot.SetLoadingProgress(.8f+.2f*session.StartupProgress);
            if(boot.loadingLabel)boot.loadingLabel.text="Loading lab… "+Mathf.RoundToInt((.8f+.2f*session.StartupProgress)*100)+"%";
        }
        IEnumerator Reveal()
        {
            while(session&&!session.StartupReady)yield return null;
            if(!session){Cleanup();yield break;}
            StartupTrace.Mark("fade.begin");
            if(boot)boot.SetLoadingProgress(1);
            // The renderer already rendered under this canvas during warmup. No extra hold or black transition.
            if(group)for(float t=0;t<.12f;t+=Time.unscaledDeltaTime){group.alpha=1-t/.12f;yield return null;}
            LastLoadingMilliseconds=ElapsedMilliseconds;
            StartupTrace.Mark("loading.hidden");
            session.player.SetStartupBlocked(false);
            Debug.Log($"Lab loading visible from boot: {LastLoadingMilliseconds:F0} ms");
            Cleanup();
        }
        void Cleanup(){if(boot&&boot.gameObject!=gameObject)Destroy(boot.gameObject);Destroy(gameObject);}
        void OnDestroy(){if(instance==this)instance=null;}
    }
}
