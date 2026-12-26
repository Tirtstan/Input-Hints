using System.Collections.Generic;
using InputHints.Providers;
using InputHints.UIToolkit;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace InputHints.Tests
{
    public sealed class InputHintsV3Tests
    {
        private readonly List<Object> created = new();
        private readonly List<InputDevice> addedDevices = new();

        [SetUp]
        public void SetUp() => HintManager.ClearProviders();

        [TearDown]
        public void TearDown()
        {
            HintManager.ClearProviders();
            for (int i = addedDevices.Count - 1; i >= 0; i--)
            {
                if (addedDevices[i] != null && addedDevices[i].added)
                    InputSystem.RemoveDevice(addedDevices[i]);
            }

            addedDevices.Clear();
            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null)
                    Object.DestroyImmediate(created[i]);
            }

            created.Clear();
        }

        [Test]
        public void DeviceProvidersRespectControlPathLayoutOnMultiDeviceSchemes()
        {
            Sprite keyboardSprite = CreateSprite("kb_pos");
            Sprite mouseSprite = CreateSprite("mouse_pos");
            Sprite touchSprite = CreateSprite("touch_pos");

            HintMapSO kbMap = CreateMap(("position", keyboardSprite, null));
            HintMapSO mouseMap = CreateMap(("position", mouseSprite, null));
            HintMapSO touchMap = CreateMap(("position", touchSprite, null));

            var kbProvider = new DeviceHintProvider<Keyboard>();
            kbProvider.HintMaps.Add(kbMap);
            var mouseProvider = new DeviceHintProvider<Mouse>();
            mouseProvider.HintMaps.Add(mouseMap);
            var touchProvider = new DeviceHintProvider<Touchscreen>();
            touchProvider.HintMaps.Add(touchMap);

            HintManager.RegisterProvider(kbProvider);
            HintManager.RegisterProvider(mouseProvider);
            HintManager.RegisterProvider(touchProvider);

            Keyboard kb = AddDevice<Keyboard>();
            Mouse mouse = AddDevice<Mouse>();
            Touchscreen touch = AddDevice<Touchscreen>();
            var devices = new InputDevice[] { kb, mouse, touch };

            Assert.That(HintManager.TryGetHint(devices, "<Mouse>/position", out Sprite resolvedMouse), Is.True);
            Assert.That(resolvedMouse, Is.SameAs(mouseSprite), "<Mouse>/position must not hit KeyboardHintProvider.");

            Assert.That(HintManager.TryGetHint(devices, "<Touchscreen>/position", out Sprite resolvedTouch), Is.True);
            Assert.That(
                resolvedTouch,
                Is.SameAs(touchSprite),
                "<Touchscreen>/position must not hit MouseHintProvider."
            );

            Assert.That(HintManager.TryGetHint(devices, "<Pointer>/position", out Sprite resolvedPointer), Is.True);
            Assert.That(resolvedPointer, Is.SameAs(mouseSprite), "<Pointer> base layout must still match Mouse.");
        }

        [Test]
        public void HintManagerGuardsNullsStopsBeforeBareDeviceRootAndAllowsTmpOnlyEntries()
        {
            HintMapSO map = CreateMap(("buttonSouth", null, "xbox_a"));
            var provider = new GamepadHintProvider(map, map, null, null);
            HintManager.RegisterProvider(provider);

            Gamepad pad = AddDevice<Gamepad>();
            var devices = new InputDevice[] { pad };

            Assert.That(HintManager.TryGetHint(null, "<Gamepad>/buttonSouth", out _), Is.False);
            Assert.That(HintManager.TryGetHint(devices, null, out _), Is.False);
            Assert.That(HintManager.TryGetHint(devices, "<Gamepad>/nonexistent/deep", out _), Is.False);

            // TMP-only entry (Glyph == null) must still resolve through TryGetTMPName.
            Assert.That(HintManager.TryGetTMPName(devices, "<Gamepad>/buttonSouth", out string tmpName), Is.True);
            Assert.That(tmpName, Is.EqualTo("xbox_a"));
        }

        [Test]
        public void InputHintElementResolvesUnboundSpriteAndFallsBackToReadableBadge()
        {
            Sprite aSprite = CreateSprite("btn_a");
            HintMapSO map = CreateMap(("buttonSouth", aSprite, "btn_a"));
            HintManager.RegisterProvider(new GamepadHintProvider(map, map, null, null));

            var element = new InputHintElement { ControlPath = "<Gamepad>/buttonSouth" };
            Assert.That(element.ResolvedSprite, Is.SameAs(aSprite));
            Assert.That(element.IsShowingFallbackText, Is.False);
            Assert.That(element.ClassListContains(InputHintElement.ResolvedClassName), Is.True);

            // Unmapped control falls back cleanly to a readable keycap badge.
            element.ControlPath = "<Keyboard>/escape";
            Assert.That(element.ResolvedSprite, Is.Null);
            Assert.That(element.IsShowingFallbackText, Is.True);
            Assert.That(element.FallbackText, Does.Contain("ESC"));
            Assert.That(element.ClassListContains(InputHintElement.FallbackClassName), Is.True);
        }

        [Test]
        public void InputHintRowElementDisplaysMultiplePathsWithSeparator()
        {
            Sprite wSprite = CreateSprite("key_w");
            Sprite sSprite = CreateSprite("key_s");
            HintMapSO kbMap = CreateMap(("w", wSprite, null), ("s", sSprite, null));
            var kbProvider = new DeviceHintProvider<Keyboard>();
            kbProvider.HintMaps.Add(kbMap);
            HintManager.RegisterProvider(kbProvider);

            var row = new InputHintRowElement { SeparatorText = "+" };
            row.ShowPaths(new[] { "<Keyboard>/w", "<Keyboard>/s" });

            Assert.That(row.ShownCount, Is.EqualTo(2));
            Assert.That(row.childCount, Is.EqualTo(3), "Two glyphs plus one separator label.");
        }

        [Test]
        public void InputHintRichLabelKeepsTemplateWhenUnbound()
        {
            var label = new InputHintRichLabel { TemplateText = "Press <action=Submit> to continue" };
            label.Refresh();

            Assert.That(label.enableRichText, Is.True);
            Assert.That(label.text, Is.EqualTo("Press <action=Submit> to continue"));
        }

        private Sprite CreateSprite(string name)
        {
            var tex = new Texture2D(16, 16);
            tex.name = name;
            created.Add(tex);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f));
            sprite.name = name;
            created.Add(sprite);
            return sprite;
        }

        private HintMapSO CreateMap(params (string path, Sprite glyph, string tmpName)[] items)
        {
            HintMapSO map = ScriptableObject.CreateInstance<HintMapSO>();
            created.Add(map);
            var entries = new HintMapSO.HintEntry[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                entries[i] = new HintMapSO.HintEntry
                {
                    ControlPath = items[i].path,
                    Glyph = items[i].glyph,
                    TMPSpriteName = items[i].tmpName,
                };
            }

            map.SetEntries(entries);
            return map;
        }

        private T AddDevice<T>()
            where T : InputDevice
        {
            T device = InputSystem.AddDevice<T>();
            addedDevices.Add(device);
            return device;
        }
    }
}
