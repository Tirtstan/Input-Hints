using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace InputHints.UIToolkit
{
    /// <summary>
    /// Unity 6.7+ <c>[UxmlElement]</c> rich-text <see cref="Label"/> that dynamically replaces <c>&lt;action=Name&gt;</c>
    /// tokens with either Unity 6.7 TextCore <c>&lt;sprite name="..."&gt;</c> tags (when a TextCore
    /// <see cref="UnityEngine.TextCore.Text.SpriteAsset"/> is assigned on the active <see cref="HintMapSO"/>)
    /// or readable bound key/button labels (<c>[ENTER]</c>, <c>[A]</c>).
    /// </summary>
    [UxmlElement]
    public partial class InputHintRichLabel : Label, IInputHintBindable
    {
        private static readonly Regex ActionTokenRegex = new(@"<action=([^>\s]+)>", RegexOptions.Compiled);

        private string templateText = string.Empty;
        private readonly List<string> pathBuffer = new();
        private PlayerInput boundPlayer;
        private bool subscribed;

        [UxmlAttribute("template-text")]
        public string TemplateText
        {
            get => templateText;
            set
            {
                string next = value ?? string.Empty;
                if (templateText == next)
                    return;
                templateText = next;
                Refresh();
            }
        }

        public InputHintRichLabel()
        {
            enableRichText = true;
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

        public void Refresh()
        {
            if (string.IsNullOrEmpty(templateText))
                return;

            PlayerInput player = boundPlayer;
            if (player == null || !player.isActiveAndEnabled || player.actions == null || player.devices.Count == 0)
            {
                text = templateText;
                return;
            }

            var devices = player.devices;
            bool hasTextCoreSprites = HintManager.TryGetUIToolkitSpriteAsset(
                devices,
                out UnityEngine.TextCore.Text.SpriteAsset spriteAsset
            );
            string spriteAssetPrefix =
                hasTextCoreSprites && spriteAsset != null ? $"\"{spriteAsset.name}\" " : string.Empty;

            text = ActionTokenRegex.Replace(templateText, match =>
            {
                string actionName = match.Groups[1].Value;
                InputAction action = player.actions.FindAction(actionName, throwIfNotFound: false);
                if (
                    action == null
                    || !InputLayoutPathUtility.TryGetActionBindingPaths(action, player.currentControlScheme, pathBuffer)
                    || pathBuffer.Count == 0
                )
                    return match.Value;

                string path = pathBuffer[0];
                if (hasTextCoreSprites && HintManager.TryGetTMPName(devices, path, out string spriteName))
                    return $"<sprite={spriteAssetPrefix}name=\"{spriteName}\">";

                return $"<b>[{InputHintElement.FormatReadableControl(path)}]</b>";
            });
        }

        private void OnAttachToPanel(AttachToPanelEvent evt)
        {
            if (string.IsNullOrEmpty(templateText) && !string.IsNullOrEmpty(text))
                templateText = text;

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
