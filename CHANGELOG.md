# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [[3.1.0]](https://github.com/Tirtstan/Input-Hints/releases/tag/v3.1.0) - 2026-12-28

### Added

- **Optional backend assemblies via `versionDefines`:** Core (`tirt.input-hints`) now depends only on `com.unity.inputsystem` (Unity 6.3+). uGUI/TMP displays (`tirt.input-hints.UGui`) auto-enable whenever `com.unity.ugui` is installed, and UI Toolkit controls (`tirt.input-hints.UIToolkit`) auto-enable on Unity 6.7+.
- `InputHintPanelBinderEditor` custom Inspector validating `PanelRenderer` and `PlayerInput` notification behavior, with live Play Mode status (bound player, active control scheme, discovered element count).
- Shared internal `PlayerInputTracker` eliminating duplicate `PlayerInput` polling and `controlsChanged` subscription logic across `HintDisplay`, `HintTMPText`, and `InputHintPanelBinder`.

### Fixed

- Fixed `HintMapSOEditor` omitting the Unity 6.7+ TextCore `uiToolkitSpriteAsset` field in the Inspector.
- Fixed `InputHintElement` default flex-shrink and fallback label padding/margins so fallback keycap badges center cleanly without clipping inside flex rows.
- Guarded `[NoAutoStaticsCleanup]` with `UNITY_6000_7_OR_NEWER` so Unity 6.3–6.6 projects compile cleanly.

### Changed

- Lowered minimum Unity version in `package.json` back to `6000.3` and removed the hard `com.unity.ugui` dependency.
- Overhauled `README.md` with balanced UI Toolkit, uGUI, and world-space coverage, fresh UI Toolkit screenshots, and moved migration notes to `UPGRADING.md`.

## [[3.0.0]](https://github.com/Tirtstan/Input-Hints/releases/tag/v3.0.0) - 2026-12-26

### Added

- **Unity 6.7+ UI Toolkit backend** (`InputHints.UIToolkit` runtime assembly):
  - `[UxmlElement]` `InputHintElement`, `InputHintRowElement`, and `InputHintRichLabel` with TextCore `SpriteAsset` support and readable fallback badges.
  - `InputHintPanelBinder` built on `PanelRenderer` + `VersionedUIReloadCallback` to bind live `PlayerInput` control-scheme updates into UI Toolkit panels.

### Changed

- Input Hints now targets Unity 6.7 or later (`"unity": "6000.7"`).
- Added `[NoAutoStaticsCleanup]` attributes for Unity 6.7 lifecycle analyzer compliance (`UAL0010`/`UAL0013`).

### Fixed

- Fixed `HintRow.Refresh()` self-aliasing list wipe when re-showing cached paths.
- Fixed `HintDisplay` and `HintTMPText` staying permanently subscribed (`isSubscribed = true`) after a tracked `PlayerInput` is destroyed.
- Fixed device providers honoring explicit `<DeviceLayout>` prefixes on multi-device control schemes, `HintManager` null guards and parent-fallback termination before bare device roots, and TMP-only map entries.

## [[2.4.0]](https://github.com/Tirtstan/Input-Hints/releases/tag/v2.4.0) - 2026-12-06

### Added

- Added `HintManager.BindingsChanged` and `HintManager.NotifyBindingsChanged()` so active `HintDisplay` and `HintTMPText` components refresh immediately after control bindings change or reset.
- Added combination separator support to `HintRow` via `combinationSeparatorPrefab` and the optional `combination` parameter on `TryShow` and `TryShowUnbound`, placing a separator (such as `+`) between glyphs held together.

### Fixed

- `HintTMPText` now subscribes to `HintManager.ProvidersChanged` so inline TMP glyph hints refresh when hint providers register after the component enables.

## [[2.3.0]](https://github.com/Tirtstan/Input-Hints/releases/tag/v2.3.0) - 2026-11-16

### Added

- Added `FallbackActionName` to hint displays (`HintImage`, `HintSpriteRenderer`, `HintComposite`). When the main action has no binding for the player's control scheme, the display shows the fallback action's glyph instead of nothing.

### Changed

