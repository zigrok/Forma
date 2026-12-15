// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Xna.Framework;

namespace Forma
{
    // Applies device-space edge preparation to a bounded subset of validated SVG paths.
    // The selected raster backend still fills, composites and antialiases the complete path.
    internal static class SvgSmallIconCoverage
    {
        internal const int SamplingScale = 3;
        private const int MaximumSourceBytes = 16 * 1024;
        private const int MaximumPreparedBytes = 64 * 1024;
        private const int MinimumTargetSize = 16;
        private const int MaximumTargetSize = 32;
        private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

        internal static bool TryPrepare(SvgImageSource source, int width, int height, out byte[] document)
        {
            document = null;
            if (width != height || width is < MinimumTargetSize or > MaximumTargetSize ||
                source.IntrinsicSize.X != source.IntrinsicSize.Y || source.SourceLength > MaximumSourceBytes ||
                source.LocalReferenceCount != 0 || source.ElementCount > 4) return false;

            var side = source.IntrinsicSize.X;
            if (source.ViewBox is { } box)
            {
                if (box.X != 0 || box.Y != 0 || box.Width != box.Height) return false;
                side = box.Width;
            }
            if (!(side > 0)) return false;

            try
            {
                using var stream = source.OpenStream();
                using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
                var root = XElement.Load(reader);
                if (root.Name != Svg + "svg" || !HasOnlyAttributes(root, "width", "height", "viewBox")) return false;
                var paths = root.Elements().Where(element => !(element.Name == Svg + "defs" && !element.HasElements &&
                    !element.HasAttributes && string.IsNullOrWhiteSpace(element.Value))).ToArray();
                if (paths.Length != 1) return false;
                var path = paths[0];
                if (path.Name == Svg + "g" && !path.HasAttributes && path.Elements().Count() == 1) path = path.Elements().Single();
                if (path.Name != Svg + "path" || path.HasElements || !HasOnlyAttributes(path, "d", "fill", "fill-rule", "stroke")) return false;
                var stroke = (string)path.Attribute("stroke");
                var fill = (string)path.Attribute("fill") ?? "#000";
                var rule = (string)path.Attribute("fill-rule") ?? "nonzero";
                var data = (string)path.Attribute("d");
                if ((stroke != null && stroke != "none") || (fill.Length != 4 && fill.Length != 7) || fill[0] != '#' ||
                    !fill.AsSpan(1).ToString().All(char.IsAsciiHexDigit) || (rule != "nonzero" && rule != "evenodd") ||
                    string.IsNullOrWhiteSpace(data)) return false;

                var pathData = PreparePath(DrawingPath.Parse(data), width / (double)side);
                if (pathData == null) return false;
                document = Encoding.UTF8.GetBytes(FormattableString.Invariant(
                    $"<svg xmlns=\"{Svg}\" width=\"{width}\" height=\"{height}\"><path fill=\"{fill}\" fill-rule=\"{rule}\" d=\"{pathData}\"/></svg>"));
                return true;
            }
            catch (Exception exception) when (exception is FormatException or XmlException or InvalidOperationException)
            {
                return false;
            }
        }

        private static bool HasOnlyAttributes(XElement element, params string[] names) =>
            element.Attributes().All(attribute => attribute.IsNamespaceDeclaration ||
                (attribute.Name.Namespace == XNamespace.None && names.Contains(attribute.Name.LocalName)));

        private static string PreparePath(DrawingPath path, double scale)
        {
            var output = new StringBuilder();
            Point current = default;
            Point start = default;
            var open = false;
            foreach (var command in path.Commands)
            {
                var a = ToPoint(command.First, scale);
                switch (command.Kind)
                {
                    case DrawingPathCommandKind.Move:
                        if (open) output.Append('Z');
                        current = start = a;
                        Append(output, 'M', current);
                        open = true;
                        break;
                    case DrawingPathCommandKind.Line:
                        current = a;
                        Append(output, 'L', current);
                        break;
                    case DrawingPathCommandKind.Cubic:
                        var b = ToPoint(command.Second, scale);
                        var end = ToPoint(command.Third, scale);
                        var controlFromStart = current + 1.5 * (a - current);
                        var controlFromEnd = end + 1.5 * (b - end);
                        var quadratic = Math.Abs(controlFromStart.X - controlFromEnd.X) < .00005 &&
                            Math.Abs(controlFromStart.Y - controlFromEnd.Y) < .00005;
                        AddCurve(output, quadratic ? new Curve(current, .5 * (controlFromStart + controlFromEnd), end) :
                            new Curve(current, a, b, end));
                        current = end;
                        break;
                    case DrawingPathCommandKind.Close:
                        output.Append('Z');
                        current = start;
                        open = false;
                        break;
                }
                if (output.Length > MaximumPreparedBytes) return null;
            }
            if (open) output.Append('Z');
            return output.Length == 0 ? null : output.ToString();
        }

        private static Point ToPoint(Vector2 vector, double scale)
        {
            var p = new Point(vector.X * scale, vector.Y * scale);
            if (Math.Abs(p.X) > 4096 || Math.Abs(p.Y) > 4096) throw new FormatException("Path lies outside the coverage profile.");
            return p;
        }

        private static void AddCurve(StringBuilder output, Curve curve)
        {
            var roots = curve.VerticalExtrema();
            var previous = 0d;
            foreach (var t in roots)
            {
                if (t <= 1e-7 || t >= 1 - 1e-7 || t == previous) continue;
                curve.Split((t - previous) / (1 - previous), out var left, out var right);
                AppendCurve(output, left);
                curve = right;
                previous = t;
            }
            AppendCurve(output, curve);
        }

