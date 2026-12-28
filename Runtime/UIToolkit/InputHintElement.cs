using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace InputHints.UIToolkit
{
    /// <summary>
    /// Unity 6.7+ <c>[UxmlElement]</c> that displays a live input glyph using <see cref="Background.FromSprite"/>.
    /// Resolves either an <see cref="ActionName"/> against a bound <see cref="PlayerInput"/> or a direct
    /// device-rooted <see cref="ControlPath"/> (for example <c>&lt;Gamepad&gt;/buttonSouth</c>).
    /// Falls back cleanly to a styled keycap badge label when no sprite is mapped for the control.
    /// </summary>
    [UxmlElement]
    public partial class InputHintElement : VisualElement, IInputHintBindable
    {
        public const string BaseClassName = "input-hint";
        public const string ResolvedClassName = "input-hint--resolved";
        public const string FallbackClassName = "input-hint--fallback";
        public const string FallbackLabelClassName = "input-hint__fallback-label";

        private string actionName = string.Empty;
        private string fallbackActionName = string.Empty;
        private string controlPath = string.Empty;
        private int bindingIndex;
        private bool hideWhenUnavailable = true;
        private bool showTextFallback = true;

        private readonly List<string> pathBuffer = new();
        private readonly Label fallbackLabel;
        private PlayerInput boundPlayer;
        private bool subscribed;
        private Sprite resolvedSprite;
        private string resolvedPath = string.Empty;

        [UxmlAttribute("action-name")]
        public string ActionName
        {
            get => actionName;
            set
            {
                string next = value ?? string.Empty;
                if (actionName == next)
                    return;
                actionName = next;
                Refresh();
            }
        }

        [UxmlAttribute("fallback-action-name")]
        public string FallbackActionName
        {
            get => fallbackActionName;
            set
            {
                string next = value ?? string.Empty;
                if (fallbackActionName == next)
                    return;
                fallbackActionName = next;
                Refresh();
            }
        }

        [UxmlAttribute("control-path")]
        public string ControlPath
        {
            get => controlPath;
            set
            {
                string next = value ?? string.Empty;
                if (controlPath == next)
                    return;
                controlPath = next;
                Refresh();
            }
        }

        [UxmlAttribute("binding-index")]
        public int BindingIndex
        {
            get => bindingIndex;
            set
            {
                int next = Mathf.Max(0, value);
                if (bindingIndex == next)
                    return;
                bindingIndex = next;
                Refresh();
            }
        }

        [UxmlAttribute("hide-when-unavailable")]
        public bool HideWhenUnavailable
        {
            get => hideWhenUnavailable;
            set
            {
                if (hideWhenUnavailable == value)
                    return;
                hideWhenUnavailable = value;
                Refresh();
            }
        }

        [UxmlAttribute("show-text-fallback")]
        public bool ShowTextFallback
        {
            get => showTextFallback;
            set
            {
                if (showTextFallback == value)
                    return;
                showTextFallback = value;
                Refresh();
            }
        }

        public Sprite ResolvedSprite => resolvedSprite;
        public string ResolvedControlPath => resolvedPath;
        public bool IsShowingFallbackText => fallbackLabel.style.display != DisplayStyle.None;
        public string FallbackText => fallbackLabel.text;

        public InputHintElement()
        {
            AddToClassList(BaseClassName);
            pickingMode = PickingMode.Ignore;
            style.flexShrink = 0;
            style.justifyContent = Justify.Center;
            style.alignItems = Align.Center;
            style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
            style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
            style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);

            fallbackLabel = new Label { pickingMode = PickingMode.Ignore };
            fallbackLabel.AddToClassList(FallbackLabelClassName);
            fallbackLabel.style.marginLeft = 0;
            fallbackLabel.style.marginRight = 0;
            fallbackLabel.style.marginTop = 0;
            fallbackLabel.style.marginBottom = 0;
            fallbackLabel.style.paddingLeft = 0;
            fallbackLabel.style.paddingRight = 0;
            fallbackLabel.style.paddingTop = 0;
            fallbackLabel.style.paddingBottom = 0;
            fallbackLabel.style.display = DisplayStyle.None;
            Add(fallbackLabel);

            RegisterCallback<AttachToPanelEvent>(OnAttachToPanel);
            RegisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
        }

        public void BindPlayer(PlayerInput player)
        {
            PlayerInput normalized = player != null ? player : null;
            if (ReferenceEquals(boundPlayer, normalized))
                return;

            boundPlayer = normalized;
            Refresh();
        }

        public void SetControlPath(string path, IReadOnlyList<InputDevice> devices = null)
        {
            controlPath = path ?? string.Empty;
            ResolveFromPath(controlPath, devices);
        }

        public void Refresh()
        {
            if (!string.IsNullOrWhiteSpace(actionName))
            {
                ResolveFromAction();
                return;
            }

            if (!string.IsNullOrWhiteSpace(controlPath))
            {
                IReadOnlyList<InputDevice> devices =
                    boundPlayer != null && boundPlayer.isActiveAndEnabled ? boundPlayer.devices : null;
                ResolveFromPath(controlPath, devices);
                return;
            }

            ClearVisual();
        }

        private void ResolveFromAction()
        {
            PlayerInput player = boundPlayer;
            if (player == null || !player.isActiveAndEnabled || player.actions == null)
            {
                ClearVisual();
                return;
            }

            if (!TryCollectSchemePaths(player, actionName) && !TryCollectSchemePaths(player, fallbackActionName))
            {
                ClearVisual();
                return;
            }

            int index = Mathf.Min(bindingIndex, pathBuffer.Count - 1);
            ResolveFromPath(pathBuffer[index], player.devices);
        }

        private bool TryCollectSchemePaths(PlayerInput player, string targetActionName)
        {
            if (string.IsNullOrWhiteSpace(targetActionName))
                return false;

            InputAction action = player.actions.FindAction(targetActionName, throwIfNotFound: false);
            return InputLayoutPathUtility.TryGetActionBindingPaths(action, player.currentControlScheme, pathBuffer);
        }

        private void ResolveFromPath(string path, IReadOnlyList<InputDevice> devices)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                ClearVisual();
                return;
            }

            Sprite sprite = null;
            bool found =
                (devices != null && devices.Count > 0 && HintManager.TryGetHint(devices, path, out sprite))
                || HintManager.TryGetHintUnbound(path, out sprite);

            if (found && sprite != null)
            {
                ApplySprite(sprite, path);
                return;
            }

            if (showTextFallback)
            {
                string readable = FormatReadableControl(path);
                if (!string.IsNullOrEmpty(readable))
                {
                    ApplyFallbackText(readable, path);
                    return;
                }
            }

            ClearVisual();
        }

        private void ApplySprite(Sprite sprite, string path)
        {
            resolvedSprite = sprite;
            resolvedPath = path;

            style.display = DisplayStyle.Flex;
            style.backgroundImage = new StyleBackground(Background.FromSprite(sprite));
            fallbackLabel.style.display = DisplayStyle.None;
            fallbackLabel.text = string.Empty;

            EnableInClassList(ResolvedClassName, true);
            EnableInClassList(FallbackClassName, false);
        }

        private void ApplyFallbackText(string text, string path)
        {
            resolvedSprite = null;
            resolvedPath = path;

            style.display = DisplayStyle.Flex;
            style.backgroundImage = StyleKeyword.None;
            fallbackLabel.text = text;
            fallbackLabel.style.display = DisplayStyle.Flex;

            EnableInClassList(ResolvedClassName, false);
            EnableInClassList(FallbackClassName, true);
        }

        private void ClearVisual()
        {
            resolvedSprite = null;
            resolvedPath = string.Empty;

            style.backgroundImage = StyleKeyword.None;
            fallbackLabel.text = string.Empty;
            fallbackLabel.style.display = DisplayStyle.None;
            style.display = hideWhenUnavailable ? DisplayStyle.None : DisplayStyle.Flex;

            EnableInClassList(ResolvedClassName, false);
            EnableInClassList(FallbackClassName, false);
        }

        internal static string FormatReadableControl(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return string.Empty;

            string readable = InputControlPath.ToHumanReadableString(
                path,
                InputControlPath.HumanReadableStringOptions.OmitDevice
            );
            return string.IsNullOrWhiteSpace(readable)
                ? InputLayoutPathUtility.RemoveRoot(path)
                : readable.ToUpperInvariant();
        }

        private void OnAttachToPanel(AttachToPanelEvent evt)
        {
            if (!subscribed)
            {
                HintManager.ProvidersChanged += Refresh;
                HintManager.BindingsChanged += Refresh;
                subscribed = true;
            }

            Refresh();
        }

        private void OnDetachFromPanel(DetachFromPanelEvent evt)
        {
            if (!subscribed)
                return;

            HintManager.ProvidersChanged -= Refresh;
            HintManager.BindingsChanged -= Refresh;
            subscribed = false;
        }
    }
}
