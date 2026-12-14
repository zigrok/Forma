// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using AngleSharp.Html;
using AngleSharp.Html.Parser;
using AngleSharp.Text;

namespace Forma.Xaml.Compiler.Html;

/// <summary>Projects CSS offsets in a decoded HTML style attribute back to its authored spelling.</summary>
internal sealed class InlineStyleSource(string path, (int Line, int Column)?[] boundaries)
{
    internal FormaSourceLocation? Range(int start, int end) =>
        boundaries[start] is { } first && boundaries[end] is { } last
            ? new(path, first.Line, first.Column, last.Line, last.Column)
            : null;

    internal static InlineStyleSource? Create(ReadOnlySpan<char> authored, string decoded, FormaSourceLocation location)
    {
        var boundaries = new (int, int)?[decoded.Length + 1];
        var line = location.Line;
        var column = location.Column;
        var offset = 0;
        for (var index = 0; index < authored.Length;)
        {
            if (offset == decoded.Length) return null;

            boundaries[offset] = (line, column);
            var character = authored[index];
            if (character == '&' && ReadReference(authored[index..], out var length) is { } value)
            {
                if (!decoded.AsSpan(offset).StartsWith(value, StringComparison.Ordinal)) return null;

                // Interior boundaries of a multi-character reference have no
                // corresponding source offset. Its two outer boundaries do.
                index += length;
                column += length;
                offset += value.Length;
                continue;
            }

            index++;
            if (character is '\n' or '\r')
            {
                if (character == '\r' && index < authored.Length && authored[index] == '\n') index++;
                if (decoded[offset] != '\n') return null;
                line++;
                column = 1;
            }
            else
            {
                if (decoded[offset] != (character == '\0' ? '\uFFFD' : character)) return null;
                column++;
            }
            offset++;
        }

        if (offset != decoded.Length || line != location.EndLine || column != location.EndColumn) return null;
        boundaries[offset] = (line, column);
        return new InlineStyleSource(location.FilePath, boundaries);
    }

    private static string? ReadReference(ReadOnlySpan<char> text, out int length)
    {
        // Find the candidate's extent, then let the same tokenizer as the
        // HTML document decide how it decodes in an attribute.
        length = 1;
        var numeric = length < text.Length && text[length] == '#';
        var hexadecimal = numeric && text.Length > 2 && text[2] is 'x' or 'X';
        if (numeric) length += hexadecimal ? 2 : 1;
        var start = length;
        while (length < text.Length && (hexadecimal ? char.IsAsciiHexDigit(text[length])
            : numeric ? char.IsAsciiDigit(text[length]) : char.IsAsciiLetterOrDigit(text[length])))
            length++;

        if (length == start) return null;
        if (length < text.Length && text[length] == ';') length++;
        else if (!numeric && length < text.Length && text[length] == '=') return null;

        var candidate = text[..length];
        using var tokenizer = new HtmlTokenizer(new TextSource(string.Concat("<i a=\"", candidate, "\">")), HtmlEntityProvider.ResolverExtended);
        var decoded = tokenizer.Get().AsTag().Attributes.Single().Value;
        return candidate.SequenceEqual(decoded) ? null : decoded;
    }
}
