using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace InputHints.UIToolkit
{
    /// <summary>
    /// Unity 6.7+ <c>[UxmlElement]</c> displaying all bindings/composite parts of an action as a horizontal row
    /// of <see cref="InputHintElement"/> glyphs (for example WASD movement keys or multi-key shortcuts).
    /// </summary>
    [UxmlElement]
    public partial class InputHintRowElement : VisualElement, IInputHintBindable
    {
        public const string BaseClassName = "input-hint-row";
        public const string SeparatorClassName = "input-hint-row__separator";

        private string actionName = string.Empty;
        private string separatorText = string.Empty;
        private int maxGlyphs = 4;
        private bool hideWhenUnavailable = true;
        private bool showTextFallback = true;

        private readonly List<string> pathBuffer = new();
        private readonly List<InputHintElement> glyphPool = new();
        private readonly List<Label> separatorPool = new();
        private PlayerInput boundPlayer;
        private bool subscribed;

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

        [UxmlAttribute("separator-text")]
        public string SeparatorText
        {
            get => separatorText;
            set
            {
                string next = value ?? string.Empty;
                if (separatorText == next)
                    return;
                separatorText = next;
                Refresh();
            }
        }

        [UxmlAttribute("max-glyphs")]
        public int MaxGlyphs
        {
            get => maxGlyphs;
            set
            {
                int next = Mathf.Max(1, value);
                if (maxGlyphs == next)
                    return;
                maxGlyphs = next;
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

        public int ShownCount { get; private set; }

        public InputHintRowElement()
        {
            AddToClassList(BaseClassName);
            pickingMode = PickingMode.Ignore;
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;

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

        public void ShowPaths(IReadOnlyList<string> paths, IReadOnlyList<InputDevice> devices = null)
        {
            Clear();
            ShownCount = 0;

            if (paths == null || paths.Count == 0)
            {
                style.display = hideWhenUnavailable ? DisplayStyle.None : DisplayStyle.Flex;
                return;
            }

            int count = Mathf.Min(paths.Count, maxGlyphs);
            for (int i = 0; i < count; i++)
            {
                if (i > 0 && !string.IsNullOrEmpty(separatorText))
                {
                    Label sep = GetOrCreateSeparator(i - 1);
                    sep.text = separatorText;
                    Add(sep);
                }

                InputHintElement glyph = GetOrCreateGlyph(i);
                glyph.HideWhenUnavailable = false;
                glyph.ShowTextFallback = showTextFallback;
                glyph.SetControlPath(paths[i], devices);
                Add(glyph);
                ShownCount++;
            }

            style.display = DisplayStyle.Flex;
        }

        public void Refresh()
        {
            if (
                string.IsNullOrWhiteSpace(actionName)
                || boundPlayer == null
                || !boundPlayer.isActiveAndEnabled
                || boundPlayer.actions == null
            )
            {
                ShowPaths(null);
                return;
            }

            InputAction action = boundPlayer.actions.FindAction(actionName, throwIfNotFound: false);
            if (!InputLayoutPathUtility.TryGetActionBindingPaths(action, boundPlayer.currentControlScheme, pathBuffer))
            {
                ShowPaths(null);
                return;
            }

            ShowPaths(pathBuffer, boundPlayer.devices);
        }

        private InputHintElement GetOrCreateGlyph(int index)
        {
            while (glyphPool.Count <= index)
                glyphPool.Add(new InputHintElement());
            return glyphPool[index];
        }

        private Label GetOrCreateSeparator(int index)
        {
            while (separatorPool.Count <= index)
            {
                var label = new Label { pickingMode = PickingMode.Ignore };
                label.AddToClassList(SeparatorClassName);
                separatorPool.Add(label);
            }

            return separatorPool[index];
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
