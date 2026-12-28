# Input Hints

<p>
  <img alt="Unity 6.3+ (UI Toolkit 6.7+)" src="https://img.shields.io/badge/Unity-6.3%2B%20%7C%20UITK%206.7%2B-black?logo=unity">
  <img alt="Input System" src="https://img.shields.io/badge/Input%20System-required-5b6ee1">
  <a href="LICENSE.md"><img alt="MIT license" src="https://img.shields.io/badge/license-MIT-lightgrey"></a>
</p>

**Device-aware input prompt glyphs for Unity — on UI Toolkit (6.7+), uGUI, TextMeshPro, and 2D/World `SpriteRenderer`.** Automatically swaps prompts for Keyboard, Mouse, Xbox, PlayStation, Switch, Steam Deck, Steam Controller, Joystick, and Touch based on the active `PlayerInput` device, with parent-path fallback and unbound lookups. *Inspired by [Input Glyphs](https://github.com/eviltwo/InputGlyphs) by eviltwo.*

| UI Toolkit (Unity 6.7+ `PanelRenderer`) | uGUI (Keyboard / Xbox) |
| :---: | :---: |
| ![UI Toolkit Input Hints bar with Kenney prompt sprites](Documentation~/Images/uitoolkit-hints.png) | ![uGUI Input Hints showing keyboard prompts](Documentation~/Images/Keyboard.png) ![uGUI Input Hints showing Xbox controller prompts](Documentation~/Images/Controller.png) |

## Why Input Hints

- **One mapping layer, every UI framework.** Author `HintMapSO` assets once (or import the bundled **Kenney Input Prompts** Quick Start sample) and display them in UI Toolkit, uGUI, TextMeshPro, or world space.
- **Zero hard uGUI dependency.** Core depends only on Unity's Input System (Unity 6.3+). uGUI/TMP components auto-enable when `com.unity.ugui` is installed; UI Toolkit `[UxmlElement]` controls auto-enable on Unity 6.7+.
- **Layout-aware & rebind-safe.** Respects explicit `<DeviceLayout>` prefixes on multi-device schemes, falls back up control paths (`dpad/left` → `dpad`), supports unbound device paths for disconnected controllers, and refreshes immediately via `HintManager.NotifyBindingsChanged()`.
- **Graceful fallbacks.** Use `FallbackActionName` when a scheme uses another action (e.g. `Back` for `Pause`), and automatic readable keycap badges (`[ESC]`, `[ENTER]`) in UI Toolkit when a binding has no mapped sprite.

```xml
<!-- UI Toolkit (Unity 6.7+): drop directly into UXML -->
<ui:UXML xmlns:ui="UnityEngine.UIElements" xmlns:inputhints="InputHints.UIToolkit">
    <inputhints:InputHintElement action-name="UI/Submit" class="hint-glyph" />
    <inputhints:InputHintRowElement action-name="Player/Move" separator-text="+" />
    <inputhints:InputHintRichLabel template-text="Press &lt;action=Jump&gt; to jump." />
</ui:UXML>
```

```csharp
using InputHints;

// Notify all active UI Toolkit, uGUI, TMP, and world displays after a runtime rebind:
HintManager.NotifyBindingsChanged();

// Or resolve any control path directly from code:
HintManager.TryGetHint(playerInput.devices, "<Gamepad>/buttonSouth", out Sprite glyph);
HintManager.TryGetHintUnbound("<XInputController>/buttonSouth", out Sprite xboxGlyph);
```

## Install

In **Window › Package Manager › + › Install package from git URL**:

```text
https://github.com/Tirtstan/Input-Hints.git
```

Append a release tag (for example `#v3.1.0`) to pin a version.

## Quick Start

1. **Import the Quick Start sample (recommended).** In **Window › Package Manager › Input Hints › Samples › Quick Start › Import**, grab the bundled [Kenney Input Prompts](https://kenney.nl/assets/input-prompts) sprites and 12 pre-configured `HintMapSO` assets.
2. **Register device providers.** Drop `InputHintProviders.prefab` (or add `KeyboardHintProviderInitializer`, `MouseHintProviderInitializer`, `GamepadHintProviderInitializer`, etc.) into your bootstrap scene.
3. **Display hints.**
   - **UI Toolkit (6.7+):** Add `InputHintPanelBinder` next to your `PanelRenderer` and place `<inputhints:InputHintElement />`, `<inputhints:InputHintRowElement />`, or `<inputhints:InputHintRichLabel />` in UXML.
   - **uGUI / World:** Add `HintImage`, `HintComposite`, `HintRow`, `HintTMPText`, or `HintSpriteRenderer` and assign your `PlayerInput` (or leave **Auto Collect** on) and `ActionName`.

> `PlayerInput` **Notification Behavior** must be **Invoke Unity Events** or **Invoke C# Events** for automatic device-switch refreshes.

## Components Across Backends

| Role | UI Toolkit (Unity 6.7+) | uGUI / TextMeshPro | World / 2D |
| --- | --- | --- | --- |
| **Single Action Glyph** | `InputHintElement` | `HintImage` | `HintSpriteRenderer` |
| **Multi-Binding / Composite Row** | `InputHintRowElement` | `HintComposite`, `HintRow` | — |
| **Inline Rich Text (`<action=...>`)** | `InputHintRichLabel` | `HintTMPText` | — |
| **Panel / Player Binder** | `InputHintPanelBinder` | Built into `HintDisplay` / `HintTMPText` | Built into `HintDisplay` |

| `HintMapSO` | `InputHintPanelBinder` |
| :---: | :---: |
| ![HintMapSO Inspector with entries, TMP and UI Toolkit sprite assets](Documentation~/Images/hint-map-inspector.png) | ![InputHintPanelBinder Inspector](Documentation~/Images/hint-panel-binder.png) |

## Docs & Companion Packages

- **[Upgrading Guide](UPGRADING.md)** & **[Changelog](CHANGELOG.md)**
- **[Sentinal](https://github.com/Tirtstan/Sentinal)** — layered menus, Back routing, focus memory, tabs, action maps, and local-player UI (UI Toolkit & uGUI).
- **[Compass](https://github.com/Tirtstan/Compass)** — spatial 8-way directional navigation for uGUI.
- **[UIToolkit-MVVM](https://github.com/Tirtstan/UIToolkit-MVVM)** — lightweight Unity 6.7+ `Unity.Properties` ViewModel & presenter companion.

## License

[MIT](LICENSE.md) © Tirt
