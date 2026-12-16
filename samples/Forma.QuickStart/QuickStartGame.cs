// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
#if FORMA_XAML_HOT_RELOAD
using System.Reflection;
using Forma.Xaml.HotReload;
#endif

namespace Forma.QuickStart;

public enum QuickStartViewKind
{
    CSharp,
    Xaml,
    SettingsForm,
    ResponsiveHud,
    InventoryList,
    DialogWorkflow,
    DataGrid,
    ThemeControl,
    DynamicText,
    RuntimeSvg,
}

public sealed class QuickStartGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly UIContext _ui;
    private readonly int _maximumFrames;
    private readonly string? _screenshotPath;
    private readonly QuickStartViewKind _viewKind;
    private readonly float _displayScale;
    private readonly string? _captureDirectory;
    private static readonly (QuickStartViewKind View, string FileName)[] Examples =
    [
        (QuickStartViewKind.CSharp, "csharp"),
        (QuickStartViewKind.Xaml, "xaml"),
        (QuickStartViewKind.SettingsForm, "settings-form"),
        (QuickStartViewKind.ResponsiveHud, "responsive-hud"),
        (QuickStartViewKind.InventoryList, "inventory-list"),
        (QuickStartViewKind.DialogWorkflow, "dialog-workflow"),
        (QuickStartViewKind.DataGrid, "data-grid"),
        (QuickStartViewKind.ThemeControl, "theme-control"),
        (QuickStartViewKind.DynamicText, "dynamic-text"),
        (QuickStartViewKind.RuntimeSvg, "runtime-svg"),
    ];
    private int _exampleIndex;
    private bool _nextExamplePending;
    private Control? _root;
    private UIFontFace? _fontFace;
    private int _renderedFrames;
    private double _hostUpdateMilliseconds;
#if FORMA_XAML_HOT_RELOAD
    private FormaXamlHotReloadService? _xamlHotReload;
    private IDisposable? _xamlHotReloadRegistration;
#endif

    public QuickStartGame(
        int maximumFrames = 0,
        string? screenshotPath = null,
        QuickStartViewKind viewKind = QuickStartViewKind.CSharp,
        float displayScale = 1,
        bool frameDiagnostics = false,
        string? captureDirectory = null)
    {
        _maximumFrames = maximumFrames;
        _screenshotPath = screenshotPath;
        _viewKind = viewKind;
        _displayScale = displayScale;
        _captureDirectory = captureDirectory;
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 800,
            PreferredBackBufferHeight = 480,
        };
        _ui = new UIContext { FrameDiagnosticsEnabled = frameDiagnostics };
        Components.Add(new UIComponent(this, _ui));
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
#if FORMA_QUICKSTART_FNA
        Window.Title = "Forma Quick Start [FNA]";
#else
        Window.Title = "Forma Quick Start [MonoGame]";
