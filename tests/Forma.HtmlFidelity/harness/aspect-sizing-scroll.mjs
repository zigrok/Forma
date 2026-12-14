// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

import { join } from 'node:path';
import { replayScrollGeometry } from './scroll-geometry-replay.mjs';

const [output, MonoGame, FNA] = process.argv.slice(2);
if (process.argv.length !== 5) {
    throw new Error('Usage: node aspect-sizing-scroll.mjs <output> <MonoGame-host.dll> <FNA-host.dll>');
}

let passed = true;
for (const [variant, file, expected] of [
    ['control', 'aspect-sizing-scroll.json', expectedSamples],
    ['mutation', 'aspect-sizing-scroll-mutation.json', expectedSamples],
    ['column-flex-width', 'column-flex-width.json', expectedColumnSamples],
]) {
    const contractFile = new URL(`../fixtures/${file}`, import.meta.url);
    const variantPassed = await replayScrollGeometry(contractFile, join(output, variant), { MonoGame, FNA },
        ['--aspect-sizing-scroll', variant], expected);
    passed = passed && variantPassed;
}
process.exitCode = passed ? 0 : 1;

function expectedColumnSamples({ steps, probes }) {
    return steps.map(({ width, expectedWidths, expectedScrollTop: top }) => {
        const flowWidth = width - 20;
        const boxes = { Scrollport: [0, 0, width, 60], Flow: [0, -top, flowWidth, 120] };
        for (const [index, id] of probes.slice(2).entries()) {
            const itemWidth = expectedWidths[index];
            const x = id === 'Centered' || id === 'Inline' ? (flowWidth - itemWidth) / 2 : 0;
            boxes[id] = [x, index * 20 - top, itemWidth, 20];
        }
        return { scrollTop: top, maxScrollTop: 60, boxes };
    });
}

function expectedSamples({ steps, probes, scrollportHeight, trackHeight, tailHeight }) {
    return steps.map(({ width, expectedColumns: [left, right], expectedRatio: [ratioWidth, ratioHeight], expectedScrollTop: top }) => {
        const flowWidth = left + right;
        const flowHeight = trackHeight + ratioHeight + tailHeight;
        const ratioY = trackHeight - top;
        const boxes = {
            Scrollport: [0, 0, width, scrollportHeight],
            Flow: [0, -top, flowWidth, flowHeight],
            Tracks: [0, -top, flowWidth, trackHeight],
            First: [0, -top, left, trackHeight],
            Second: [left, -top, right, trackHeight],
            Ratio: [0, ratioY, ratioWidth, ratioHeight],
            Tail: [0, ratioY + ratioHeight, flowWidth, tailHeight],
        };
        if (probes.includes('Row')) boxes.Row = [0, ratioY, flowWidth, ratioHeight];
        return { scrollTop: top, maxScrollTop: Math.round(flowHeight) - scrollportHeight, boxes };
    });
}
