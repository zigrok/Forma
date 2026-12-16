// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml;
using Microsoft.Xna.Framework;

namespace Forma.Stories;

/// <summary>Hosts Forma controls supplied by an application's story registry.</summary>
public sealed class StoryBrowserView : Container, IXamlUpdateParticipant
{
    private const int PreviewPadding = 12;
    private readonly Control _layout;
    private readonly Control _workspace;
    private readonly MarginContainer _previewHost;
    private readonly MarginContainer _controlsHost;
    private readonly ScrollContainer _canvas;
    private readonly ScrollContainer _controls;
    private readonly ScrollContainer _navigationScroll;
    private readonly ItemList _navigation;
    private readonly Label _title;
    private readonly Label _browserTitle;
    private readonly Button _reset;
    private readonly LineEdit _search;
    private readonly OptionButton _width;
    private readonly OptionButton _scale;
    private readonly OptionButton _locale;
    private readonly Dictionary<int, Story> _visible = [];
    private IReadOnlyList<Story> _stories = [];
    private Story? _selected;
    private StoryPreview? _preview;
    private bool _mounted;
    private bool _changingSelection;
    private float _navigationViewportHeight;
    private Action<int>? _applyScale;
    private Action<int>? _applyLocale;
    private readonly int[] _widths = [0, 640, 960, 1280];

    /// <summary>Loads the browser's compiled layout with default English labels.</summary>
    public StoryBrowserView()
    {
        FormaXamlLoader.Load(this);
        var scope = NameScope.GetNameScope(this)!;
        _layout = scope.Find<Control>("BrowserLayout");
        _workspace = scope.Find<Control>("StoryWorkspace");
        _title = scope.Find<Label>("StoryTitle");
        _browserTitle = scope.Find<Label>("BrowserTitle");
        _search = scope.Find<LineEdit>("StorySearch");
        _navigation = scope.Find<ItemList>("StoryList");
        _navigationScroll = scope.Find<ScrollContainer>("StoryNavigationScroll");
        _reset = scope.Find<Button>("ResetStory");
        _canvas = scope.Find<ScrollContainer>("StoryCanvas");
        _controls = scope.Find<ScrollContainer>("StoryControls");
        _previewHost = scope.Find<MarginContainer>("PreviewHost");
        _controlsHost = scope.Find<MarginContainer>("ControlsHost");
        _width = scope.Find<OptionButton>("ViewportWidth");
        _scale = scope.Find<OptionButton>("PreviewScale");
        _locale = scope.Find<OptionButton>("PreviewLocale");
        _previewHost.ThemeOverrides = new Thickness(PreviewPadding);
        _controlsHost.ThemeOverrides = new Thickness(8);
        _navigation.ItemHeight = 33;
        _navigation.AutoHeight = true;
        _navigationScroll.VerticalScrollBar.AutomationId = "stories.scrollbar";
        _navigation.SetAllowSearch(false);
        _search.TextChanged += (_, _) => RefreshNavigation();
        _navigation.ItemSelected += (_, index) =>
        {
            if (!_changingSelection && _visible.TryGetValue(index, out var story))
                Select(story.Id);
        };
        _reset.Pressed += (_, _) => Reset();
        _width.ItemSelected += (_, index) => ResizePreview(_widths[index]);
        _scale.ItemSelected += (_, index) => _applyScale?.Invoke(index);
        _locale.ItemSelected += (_, index) => _applyLocale?.Invoke(index);
        _locale.Visible = _scale.Visible = false;
        _controls.Visible = _reset.Enabled = false;
        Attached += (_, _) =>
        {
            if (_preview is null && _selected is not null)
                Mount(_selected);
        };
        Detached += (_, _) =>
        {
            ClearPreview();
            foreach (var option in new[] { _width, _scale, _locale })
            {
                option.Popup.Hide();
                option.Popup.Context?.Remove(option.Popup);
            }
        };
        XamlAttachment.RegisterUpdateParticipant(this, this);
        SetLabels("Forma Stories", "Search stories", "Reset story", "Fit preview");
    }

    /// <summary>The selected story ID, or null when the browser has no stories.</summary>
    public string? SelectedStoryId => _selected?.Id;

    /// <summary>Updates the visible and accessible labels without changing the selected story.</summary>
    public void SetLabels(string title, string search, string reset, string fit,
        string width = "Preview width", string scale = "UI scale", string locale = "Language")
    {
        _browserTitle.Text = title;
        _search.PlaceholderText = search;
        _search.AccessibilityLabel = search;
        _reset.Text = reset;
        _width.AccessibilityLabel = width;
        _scale.AccessibilityLabel = scale;
        _locale.AccessibilityLabel = locale;
        var widthIndex = Math.Max(0, _width.Selected);
        _width.Clear();
        foreach (var pixels in _widths)
            _width.AddItem(pixels == 0 ? fit : $"{pixels}px");
        _width.Select(widthIndex);
    }

    /// <summary>Shows the supplied UI scale choices and passes changes to the host by index.</summary>
    public void ConfigureScale(IReadOnlyList<string> options, int selected, Action<int> apply)
    {
        Configure(_scale, options, selected);
        _applyScale = apply;
    }

    /// <summary>Shows the supplied language choices and passes changes to the host by index.</summary>
    public void ConfigureLocale(IReadOnlyList<string> options, int selected, Action<int> apply)
    {
        Configure(_locale, options, selected);
        _applyLocale = apply;
    }