#endif
    }

    protected override void LoadContent()
    {
        _fontFace = UIFontFace.FromProjectFile(AppContext.BaseDirectory, "Fonts/Inter_Regular.ttf");
        var font = new DynamicUIFont(_fontFace, 20);
        _ui.Theme.FontFamily = new UIFontFamily(new[] { font });
        _ui.TooltipUIFont = font;
        _ui.DisplayScale = _displayScale;

        LoadExample(_captureDirectory is null ? _viewKind : Examples[0].View);
    #if FORMA_XAML_HOT_RELOAD
        if (_captureDirectory is null && _viewKind == QuickStartViewKind.Xaml) StartXamlHotReload();
    #endif

        base.LoadContent();
    }

    private void LoadExample(QuickStartViewKind kind)
    {
        _root = kind switch
        {
            QuickStartViewKind.Xaml => new FirstView(),
            QuickStartViewKind.SettingsForm => new SettingsFormView(),
            QuickStartViewKind.ResponsiveHud => ResponsiveHudView.Create(_displayScale),
            QuickStartViewKind.InventoryList => new InventoryListView(),
            QuickStartViewKind.DialogWorkflow => new DialogWorkflowView(),
            QuickStartViewKind.DataGrid => new DataGridExampleView(),
            QuickStartViewKind.ThemeControl => new ThemeControlView(),
            QuickStartViewKind.DynamicText => DynamicTextExampleView.Create(_fontFace!),
            QuickStartViewKind.RuntimeSvg => RuntimeSvgExampleView.Create(),
            _ => QuickStartView.Create(),
        };
        _ui.Add(_root);
    }

    protected override void Update(GameTime gameTime)
    {
        var started = _ui.FrameDiagnosticsEnabled ? Stopwatch.GetTimestamp() : 0L;
        if (_nextExamplePending)
        {
            _nextExamplePending = false;
            _ui.Remove(_root!);
            _ui.ClearDynamicGlyphCache();
            _ui.ClearSvgRasterCache();
            _ui.TextLayoutEngine.Clear();
            LoadExample(Examples[_exampleIndex].View);
        }
        if (_root is not null)
        {
            var viewport = GraphicsDevice.Viewport;
            var logicalViewport = new Vector2(viewport.Width, viewport.Height) / _displayScale;
            _ui.ViewportSize = logicalViewport;
            _root.Position = new Vector2(40, 40);
            _root.Size = new Vector2(
                Math.Max(0, logicalViewport.X - 80),
                Math.Max(0, logicalViewport.Y - 80));
        }
        base.Update(gameTime);
        if (started != 0) _hostUpdateMilliseconds += Stopwatch.GetElapsedTime(started).TotalMilliseconds;
    }

    protected override void Draw(GameTime gameTime)
    {
        var started = _ui.FrameDiagnosticsEnabled ? Stopwatch.GetTimestamp() : 0L;
        GraphicsDevice.Clear(new Color(24, 28, 36));
        base.Draw(gameTime);

        _renderedFrames++;
        if (started != 0)
        {
            var hostDrawMilliseconds = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            var sample = _ui.TakeFrameDiagnostics();
            if (_renderedFrames == 1 || sample.ArrangedControls > 0 || sample.Attachment.Count > 0 || sample.Detachment.Count > 0)
            {
                Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
                    $"frame={_renderedFrames} host_update_ms={_hostUpdateMilliseconds:F3} host_draw_ms={hostDrawMilliseconds:F3} " +
                    $"forma_update_ms={sample.Update.Elapsed.TotalMilliseconds:F3} forma_draw_ms={sample.Draw.Elapsed.TotalMilliseconds:F3} " +
                    $"attached={sample.Attachment.Count} detached={sample.Detachment.Count} styles={sample.StyleEvaluation.Count} " +
                    $"arranged={sample.ArrangedControls} layout_ms={sample.Layout.Elapsed.TotalMilliseconds:F3} path_clips={sample.PathClip.Count}"));
            }
            _hostUpdateMilliseconds = 0;
        }
        if (_captureDirectory is not null)
        {
            if (_nextExamplePending || _exampleIndex >= Examples.Length) return;
            var example = Examples[_exampleIndex];
            var frames = example.View == QuickStartViewKind.RuntimeSvg ? 6 : 3;
            if (_renderedFrames >= frames)
            {
#if FORMA_QUICKSTART_FNA
                const string runtime = "FNA";
#else
                const string runtime = "MonoGame";
#endif
                SaveScreenshot(Path.Combine(_captureDirectory, $"{example.FileName}-{runtime}.png"));
                if (++_exampleIndex == Examples.Length) Exit();
                else
                {
                    _nextExamplePending = true;
                    _renderedFrames = 0;
                }
            }
            return;
        }

        if (_screenshotPath is not null && _renderedFrames == Math.Max(1, _maximumFrames))
            SaveScreenshot(_screenshotPath);
        if (_maximumFrames > 0 && _renderedFrames >= _maximumFrames)
            Exit();
    }

    private void SaveScreenshot(string path)
    {
        var viewport = GraphicsDevice.Viewport;
        var pixels = new Color[viewport.Width * viewport.Height];
        GraphicsDevice.GetBackBufferData(pixels);
        using var screenshot = new Texture2D(GraphicsDevice, viewport.Width, viewport.Height);
        screenshot.SetData(pixels);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var stream = File.Create(path);
        screenshot.SaveAsPng(stream, viewport.Width, viewport.Height);
    }

#if FORMA_XAML_HOT_RELOAD
    private void StartXamlHotReload()
    {
        var sourceRoot = typeof(QuickStartGame).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(metadata => metadata.Key == "FormaQuickStartXamlRoot")
            .Value ?? throw new InvalidOperationException("Debug XAML source metadata is empty.");
        _xamlHotReload = new FormaXamlHotReloadService(_ui, sourceRoot);
        _xamlHotReloadRegistration = _xamlHotReload.Register<Control>(
            "FirstView.xaml",
            () => _root ?? throw new InvalidOperationException("The XAML root is not loaded."),
            (oldRoot, replacement) =>
            {
                if (replacement is not BoxContainer root)
                    throw new InvalidOperationException("FirstView must have a BoxContainer root.");
                _ui.Remove(oldRoot);
                _root = root;
                _ui.Add(root);
            });
    }
#endif

    protected override void Dispose(bool disposing)
    {
#if FORMA_XAML_HOT_RELOAD
        if (disposing)
        {
            _xamlHotReloadRegistration?.Dispose();
            _xamlHotReload?.Dispose();
        }
#endif
        base.Dispose(disposing);
        if (disposing) _fontFace?.Dispose();
    }
}
