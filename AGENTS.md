# Project preferences and continuity

- For UI polish, game feel, animation, rewards, or feedback work, first read `Assets/_LabSorting/FeelUIPolishGuide.md` and `Assets/_LabSorting/DOTweenFeelKnowledge.md`, then inspect the current implementation.
- User preference (2026-12-02): explore and use More Mountains Feel to make Lab Sorting's UI more juicy, polished, and expressive; retain useful recipes for future sessions.
- Feel is already imported under `Assets/Feel`. Coordinate with existing UI motion, DOTween, sound, and Nice Vibrations owners; avoid two systems writing the same animated property or playing duplicate cues.
- The guide records research and proposed effects, not completed runtime changes. Check local APIs and actual scene wiring before applying a recipe.
- User explicitly wants DOTween Pro and Feel knowledge retained and reused together. DOTween Pro is installed under `Assets/Plugins/Demigiant/DOTweenPro`; its TMP module was disabled when inspected. Check module settings before using TMP-specific APIs. The supplied Feel video has verified metadata/chapter headings, but full playback/transcript was not accessible; do not claim it was watched.
