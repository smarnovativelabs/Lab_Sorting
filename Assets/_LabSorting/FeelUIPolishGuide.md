# Feel UI polish: reusable project guide

Saved: 2026-12-02. Scope: research, project audit, and future implementation recipes. No new runtime effects were implemented or play-tested in this research pass.

Companion reference: [DOTween Pro + Feel knowledge](DOTweenFeelKnowledge.md), including verified local Pro configuration, coordination patterns, and the later successful video metadata check.

## User intent

Make the UI more juicy and polished by using More Mountains Feel effectively. Explore a broad range of effects and retain the findings so future work can build on them. Aim for responsive taps, satisfying rewards, coordinated transitions, and expressive success/error feedback. Prioritize meaningful, readable effects over adding every effect to every interaction.

## Reference and evidence

- User video: https://www.youtube.com/watch?v=gK_7etknD4k
- The official [Getting started tutorial](https://feel-docs.moremountains.com/getting-started.html) embeds that exact video ID. Its written walkthrough was accessible. A later direct public-page request verified the video's title, creator, duration, and description chapter timestamps; playback remained inaccessible and caption endpoints returned empty bodies. See the companion reference for the verified chapter navigation. These are not full-video viewing or transcript notes.
- [MMF Player](https://feel-docs.moremountains.com/mmf-player.html): sequence authoring, playback, lifecycle, timing, and legacy naming.
- [Feedback catalogue](https://feel-docs.moremountains.com/list_mmfeedbacks.html): discovery reference; check the installed classes before choosing a feature.
- [Recipes](https://feel-docs.moremountains.com/recipes.html): setup examples for particles, camera feedback, and other effects.
- [Custom feedbacks](https://feel-docs.moremountains.com/creating_mmfeedbacks.html): extension guidance if a project-specific adapter is needed.

Local source observations below are the authority for this project's existing behavior. Numerical recipes are proposed design starting points, not vendor presets or measured device results.

## Installed baseline

- Unity `6000.3.13f1` (`ProjectSettings/ProjectVersion.txt`).
- URP `17.3.0`, Cinemachine `3.1.7`, uGUI `2.0.0`, localization `1.5.14` (`Packages/manifest.json`).
- Imported folders: `Assets/Feel/MMFeedbacks`, `Assets/Feel/MMTools`, `Assets/Feel/NiceVibrations`. Exact installed Feel release was not established; do not label it with the website's version.
- Online docs displayed Feel 6.4; their current installation recipe names Unity 6000.5.0f1 or higher. This project is on 6000.3.13f1: do not assume a plugin upgrade is compatible or required.
- A search of `Assets/_LabSorting/Core` found no `MMF_` or `MoreMountains` references. Existing feedback primarily uses custom code, DOTween, and `Lofelt.NiceVibrations`. This does not prove there are no serialized MMF players in scenes/prefabs; inspect those when implementing.
- Important HUD labels use `UnityEngine.UI.Text`, including the wallet and sorted-count increment. TMP feedbacks cannot directly target these; do not migrate text components merely to get a count animation.

## Existing owners to coordinate with

Paths below are relative to `Assets/_LabSorting/`.

| Area | Current code and behavior | Integration implication |
| --- | --- | --- |
| Buttons | `Core/UI/UIButtonMotion.cs`: 0.92 press scale, 0.045 release overshoot over 0.16 s; optional 0.06 pulse over 2 s; unscaled time; preserves configured rest scale and compensates hit area | Keep this as the button-scale owner. Add a glow/icon child for Feel or deliberately replace the owner while preserving sizing and touch behavior. |
| Panel transitions | `Core/UI/DesignerPanelMotion.cs`: scale 0.94 to 1 over 0.24 s, short slide, 0.20 s fade, staggered offer fades; 0.12 s close; cleanup on disable | Coordinate with `AnimatedPanelClose` and modal owners. Do not run a second scale/fade sequence on the same card. |
| Cash | `Core/UI/WalletJuice.cs`: pooled six-coin default, stagger 0.05 s, flight duration field 0.55 s, separate bump target; quiet period for restore | Keep wallet number changes in `EconomyHUD`; enrich an independent child highlight. Existing bump deliberately avoids `UIButtonMotion`. |
| Sorted progress | `Core/UI/SortedProgressFeedback.cs`: waits for `ItemPlacementArrived`, merges increments, synchronizes on reset/background | Do not trigger a second increment on logical `ItemPlaced`. Keep displayed count ownership and arrival timing. |
| Rack celebration | `Core/UI/SortingCelebration.cs`: pooled 18-piece default confetti, ~0.9 s sequence, triggered by `SortingFeedback.RackCelebrated` | Add a coordinated accent to this celebration, not another unsynchronized confetti system. |
| Sorting audio/haptics | `Core/Sorting/SortingFeedback.cs` and partial files: action cues, impact timing, preference checks, throttling, reset handling | Route through the existing service or explicitly transfer ownership. Preserve `LabSorting.Sound` and `LabSorting.Haptics`. |
| UI audio | `Core/UI/UISoundFeedback.cs` calls `LabSoundscape.Click` through Button.onClick | Avoid an extra Feel click sound on that same event. |
| Hold interactions | `Core/UI/SortingHoldButton.cs` | PICK/PLACE act on press and can repeat; do not wire the same action again on release/onClick. |

## Useful feedbacks confirmed in local source

Search exact class filenames inside `Assets/Feel/MMFeedbacks` when implementing.

| Goal | Available classes | Best fit here |
| --- | --- | --- |
| Pop, bounce, elastic settling | `MMF_Scale`, `MMF_ScaleSpring`, `MMF_SquashAndStretch`, `MMF_SquashAndStretchSpring` | Child icons, reward badges, completion art. |
| Slide, nudge, wobble | `MMF_Position`, `MMF_PositionShake`, `MMF_PositionSpring`, `MMF_Rotation`, `MMF_RotationShake`, `MMF_RotationSpring` | Short rejection nudge or decorative card motion. `MMF_Position.Spaces.RectTransform` exists. |
| Fade, tint, fill | `MMF_CanvasGroup`, `MMF_Image`, `MMF_ImageAlpha`, `MMF_ImageFill`, `MMF_GraphicCrossFade`, `MMF_TextColor` | Highlight overlays, progress accents, selection changes. |
| UI shape and texture | `MMF_RectTransformSizeDelta`, `MMF_RectTransformOffset`, `MMF_ImageSprite`, `MMF_ImageTextureOffset`, `MMF_ImageMaterial` | Badge reveal, sprite swap, optional sheen with a suitable material. Avoid fighting layout-driven dimensions. |
| TextMesh Pro effects | `MMF_TMPCountTo`, `MMF_TMPTextReveal`, `MMF_TMPColor`, `MMF_TMPAlpha`, `MMF_TMPCharacterSpacing` | Only on actual TMP components; existing legacy Text counters retain their current formatter. |
| Particles | `MMF_Particles`, `MMF_ParticlesInstantiation` | World sparkle/burst; UI particles need a suitable canvas rendering solution. `Assets/AssetKits/ParticleImage` is present, but integration has not been verified. |
| Audio | `MMF_Sound`, `MMF_MMSoundManagerSound` | Future centralized cue authoring, with existing mute/routing preserved. |
| Haptics | `MMF_NVPreset`, `MMF_NVEmphasis`, `MMF_NVClip`, `MMF_NVContinuous`, `MMF_NVControl` | Selection/light success accents. `MMF_Haptics` explicitly marks itself deprecated. |
| Sequence/event coordination | `MMF_Pause`, `MMF_HoldingPause`, `MMF_Events` | Group a visual sequence; keep game transactions outside it. |
| Camera/URP accents | `MMF_CinemachineImpulse`, `MMF_Bloom_URP`, `MMF_Vignette_URP` | Optional milestone experiments after device profiling. Local Cinemachine feedback supports `MM_CINEMACHINE3`; confirm project defines and listeners. |

Source-file presence does not guarantee a feedback's optional dependency, compile define, target, or shaker is configured in the running scene.

## Proposed effect recipes

All timings and amplitudes below require visual tuning at the project's reference resolution and on a phone. Prefer 1-3 coordinated layers per routine event, with stronger sequences reserved for achievements.

| Priority / event | Suggested recipe | Ownership and trigger |
| --- | --- | --- |
| P1: button feedback | Preserve current press/pop; fade a child highlight 0 to 0.15 to 0 over 0.12-0.18 s. Optional decorative icon rotation of 2-3 degrees settling in 0.18 s. | `UIButtonMotion` remains scale owner; skip disabled controls; use existing click sound. |
| P1: selection | Brief child outline/tint pulse over 0.15-0.22 s; icon scale peak 1.04, back to rest. | Trigger only on a real category change; preserve clear persistent selected styling. |
| P1: rejection | Nudge a child visual 4-6 reference pixels sideways, settle over 0.18-0.24 s; short warning tint plus existing rejection cue. | Failed transaction only; coalesce repeated/held rejection; avoid moving the hit target or shaking the camera. |
| P1: wallet arrival | Keep pooled coin flight/count-up; flash a small rim highlight when coins arrive, with a 1.05-1.08 child badge pop over ~0.20 s. | Coordinate with `WalletJuice.bump`; suppress on loading/restore and spending. |
| P1: progress arrival | Brief fill/outline brighten, ~0.15 s, when the existing increment merges into the badge. | Extend `SortedProgressFeedback`; do not add a second counter or duplicate the progress-scale pulse. |
| P2: modal opening | If transitioning ownership to Feel, match current 0.94 to 1 scale, 0.20-0.24 s fade/slide and ~0.05 s child staggering first; tune a small overshoot afterward. | Keep modal input locks, close callbacks, cleanup and responsive positioning in the controller. |
| P2: Search/Magnet | One activation ring and child-icon pop; soft sustained indicator while active; small completion accent after the result. | Confirm success before reward-like feedback; failed/no-charge use must read as failure. Coalesce magnet batches. |
| P2: rack complete | Existing confetti + label accent, followed by one reward badge spring; stagger accents by 0.06-0.10 s. | Use `RackCelebrated`; preserve reset/background cancellation. |
| P2: level complete | Card entrance, brief art squash/stretch, existing celebration, sequential stat reveal at 0.06-0.10 s intervals. | Completion acknowledgement/reward remains transaction-owned; do not replay on restore. |
| P3: tutorial cue | Gentle 1.00 to 1.03 child pulse with a 1.4-2 s period, only while the action needs attention. | Coordinate with guided tutorial and existing idle pulse; stop on completion, occlusion, or modal change. |
| P3: optional richness | Small isolated sheen, bounded UI sparkles, or a very mild milestone camera impulse. | Choose only after comparing against the simpler version on target hardware; avoid persistent full-screen distortion. |

## Implementation workflow for the next session

1. Inspect the active designer scene/prefab and the exact component controlling each property. The README contains historical behavior; current code and scene wiring take precedence.
2. Begin with one button child highlight, one rejection nudge, and one wallet/progress accent. Compare in Play mode before expanding.
3. Use a small `MMF_Player` per semantic event, with explicit targets. Name proposed reusable presets `UI_Select`, `UI_Reject`, `UI_RewardArrival`, and `UI_Milestone`; these presets do not exist yet.
4. Set UI playback to unscaled time, initialize after runtime target binding, and use deterministic success/failure cues. Allow randomness only in decorative variation.
5. Configure overlap/retrigger behavior deliberately. Use per-event cooldowns or merge repeated cues; do not restart a long reward sequence on every magnet item.
6. The installed player exposes `StopFeedbacksOnDisable` and `RestoreInitialValuesOnDisable`, both defaulting false. Set lifecycle behavior deliberately and verify each selected feedback restores its properties. `ResetFeedbacks()` is not a substitute for checking visual restoration.
7. Keep game state changes, save operations, purchases and input locks in existing controllers. Feedback playback/completion must not decide whether an item or reward was granted.
8. If a custom adapter is necessary, add it under project-owned code. Extend a suitable feedback or use an event bridge; avoid editing vendor files. The official custom-feedback guide recommends inheritance for variants to reduce upgrade loss.
9. Save reusable prefab/Inspector configurations with bound targets and document ownership. For copying MMF sequences, use the player's own Copy all/Paste workflow described in the official player docs.

## Checks before calling an implementation finished

- Tap, hold, drag off, multi-touch, disabled control, rapid repeated input, and customized control sizes keep working; decoration must not intercept raycasts.
- Open/close/reopen a panel mid-animation; pause at timeScale zero; background/resume; disable/re-enable; restore a save mid-reward. Confirm correct final alpha, scale, position and input blocking.
- Sound/haptics off remains off. One event produces one intended cue; no phantom wallet reward on load and no delayed cue after a scene closes.
- Check safe areas, narrow phones, long translations, Arabic/RTL, and large text. Avoid animating layout anchors or text size in ways that invalidate fitting.
- Reuse pools/cached sources and bound particle/voice counts. Profile actual target Android hardware for frame time, GC and overdraw; vendor availability is not performance evidence.
- Run existing affected checks, especially button/hold, wallet, progress, modal, restore and localization checks; add regression coverage only for newly introduced behavior. This research pass ran no Unity tests because it changes documentation only.

## Resume prompt

"Read AGENTS.md and Assets/_LabSorting/FeelUIPolishGuide.md. Inspect the current UI owners and active scene, then implement the highest-value Feel accents with reusable settings, preserving input, sound/haptic preferences, localization and restore behavior. Start with buttons, rejection, wallet and sorted progress; verify visually and on the target device where available."
