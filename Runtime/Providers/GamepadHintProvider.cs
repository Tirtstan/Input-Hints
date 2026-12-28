using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_WSA
using UnityEngine.InputSystem.Switch;
#endif

namespace InputHints.Providers
{
    /// <summary>
    /// Gamepad-specific hint provider that selects the correct <see cref="HintMapSO"/>
    /// based on the detected controller subtype (Xbox, PlayStation, Switch, Steam, or fallback).
    /// </summary>
    public class GamepadHintProvider
        : IHintProvider,
            IUnboundHintProvider
#if UNITY_6000_7_OR_NEWER
            ,
            IUIToolkitHintProvider
#endif
    {
        private readonly HintMapSO fallbackMap;
        private readonly HintMapSO xboxMap;
        private readonly HintMapSO playstationMap;
        private readonly HintMapSO switchProMap;
        private readonly HintMapSO steamDeckMap;
        private readonly HintMapSO steamControllerMap;

        private const string STEAM_DECK_PRODUCT = "Steam Deck";
        private const string STEAM_CONTROLLER_PRODUCT = "Steam Controller";

        public GamepadHintProvider(
            HintMapSO fallbackMap,
            HintMapSO xboxMap,
            HintMapSO playstationMap,
            HintMapSO switchProMap,
            HintMapSO steamDeckMap = null,
            HintMapSO steamControllerMap = null
        )
        {
            this.fallbackMap = fallbackMap;
            this.xboxMap = xboxMap;
            this.playstationMap = playstationMap;
            this.switchProMap = switchProMap;
            this.steamDeckMap = steamDeckMap;
            this.steamControllerMap = steamControllerMap;
        }

        public bool CanProvide(IReadOnlyList<InputDevice> activeDevices)
        {
            if (activeDevices == null)
                return false;

            for (int i = 0; i < activeDevices.Count; i++)
            {
                if (activeDevices[i] is Gamepad)
                    return true;
            }

            return false;
        }

        public bool TryGetHint(IReadOnlyList<InputDevice> devices, string controlPath, out Sprite sprite)
        {
            sprite = null;

            Gamepad gamepad = FindGamepad(devices);
            if (gamepad == null || !InputLayoutPathUtility.MatchesDeviceLayout(controlPath, nameof(Gamepad)))
                return false;

            HintMapSO map = GetMapForDevice(gamepad);
            if (map == null)
                return false;

            string localPath = ResolveLocalPath(gamepad, controlPath);

            if (map.TryGetEntry(localPath, out HintMapSO.HintEntry entry))
            {
                sprite = entry.Glyph;
                return true;
            }

            return false;
        }

        public bool TryGetHintUnbound(string controlPath, out Sprite sprite)
        {
            sprite = null;

            string deviceLayout = InputControlPath.TryGetDeviceLayout(controlPath);
            if (
                string.IsNullOrEmpty(deviceLayout)
                || !InputSystem.IsFirstLayoutBasedOnSecond(deviceLayout, nameof(Gamepad))
            )
                return false;

            HintMapSO map = GetMapForLayout(deviceLayout);
            return TryGetFromMap(map, InputLayoutPathUtility.RemoveRoot(controlPath), out sprite);
        }

        private static bool TryGetFromMap(HintMapSO map, string localPath, out Sprite sprite)
        {
            sprite = null;

            if (map == null)
                return false;

            if (map.TryGetEntry(localPath, out HintMapSO.HintEntry entry))
            {
                sprite = entry.Glyph;
                return true;
            }

            return false;
        }

        public bool TryGetTMPSpriteAsset(IReadOnlyList<InputDevice> devices, out ScriptableObject spriteAsset)
        {
            spriteAsset = null;

            Gamepad gamepad = FindGamepad(devices);
            if (gamepad == null)
                return false;

            HintMapSO map = GetMapForDevice(gamepad);
            if (map != null && map.TMPSpriteAsset != null)
            {
                spriteAsset = map.TMPSpriteAsset;
                return true;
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

            Gamepad gamepad = FindGamepad(devices);
            if (gamepad == null)
                return false;

            HintMapSO map = GetMapForDevice(gamepad);
            if (map != null && map.UIToolkitSpriteAsset != null)
            {
                spriteAsset = map.UIToolkitSpriteAsset;
                return true;
            }

            return false;
        }
#endif

        public bool TryGetTMPName(IReadOnlyList<InputDevice> devices, string controlPath, out string tmpName)
        {
            tmpName = null;

            Gamepad gamepad = FindGamepad(devices);
            if (gamepad == null || !InputLayoutPathUtility.MatchesDeviceLayout(controlPath, nameof(Gamepad)))
                return false;

            HintMapSO map = GetMapForDevice(gamepad);
            if (map == null)
                return false;

            string localPath = ResolveLocalPath(gamepad, controlPath);

            if (map.TryGetEntryAny(localPath, out HintMapSO.HintEntry entry))
            {
                tmpName = entry.ResolvedTMPName;
                return true;
            }

            return false;
        }

        private static Gamepad FindGamepad(IReadOnlyList<InputDevice> devices)
        {
            if (devices == null)
                return null;

            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i] is Gamepad gp)
                    return gp;
            }

            return null;
        }

        private HintMapSO GetMapForDevice(InputDevice device)
        {
            // check for Steam Deck/Controller specifically first as they might match other types (like XInput)
            string product = device.description.product ?? string.Empty;
            if (product.Contains(STEAM_DECK_PRODUCT, System.StringComparison.OrdinalIgnoreCase))
                return steamDeckMap != null ? steamDeckMap : (xboxMap != null ? xboxMap : fallbackMap);
            if (product.Contains(STEAM_CONTROLLER_PRODUCT, System.StringComparison.OrdinalIgnoreCase))
                return steamControllerMap != null ? steamControllerMap : fallbackMap;

            HintMapSO map = device switch
            {
                XInputController => xboxMap,
                DualShockGamepad => playstationMap,
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_WSA
                SwitchProControllerHID => switchProMap,
#endif
                Gamepad => fallbackMap,
                _ => null,
            };

            return map != null ? map : fallbackMap;
        }

        private HintMapSO GetMapForLayout(string deviceLayout)
        {
            if (deviceLayout.Contains("SteamDeck", System.StringComparison.OrdinalIgnoreCase))
                return steamDeckMap != null ? steamDeckMap : fallbackMap;

            if (deviceLayout.Contains("SteamController", System.StringComparison.OrdinalIgnoreCase))
                return steamControllerMap != null ? steamControllerMap : fallbackMap;

            if (InputSystem.IsFirstLayoutBasedOnSecond(deviceLayout, nameof(XInputController)))
                return xboxMap != null ? xboxMap : fallbackMap;

            if (InputSystem.IsFirstLayoutBasedOnSecond(deviceLayout, nameof(DualShockGamepad)))
                return playstationMap != null ? playstationMap : fallbackMap;

#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_WSA
            if (InputSystem.IsFirstLayoutBasedOnSecond(deviceLayout, nameof(SwitchProControllerHID)))
                return switchProMap != null ? switchProMap : fallbackMap;
#endif

            return fallbackMap;
        }

        private static string ResolveLocalPath(Gamepad device, string controlPath)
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
