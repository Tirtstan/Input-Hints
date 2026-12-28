using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InputHints.Providers
{
    /// <summary>
    /// Generic hint provider for a specific <see cref="InputDevice"/> type.
    /// Looks up control paths against one or more <see cref="HintMapSO"/> assets.
    /// </summary>
    public class DeviceHintProvider<T>
        : IHintProvider,
            IUnboundHintProvider
#if UNITY_6000_7_OR_NEWER
            ,
            IUIToolkitHintProvider
#endif
        where T : InputDevice
    {
        public readonly List<HintMapSO> HintMaps = new();

        public bool CanProvide(IReadOnlyList<InputDevice> activeDevices)
        {
            if (activeDevices == null)
                return false;

            for (int i = 0; i < activeDevices.Count; i++)
            {
                if (activeDevices[i] is T)
                    return true;
            }

            return false;
        }

        public bool TryGetHint(IReadOnlyList<InputDevice> devices, string controlPath, out Sprite sprite)
        {
            sprite = null;

            T supportedDevice = FindDevice(devices);
            if (supportedDevice == null || !InputLayoutPathUtility.MatchesDeviceLayout(controlPath, typeof(T).Name))
                return false;

            string localPath = ResolveLocalPath(supportedDevice, controlPath);

            for (int i = 0; i < HintMaps.Count; i++)
            {
                if (HintMaps[i] != null && HintMaps[i].TryGetEntry(localPath, out HintMapSO.HintEntry entry))
                {
                    sprite = entry.Glyph;
                    return true;
                }
            }

            return false;
        }

        public bool TryGetHintUnbound(string controlPath, out Sprite sprite)
        {
            sprite = null;

            string deviceLayout = InputControlPath.TryGetDeviceLayout(controlPath);
            if (
                string.IsNullOrEmpty(deviceLayout)
                || !InputSystem.IsFirstLayoutBasedOnSecond(deviceLayout, typeof(T).Name)
            )
                return false;

            string localPath = InputLayoutPathUtility.RemoveRoot(controlPath);
            for (int i = 0; i < HintMaps.Count; i++)
            {
                if (HintMaps[i] != null && HintMaps[i].TryGetEntry(localPath, out HintMapSO.HintEntry entry))
                {
                    sprite = entry.Glyph;
                    return true;
                }
            }

            return false;
        }

        public bool TryGetTMPSpriteAsset(IReadOnlyList<InputDevice> devices, out ScriptableObject spriteAsset)
        {
            spriteAsset = null;

            if (!CanProvide(devices))
                return false;

            for (int i = 0; i < HintMaps.Count; i++)
            {
                if (HintMaps[i] != null && HintMaps[i].TMPSpriteAsset != null)
                {
                    spriteAsset = HintMaps[i].TMPSpriteAsset;
                    return true;
                }
            }

            return false;
        }

#if UNITY_6000_7_OR_NEWER
        public bool TryGetUIToolkitSpriteAsset(
            IReadOnlyList<InputDevice> devices,
            out UnityEngine.TextCore.Text.SpriteAsset spriteAsset
        )
        {
            spriteAsset = null;

            if (!CanProvide(devices))
                return false;

            for (int i = 0; i < HintMaps.Count; i++)
            {
                if (HintMaps[i] != null && HintMaps[i].UIToolkitSpriteAsset != null)
                {
                    spriteAsset = HintMaps[i].UIToolkitSpriteAsset;
                    return true;
                }
            }

            return false;
        }
#endif

        public bool TryGetTMPName(IReadOnlyList<InputDevice> devices, string controlPath, out string tmpName)
        {
            tmpName = null;

            T supportedDevice = FindDevice(devices);
            if (supportedDevice == null || !InputLayoutPathUtility.MatchesDeviceLayout(controlPath, typeof(T).Name))
                return false;

            string localPath = ResolveLocalPath(supportedDevice, controlPath);

            for (int i = 0; i < HintMaps.Count; i++)
            {
                if (HintMaps[i] != null && HintMaps[i].TryGetEntryAny(localPath, out HintMapSO.HintEntry entry))
                {
                    tmpName = entry.ResolvedTMPName;
                    return true;
                }
            }

            return false;
        }

        private static T FindDevice(IReadOnlyList<InputDevice> devices)
        {
            if (devices == null)
                return null;

            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i] is T typed)
                    return typed;
            }

            return null;
        }

        private static string ResolveLocalPath(T device, string controlPath)
        {
            string localPath = InputLayoutPathUtility.RemoveRoot(controlPath);
            if (InputLayoutPathUtility.HasPathComponent(controlPath))
            {
                InputControl control = device.TryGetChildControl(controlPath);
                if (control != null)
                    localPath = InputLayoutPathUtility.RemoveRoot(control.path);
            }

            return localPath;
        }
    }
}
