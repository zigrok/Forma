// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

namespace Forma;

/// <summary>Indicates whether a diagnostic is informational, advisory, or an error.</summary>
public enum FormaDiagnosticSeverity
{
    /// <summary>Informational output that does not require a change.</summary>
    Info,
    /// <summary>An issue to review that allows compilation to continue.</summary>
    Warning,
    /// <summary>An issue that prevents the view from compiling.</summary>
    Error,
}

/// <summary>A position or range in an authored view or stylesheet.</summary>
/// <param name="FilePath">The source file path as reported by the authoring tool.</param>
/// <param name="Line">The one-based start line, or zero when unknown.</param>
/// <param name="Column">The one-based start column, or zero when unknown.</param>
/// <param name="EndLine">The one-based end line, or zero when omitted.</param>
/// <param name="EndColumn">The one-based end column, or zero when omitted.</param>
public sealed record FormaSourceLocation(string FilePath, int Line, int Column, int EndLine = 0, int EndColumn = 0);

/// <summary>A diagnostic produced while processing a view or its resources.</summary>
/// <param name="Code">The diagnostic identifier.</param>
/// <param name="Severity">Whether the diagnostic represents an error, a warning, or a message.</param>
/// <param name="Message">A human-readable description of the issue.</param>
/// <param name="Location">The location in the original authoring source.</param>
public sealed record FormaDiagnostic(
    string Code,
    FormaDiagnosticSeverity Severity,
    string Message,
    FormaSourceLocation Location)
{
    /// <summary>Formats the diagnostic with its source position, severity, and code.</summary>
    public override string ToString() => $"{Location.FilePath}({Location.Line},{Location.Column}): {Severity.ToString().ToLowerInvariant()} {Code}: {Message}";
}
