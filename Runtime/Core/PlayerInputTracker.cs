using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InputHints
{
    /// <summary>
    /// Shared <see cref="PlayerInput"/> resolution, polling, and <c>controlsChanged</c> subscription helper
    /// used by uGUI, TMP, world-space, and UI Toolkit hint binders so event lifecycle logic has one owner.
    /// </summary>
    internal sealed class PlayerInputTracker
    {
        private readonly Action onControlsChanged;
        private PlayerInput subscribedPlayer;
        private bool isSubscribed;
        private float pollTimer;

        public PlayerInput SubscribedPlayer => subscribedPlayer != null ? subscribedPlayer : null;

        public PlayerInputTracker(Action onControlsChanged)
        {
            this.onControlsChanged = onControlsChanged;
        }

        public void ResetTimer() => pollTimer = 0f;

        /// <summary>
        /// Resolves <paramref name="assignedPlayer"/> (auto-collecting the first active <see cref="PlayerInput"/>
        /// when enabled), updates event subscriptions if the target changed, and returns <see langword="true"/>
        /// when the tracked player changed.
        /// </summary>
        public bool Sync(ref PlayerInput assignedPlayer, bool autoCollect)
        {
            if (assignedPlayer == null && autoCollect && PlayerInput.all.Count > 0)
                assignedPlayer = PlayerInput.all[0];

            PlayerInput normalized = assignedPlayer != null ? assignedPlayer : null;
            if (ReferenceEquals(normalized, subscribedPlayer))
                return false;

            Unsubscribe();
            subscribedPlayer = normalized;
            if (subscribedPlayer != null)
                Subscribe(subscribedPlayer);

            return true;
        }

        /// <summary>
        /// Advances the unscaled poll timer and runs <see cref="Sync"/> when <paramref name="pollInterval"/> elapses.
        /// Returns <see langword="true"/> if a poll tick ran (even if the player did not change).
        /// </summary>
        public bool TickPoll(
            ref PlayerInput assignedPlayer,
            bool autoCollect,
            float pollInterval,
            out bool playerChanged
        )
        {
            playerChanged = false;
            pollTimer += Time.unscaledDeltaTime;
            if (pollTimer < pollInterval)
                return false;

            pollTimer = 0f;
            playerChanged = Sync(ref assignedPlayer, autoCollect);
            return true;
        }

        public void Clear()
        {
            Unsubscribe();
            subscribedPlayer = null;
            pollTimer = 0f;
        }

        public static bool SupportsControlChangeEvents(PlayerInput player) =>
            player != null
            && (
                player.notificationBehavior == PlayerNotifications.InvokeUnityEvents
                || player.notificationBehavior == PlayerNotifications.InvokeCSharpEvents
            );

        private void Subscribe(PlayerInput player)
        {
            if (isSubscribed || player == null)
                return;

            switch (player.notificationBehavior)
            {
                case PlayerNotifications.InvokeUnityEvents:
                    player.controlsChangedEvent.AddListener(HandleControlsChanged);
                    break;
                case PlayerNotifications.InvokeCSharpEvents:
                    player.onControlsChanged += HandleControlsChanged;
                    break;
            }

            isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!isSubscribed)
                return;

            isSubscribed = false;
            if (subscribedPlayer == null)
                return;

            switch (subscribedPlayer.notificationBehavior)
            {
                case PlayerNotifications.InvokeUnityEvents:
                    subscribedPlayer.controlsChangedEvent.RemoveListener(HandleControlsChanged);
                    break;
                case PlayerNotifications.InvokeCSharpEvents:
                    subscribedPlayer.onControlsChanged -= HandleControlsChanged;
                    break;
            }
        }

        private void HandleControlsChanged(PlayerInput changedPlayer)
        {
            if (changedPlayer == subscribedPlayer)
                onControlsChanged?.Invoke();
        }
    }
}
