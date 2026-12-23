// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Forma.Tests
{
    public class ShaderEffectTest
    {
        private static readonly ViewProperty<string> Overlay = new ViewProperty<string>(nameof(Control.ShaderEffect),
                target => ((Control)target).ShaderEffect, (target, value) => ((Control)target).ShaderEffect = value);

        private static Style Rule(string selector, string name)
        {
            var style = new Style(selector);
            style.Setters.Add(new StyleSetter<string>(Overlay, name));
            return style;
        }

        [Test]
        public void ControlStateSelectsAnOverlayAndRestoresOriginalPaint()
        {
            using var ui = new UIContext();
            var root = new Control();
            var button = new Button { ToggleMode = true, FocusMode = FocusMode.All };
            root.AddChild(button);
            StyleEngine.Attach(root, new[] { Rule("Button:hover", "hover"), Rule("Button:focus", "focus"),
                Rule("Button:pressed", "press") });
            ui.Add(root);
            button.PointerEntered();
            Assert.That(button.ShaderEffect, Is.EqualTo("hover"));
            ui.SetFocus(button);
            Assert.That(button.ShaderEffect, Is.EqualTo("focus"));
            button.ButtonPressed = true;
            Assert.That(button.ShaderEffect, Is.EqualTo("press"));
            button.ButtonPressed = false;
            button.PointerExited();
            ui.SetFocus(null);
            Assert.That(button.ShaderEffect, Is.Empty);
            Assert.That(ui.ShaderEffects.Find("unknown"), Is.Null);
        }

        [Test]
        public void RegistrationsAreScopedAndBounded()
        {
            using var first = new UIContext();
            using var second = new UIContext();
            first.ShaderEffects.Register("signal", _ => throw new System.InvalidOperationException("Registration must be lazy."),
                (_, _) => { }, overflow: 8, blend: ShaderBlend.Screen);
            var definition = first.ShaderEffects.Find("signal");
            Assert.That(definition.Overflow, Is.EqualTo(8));
            Assert.That(definition.Blend, Is.EqualTo(ShaderBlend.Screen));
            Assert.That(first.ShaderEffects.Find("signal"), Is.SameAs(definition));
            Assert.That(second.ShaderEffects.Find("signal"), Is.Null);
            Assert.Throws<System.ArgumentException>(() => first.ShaderEffects.Add("signal", definition));
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                first.ShaderEffects.Add("large", new ShaderEffects.Definition { Overflow = 257 }));
        }

        [Test]
        public void OverlayTracksScaleOverflowPressAndReentryWithoutMotionDrift()
        {
            using var ui = new UIContext { DisplayScale = 2 };
            var button = new Button { ToggleMode = true, Size = new Vector2(80, 30), Position = new Vector2(20, 40) };
            ui.Add(button);
            var clock = new ShaderClock();
            var effect = new ShaderEffects.Definition { Overflow = 6 };
            void Tick(int t) => ui.Update(new GameTime(System.TimeSpan.FromSeconds(t), System.TimeSpan.Zero),
                new MouseState(), new KeyboardState());
            Tick(2);
            var first = clock.Sample(button, effect, 1);
            Assert.That(first.Scale, Is.EqualTo(2));
            Assert.That(first.PaintBounds, Is.EqualTo(new Rectangle(14, 34, 92, 42)));
            Tick(3);
            button.ButtonPressed = true;
            var down = clock.Sample(button, effect, 2);
            Assert.That(down.Age, Is.EqualTo(1));
            Assert.That(down.PressAge, Is.Zero);
            Tick(4);
            Assert.That(clock.Sample(button, effect, 3).PressAge, Is.EqualTo(1));
            Assert.That(clock.Sample(button, effect, 5).Age, Is.Zero);
            ui.ReducedMotion = true;
            var still = clock.Sample(button, effect, 6);
            Assert.That(still.Time, Is.Zero);
            Assert.That(still.ReducedMotion, Is.True);
            Assert.That(still.PressAge, Is.EqualTo(float.MaxValue));
        }
    }
}
