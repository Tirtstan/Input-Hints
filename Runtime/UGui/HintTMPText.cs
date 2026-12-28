using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InputHints.TMP
{
    /// <summary>
    /// Swaps the <see cref="TMP_SpriteAsset"/> on a <see cref="TMP_Text"/> component
    /// based on the active input device. Can also dynamically replace <c>&lt;action=ActionName&gt;</c>
    /// tags embedded in the text with resolved sprite formatting at runtime.
    /// </summary>
    public class HintTMPText : MonoBehaviour
    {
        [Header("Components")]
        [Tooltip("TMP text component whose sprite asset and text will be managed.")]
        [SerializeField]
        private TMP_Text targetText;

        [Tooltip("PlayerInput used to detect the active device and resolve actions.")]
        public PlayerInput PlayerInput;

        [Header("Formatting")]
        [Tooltip(
            "Input Action names to look for and replace in the TMP Text box. Formatted dynamically as <action=ActionName>."
        )]
        public string[] InputActionNames;

        [Header("Detection")]
        [Tooltip("How often (seconds) to check for PlayerInput changes.")]
        [Min(0f)]
        [SerializeField]
        private float pollInterval = 1f;

        [Tooltip("Automatically find a PlayerInput if none is assigned.")]
        [SerializeField]
        private bool autoCollectPlayerInput = true;

        private PlayerInputTracker tracker;
        private TMP_SpriteAsset lastAppliedAsset;
        private string originalTextTemplate;
        private readonly List<string> pathBuffer = new();

        private PlayerInputTracker Tracker => tracker ??= new PlayerInputTracker(UpdateHints);

        /// <summary>
        /// The TMP text component whose sprite asset is being managed.
        /// </summary>
        public TMP_Text TargetText => targetText;

#if UNITY_EDITOR
        private void Reset()
        {
            targetText = GetComponent<TMP_Text>();
        }
#endif

        private void Awake()
        {
            if (targetText == null)
                targetText = GetComponent<TMP_Text>();

            if (targetText != null)
                originalTextTemplate = targetText.text;
        }

        private void OnEnable()
        {
            Tracker.Clear();
            HintManager.ProvidersChanged += OnHintProvidersChanged;
            HintManager.BindingsChanged += OnHintBindingsChanged;
            if (Tracker.Sync(ref PlayerInput, autoCollectPlayerInput) && Tracker.SubscribedPlayer != null)
                UpdateHints();
        }

        private void OnDisable()
        {
            HintManager.ProvidersChanged -= OnHintProvidersChanged;
            HintManager.BindingsChanged -= OnHintBindingsChanged;
            tracker?.Clear();
        }

        private void Update()
        {
            if (
                Tracker.TickPoll(ref PlayerInput, autoCollectPlayerInput, pollInterval, out bool changed)
                && changed
                && Tracker.SubscribedPlayer != null
            )
                UpdateHints();
        }

        /// <summary>
        /// Update the base string template from code and apply current hints immediately.
        /// </summary>
        public void SetText(string newTextTemplate)
        {
            originalTextTemplate = newTextTemplate;
            if (targetText != null && (PlayerInput == null || !PlayerInput.isActiveAndEnabled))
                targetText.text = originalTextTemplate;
            UpdateHints();
        }

        /// <summary>
        /// Force a refresh of the TMP sprite asset and text based on the current device and bindings.
        /// </summary>
        public void UpdateHints()
        {
            if (targetText == null || PlayerInput == null || !PlayerInput.isActiveAndEnabled)
                return;

            var devices = PlayerInput.devices;
            if (devices.Count == 0)
                return;

            if (
                HintManager.TryGetTMPSpriteAsset(devices, out ScriptableObject assetObj)
                && assetObj is TMP_SpriteAsset spriteAsset
                && spriteAsset != lastAppliedAsset
            )
            {
                targetText.spriteAsset = spriteAsset;
                lastAppliedAsset = spriteAsset;
            }

            if (!string.IsNullOrEmpty(originalTextTemplate))
            {
                string formattedText = originalTextTemplate;

                if (InputActionNames != null && InputActionNames.Length > 0 && PlayerInput.actions != null)
                {
                    for (int i = 0; i < InputActionNames.Length; i++)
                    {
                        string actionName = InputActionNames[i];
                        if (string.IsNullOrEmpty(actionName))
                            continue;

                        string placeholder = $"<action={actionName}>";
                        if (!formattedText.Contains(placeholder))
                            continue;

                        string resolvedTag = placeholder;
                        InputAction action = PlayerInput.actions.FindAction(actionName, throwIfNotFound: false);
                        if (action != null)
                        {
                            string scheme = Application.isPlaying ? PlayerInput.currentControlScheme : null;
                            if (
                                InputLayoutPathUtility.TryGetActionBindingPaths(action, scheme, pathBuffer)
                                && pathBuffer.Count > 0
                                && HintManager.TryGetTMPName(devices, pathBuffer[0], out string tmpName)
                            )
                            {
                                resolvedTag = $"<sprite name=\"{tmpName}\">";
                            }
                        }

                        formattedText = formattedText.Replace(placeholder, resolvedTag);
                    }
                }

                targetText.text = formattedText;
            }
        }

        private void OnHintProvidersChanged()
        {
            if (isActiveAndEnabled)
                UpdateHints();
        }

        private void OnHintBindingsChanged()
        {
            if (isActiveAndEnabled)
                UpdateHints();
        }
    }
}
