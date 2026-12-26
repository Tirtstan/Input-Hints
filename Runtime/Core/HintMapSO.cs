using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace InputHints
{
    /// <summary>
    /// Maps input control local paths to hint sprites.
    /// Optionally holds a <see cref="TMP_SpriteAsset"/> for inline TextMeshPro usage.
    /// </summary>
    [CreateAssetMenu(fileName = "HintMap", menuName = "Input Hints/Hint Map")]
    public class HintMapSO : ScriptableObject
    {
        [Serializable]
        public class HintEntry
        {
            [Tooltip("Input control local path, e.g. 'buttonSouth' or 'dpad/left'.")]
            public string ControlPath;

            [Tooltip("Sprite from a SpriteAtlas or sprite sheet.")]
            public Sprite Glyph;

            [Tooltip(
                "Name for TMP/UI Toolkit <sprite name=X> tags. Falls back to Glyph.name, then ControlPath if empty."
            )]
            public string TMPSpriteName;

            /// <summary>
            /// Returns the resolved TMP sprite name, falling back to Glyph.name then ControlPath when empty.
            /// </summary>
            public string ResolvedTMPName =>
                string.IsNullOrEmpty(TMPSpriteName)
                    ? Glyph != null
                        ? Glyph.name
                        : ControlPath
                    : TMPSpriteName;
        }

        [SerializeField]
        private HintEntry[] entries = Array.Empty<HintEntry>();

        [Header("TMP")]
        [Tooltip("TMP Sprite Asset for inline <sprite name=X> tags. Sprite names should match control paths.")]
        [SerializeField]
        private TMP_SpriteAsset tmpSpriteAsset;

        [Header("UI Toolkit (Unity 6.7+)")]
        [Tooltip("Optional TextCore SpriteAsset for inline UI Toolkit <sprite name=X> rich-text tags.")]
        [SerializeField]
        private UnityEngine.TextCore.Text.SpriteAsset uiToolkitSpriteAsset;

        /// <summary>
        /// The TMP Sprite Asset associated with this hint map.
        /// Sprite names inside should match the control paths (e.g. buttonSouth, w, space).
        /// </summary>
        public TMP_SpriteAsset TMPSpriteAsset => tmpSpriteAsset;

        /// <summary>
        /// Optional Unity 6.7+ TextCore SpriteAsset for UI Toolkit inline rich-text sprites.
        /// </summary>
        public UnityEngine.TextCore.Text.SpriteAsset UIToolkitSpriteAsset => uiToolkitSpriteAsset;

        private Dictionary<string, HintEntry> lookup;
        private bool isDirty = true;

        /// <summary>
        /// Tries to find a hint entry with an assigned sprite glyph for the given local control path (e.g. "buttonSouth").
        /// Uses a dictionary for O(1) lookups after first access.
        /// </summary>
        public bool TryGetEntry(string controlPath, out HintEntry entry)
        {
            if (TryGetEntryAny(controlPath, out entry) && entry.Glyph != null)
                return true;

            entry = null;
            return false;
        }

        /// <summary>
        /// Tries to find any hint entry for the given local control path, including TMP/TextCore-only entries whose Glyph is null.
        /// </summary>
        public bool TryGetEntryAny(string controlPath, out HintEntry entry)
        {
            if (string.IsNullOrEmpty(controlPath))
            {
                entry = null;
                return false;
            }

            RebuildLookupIfNeeded();
            if (lookup.TryGetValue(controlPath, out entry))
                return true;

            entry = null;
            return false;
        }

        /// <summary>Replaces entries at runtime (useful for procedural samples and tests).</summary>
        public void SetEntries(HintEntry[] runtimeEntries)
        {
            entries = runtimeEntries ?? Array.Empty<HintEntry>();
            isDirty = true;
        }

        /// <summary>
        /// Returns all entries. Useful for tooling and inspection.
        /// </summary>
        public IReadOnlyList<HintEntry> GetAllEntries() => entries;

        private void RebuildLookupIfNeeded()
        {
            if (!isDirty && lookup != null)
                return;

            lookup ??= new Dictionary<string, HintEntry>(entries.Length, StringComparer.Ordinal);
            lookup.Clear();

            for (int i = 0; i < entries.Length; i++)
            {
                HintEntry e = entries[i];
                if (string.IsNullOrEmpty(e.ControlPath))
                    continue;

                lookup.TryAdd(e.ControlPath, e);
            }

            isDirty = false;
        }

        private void OnValidate()
        {
            isDirty = true;
        }

        private void OnEnable()
        {
            isDirty = true;
        }
    }
}
