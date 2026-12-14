# Copyright (c) 2026 Igor Hipólito Vieira
# SPDX-License-Identifier: MIT

from base64 import b64encode
from io import BytesIO
from pathlib import Path
from textwrap import fill

from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen


def glyph(points=()):
    pen = TTGlyphPen(None)
    if points:
        pen.moveTo(points[0])
        for point in points[1:]:
            pen.lineTo(point)
        pen.closePath()
    return pen.glyph()


font = FontBuilder(1024, isTTF=True)
font.setupGlyphOrder([".notdef", "A", "B"])
font.setupCharacterMap({65: "A", 66: "B"})
# All outline coordinates lie on the 16px pixel grid, including the descender.
font.setupGlyf({
    ".notdef": glyph(),
    "A": glyph(((128, 0), (128, 640), (256, 640), (256, 128), (512, 128), (512, 0))),
    "B": glyph(((64, -128), (64, 384), (384, 384), (384, -128))),
})
font.setupHorizontalMetrics({".notdef": (512, 0), "A": (640, 128), "B": (512, 64)})
font.setupHorizontalHeader(ascent=768, descent=-256, lineGap=0)
font.setupNameTable({"familyName": "Forma Canvas Probe", "styleName": "Regular",
                     "uniqueFontIdentifier": "FormaCanvasProbe-Regular", "fullName": "Forma Canvas Probe Regular",
                     "psName": "FormaCanvasProbe-Regular"})
font.setupOS2(sTypoAscender=768, sTypoDescender=-256, sTypoLineGap=0, usWinAscent=768, usWinDescent=256)
font.setupPost()
font.font["head"].created = font.font["head"].modified = 2082844800
output = BytesIO()
font.save(output)
Path(__file__).with_name("canvas-text-face.b64").write_text(fill(b64encode(output.getvalue()).decode(), 76) + "\n")
