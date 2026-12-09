#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using LabSorting.Sorting;
using LabSorting.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LabSorting.Prototype
{
    // Stage an isolated demonstration of the normal gameplay guide.
    [DefaultExecutionOrder(12100)]
    public sealed class RackArrowPreview : MonoBehaviour
    {
        SortingSession session;
        public bool Staged { get; private set; }

        IEnumerator Start()
        {
            SceneManager.sceneLoaded += PrepareLab;
            yield return SceneManager.LoadSceneAsync("Assets/Scenes/Lab_Sorting.unity", LoadSceneMode.Additive);
            if (!session) yield break;
            while (!session.StartupReady || session.player.blocked) yield return null;

            var item = session.items.FirstOrDefault(i => i && i.definition && i.definition.displayName == "Spool Bandage" &&
                i.location == ItemLocation.Loose && !i.Moving && !i.PickLocked);
            if (!item || !session.TryPick(item)) yield break;
            while (!LabRackRoutes.For(session).Ready) yield return null;
            var rack = MatchingRackGuide.FindRack(session, item.definition);
            if (!rack) yield break;
            var approach = rack.transform.position - rack.transform.forward * 2.8f + Vector3.up * .03f;
            session.player.character.Motor.SetPosition(approach);
            yield return null;
            session.player.look.SnapToDirection(rack.transform.position + Vector3.up * 1.65f - session.player.view.transform.position);
            Staged = true;
        }

        void PrepareLab(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != "Assets/Scenes/Lab_Sorting.unity") return;
            SceneManager.SetActiveScene(scene);
            session = FindFirstObjectByType<SortingSession>();
            session.persistence = false;
            var settings = FindFirstObjectByType<SettingsTutorialPanel>();
            settings.autoTutorial = settings.promptForLanguage = false;
            FindFirstObjectByType<FirstLaunchTour>().autoPlay = false;
            FindFirstObjectByType<ServicePresentation>().automaticConnectivity = false;
        }

        void OnDestroy() => SceneManager.sceneLoaded -= PrepareLab;
    }
}
#endif
