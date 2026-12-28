using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InputHints.Display
{
    /// <summary>
    /// Abstract base for all hint display components. Handles PlayerInput tracking,
    /// event subscription, and slow-tick polling for late-spawned PlayerInput instances.
    /// Subclasses only need to implement <see cref="ApplyHint"/> and <see cref="ClearHint"/>.
    /// </summary>
    public abstract class HintDisplay : MonoBehaviour
    {
        [Header("Input Source")]
        [Tooltip("PlayerInput to read bindings and active devices from.")]
        public PlayerInput PlayerInput;

        [Tooltip("Input Action name used to resolve the displayed hint.")]
        public string ActionName = string.Empty;

        [Tooltip(
            "Optional Input Action shown instead when Action Name has no binding for the player's control scheme "
                + "(e.g. Back for schemes that open Pause through Back)."
        )]
        public string FallbackActionName = string.Empty;

        [Tooltip("Optional binding index to resolve when multiple bindings are present. Default is 0.")]
        [Min(0)]
        public int BindingIndex = 0;

        [Header("Detection")]
        [Tooltip("How often (seconds) to check for PlayerInput changes. 0 = every frame.")]
        [Min(0f)]
        [SerializeField]
        private float pollInterval = 1f;

        [Tooltip("Automatically find a PlayerInput if none is assigned.")]
        [SerializeField]
        private bool autoCollectPlayerInput = true;

        private PlayerInputTracker tracker;
        private readonly List<string> pathBuffer = new();
        private bool pendingHintRefresh;

        private PlayerInputTracker Tracker => tracker ??= new PlayerInputTracker(RefreshHints);

        protected virtual void OnEnable()
        {
            Tracker.Clear();
            pendingHintRefresh = false;
            HintManager.ProvidersChanged += OnHintProvidersChanged;
            HintManager.BindingsChanged += OnHintBindingsChanged;
            CheckPlayerInput();
        }

        protected virtual void OnDisable()
        {
            HintManager.ProvidersChanged -= OnHintProvidersChanged;
            HintManager.BindingsChanged -= OnHintBindingsChanged;
            tracker?.Clear();
            pendingHintRefresh = false;
        }

        protected virtual void Update()
        {
            if (!Tracker.TickPoll(ref PlayerInput, autoCollectPlayerInput, pollInterval, out bool changed))
                return;

            if (changed)
            {
                if (Tracker.SubscribedPlayer != null)
                    RefreshHints();
                else
                    ClearHint();
                return;
            }

            if (pendingHintRefresh && Tracker.SubscribedPlayer != null)
                RefreshHints();
        }

        /// <summary>
        /// Called when a hint sprite is successfully resolved for a binding.
        /// </summary>
        protected abstract void ApplyHint(Sprite sprite, string controlPath);

        /// <summary>
        /// Called when no hint could be resolved (clear the display).
        /// </summary>
        protected abstract void ClearHint();

        /// <summary>
        /// Force a refresh of the displayed hints. Call externally when you know
        /// the PlayerInput or action has changed.
        /// </summary>
        public void RefreshHints()
        {
            if (PlayerInput == null || !PlayerInput.isActiveAndEnabled)
            {
                pendingHintRefresh = false;
                ClearHint();
                return;
            }

            var devices = PlayerInput.devices;
            if (devices.Count == 0 || string.IsNullOrWhiteSpace(ActionName) || PlayerInput.actions == null)
            {
                pendingHintRefresh = false;
                ClearHint();
                return;
            }

            if (!TryGetSchemeBindingPaths(ActionName) && !TryGetSchemeBindingPaths(FallbackActionName))
            {
                pendingHintRefresh = false;
                ClearHint();
                return;
            }

            OnBindingsResolved(devices, pathBuffer);
        }

        private bool TryGetSchemeBindingPaths(string actionName)
        {
            if (string.IsNullOrWhiteSpace(actionName) || PlayerInput == null || PlayerInput.actions == null)
                return false;

            InputAction action = PlayerInput.actions.FindAction(actionName, throwIfNotFound: false);
            return InputLayoutPathUtility.TryGetActionBindingPaths(
                action,
                PlayerInput.currentControlScheme,
                pathBuffer
            );
        }

        /// <summary>
        /// Called after binding paths have been resolved. Override for custom handling
        /// (e.g. <see cref="HintComposite"/> spawns multiple children).
        /// </summary>
        protected virtual void OnBindingsResolved(
            IReadOnlyList<InputDevice> devices,
            IReadOnlyList<string> bindingPaths
        )
        {
            if (bindingPaths.Count > 0)
            {
                int index = Mathf.Min(BindingIndex, bindingPaths.Count - 1);
                if (HintManager.TryGetHint(devices, bindingPaths[index], out Sprite sprite))
                {
                    pendingHintRefresh = false;
                    ApplyHint(sprite, bindingPaths[index]);
                    return;
                }

                pendingHintRefresh = true;
            }
            else
            {
                pendingHintRefresh = false;
            }

            ClearHint();
        }

        private void CheckPlayerInput()
        {
            if (Tracker.Sync(ref PlayerInput, autoCollectPlayerInput))
            {
                if (Tracker.SubscribedPlayer != null)
                    RefreshHints();
                else
                    ClearHint();
                return;
            }

            if (Tracker.SubscribedPlayer == null)
                ClearHint();
            else if (pendingHintRefresh)
                RefreshHints();
        }

        private void OnHintProvidersChanged()
        {
            if (isActiveAndEnabled)
                RefreshHints();
        }

        private void OnHintBindingsChanged()
        {
            if (isActiveAndEnabled)
                RefreshHints();
        }
    }
}
