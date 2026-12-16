// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;

namespace Forma;

public enum FormaDiagnosticSeverity
{
    Info,
    Warning,
    Error,
}

public sealed record FormaSourceLocation(string FilePath, int Line, int Column, int EndLine = 0, int EndColumn = 0);

public sealed record FormaDiagnostic(
    string Code,
    FormaDiagnosticSeverity Severity,
    string Message,
    FormaSourceLocation Location)
{
    public override string ToString() => $"{Location.FilePath}({Location.Line},{Location.Column}): {Severity.ToString().ToLowerInvariant()} {Code}: {Message}";
}
