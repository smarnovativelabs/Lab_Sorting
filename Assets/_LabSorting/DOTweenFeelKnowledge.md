# DOTween Pro + Feel: retained working knowledge

Saved 2026-12-02 for future Lab Sorting work. This is research and implementation guidance, not a record of new shipped effects. Read alongside [FeelUIPolishGuide.md](FeelUIPolishGuide.md), which maps existing UI owners and proposed effect recipes.

## Evidence and the supplied video

User reference: [Feel Tutorial: Getting Started](https://www.youtube.com/watch?v=gK_7etknD4k), by More Mountains, duration 35:23 (2,123 seconds).

A direct public YouTube-page read succeeded after browser automation and the web reader failed. Title, creator, duration, description, and an English automatic-caption track were retrieved. Both the JSON-format and raw caption requests returned HTTP 200 with empty bodies. Browser playback could not connect. Therefore: metadata and chapter navigation are verified; full audiovisual content and transcript are NOT reviewed. Do not describe this as having watched the full video. Do not save temporary caption signatures/URLs as reusable sources.

Selected navigation points below come from the creator's description, with topic names paraphrased. They are starting points for a future viewing, not claims about observed footage:

| Timestamp | Topic indicated by description |
| --- | --- |
| 7:35 | First effect integration |
| 13:38 | Expanding the effect stack |
| 17:50 | How effect receivers work |
| 23:50 | Additional tools |
| 32:30 | Event-based triggering |

The description identifies this as a Feel introduction and links the [written walkthrough](https://feel-docs.moremountains.com/getting-started.html). It does not establish that the video teaches DOTween Pro. DOTween Pro guidance here comes separately from Demigiant documentation and installed source.

The written Feel walkthrough demonstrates separating a visual child from gameplay physics, triggering different players for different actions, and combining transform motion, cached audio, camera response, and receivers for post effects. Its broader lesson for this project: bind a meaningful game event to a small presentation sequence. Adapt legacy tutorial names to `MMF_Player`, and use this project's URP/Cinemachine versions rather than copying an old pipeline setup verbatim. This paragraph summarizes the written source, not unseen video footage.

## Local inventory and limitations

Verified files:

- `Assets/Plugins/Demigiant/DOTween/DOTween.dll` and `DOTween.XML`.
- `Assets/Plugins/Demigiant/DOTween/Modules/DOTweenModuleUI.cs`.
- `Assets/Plugins/Demigiant/DOTweenPro/DOTweenAnimation.cs` and `DOTweenPro.dll`.
- `Assets/Plugins/Demigiant/DOTweenPro/DOTweenTextMeshPro.cs`.
- Feel components under `Assets/Feel/MMFeedbacks`; details are in the companion guide.

The DOTween UI module is enabled (`#if true ... // MODULE_MARKER`). Its local APIs include `DOAnchorPos`, `DOSizeDelta`, `DOFillAmount`, `DOText`, and `DOCounter`. Pro's TMP source is enclosed in `#if false // MODULE_MARKER`; `DOTweenAnimation.cs` also has a disabled TMP marker. This is an actual configuration limitation, not evidence that TMP animation is unavailable in DOTween Pro generally. Use the DOTween Utility Panel to review/setup modules when a task needs TMP; do not blindly flip vendor source markers or migrate existing uGUI Text labels.

The installed `DOTweenAnimation.AnimationType` includes move/rotate/scale, punch/shake, color/fade/text, camera options, and UIWidthHeight. Its enum does not include the newer FillAmount entry mentioned by current online Pro documentation; the local UI module nevertheless exposes `Image.DOFillAmount`. Choose the existing code API for fill rather than assuming a matching Inspector option.

DLL file/product metadata reports generic `1.0.0.0`; that does not establish the package's actual release. No exact DOTween/Pro release was established. No plugin upgrade or module change was performed.

## Choosing responsibility

Suggested project architecture, based on the current code audit:

| Responsibility | Preferred owner | Reason |
| --- | --- | --- |
| Runtime-dependent panel movement, coin endpoints, progress timing | Existing project code + DOTween | Current controllers already know layout, destination, interruption and restore state. |
| Designer-authored decorative motion on a stable target | DOTween Pro `DOTweenAnimation` | Inspector tuning can be useful when binding and replay behavior are simple. |
| An event's coordinated sparkle, child glow, sound/haptic request | Feel `MMF_Player` | Tune the collection of presentation effects together. |
| Inventory, wallet balance, rewards, save, modal locks | Existing gameplay/UI controller | Feedback completion must not grant transactions or decide input authority. |

Pro's official feature page also describes a visual path editor, a lifecycle manager, and TMP character animation. The path editor does not support UI RectTransforms; it is not a drop-in replacement for the wallet's canvas animation. See [Demigiant's Pro reference](https://dotween.demigiant.com/pro.php). Availability/configuration must still be checked locally.

Neither package needs to replace the other. For example: a confirmed reward updates cash through the session, existing DOTween flies pooled coins, and an arrival event requests a Feel glow on a separate child. Keep the current sound/haptic route so one event does not produce duplicate cues.

## DOTween behavior to remember

These details were checked in installed C# and `DOTween.XML`; the [official API reference](https://dotween.demigiant.com/documentation.php) provides further context.

- Build a `Sequence` before it starts. `Append` follows the sequence's current end, `Join` starts at the last inserted tween/callback/interval's start, and `Insert` uses an explicit timeline position. A join does not mean every effect starts at zero.
- Use unscaled updating for menus that should animate while paused. Put update policy on the owning sequence; do not rely on child settings overriding it.
- Retain an owner-specific tween/sequence handle. A broad target kill can stop unrelated effects on the same object. `SetTarget` filtering and `SetLink` lifetime binding have different purposes.
- The installed XML says `SetLink` has no effect on a tween nested inside a sequence. Link the root sequence if using this mechanism, and explicitly decide what happens on disable and reuse.
- `Kill(false)` cancels without forcing the end state. `Kill(true)` completes before killing; do not use it for generic cancellation when completion behavior would be wrong. Restore intended presentation state explicitly.
- If reusing a finished tween, configure auto-kill off before playback and use the chosen rewind/restart policy. If layout/endpoints change, rebuilding from the new baseline can be safer than replaying cached positions.
- Recyclable tweens need careful reference cleanup; a recycled handle must not be treated as permanent ownership. Pooling coin GameObjects does not by itself prove zero tween allocations.
- An infinite decorative loop must be stopped when hidden or when its prompt is no longer relevant.

### Installed Pro behavior

`DOTweenAnimation.cs` defaults `autoPlay=true`, `autoKill=true`, `isIndependentUpdate=false`. Review all three for repeated UI feedback. It creates most tweens in Awake; its move-to-transform case can defer creation until Start. Do not call an uninitialized component and assume a tween exists.

The inspected component kills its tween in OnDestroy. It does not itself define OnDisable cleanup. A disabled pooled panel therefore needs an explicit lifetime strategy, such as a checked visual-manager configuration or project-owned stop/reset behavior.

Its `DOPlay`/`DORestart` helpers operate through the GameObject target, potentially controlling multiple animations. Use separate effect objects or verified IDs when isolation matters. `DORestart(true)` only reevaluates relative tweens in the inspected implementation; it is not a universal responsive-layout rebuild.

## Combining packages without conflicting animations

Use a hierarchy such as the following when new decoration is appropriate:

```text
ButtonRoot           existing input, layout and UIButtonMotion
  Content            existing label/icon layout
  AccentVisual       one dedicated scale/rotation owner
  Glow               Feel owns color/alpha; raycastTarget=false
Feedbacks            MMF_Player bound to the explicit accent targets
```

This is a proposal, not an existing prefab. One property has one active writer: do not put Feel scale, a Pro scale animation, and UIButtonMotion on the same transform. Separate children also need correct pivots and clipping boundaries.

Two reasonable orchestration patterns:

1. A controller owns DOTween timing and invokes a separate Feel accent at the relevant semantic event (accepted action, arrival, completion). Cancel both on reset/background/disable.
2. A Feel event calls a narrow project-owned motion adapter. The adapter owns its tween handle and cleanup. Merely firing an event does not make Feel wait for that external tween; coordinate completion explicitly if the next step depends on arrival.

No dedicated DOTween-named integration file was found under the imported Feel folder during this audit. Do not assume an automatic bridge; confirm available Inspector feedbacks before choosing an integration API.

## First implementation candidates

Proposed tuning ranges, not vendor presets or tested outcomes:

| Event | DOTween/current owner | Feel addition |
| --- | --- | --- |
| Button tap | Keep current press and release pop | Small child highlight fading over 0.12-0.18 s; existing click audio remains authoritative. |
| Invalid action | Dedicated child nudge, 4-6 reference pixels, ~0.20 s | Warning tint; route through existing rejection throttling. |
| Panel open | Keep current 0.24 s motion and 0.20 s fade | Optional decoration after the card settles; no duplicate card alpha/scale writer. |
| Coin arrival | Keep pooled wallet flight and separate bump | A 0.15-0.20 s rim highlight, synchronized with actual arrival. |
| Sorted increment | Preserve arrival-based merge/count in SortedProgressFeedback | Brief independent badge glow; no duplicate count update. |
| Rack/level success | Existing confetti and completion ownership | One coordinated child spring/sparkle accent, with existing mute/haptic preferences. |

Start with the first three or four and compare against the current UI. Prioritize consistent timing, readable hierarchy and satisfying arrival over simultaneous full-screen effects.

## Reuse and verification

For each saved effect record: semantic trigger, exact target/property owner, baseline, duration/ease, time mode, cooldown/retrigger rule, disable/reset behavior, sound/haptic owner, and expected quality-tier cost. Store authored settings in project-owned prefabs/components; do not modify vendor assets as the main customization strategy.

Before shipping an implementation, check repeated taps and holds, pointer exit, panel close/reopen mid-animation, timeScale zero, background/resume, save restoration, custom control sizes, localization/RTL, missing/destroyed targets, and mute/haptics-off. Confirm decorative images do not intercept input. Profile repeated rewards on target Android hardware, including allocations, canvas rebuilds and particle overdraw.

The repository's `AGENTS.md` links this knowledge so later agents working in this project can discover it. It is durable project documentation, not a claim of global memory across unrelated projects. This research pass changed documentation only; Unity playback, visual QA and device tests remain for implementation work.
