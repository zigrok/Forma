// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Forma.Html.Compiler;

using Forma.Authoring;

namespace Forma.Html.HotReload;

/// <summary>Rebuilds HTML views from source and applies valid replacements on the UI thread.</summary>
public sealed class HtmlHotReloadService : IDisposable
{
    private readonly string _root;
    private readonly object _gate = new();
    private readonly List<Registration> _registrations = [];
    private readonly ConcurrentQueue<Prepared[]> _pending = new();
    private readonly HashSet<string> _changed = new(StringComparer.Ordinal);
    private readonly FileSystemWatcher? _watcher;
    private readonly Timer? _debounce;
    private readonly IDisposable _frameCallback;
    private volatile bool _disposed;

    /// <summary>Creates a service that queues view replacements on the supplied UI context.</summary>
    /// <param name="context">The UI context hosting the registered views.</param>
    /// <param name="sourceRoot">The directory used to resolve registered source paths.</param>
    /// <param name="watchFiles">Whether to watch the source directory for edits.</param>
    public HtmlHotReloadService(UIContext context, string sourceRoot, bool watchFiles = true)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!RuntimeFeature.IsDynamicCodeCompiled || (AppContext.TryGetSwitch("Forma.Trimmed", out var trimmed) && trimmed))
            throw new PlatformNotSupportedException("HTML hot reload requires a development build with dynamic code.");
        _root = Path.GetFullPath(sourceRoot);
        _frameCallback = context.RegisterFrameBoundaryCallback(_ => ApplyPending());

        if (!watchFiles) return;
        _debounce = new Timer(_ => ReloadChanged());
        _watcher = new FileSystemWatcher(_root)
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite,
        };
        _watcher.Changed += (_, change) => Schedule(change.FullPath);
        _watcher.Created += (_, change) => Schedule(change.FullPath);
        _watcher.Deleted += (_, change) => Schedule(change.FullPath);
        _watcher.Renamed += (_, change) => { Schedule(change.OldFullPath); Schedule(change.FullPath); };
        _watcher.EnableRaisingEvents = true;
    }

    /// <summary>Reports the diagnostics for a reload attempt, including an empty list after a successful rebuild.</summary>
    public event Action<IReadOnlyList<FormaDiagnostic>>? DiagnosticsChanged;

    /// <summary>Registers a view and a factory for code-behind that calls <see cref="ViewLoader.Load{T}(T,IServiceProvider)"/>.</summary>
    public IDisposable Register<T>(string source, Func<T> current, Action<T, T> replace, Func<T>? create = null)
        where T : Control
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(replace);
        var path = Normalize(source);
        if (!HasExtension(path, ".html")) throw new ArgumentException("An HTML view path is required.", nameof(source));

        var codeBehind = create == null ? null : typeof(T);
        var registration = new Registration(path, codeBehind, () => current(), (oldView, next) => replace((T)oldView, (T)next),
            program => create == null
                ? (T)program.Build(null)
                : ViewLoader.CreatePreview(create, (provider, view) => program.Populate(provider, view)));
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _registrations.Add(registration);
        }
        return new Removal(this, registration);
    }

    /// <summary>Rebuilds the requested HTML view or every registered view affected by a linked stylesheet.</summary>
    public Task RequestReloadAsync(string source) => ReloadAsync([Normalize(source)]);

    private void Schedule(string absolute)
    {
        var path = Normalize(absolute);
        if (!HasExtension(path, ".html") && !HasExtension(path, ".css") && !HasExtension(path, ".svg")) return;
        lock (_gate)
        {
            if (_disposed) return;
            _changed.Add(path);
            _debounce!.Change(150, Timeout.Infinite);
        }
    }

    private async void ReloadChanged()
    {
        string[] paths;
        lock (_gate)
        {
            paths = _changed.ToArray();
            _changed.Clear();
        }
        await ReloadAsync(paths).ConfigureAwait(false);
    }

    private async Task ReloadAsync(string[] paths)
    {
        if (paths.Length == 0) return;
        (Registration Registration, long Version)[] requested;
        lock (_gate)
        {
            if (_disposed) return;
            var assetsChanged = paths.Any(path => HasExtension(path, ".svg"));
            requested = _registrations
                .Where(view => assetsChanged || paths.Any(path => path == view.Source ||
                    HasExtension(path, ".css") && (view.Dependencies == null || view.Dependencies.Contains(path))))
                .Select(view => (view, ++view.Version)).ToArray();
        }
        if (requested.Length == 0) return;

        var sourceProject = new FormaHtmlProject(_root);
        var prepared = new List<Prepared>(requested.Length);
        var warnings = new List<FormaDiagnostic>();
        var source = requested[0].Registration.Source;
        try
        {
            foreach (var group in requested.GroupBy(entry => entry.Registration.Source))
            {
                source = group.Key;
                var fullPath = Path.Combine(_root, source);
                var html = await File.ReadAllTextAsync(fullPath).ConfigureAwait(false);
                var result = FormaHtmlConverter.ReadView(html, source, sourceProject);
                if (!result.Succeeded)
                {
                    ReportIfCurrent(requested, result.Diagnostics);
                    return;
                }
                warnings.AddRange(result.Diagnostics);
                foreach (var roots in group.GroupBy(entry => entry.Registration.CodeBehind))
                {
                    var type = roots.Key;
                    var compiler = ViewEmitter.CreateSre(type?.Assembly.GetName().Name);
                    FormaCompiledCallbacks program;
                    try
                    {
                        var document = new ViewDocument(fullPath, result.Document!.Root, result.Document.Namespaces);
                        var lowered = new ViewLowerer().Lower("", document);
                        if (lowered.RootClass != type?.FullName)
                            throw new InvalidOperationException("The view's data-class must match the registered code-behind factory.");
                        program = compiler.CompileSre(lowered, type);
                    }
                    catch (ViewCompilationException exception)
                    {
                        ReportIfCurrent(requested, exception.Diagnostics);
                        return;
                    }
                    foreach (var (registration, version) in roots)
                        prepared.Add(new Prepared(registration, version, program, result.Map.Dependencies.ToHashSet(StringComparer.Ordinal)));
                }
            }
            lock (_gate)
            {
                if (!IsCurrent(requested)) return;
                foreach (var item in prepared) item.Registration.Dependencies = item.Dependencies;
                _pending.Enqueue(prepared.ToArray());
            }
            ReportIfCurrent(requested, warnings);
        }
        catch (Exception exception)
        {
            ReportIfCurrent(requested, [ReloadError(source, exception)]);
        }
    }

    private bool IsCurrent(IEnumerable<(Registration Registration, long Version)> batch) =>
        !_disposed && batch.All(item => !item.Registration.Removed && item.Registration.Version == item.Version);

    private void ReportIfCurrent((Registration Registration, long Version)[] batch, IReadOnlyList<FormaDiagnostic> diagnostics)
    {
        lock (_gate) if (!IsCurrent(batch)) return;
        DiagnosticsChanged?.Invoke(diagnostics);
    }

    private void ApplyPending()
    {
        while (_pending.TryDequeue(out var batch))
        {
            lock (_gate)
                if (!IsCurrent(batch.Select(item => (item.Registration, item.Version)))) continue;
            var replacements = new List<(Registration Registration, Control Expected, Control Value)>();
            foreach (var item in batch)
            {
                try
                {
                    var old = item.Registration.Current();
                    var replacement = item.Registration.Create(item.Program);
                    if (old.HasLocalDataContext) replacement.DataContext = old.DataContext;
                    replacements.Add((item.Registration, old, replacement));
                }
                catch (Exception exception)
                {
                    DiagnosticsChanged?.Invoke([ReloadError(item.Registration.Source, exception)]);
                    break;
                }
            }
            if (replacements.Count != batch.Length) continue;
            foreach (var (registration, expected, replacement) in replacements)
            {
                if (!ReferenceEquals(expected, registration.Current())) continue;
                try { registration.Replace(expected, replacement); }
                catch (Exception exception) { DiagnosticsChanged?.Invoke([ReloadError(registration.Source, exception)]); }
            }
        }
    }

    private static FormaDiagnostic ReloadError(string source, Exception error) =>
        new("FHTML7001", FormaDiagnosticSeverity.Error, error.Message, new FormaSourceLocation(source, 1, 1));

    private string Normalize(string source)
    {
        var relative = Path.GetRelativePath(_root, Path.GetFullPath(source, _root)).Replace('\\', '/');
        if (relative == ".." || relative.StartsWith("../", StringComparison.Ordinal) || Path.IsPathRooted(relative))
            throw new ArgumentException("The source must be within the project directory.", nameof(source));
        return relative;
    }

    private static bool HasExtension(string source, string extension) =>
        Path.GetExtension(source).Equals(extension, StringComparison.OrdinalIgnoreCase);

    /// <summary>Stops watching source files and unregisters the frame callback.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _registrations.Clear();
            _pending.Clear();
        }
        _watcher?.Dispose();
        _debounce?.Dispose();
        _frameCallback.Dispose();
    }

    private sealed class Removal(HtmlHotReloadService owner, Registration registration) : IDisposable
    {
        public void Dispose()
        {
            lock (owner._gate)
            {
                registration.Removed = true;
                owner._registrations.Remove(registration);
            }
        }
    }

    private sealed class Registration(string source, Type? codeBehind, Func<Control> current,
        Action<Control, Control> replace, Func<FormaCompiledCallbacks, Control> create)
    {
        internal string Source { get; } = source;
        internal Type? CodeBehind { get; } = codeBehind;
        internal Func<Control> Current { get; } = current;
        internal Action<Control, Control> Replace { get; } = replace;
        internal Func<FormaCompiledCallbacks, Control> Create { get; } = create;
        internal HashSet<string>? Dependencies { get; set; }
        internal long Version { get; set; }
        internal bool Removed { get; set; }
    }

    private sealed record Prepared(Registration Registration, long Version, FormaCompiledCallbacks Program,
        HashSet<string> Dependencies);
}
