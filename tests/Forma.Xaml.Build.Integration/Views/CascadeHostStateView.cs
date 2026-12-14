// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml;
using Microsoft.Xna.Framework.Input;

namespace Forma.Xaml.Build.Integration.Views;

public sealed class CascadeHostStateView : BoxContainer
{
    private GamePadState _previousPad;

    public CascadeHostStateView() => FormaXamlLoader.Load(this);

    public void ApplyHostState(UIContext context)
    {
        SetData("density", context.DisplayScale >= 1.5f ? "high" : "normal");
        SetData("locale", context.ApplicationCulture.Name);
        SetData("input", context.InputModality.ToString().ToLowerInvariant());
    }

    public void UpdateController(UIContext context, GamePadState pad)
    {
        var down = pad.IsButtonDown(Buttons.DPadDown) && !_previousPad.IsButtonDown(Buttons.DPadDown);
        var up = pad.IsButtonDown(Buttons.DPadUp) && !_previousPad.IsButtonDown(Buttons.DPadUp);
        _previousPad = pad;
        if (!down && !up) return;

        context.InputModality = InputModality.Gamepad;
        ApplyHostState(context);
        var direction = down ? Keys.Down : Keys.Up;
        context.InjectKeyPress(direction);
        context.InjectKeyRelease(direction);
    }
}
