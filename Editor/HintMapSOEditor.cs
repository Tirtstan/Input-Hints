using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace InputHints.Editor
{
    /// <summary>
    /// Custom editor for <see cref="HintMapSO"/> that draws entries, TMP and Unity 6.7+ TextCore sprite assets,
    /// and highlights entries with missing paths or glyphs.
    /// </summary>
    [CustomEditor(typeof(HintMapSO))]
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class HintMapSOEditor : UnityEditor.Editor
    {
        private SerializedProperty entriesProperty;
        private SerializedProperty tmpSpriteAssetProperty;
#if UNITY_6000_7_OR_NEWER
        private SerializedProperty uiToolkitSpriteAssetProperty;
#endif
        private static Type cachedTmpSpriteAssetType;
        private static bool tmpTypeResolved;

        private void OnEnable()
        {
            entriesProperty = serializedObject.FindProperty("entries");
            tmpSpriteAssetProperty = serializedObject.FindProperty("tmpSpriteAsset");
#if UNITY_6000_7_OR_NEWER
            uiToolkitSpriteAssetProperty = serializedObject.FindProperty("uiToolkitSpriteAsset");
#endif
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            HintMapSO hintMap = (HintMapSO)target;

            EditorGUILayout.PropertyField(entriesProperty, true);

            EditorGUILayout.Space();
            DrawTmpSpriteAssetField();

#if UNITY_6000_7_OR_NEWER
            if (uiToolkitSpriteAssetProperty != null)
                EditorGUILayout.PropertyField(uiToolkitSpriteAssetProperty);
#endif

            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();

            IReadOnlyList<HintMapSO.HintEntry> entries = hintMap.GetAllEntries();
            int total = entries.Count;
            int missingSprite = 0;
            int missingPath = 0;
            int hasTMPName = 0;

            for (int i = 0; i < entries.Count; i++)
            {
                if (string.IsNullOrEmpty(entries[i].ControlPath))
                    missingPath++;
                if (entries[i].Glyph == null)
                    missingSprite++;
                if (!string.IsNullOrEmpty(entries[i].TMPSpriteName))
                    hasTMPName++;
            }

            EditorGUILayout.LabelField("Summary", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"  Total entries: {total}");
            EditorGUILayout.LabelField($"  With explicit sprite names: {hasTMPName}");
            EditorGUILayout.LabelField($"  TMP Sprite Asset: {(hintMap.TMPSpriteAsset != null ? hintMap.TMPSpriteAsset.name : "None")}");
#if UNITY_6000_7_OR_NEWER
            EditorGUILayout.LabelField(
                $"  UI Toolkit Sprite Asset: {(hintMap.UIToolkitSpriteAsset != null ? hintMap.UIToolkitSpriteAsset.name : "None")}"
            );
#endif

            if (missingPath > 0)
                EditorGUILayout.HelpBox($"{missingPath} entries are missing a ControlPath.", MessageType.Warning);

            if (missingSprite > 0)
                EditorGUILayout.HelpBox($"{missingSprite} entries are missing a Glyph sprite.", MessageType.Warning);
        }

        private void DrawTmpSpriteAssetField()
        {
            if (tmpSpriteAssetProperty == null)
                return;

            Type tmpType = ResolveTmpSpriteAssetType();
            if (tmpType == null)
            {
                if (tmpSpriteAssetProperty.objectReferenceValue != null)
                    EditorGUILayout.PropertyField(tmpSpriteAssetProperty);
                return;
            }

            EditorGUI.BeginChangeCheck();
            UnityEngine.Object next = EditorGUILayout.ObjectField(
                new GUIContent(
                    "TMP Sprite Asset",
                    "TMP Sprite Asset for inline <sprite name=X> tags in uGUI TextMeshPro."
                ),
                tmpSpriteAssetProperty.objectReferenceValue,
                tmpType,
                false
            );
            if (EditorGUI.EndChangeCheck())
                tmpSpriteAssetProperty.objectReferenceValue = next;
        }

        private static Type ResolveTmpSpriteAssetType()
        {
            if (tmpTypeResolved)
                return cachedTmpSpriteAssetType;

            tmpTypeResolved = true;
            cachedTmpSpriteAssetType = Type.GetType("TMPro.TMP_SpriteAsset, Unity.TextMeshPro");
            return cachedTmpSpriteAssetType;
        }
    }
}
