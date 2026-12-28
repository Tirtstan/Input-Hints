using System.Collections.Generic;
#if UNITY_6000_7_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif
using UnityEngine.InputSystem;

namespace InputHints
{
    /// <summary>
    /// Utilities for working with Input System layout and control paths.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [NoAutoStaticsCleanup]
#endif
    public static class InputLayoutPathUtility
    {
        private static readonly List<int> bindingIndexBuffer = new();

        /// <summary>
        /// Remove the root (device name) from a control path.
        /// Example: &lt;Gamepad&gt;/dpad/left → dpad/left
        /// </summary>
        public static string RemoveRoot(string inputControlPath)
        {
            if (string.IsNullOrEmpty(inputControlPath))
                return string.Empty;

            int startIndex = inputControlPath[0] == InputControlPath.Separator ? 1 : 0;
            int separationIndex = inputControlPath.IndexOf(InputControlPath.Separator, startIndex);

            if (separationIndex == -1)
                return inputControlPath;

            if (separationIndex + 1 >= inputControlPath.Length)
                return string.Empty;

            return inputControlPath.Substring(separationIndex + 1);
        }

        /// <summary>
        /// Get the parent path of an input layout path.
        /// Example: /leftStick/x → /leftStick
        /// </summary>
        public static string GetParent(string inputLayoutPath)
        {
            if (string.IsNullOrEmpty(inputLayoutPath))
                return string.Empty;

            int lastSeparatorIndex = inputLayoutPath.LastIndexOf(InputControlPath.Separator);
            if (lastSeparatorIndex == -1)
                return string.Empty;

            return inputLayoutPath.Substring(0, lastSeparatorIndex);
        }

        /// <summary>
        /// Searches for bindings within an action that match the control scheme
        /// and returns their effective paths.
        /// </summary>
        /// <param name="action">Target action.</param>
        /// <param name="controlScheme">Control scheme for mask filtering.</param>
        /// <param name="results">Effective paths of detected bindings.</param>
        /// <returns>True if any binding paths were found.</returns>
        public static bool TryGetActionBindingPaths(InputAction action, string controlScheme, List<string> results)
        {
            results.Clear();

            if (action == null)
                return false;

            bindingIndexBuffer.Clear();
            InputActionBindingLookup.GetBindingIndexes(
                action,
                InputBinding.MaskByGroup(controlScheme),
                bindingIndexBuffer
            );

            for (int i = 0; i < bindingIndexBuffer.Count; i++)
            {
                int bindingIndex = bindingIndexBuffer[i];
                if (action.bindings[bindingIndex].isComposite)
                    continue;

                string path = action.bindings[bindingIndex].effectivePath;
                if (!string.IsNullOrEmpty(path))
                    results.Add(path);
            }

            return results.Count > 0;
        }

        /// <summary>
        /// Returns true if the path contains special path components (&lt; { or ().
        /// </summary>
        public static bool HasPathComponent(string path) =>
            !string.IsNullOrEmpty(path) && (path.IndexOf('<') >= 0 || path.IndexOf('{') >= 0 || path.IndexOf('(') >= 0);

        /// <summary>
        /// Returns true when <paramref name="controlPath"/> either has no explicit device layout prefix or its layout
        /// is compatible with <paramref name="providerLayout"/> (including shared base layouts such as Pointer).
        /// </summary>
        public static bool MatchesDeviceLayout(string controlPath, string providerLayout)
        {
            if (string.IsNullOrEmpty(controlPath) || string.IsNullOrEmpty(providerLayout))
                return false;

            string deviceLayout = InputControlPath.TryGetDeviceLayout(controlPath);
            if (string.IsNullOrEmpty(deviceLayout))
                return true;

            return InputSystem.IsFirstLayoutBasedOnSecond(deviceLayout, providerLayout)
                || InputSystem.IsFirstLayoutBasedOnSecond(providerLayout, deviceLayout);
        }
    }
}