    private static void Configure(OptionButton button, IReadOnlyList<string> options, int selected)
    {
        button.Clear();
        button.Visible = options.Count > 0;
        foreach (var option in options)
            button.AddItem(option);
        button.Select(button.Visible ? selected : -1);
    }

    /// <summary>Replaces the story list and mounts the preferred, previously selected, or first available story.</summary>
    /// <exception cref="ArgumentException">A story ID is empty or occurs more than once.</exception>
    public void SetStories(IEnumerable<Story> stories, string? preferredId = null)
    {
        var entries = stories.ToArray();
        if (entries.Any(story => string.IsNullOrWhiteSpace(story.Id))
            || entries.Select(story => story.Id).Distinct(StringComparer.Ordinal).Count() != entries.Length)
            throw new ArgumentException("Story IDs must be nonempty and unique.", nameof(stories));

        var requested = preferredId ?? SelectedStoryId;
        ClearPreview();
        _stories = entries;
        _selected = null;
        var next = _stories.FirstOrDefault(story => story.Id == requested) ?? _stories.FirstOrDefault();
        _reset.Enabled = next is not null;
        if (next is not null)
            Mount(next);
        else
        {
            _title.Text = string.Empty;
            _controls.Visible = false;
            _workspace.Classes.Remove("with-controls");
        }
        RefreshNavigation();
    }

    /// <summary>Selects a story by ID. Returns false and keeps the current selection if the ID is unknown.</summary>
    public bool Select(string id)
    {
        var next = _stories.FirstOrDefault(story => story.Id == id);
        if (next is null)
            return false;
        if (_selected != next)
            Mount(next);
        return true;
    }

    /// <summary>Recreates the selected preview and its fixture state.</summary>
    public void Reset()
    {
        if (_selected is not null)
            Mount(_selected);
    }

    void IXamlUpdateParticipant.Update(GameTime time)
    {
        var height = _navigationScroll.Viewport.Y;
        if (_navigationViewportHeight != height)
        {
            _navigationViewportHeight = height;
            RevealNavigationSelection();
        }
        NotifyMounted();
        _preview?.Update?.Invoke(time);
    }

    /// <summary>Fits the browser layout to the available area.</summary>
    protected override void ArrangeChildren() => FitChildInRect(_layout, Vector2.Zero, Size, rtl: false);

    private void RefreshNavigation()
    {
        var query = _search.Text.Trim();
        _navigationScroll.ScrollTo(Vector2.Zero);
        _navigation.Clear();
        _visible.Clear();
        foreach (var group in _stories.Where(story =>
                     story.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                     story.Group.Contains(query, StringComparison.OrdinalIgnoreCase)).GroupBy(story => story.Group))
        {
            _navigation.AddItem(group.Key, selectable: false);
            foreach (var story in group)
                _visible.Add(_navigation.AddItem("  " + story.Name), story);
        }
        SyncNavigation();
    }

    private void SyncNavigation()
    {
        foreach (var (index, story) in _visible)
        {
            if (story != _selected)
                continue;
            _changingSelection = true;
            try { _navigation.Select(index); }
            finally { _changingSelection = false; }
            RevealNavigationSelection();
            break;
        }
    }

    private void RevealNavigationSelection()
    {
        var height = _navigationScroll.Viewport.Y;
        var index = _navigation.Current;
        if (index < 0 || height <= 0)
            return;

        var top = index * _navigation.ItemHeight;
        var bottom = top + _navigation.ItemHeight;
        var offset = _navigationScroll.ScrollOffset.Y;
        var target = height < _navigation.ItemHeight
            ? top
            : Math.Clamp(offset, bottom - height, top);
        if (target != offset)
            _navigationScroll.ScrollTo(new Vector2(0, target));
    }

    private void Mount(Story story)
    {
        ClearPreview();
        _canvas.ScrollTo(Vector2.Zero);
        var preview = story.Create();
        _selected = story;
        _preview = preview;
        _title.Text = story.Name;
        if (!preview.FillHeight)
            preview.View.VerticalSizeFlags = SizeFlags.ShrinkCenter;
        _previewHost.AddChild(preview.View);
        _controls.Visible = preview.Controls is not null;
        if (preview.Controls is { } controls)
        {
            _workspace.Classes.Add("with-controls");
            _controlsHost.AddChild(controls);
        }
        else
        {
            _workspace.Classes.Remove("with-controls");
        }
        NotifyMounted();
        SyncNavigation();
    }

    private void NotifyMounted()
    {
        if (_preview is not { } preview || Context is null || _mounted)
            return;
        _mounted = true;
        preview.OnMount?.Invoke();
    }

    private void ClearPreview()
    {
        if (_preview is not { } preview)
            return;

        _preview = null;
        var wasMounted = _mounted;
        _mounted = false;
        try
        {
            if (wasMounted)
                preview.OnUnmount?.Invoke();
        }
        finally
        {
            _previewHost.RemoveChild(preview.View);
            if (preview.Controls is { } controls)
                _controlsHost.RemoveChild(controls);
        }
    }

    private void ResizePreview(int width)
    {
        _previewHost.CustomMinimumSize = new Vector2(width == 0 ? 0 : width + 2 * PreviewPadding, 0);
        _previewHost.HorizontalSizeFlags = width == 0 ? SizeFlags.Expand | SizeFlags.Fill : SizeFlags.ShrinkCenter;
        _canvas.ScrollTo(Vector2.Zero);
    }
}
