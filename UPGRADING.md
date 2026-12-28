# Upgrading Input Hints

Migration notes for major Input Hints releases. For the complete list of changes, see [CHANGELOG.md](CHANGELOG.md).

## 2.x → 3.x

1. **Unity 6.3+ (UI Toolkit 6.7+):** Core and uGUI/TMP support Unity 6.3 or later; UI Toolkit controls (`InputHintElement`, `InputHintRowElement`, `InputHintRichLabel`, `InputHintPanelBinder`) auto-enable on Unity 6.7+.
2. **Optional uGUI/TMP assembly (`3.1.0`):** `HintImage`, `HintComposite`, `HintRow`, and `HintTMPText` now live in `tirt.input-hints.UGui` (auto-referenced, enabled automatically whenever `com.unity.ugui` is installed).
   - Projects using `Assembly-CSharp` need no changes.
   - Projects with explicit `.asmdef` files referencing uGUI/TMP hint displays should add `"tirt.input-hints.UGui"` alongside `"tirt.input-hints"`.
   - Script GUIDs are unchanged, so existing prefabs and scenes stay wired.
3. **`HintMapSO.TMPSpriteAsset` type (`3.1.0`):** Stored as `ScriptableObject` so core stays free of a hard `com.unity.ugui` dependency. Existing `HintMapSO` assets serialize identically; `HintMapSOEditor` still filters the field to `TMP_SpriteAsset` when TextMeshPro is installed and now also exposes the Unity 6.7+ TextCore `SpriteAsset`.
4. **Quick Start sample (`2.3.0+`):** Bundled Kenney sprites and `HintMapSO` assets live under `Samples~/Quick Start`. Import the sample via **Window › Package Manager › Input Hints › Samples › Quick Start › Import**.
