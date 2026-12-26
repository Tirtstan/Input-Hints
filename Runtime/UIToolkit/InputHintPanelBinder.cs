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
        private PanelRenderer subscribedRenderer;
        private VisualElement panelRoot;
        private VisualElement trackedRoot;
        private int lastReloadVersion = -1;
        private PlayerInput subscribedPlayer;
        private bool isSubscribed;
        private float pollTimer;

        public PanelRenderer PanelRenderer => ResolvePanelRenderer();
        public PlayerInput PlayerInput => playerInput;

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
            pollTimer = 0f;
            RegisterReloadCallback();
            SyncPlayer(forceRefresh: true);
        }

        private void OnDisable()
        {
            UnregisterReloadCallback();
            UnsubscribePlayer();
            cachedBindables.Clear();
            panelRoot = null;
            trackedRoot = null;
            lastReloadVersion = -1;
        }

        private void Update()
        {
            if (!autoCollectPlayerInput && subscribedPlayer == playerInput)
                return;

            pollTimer += Time.unscaledDeltaTime;
            if (pollTimer < pollInterval)
                return;

            pollTimer = 0f;
            SyncPlayer(forceRefresh: false);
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
            if (playerInput == null && autoCollectPlayerInput && PlayerInput.all.Count > 0)
                playerInput = PlayerInput.all[0];

            PlayerInput normalized = playerInput != null ? playerInput : null;
            bool changed = !ReferenceEquals(normalized, subscribedPlayer);
            if (changed)
            {
                UnsubscribePlayer();
                subscribedPlayer = normalized;
                if (subscribedPlayer != null)
                    SubscribePlayer(subscribedPlayer);
            }

            if (changed || forceRefresh || !ReferenceEquals(trackedRoot, ResolveRoot()))
                RefreshAll();
        }

        private void SubscribePlayer(PlayerInput player)
        {
            if (isSubscribed || player == null)
                return;

            switch (player.notificationBehavior)
            {
                case PlayerNotifications.InvokeUnityEvents:
                    player.controlsChangedEvent.AddListener(OnControlsChanged);
                    break;
                case PlayerNotifications.InvokeCSharpEvents:
                    player.onControlsChanged += OnControlsChanged;
                    break;
            }

            isSubscribed = true;
        }

        private void UnsubscribePlayer()
        {
            if (!isSubscribed)
                return;

            isSubscribed = false;
            if (subscribedPlayer == null)
                return;

            switch (subscribedPlayer.notificationBehavior)
            {
                case PlayerNotifications.InvokeUnityEvents:
                    subscribedPlayer.controlsChangedEvent.RemoveListener(OnControlsChanged);
                    break;
                case PlayerNotifications.InvokeCSharpEvents:
                    subscribedPlayer.onControlsChanged -= OnControlsChanged;
                    break;
            }
        }

        private void OnControlsChanged(PlayerInput changedPlayer)
        {
            if (changedPlayer == subscribedPlayer)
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
