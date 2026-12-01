# Lab localization

The game uses the existing Unity Localization LabUI collection. The 15 locale codes are en, fr, tr, pt, es, ar, de, id, nl, it, pl, ru, ja, ko and uk. Translations are bundled through Addressables; no translation service is contacted by the game.

The saved Lab.Language preference wins over device detection. Unsupported device languages fall back to English. The dropdown saves immediately. The language grid stages a choice until Apply; closing the grid cancels that choice. Both controls share the same service.

Translations.json is the authored import catalog. Import it with Tools > Lab Sorting > Import 15 Languages. Existing LabUI keys are preserved; new language-panel copy uses stable ui.language.* keys. The importer validates the shape and completeness of every row before updating tables.

Tools/Localization/source.json contains player-facing source text and existing Spanish translations. translate.cjs is an authoring utility which sends only this text to Google Translate when translations are missing from translation-cache.json. It never runs in a player build. The user approved this service for the present task. reviewed-overrides.json records reviewed game terminology and contextual corrections so regeneration preserves them. Translation assistance and terminology review do not constitute a native-speaker linguistic certification.

ArabicSupport.cs was reused from the Motel reference project with its MIT notice intact. Arabic is wrapped in logical order and then shaped line by line. Numeric fractions and prices are protected so values such as 3 / 10 retain their meaning. Legacy UI Text and TextMesh rack labels select bundled fonts. Rack materials retain depth testing and follow dynamic font-atlas rebuilds.

Noto fonts are bundled with their OFL licenses. Arabic comes from the Motel reference. Japanese and Korean static faces come from https://github.com/notofonts/noto-cjk/tree/main/Sans/SubsetOTF ; Latin/Cyrillic comes from https://github.com/notofonts/noto-fonts/tree/main/hinted/ttf/NotoSans .

Relevant Unity integration tests: SortingIntegrationTests.FifteenLanguagesAndSettings and SortingIntegrationTests.LanguagePanelLayout. They cover locale selection, saved preference, a fresh play session, rapid switching, Arabic counters, bundled glyph coverage, rack fonts/depth, apply/cancel, real dropdown creation, screen proportions, and button raycasts. Test preferences and gameplay saves are isolated/restored by the existing fixture.

Validation on 2026-12-01: Logs/Localization-release-checks.xml passes both localization/UI tests after the final Arabic rendering and label-spacing fixes. The checks include visible text geometry and layouts at 1280x720, 1600x720 and 1024x768. Logs/Localization-acceptance-results.xml also records the passing SmartPlace and DesignerSpanishAndRackFeedback regressions. Screenshots in Logs/Localization-settings-{ar,de,ja}.png, Localization-dropdown.png and Localization-panel-en.png were visually reviewed. Testing was in Unity Editor; a physical-device build and native-speaker linguistic review were not performed.
