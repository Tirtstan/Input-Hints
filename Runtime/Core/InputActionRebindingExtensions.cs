using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace InputHints
{
    /// <summary>
    /// Internal binding index lookup helper (avoids colliding with <c>UnityEngine.InputSystem.InputActionRebindingExtensions</c>).
    /// </summary>
    internal static class InputActionBindingLookup
    {
        /// <summary>
        /// Gets the indexes of all bindings in the action that match the specified binding mask.
        /// </summary>
        public static void GetBindingIndexes(InputAction action, InputBinding bindingMask, List<int> results)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));
            if (results == null)
                throw new ArgumentNullException(nameof(results));

            results.Clear();

            ReadOnlyArray<InputBinding> bindings = action.bindings;
            for (int i = 0; i < bindings.Count; ++i)
            {
                if (bindingMask.Matches(bindings[i]))
                    results.Add(i);
            }
        }
    }
}
