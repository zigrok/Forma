// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.ComponentModel;
using System.Globalization;
using Forma.Xaml;
using Microsoft.Xna.Framework;

namespace Forma.Catalog;

public sealed class InstrumentPanelSample : INotifyPropertyChanged
{
    private float _level = 76;
    private float _previewWidth = 320;

    public event PropertyChangedEventHandler PropertyChanged;

    public float Level
    {
        get => _level;
        set
        {
            if (_level == value) return;
            _level = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Level)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Readout)));
        }
    }

    public float PreviewWidth
    {
        get => _previewWidth;
        set
        {
            if (_previewWidth == value) return;
            _previewWidth = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PreviewWidth)));
        }
    }

    public string Readout => Level.ToString("0", CultureInfo.InvariantCulture);
}

public sealed class InstrumentPanelStoryView : Container
{
    public InstrumentPanelSample Sample { get; } = new();

    public InstrumentPanelStoryView()
    {
        DataContext = Sample;
        FormaXamlLoader.Load(this);
    }

    public override Vector2 GetMinimumSize() => Children[0].GetMinimumSize();

    protected override void ArrangeChildren() => FitChildInRect(Children[0], Vector2.Zero, Size, rtl: false);

    public void SelectProfile(string profile)
    {
        var (width, level, input) = profile switch
        {
            "compact" => (180f, 24f, InputModality.Pointer),
            "wide" => (460f, 76f, InputModality.Pointer),
            "controller" => (460f, 96f, InputModality.Gamepad),
            _ => throw new ArgumentException($"Unknown instrument profile: {profile}", nameof(profile)),
        };
        Sample.PreviewWidth = width;
        Sample.Level = level;
        SetInputProfile(input);
    }

    private void SetInputProfile(InputModality input)
    {
        if (Context is { } context) context.InputModality = input;
    }

    private void OnPointerPressed(object sender, EventArgs args) => SetInputProfile(InputModality.Pointer);
    private void OnGamepadPressed(object sender, EventArgs args) => SetInputProfile(InputModality.Gamepad);
    private void OnNarrowPressed(object sender, EventArgs args) => Sample.PreviewWidth = 180;
    private void OnWidePressed(object sender, EventArgs args) => Sample.PreviewWidth = 460;
    private void OnResetPressed(object sender, EventArgs args) => Sample.Level = 76;
}
