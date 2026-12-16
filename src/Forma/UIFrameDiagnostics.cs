// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Diagnostics;

namespace Forma;

/// <summary>A count and total elapsed CPU wall time for one kind of UI work.</summary>
/// <param name="Count">The number of measured operations of this kind.</param>
/// <param name="Elapsed">The sum of their elapsed CPU wall time.</param>
public readonly record struct UIWorkMeasurement(int Count, TimeSpan Elapsed);

/// <summary>Work accumulated by one UI context between host-defined frame boundaries.</summary>
/// <remarks>Timings are inclusive and can overlap. Draw measures CPU submission, not GPU execution.</remarks>
/// <param name="Update">Input processing and update work measured by the context.</param>
/// <param name="Draw">CPU time spent preparing and submitting UI draws.</param>
/// <param name="Layout">Layout passes and their elapsed time.</param>
/// <param name="ArrangedControls">The number of control arrangements processed, including repeat arrangements.</param>
/// <param name="Attachment">Work triggered by attaching controls to this context.</param>
/// <param name="Detachment">Work triggered by detaching controls from this context.</param>
/// <param name="StyleEvaluation">Style evaluations and their elapsed time.</param>
/// <param name="PathClip">Work spent preparing path clipping.</param>
public readonly record struct UIFrameDiagnostics(
    UIWorkMeasurement Update,
    UIWorkMeasurement Draw,
    UIWorkMeasurement Layout,
    int ArrangedControls,
    UIWorkMeasurement Attachment,
    UIWorkMeasurement Detachment,
    UIWorkMeasurement StyleEvaluation,
    UIWorkMeasurement PathClip)
{
    /// <summary>The number of offscreen render targets created during the measurement interval.</summary>
    public int OffscreenTargetsAllocated { get; init; }
    /// <summary>The number of requests served by existing offscreen render targets.</summary>
    public int OffscreenTargetsReused { get; init; }
    /// <summary>Batch boundaries introduced by dynamic text uploads or shader changes.</summary>
    public int DynamicTextBatchBreaks { get; init; }
    /// <summary>Path fill requests that needed tessellation during drawing.</summary>
    public int PathFillTessellations { get; init; }
    /// <summary>Path stroke requests that needed tessellation during drawing.</summary>
    public int PathStrokeTessellations { get; init; }
    /// <summary>Geometry meshes built for composited paths.</summary>
    public int ClipMeshesBuilt { get; init; }
    /// <summary>Solid triangle draw submissions issued by the Forma renderer.</summary>
    public int SolidTriangleSubmissions { get; init; }
}

public sealed partial class UIContext
{
    internal UIWorkRecorder FrameRecorder { get; private set; }

    /// <summary>Enable work counters and timings for this context. Disabled by default.</summary>
    /// <remarks>Configure and read diagnostics from the same thread that updates and draws this context.</remarks>
    public bool FrameDiagnosticsEnabled
    {
        get => FrameRecorder != null;
        set
        {
            if (value) FrameRecorder ??= new UIWorkRecorder();
            else FrameRecorder = null;
        }
    }

    /// <summary>Returns accumulated work and starts a new measurement interval.</summary>
    /// <remarks>
    /// Call after the host draws its frame, or use any consistent boundary outside UI callbacks.
    /// Multiple updates and draws accumulate until read. Work initiated outside these methods
    /// belongs to the same interval. Disabled contexts return an empty snapshot.
    /// </remarks>
    public UIFrameDiagnostics TakeFrameDiagnostics() => FrameRecorder?.TakeSnapshot() ?? default;
}

internal enum UIWorkKind { Update, Draw, Layout, Attachment, Detachment, StyleEvaluation, PathClip }

internal sealed class UIWorkRecorder
{
    private readonly (int Count, long TimestampTicks)[] _operations = new (int, long)[(int)UIWorkKind.PathClip + 1];
    internal int ArrangedControls { get; set; }
    internal int OffscreenTargetsAllocated { get; set; }
    internal int OffscreenTargetsReused { get; set; }
    internal int DynamicTextBatchBreaks { get; set; }
    internal int PathFillTessellations { get; set; }
    internal int PathStrokeTessellations { get; set; }
    internal int ClipMeshesBuilt { get; set; }
    internal int SolidTriangleSubmissions { get; set; }

    internal Scope Measure(UIWorkKind kind) => new(this, kind);

    internal UIFrameDiagnostics TakeSnapshot()
    {
        var snapshot = new UIFrameDiagnostics(Get(UIWorkKind.Update), Get(UIWorkKind.Draw), Get(UIWorkKind.Layout),
            ArrangedControls, Get(UIWorkKind.Attachment), Get(UIWorkKind.Detachment),
            Get(UIWorkKind.StyleEvaluation), Get(UIWorkKind.PathClip))
        {
            OffscreenTargetsAllocated = OffscreenTargetsAllocated,
            OffscreenTargetsReused = OffscreenTargetsReused,
            DynamicTextBatchBreaks = DynamicTextBatchBreaks,
            PathFillTessellations = PathFillTessellations,
            PathStrokeTessellations = PathStrokeTessellations,
            ClipMeshesBuilt = ClipMeshesBuilt,
            SolidTriangleSubmissions = SolidTriangleSubmissions,
        };
        Array.Clear(_operations);
        ArrangedControls = 0;
        OffscreenTargetsAllocated = 0;
        OffscreenTargetsReused = 0;
        DynamicTextBatchBreaks = 0;
        PathFillTessellations = 0;
        PathStrokeTessellations = 0;
        ClipMeshesBuilt = 0;
        SolidTriangleSubmissions = 0;
        return snapshot;
    }

    private UIWorkMeasurement Get(UIWorkKind kind)
    {
        var (count, ticks) = _operations[(int)kind];
        return new UIWorkMeasurement(count, Stopwatch.GetElapsedTime(0, ticks));
    }

    internal readonly struct Scope : IDisposable
    {
        private readonly UIWorkRecorder _owner;
        private readonly UIWorkKind _kind;
        private readonly long _started;

        internal Scope(UIWorkRecorder owner, UIWorkKind kind)
        {
            _owner = owner;
            _kind = kind;
            _started = Stopwatch.GetTimestamp();
        }

        public void Dispose()
        {
            if (_owner == null) return;
            ref var operation = ref _owner._operations[(int)_kind];
            operation.Count++;
            operation.TimestampTicks += Stopwatch.GetTimestamp() - _started;
        }
    }
}
