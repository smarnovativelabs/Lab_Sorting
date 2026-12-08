#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using LabSorting.Sorting;
using LabSorting.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LabSorting.Prototype
{
    // Only the preview scene owns this component and its extra HUD graphic.
    [DefaultExecutionOrder(12100)]
    public sealed class RackArrowPreview : MonoBehaviour
    {
        const float MaxWidth = 108f;
        const float MaxHeight = 98f;
        MatchingRackGuide guide;
        SortingSession session;
        TutorialRackArrow arrow;
        RectTransform area;
        Camera uiCamera;
        RectTransform progressPlate;
        readonly Vector3[] corners = new Vector3[4];

        IEnumerator Start()
        {
            SceneManager.sceneLoaded += PrepareLab;
            yield return SceneManager.LoadSceneAsync("Assets/Scenes/Lab_Sorting.unity", LoadSceneMode.Additive);
            if (!session || !guide) yield break;
            while (!session.StartupReady || session.player.blocked) yield return null;

            var item = session.items.FirstOrDefault(i => i && i.definition && !i.definition.isRat &&
                i.location == ItemLocation.Loose && !i.Moving && !i.PickLocked);
            if (!item || !session.TryPick(item)) yield break;
            while (!LabRackRoutes.For(session).Ready) yield return null;
            var rack = MatchingRackGuide.FindRack(session, item.definition);
            if (!rack) yield break;
            var approach = rack.transform.position - rack.transform.forward * 2.8f + Vector3.up * .03f;
            session.player.character.Motor.SetPosition(approach);
            yield return null;
            session.player.look.SnapToDirection(rack.transform.position + Vector3.up * 1.65f - session.player.view.transform.position);
        }

        void PrepareLab(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != "Assets/Scenes/Lab_Sorting.unity") return;
            SceneManager.SetActiveScene(scene);
            session = FindFirstObjectByType<SortingSession>();
            guide = FindFirstObjectByType<MatchingRackGuide>();
            session.persistence = false;
            var settings = FindFirstObjectByType<SettingsTutorialPanel>();
            settings.autoTutorial = settings.promptForLanguage = false;
            FindFirstObjectByType<FirstLaunchTour>().autoPlay = false;
            FindFirstObjectByType<ServicePresentation>().automaticConnectivity = false;

            area = (RectTransform)guide.label.transform.parent;
            var canvas = area.GetComponentInParent<Canvas>();
            uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var graphic = new GameObject("Animated rack arrow", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TutorialRackArrow), typeof(UnityEngine.UI.Outline));
            graphic.transform.SetParent(area, false);
            arrow = graphic.GetComponent<TutorialRackArrow>();
            var progress = canvas.GetComponent<SortingHUD>()?.progress;
            if (progress) progressPlate = progress.rectTransform;
            graphic.transform.SetAsFirstSibling();
            arrow.rectTransform.pivot = new Vector2(.5f, 0);
            arrow.color = new Color(1f, .77f, .2f);
            arrow.raycastTarget = false;
            var outline = graphic.GetComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(.025f, .07f, .22f, 1);
            outline.effectDistance = new Vector2(2, -2);
            arrow.enabled = false;
        }

        void LateUpdate()
        {
            if (!arrow) return;
            arrow.enabled = guide && guide.MarkerVisible && guide.MarkerIsPin && guide.MarkerRack && PositionAbovePin();
        }

        bool PositionAbovePin()
        {
            var pin = guide.MarkerScreenRect;
            var rect = arrow.rectTransform;
            float scale = arrow.canvas.scaleFactor;
            float tipAtRest = pin.yMax + 5 * scale;
            float ceiling = Mathf.Min(Screen.safeArea.yMax, session.player.view.pixelRect.yMax);

            // The arrow is a HUD graphic. Room geometry cannot cut it off above the pin.
            // Reserve the sorted counter's space and the full stroke before moving the tip.
            if (progressPlate && progressPlate.gameObject.activeInHierarchy)
            {
                progressPlate.GetWorldCorners(corners);
                var lo = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[0]);
                var hi = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[2]);
                if (pin.center.x + MaxWidth * .5f * scale > lo.x && pin.center.x - MaxWidth * .5f * scale < hi.x && lo.y > pin.yMax)
                    ceiling = Mathf.Min(ceiling, lo.y);
            }
            float room = (ceiling - tipAtRest) / scale - 5;
            if (room < 18) return false;
            float travel = Mathf.Min(14, room * .14f);
            float height = Mathf.Min(MaxHeight, room - travel);
            float width = Mathf.Min(MaxWidth, height * 1.25f);
            float sideRoom = Mathf.Min(pin.center.x - Screen.safeArea.xMin, Screen.safeArea.xMax - pin.center.x);
            if (width * scale * .5f + 2 > sideRoom) return false;
            rect.sizeDelta = new Vector2(width, height);
            float bob = .5f - .5f * Mathf.Cos(Time.unscaledTime * Mathf.PI * 1.6f);
            var tip = new Vector2(pin.center.x, tipAtRest + bob * travel * scale);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, tip, uiCamera, out var local)) return false;
            rect.localPosition = local;
            return true;
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= PrepareLab;
            if (arrow) Destroy(arrow.gameObject);
        }
    }
}
#endif
