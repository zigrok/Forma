// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Stories;
using Forma.Xaml;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Forma.Tests;

public sealed class StoryBrowserTest
{
    [Test]
    public void NavigationShowsScrollbarOnlyWhenStoriesOverflowAndKeepsKeyboardSelectionVisible()
    {
        using var context = new UIContext { ViewportSize = new Vector2(1100, 720) };
        var browser = new StoryBrowserView { Size = context.ViewportSize };
        browser.SetStories(Enumerable.Range(1, 40).Select(index =>
            new Story($"story-{index}", "Examples", $"Example {index}", () => new StoryPreview(new Label()))));
        context.Add(browser);
        context.Layout();

        var scope = NameScope.GetNameScope(browser)!;
        var scroll = scope.Find<ScrollContainer>("StoryNavigationScroll");
        var list = scope.Find<ItemList>("StoryList");
        var bar = scroll.VerticalScrollBar;
        Assert.That(bar.Visible, Is.True);

        Assert.That(context.InjectPointerWheel(scroll.Bounds.Center, -120), Is.True);
        Assert.That(scroll.ScrollOffset.Y, Is.GreaterThan(0));
        context.Layout();

        var beforeDrag = scroll.ScrollOffset.Y;
        var thumb = bar.Bounds.Location + bar.GetGrabberRectangle().Center;
        var dragEnd = thumb + new Point(0, 60);
        context.InjectPointerMove(thumb);
        context.InjectPointerPress(thumb);
        context.InjectPointerMove(dragEnd);
        context.InjectPointerRelease(dragEnd);
        Assert.That(scroll.ScrollOffset.Y, Is.GreaterThan(beforeDrag));

        browser.Select("story-2");
        list.GrabFocus();
        for (var press = 0; press < 10; press++)
            context.InjectKeyPress(Keys.PageDown);
        context.Layout();

        Assert.That(browser.SelectedStoryId, Is.EqualTo("story-40"));
        Assert.That(list.GetItemRect(list.Current).Bottom, Is.LessThanOrEqualTo(scroll.Bounds.Bottom));
        Assert.That(bar.Value, Is.EqualTo(scroll.ScrollOffset.Y).Within(1));

        scope.Find<LineEdit>("StorySearch").Text = "Example 40";
        Assert.That(context.WaitForSettled(), Is.True);
        Assert.That(bar.Visible, Is.False);
        Assert.That(scroll.ScrollOffset.Y, Is.Zero);
    }

    [Test]
    public void ResetAndSelectionReplaceThePreviewAndUnmountEachInstanceOnce()
    {
        using var context = new UIContext { ViewportSize = new Vector2(1100, 720) };
        var browser = new StoryBrowserView { Size = context.ViewportSize };
        var mounted = new List<int>();
        var unmounted = new List<int>();
        var instance = 0;

        StoryPreview Create()
        {
            int id = ++instance;
            return new StoryPreview(new Label { Text = id.ToString() },
                OnMount: () => mounted.Add(id), OnUnmount: () => unmounted.Add(id));
        }

        browser.SetStories([new Story("first", "Controls", "First", Create), new Story("second", "Controls", "Second", Create)]);
        context.Add(browser);
        context.Update(new GameTime(), default, default);
        browser.Reset();
        Assert.That(browser.Select("second"), Is.True);
        Assert.That(browser.SelectedStoryId, Is.EqualTo("second"));
        context.Remove(browser);

        Assert.That(mounted, Is.EqualTo(new[] { 1, 2, 3 }));
        Assert.That(unmounted, Is.EqualTo(new[] { 1, 2, 3 }));
    }
}
