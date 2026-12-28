using InputHints.UIToolkit;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InputHints.Editor
{
    /// <summary>
    /// Custom editor for <see cref="InputHintPanelBinder"/> that validates its <c>PanelRenderer</c> and
    /// <see cref="PlayerInput"/> notification behavior and displays live binding status in Play Mode.
    /// </summary>
    [CustomEditor(typeof(InputHintPanelBinder))]
    public sealed class InputHintPanelBinderEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            InputHintPanelBinder binder = (InputHintPanelBinder)target;

            if (binder.PanelRenderer == null)
            {
                EditorGUILayout.HelpBox(
                    "Expected a PanelRenderer assigned or on this GameObject; actual: none. "
                        + "UI Toolkit hint elements will not bind until a PanelRenderer is attached.",
                    MessageType.Warning
                );
            }

            PlayerInput player = binder.PlayerInput;
            if (player != null && !PlayerInputTracker.SupportsControlChangeEvents(player))
            {
                EditorGUILayout.HelpBox(
                    "PlayerInput's Notification Behavior must be 'Invoke Unity Events' or 'Invoke C# Events' "
                        + "for automatic device-change hint refreshes.",
                    MessageType.Error
                );
            }

            if (Application.isPlaying)
            {
                EditorGUILayout.Space();
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField("Live Status", EditorStyles.boldLabel);
                EditorGUILayout.LabelField(
                    "Bound Player",
                    player != null ? $"{player.name} ({player.currentControlScheme})" : "None"
                );
                EditorGUILayout.LabelField("Bound Elements", binder.DiscoveredCount.ToString());
                EditorGUILayout.EndVertical();
            }
        }
    }
}