- A hint display whose action can't be found in the player's action asset now clears its glyph instead of keeping the previous one.
- Moved the Quick Start sample to `Samples~` and the README images to `Documentation~`, so Unity no longer imports them into every project. Import the sample from the Package Manager to use its sprites and hint maps. **Breaking:** projects that referenced the sample's assets inside the package must import the sample first. Its assets keep their GUIDs, so existing references reconnect.
- Declared the Input System and Unity UI dependencies in `package.json`, and pointed the documentation, changelog and license links at the GitHub repository.
- Updated the test assembly to the current Test Framework setup.

## [[2.2.1]](https://github.com/Tirtstan/Input-Hints/releases/tag/v2.2.1) - 2026-09-19

### Fixed

- Fixed `HintImage` compilation on Unity 6.6+ after Unity added maximum width and height to its UI layout interface. Older Unity versions remain supported.

## [[2.2.0]](https://github.com/Tirtstan/Input-Hints/releases/tag/v2.2.0) - 2026-09-18

### Added

- Added a touchscreen hint map to the Quick Start sample and wired its provider initializer.
- Added glyph mappings for the remaining supported keyboard and mouse controls, including navigation keys, keypad operators, meta keys, mouse side buttons, scrolling, and movement.

### Changed

- Updated the bundled Quick Start sprites to Kenney Input Prompts 1.5.
- Changed the sample hint maps to use solid glyph variants throughout.

### Fixed

- Rebuilt incomplete sprite-sheet slicing and corrected shifted or mismatched glyph assignments across the keyboard, mouse, gamepad, joystick, and touchscreen maps.
- Corrected stick-click glyphs, Xbox right-stick directions, PlayStation menu and touchpad controls, and Steam Controller stick and touchpad mappings.

## [[2.1.0]](https://github.com/Tirtstan/Input-Hints/releases/tag/v2.1.0) - 2026-09-13

### Added

- Added unbound lookup for full device paths. Menus can now show the correct glyphs without matching hardware connected.
- Added `HintRow` for displaying several caller-supplied control paths. It only replaces fallback text when every glyph resolves.

## [[2.0.2]](https://github.com/Tirtstan/Input-Hints/releases/tag/v2.0.2) - 2026-07-02

### Fixed

- **Hint provider registration timing** — `HintDisplay` retries hint resolution when additional providers register, and provider initializers register on `OnEnable` as well as `Awake` with `DefaultExecutionOrder(-1000)`.

## [[2.0.1]](https://github.com/Tirtstan/Input-Hints/releases/tag/v2.0.1) - 2026-06-16

### Fixed

- **Unity 6.5 Support** — `HintImageEditor` no longer uses deprecated `GetInstanceID` / `EntityId` APIs when deferring layout rebuilds; pending hints are tracked by direct reference instead.
- Updated README.md.

## [[2.0.0]](https://github.com/Tirtstan/Input-Hints/releases/tag/v2.0.0) - 2026-04-19

### Added

- **Hint maps** — `HintMapSO` assets map Input System control paths (e.g. `buttonSouth`, `space`) to sprites and optional TextMeshPro sprite assets.
- **Central resolution** — `HintManager` registers `IHintProvider` implementations in order and resolves sprites and TMP names with parent-path fallback via `InputLayoutPathUtility`.
- **Provider initializers**
    - `GamepadHintProviderInitializer` — subtype maps for Xbox, PlayStation, Switch Pro, Steam Deck, and Steam Controller, plus a fallback map.
    - `KeyboardHintProviderInitializer`, `MouseHintProviderInitializer`, `TouchscreenHintProviderInitializer`, `JoystickHintProviderInitializer` — generic `HintProviderInitializer<T>` wrappers for other device types.
- **Display components** — `HintImage` (UI), `HintSpriteRenderer` (world space), and `HintComposite` (multi-binding composites with pooled `HintImage` children). All extend `HintDisplay` (`PlayerInput`, action name, binding index, polling).
- **TextMeshPro** — `HintTMPText` swaps the active `TMP_SpriteAsset` for the current device and can replace `<action=ActionName>` placeholders in text with resolved sprite tags.
- **Editor** — inspectors for `HintImage` and `HintTMPText`, and a custom editor for `HintMapSO`.