        private static void AppendCurve(StringBuilder output, Curve curve)
        {
            // The device grid keeps 8 bits of X precision. The coverage walker snaps Y edges to quarters.
            // Bound subdivisions by curvature in device space so small curves keep the same coverage at a given size.
            var fixedCurve = curve.Quantize();
            var n = fixedCurve.Subdivisions();
            for (var i = 1; i <= n; i++)
            {
                fixedCurve.Split(i / (double)n, out var left, out _);
                Append(output, 'L', (1d / 256) * left.End);
            }
        }

        private static void Append(StringBuilder output, char command, Point point)
        {
            var y = Math.Floor(point.Y * 4 + .5) / 4;
            output.Append(CultureInfo.InvariantCulture, $"{command}{point.X:0.######} {y:0.######}");
        }

        internal static SvgRasterData Downsample(SvgRasterData supersampled)
        {
            var width = supersampled.Width / SamplingScale;
            var height = supersampled.Height / SamplingScale;
            var pixels = new byte[width * height * 4];
            const int samples = SamplingScale * SamplingScale;
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width * 4; x++)
            {
                var sum = 0;
                var offset = (y * supersampled.Width + x / 4) * SamplingScale * 4 + x % 4;
                for (var row = 0; row < SamplingScale; row++)
                for (var column = 0; column < SamplingScale; column++)
                    sum += supersampled.Pixels[offset + (row * supersampled.Width + column) * 4];
                pixels[y * width * 4 + x] = (byte)((sum + samples / 2) / samples);
            }
            return new SvgRasterData(width, height, pixels);
        }

        private readonly record struct Point(double X, double Y)
        {
            public static Point operator +(Point a, Point b) => new Point(a.X + b.X, a.Y + b.Y);
            public static Point operator -(Point a, Point b) => new Point(a.X - b.X, a.Y - b.Y);
            public static Point operator *(double factor, Point p) => new Point(factor * p.X, factor * p.Y);
            internal Point Quantize() => new Point(Math.Truncate(X * 256), Math.Truncate(Y * 256));
        }

        private readonly record struct Curve(Point Start, Point A, Point B, Point End, bool IsQuadratic)
        {
            internal Curve(Point start, Point control, Point end) : this(start, control, default, end, true) { }
            internal Curve(Point start, Point a, Point b, Point end) : this(start, a, b, end, false) { }

            internal double[] VerticalExtrema()
            {
                if (IsQuadratic)
                {
                    var a = Start.Y - 2 * A.Y + End.Y;
                    return a == 0 ? Array.Empty<double>() : new[] { (Start.Y - A.Y) / a };
                }
                var qa = -Start.Y + 3 * A.Y - 3 * B.Y + End.Y;
                var qb = 2 * (Start.Y - 2 * A.Y + B.Y);
                var qc = A.Y - Start.Y;
                if (Math.Abs(qa) < 1e-9) return qb == 0 ? Array.Empty<double>() : new[] { -qc / qb };
                var discriminant = qb * qb - 4 * qa * qc;
                if (discriminant < 0) return Array.Empty<double>();
                var dx = Math.Sqrt(discriminant);
                var t0 = (-qb - dx) / (2 * qa);
                var t1 = (-qb + dx) / (2 * qa);
                return t0 < t1 ? new[] { t0, t1 } : new[] { t1, t0 };
            }

            internal void Split(double t, out Curve left, out Curve right)
            {
                var p = Start + t * (A - Start);
                if (IsQuadratic)
                {
                    var q = A + t * (End - A);
                    var middle = p + t * (q - p);
                    left = new Curve(Start, p, middle);
                    right = new Curve(middle, q, End);
                    return;
                }
                var v = A + t * (B - A);
                var w = B + t * (End - B);
                var a = p + t * (v - p);
                var b = v + t * (w - v);
                var m = a + t * (b - a);
                left = new Curve(Start, p, a, m);
                right = new Curve(m, b, w, End);
            }

            internal Curve Quantize() => new Curve(Start.Quantize(), A.Quantize(), B.Quantize(), End.Quantize(), IsQuadratic);

            internal int Subdivisions()
            {
                var c = Start.Y > End.Y ? new Curve(End, IsQuadratic ? A : B, A, Start, IsQuadratic) : this;
                var dx = CurveDeviation((int)c.Start.X, (int)c.A.X, (int)c.B.X, (int)c.End.X, IsQuadratic);
                var dy = CurveDeviation((int)c.Start.Y, (int)c.A.Y, (int)c.B.Y, (int)c.End.Y, IsQuadratic);
                var distance = (Math.Max(dx, dy) + Math.Min(dx, dy) / 2 + 16) / 32;
                var bits = distance == 0 ? 0 : 1 + System.Numerics.BitOperations.Log2((uint)distance);
                return 1 << Math.Clamp(bits / 2 + (IsQuadratic ? 0 : 1), 1, 6);
            }

            private static int CurveDeviation(int start, int a, int b, int end, bool isQuadratic) => isQuadratic
                ? Math.Abs((2 * a - start - end) >> 2)
                : Math.Max(Math.Abs(((8 * start - 15 * a + 6 * b + end) * 19) >> 9),
                    Math.Abs(((start + 6 * a - 15 * b + 8 * end) * 19) >> 9));
        }
    }
}
