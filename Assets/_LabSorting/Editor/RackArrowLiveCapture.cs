using System.Collections.Generic;
using System.IO;
using System.Linq;
using LabSorting.Prototype;
using LabSorting.Sorting;
using LabSorting.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Frames come from the running preview's Game View. Leave the final low-roof rack on screen.
[InitializeOnLoad]
static class RackArrowLiveCapture
{
    const string Folder = "Logs/RackArrowPreview/RoofTest";
    const string Request = Folder + "/capture.request";
    const string ScenePath = "Assets/_LabSorting/Prototype/Scenes/RackArrow_Preview.unity";
    const string Restore = "LabSorting.RoofCapture.PreviousStartScene";
    const string Fresh = "LabSorting.RoofCapture.FreshPlay";
    const float ProbeHeight = 3f;
    const int FramesPerView = 18;

    sealed class RackView
    {
        public SortRack rack;
        public Bounds bounds;
        public float clearance;
        public string overhead;
    }

    static List<RackView> views;
    static RackView view;
    static int lowViews, frame;
    static bool openCaptured, openTried, aimed;
    static string firstRoof;
    static double next, deadline;
    static string shot;

    static RackArrowLiveCapture()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            string prior = SessionState.GetString(Restore, "<absent>");
            if (prior == "<absent>") return;
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(prior) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(prior);
            SessionState.EraseString(Restore);
        };
    }

    [MenuItem("Tools/Lab Sorting/Preview rack arrow under roofs")]
    static void Run()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Request, "capture");
        views = null;
        view = null;
        lowViews = 0;
        openCaptured = openTried = false;
        firstRoof = null;
        SessionState.EraseBool(Fresh);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        if (now < next) return;
        next = now + .1;
        if (!File.Exists(Request)) { EditorApplication.update -= Tick; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            SessionState.SetBool(Fresh, true);
            SessionState.SetString(Restore, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            EditorApplication.EnterPlaymode();
            return;
        }
        if (!EditorApplication.isPlaying || !Object.FindFirstObjectByType<RackArrowPreview>()) return;
        // Physics and audio caches are initialized on scene startup. A script reload in a
        // running preview is unsuitable for testing real pickup, navigation and placement.
        if (!SessionState.GetBool(Fresh, false))
        {
            EditorApplication.ExitPlaymode();
            next = now + 1;
            return;
        }
        var guide = Object.FindFirstObjectByType<MatchingRackGuide>();
        if (!guide || !guide.session || !guide.session.StartupReady || !guide.session.Active || guide.session.player.blocked) return;
        var session = guide.session;
        if (views == null)
        {
            views = session.racks.Where(r => r && r.gameObject.activeInHierarchy && r.CanAccept(session.Active.definition))
                .Select(Measure).Where(v => v != null)
                .OrderBy(v => v.clearance).ThenBy(v => Vector3.Distance(session.player.transform.position, v.rack.transform.position)).ToList();
            File.WriteAllLines(Folder + "/rack-clearances.txt", views.Select(Describe));
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        }
        if (view == null)
        {
            bool wantOpen = !openTried;
            var candidates = views.Where(v => wantOpen ? v.overhead == null : v.overhead != null);
            view = candidates.OrderBy(v => lowViews == 1 && v.overhead == firstRoof).FirstOrDefault();
            if (view == null)
            {
                if (wantOpen) { openTried = true; return; }
                Finish();
                return;
            }
            views.Remove(view);
            shot = wantOpen ? "open" : "low-" + (lowViews + 1);
            frame = 0;
            aimed = false;
            var t = view.rack.transform;
            var approach = t.position - t.forward * 2.85f + Vector3.up * .03f;
            session.player.character.Motor.SetPosition(approach);
            next = now + .45;
            deadline = now + 5;
            return;
        }
        if (!aimed)
        {
            var target = new Vector3(view.bounds.center.x, view.bounds.max.y - .28f, view.bounds.center.z);
            session.player.look.SnapToDirection(target - session.player.view.transform.position);
            aimed = true;
            next = now + .6;
            return;
        }
        var arrow = guide.label.transform.parent.Find("Animated rack arrow")?.GetComponent<TutorialRackArrow>();
        bool visible = guide.MarkerVisible && guide.MarkerIsPin && guide.MarkerRack == view.rack && arrow && arrow.enabled;
        if (visible)
        {
            var uiCamera = arrow.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : arrow.canvas.worldCamera;
            Vector2 tip = RectTransformUtility.WorldToScreenPoint(uiCamera, arrow.rectTransform.position);
            var pin = guide.MarkerScreenRect;
            if (Mathf.Abs(tip.x - pin.center.x) <= 1 && tip.y > pin.yMax && arrow.rectTransform.rect.width > 92)
            {
                if (frame == 0) File.WriteAllText(Folder + "/" + shot + "-rack.txt", Describe(view) + "\n");
                string prefix = Folder + "/" + shot;
                ScreenCapture.CaptureScreenshot(prefix + "-" + frame.ToString("00") + ".png");
                File.AppendAllText(prefix + "-rack.txt", $"frame={frame} width={arrow.rectTransform.rect.width:F1} height={arrow.rectTransform.rect.height:F1} tipX={tip.x:F2} pinX={pin.center.x:F2} gap={tip.y - pin.yMax:F2}\n");
                frame++;
                deadline = now + 5;
                if (frame < FramesPerView) return;
                if (view.overhead == null) openTried = openCaptured = true;
                else { if (lowViews == 0) firstRoof = view.overhead; lowViews++; }
                if (lowViews == 2) { Finish(); return; }
                view = null;
                next = now + .6;
                return;
            }
        }
        if (now < deadline) return;
        File.AppendAllText(Folder + "/skipped.txt", Describe(view) + " guide=" + guide.MarkerRack + "\n");
        view = null;
    }

    // Use the same frame geometry as MatchingRackGuide and measure from its top, not from the floor.
    static RackView Measure(SortRack rack)
    {
        var frameRenderers = rack.GetComponentsInChildren<MeshRenderer>().Where(rack.IsFrameRenderer).ToArray();
        if (frameRenderers.Length == 0) return null;
        var bounds = frameRenderers[0].bounds;
        foreach (var renderer in frameRenderers) bounds.Encapsulate(renderer.bounds);
        var origin = new Vector3(bounds.center.x, bounds.max.y + .015f, bounds.center.z);
        var result = new RackView { rack = rack, bounds = bounds, clearance = ProbeHeight };
        int mask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("SortingItem", "HeldItem");
        foreach (var hit in Physics.RaycastAll(origin, Vector3.up, ProbeHeight, mask, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance >= result.clearance || hit.normal.y > -.45f || hit.transform.IsChildOf(rack.transform)) continue;
            result.clearance = hit.distance;
            result.overhead = hit.collider.gameObject.name;
        }
        return result;
    }

    static string Describe(RackView v) =>
        $"{v.rack.name} | clearance={v.clearance:F3} m | above={v.overhead ?? "clear for 3 m"} | rackTop={v.bounds.max.y:F3}";

    static void Finish()
    {
        File.WriteAllText(Folder + "/finished.txt", $"open={openCaptured}, lowRoofViews={lowViews}\n");
        File.Delete(Request);
        SessionState.EraseBool(Fresh);
        EditorApplication.update -= Tick;
    }
}
