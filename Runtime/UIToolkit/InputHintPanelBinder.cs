using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace InputHints.UIToolkit
{
    /// <summary>
    /// Unity 6.7+ <see cref="PanelRenderer"/> binder that discovers every <see cref="IInputHintBindable"/> UI Toolkit
    /// element via <see cref="PanelRenderer.VersionedUIReloadCallback"/>, binds them to a <see cref="PlayerInput"/>
    /// (explicitly assigned or auto-collected), and refreshes all hints on scheme switches, device changes, or rebinds.
    /// </summary>
    [AddComponentMenu("Input Hints/UI Toolkit/Input Hint Panel Binder")]
    public sealed class InputHintPanelBinder : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField]
        [Tooltip("Target PanelRenderer. Resolves on this GameObject when omitted.")]
        private PanelRenderer panelRenderer;

        [SerializeField]
        [Tooltip("Optional named container VisualElement to scope binding. Leave empty for the panel root.")]
        private string containerElementName = string.Empty;

        [Header("Input Source")]
        [SerializeField]
        [Tooltip("Explicit PlayerInput to bind. Leave empty with Auto Collect enabled to follow the active player.")]
        private PlayerInput playerInput;

        [SerializeField]
        [Tooltip("Automatically bind the first active PlayerInput when none is explicitly assigned.")]
        private bool autoCollectPlayerInput = true;

        [SerializeField]
        [Min(0f)]
        [Tooltip(
            "Seconds between checks for late-spawned or destroyed PlayerInput instances when Auto Collect is enabled."
        )]
        private float pollInterval = 0.25f;

        private readonly List<IInputHintBindable> cachedBindables = new();
        private PlayerInputTracker tracker;
        private PanelRenderer subscribedRenderer;
        private VisualElement panelRoot;
        private VisualElement trackedRoot;
        private int lastReloadVersion = -1;

        private PlayerInputTracker Tracker => tracker ??= new PlayerInputTracker(RefreshAll);

        public PanelRenderer PanelRenderer => ResolvePanelRenderer();
        public PlayerInput PlayerInput => playerInput;
        public int DiscoveredCount => cachedBindables.Count;

        public void SetPlayer(PlayerInput player)
        {
            autoCollectPlayerInput = false;
            playerInput = player;
            SyncPlayer(forceRefresh: true);
        }

        public void RefreshAll()
        {
            EnsureTreeCollected();
            PlayerInput active = playerInput != null ? playerInput : null;
            for (int i = 0; i < cachedBindables.Count; i++)
            {
                cachedBindables[i].BindPlayer(active);
                cachedBindables[i].Refresh();
            }
        }

        private void OnEnable()
        {
            Tracker.Clear();
            RegisterReloadCallback();
            SyncPlayer(forceRefresh: true);
        }

        private void OnDisable()
        {
            UnregisterReloadCallback();
            tracker?.Clear();
            cachedBindables.Clear();
            panelRoot = null;
            trackedRoot = null;
            lastReloadVersion = -1;
        }

        private void Update()
        {
            if (!autoCollectPlayerInput && ReferenceEquals(Tracker.SubscribedPlayer, playerInput))
                return;

            if (Tracker.TickPoll(ref playerInput, autoCollectPlayerInput, pollInterval, out bool changed))
            {
                if (changed || !ReferenceEquals(trackedRoot, ResolveRoot()))
                    RefreshAll();
            }
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement root, int version)
        {
            panelRoot = root;
            if (lastReloadVersion == version && ReferenceEquals(trackedRoot, ResolveRoot()))
                return;

            lastReloadVersion = version;
            trackedRoot = null;
            RefreshAll();
        }

        private void RegisterReloadCallback()
        {
            PanelRenderer renderer = ResolvePanelRenderer();
            if (ReferenceEquals(subscribedRenderer, renderer))
                return;

            UnregisterReloadCallback();
            subscribedRenderer = renderer;
            if (subscribedRenderer != null)
                subscribedRenderer.RegisterUIReloadCallback(OnUIReload);
        }

        private void UnregisterReloadCallback()
        {
            if (subscribedRenderer == null)
                return;

            subscribedRenderer.UnregisterUIReloadCallback(OnUIReload);
            subscribedRenderer = null;
        }

        private void SyncPlayer(bool forceRefresh)
        {
            bool changed = Tracker.Sync(ref playerInput, autoCollectPlayerInput);
            if (changed || forceRefresh || !ReferenceEquals(trackedRoot, ResolveRoot()))
                RefreshAll();
        }

        private PanelRenderer ResolvePanelRenderer()
        {
            if (panelRenderer == null)
                TryGetComponent(out panelRenderer);

            return panelRenderer;
        }

        private VisualElement ResolveRoot()
        {
            if (panelRoot == null)
                return null;

            return string.IsNullOrEmpty(containerElementName)
                ? panelRoot
                : panelRoot.Q<VisualElement>(containerElementName);
        }

        private void EnsureTreeCollected()
        {
            VisualElement root = ResolveRoot();
            if (ReferenceEquals(trackedRoot, root))
                return;

            trackedRoot = root;
            cachedBindables.Clear();
            if (trackedRoot != null)
                CollectBindables(trackedRoot);
        }

        private void CollectBindables(VisualElement element)
        {
            if (element is IInputHintBindable bindable)
                cachedBindables.Add(bindable);

            int count = element.hierarchy.childCount;
            for (int i = 0; i < count; i++)
                CollectBindables(element.hierarchy[i]);
        }
    }
}
