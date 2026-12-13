#!/usr/bin/env python3
# Copyright (c) 2026 Igor Hipólito Vieira
# SPDX-License-Identifier: MIT
"""Regenerate the original two-rectangle rasterization test font with fontTools."""
from pathlib import Path

from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen


def rectangle(pen, left, bottom, right, top, reverse=False):
    corners = [(left, top), (right, top), (right, bottom), (left, bottom)]
    if reverse:
        corners.reverse()
    pen.moveTo(corners[0])
    for point in corners[1:]:
        pen.lineTo(point)
    pen.closePath()


font = FontBuilder(1000, isTTF=True)
glyph_order = [".notdef", "overlap", "single", "disjoint", "hole"]
font.setupGlyphOrder(glyph_order)
font.setupCharacterMap({
    ord("T"): "overlap",
    ord("I"): "single",
    ord("U"): "disjoint",
    ord("O"): "hole",
})
glyphs = {}
for name in glyph_order:
    pen = TTGlyphPen(None)
    if name == "overlap":
        rectangle(pen, 32, 560, 596, 690)
        rectangle(pen, 231, 0, 397, 690)
    if name == "single":
        rectangle(pen, 231, 0, 397, 690)
    if name == "disjoint":
        rectangle(pen, 45, 0, 200, 690)
        rectangle(pen, 300, 0, 500, 690)
    if name == "hole":
        rectangle(pen, 35, 0, 585, 690)
        rectangle(pen, 160, 160, 465, 530, reverse=True)
    glyphs[name] = pen.glyph()
font.setupGlyf(glyphs)
font.setupHorizontalMetrics({
    ".notdef": (630, 0),
    "overlap": (630, 32),
    "single": (630, 231),
    "disjoint": (630, 45),
    "hole": (630, 35),
})
font.setupHorizontalHeader(ascent=820, descent=-200)
font.setupOS2(sTypoAscender=820, sTypoDescender=-200, usWinAscent=820, usWinDescent=200)
font.setupNameTable({
    "familyName": "Forma Test Overlap",
    "styleName": "Regular",
    "uniqueFontIdentifier": "Forma.Test.Overlap.1",
    "psName": "FormaTestOverlap",
    "fullName": "Forma Test Overlap",
    "copyright": "Copyright (c) 2026 Igor Hipólito Vieira",
    "licenseDescription": "MIT",
})
font.setupPost()
font.font.recalcTimestamp = False
font.font["head"].created = font.font["head"].modified = 2082844800
font.save(Path(__file__).with_name("OverlapProbe.ttf"))
