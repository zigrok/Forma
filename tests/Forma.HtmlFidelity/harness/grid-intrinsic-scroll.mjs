// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

import { replayScrollGeometry } from './scroll-geometry-replay.mjs';

const [output, MonoGame, FNA] = process.argv.slice(2);
if (process.argv.length !== 5) {
    throw new Error('Usage: node grid-intrinsic-scroll.mjs <output> <MonoGame-host.dll> <FNA-host.dll>');
}

const contractFile = new URL('../fixtures/grid-intrinsic-scroll.json', import.meta.url);
const passed = await replayScrollGeometry(contractFile, output, { MonoGame, FNA }, ['--grid-intrinsic-scroll'], contract =>
    contract.steps.map(({ width, expectedColumns: [left, right], expectedScrollTop: top }) => ({
        scrollTop: top,
        maxScrollTop: 100,
        boxes: {
            Scrollport: [0, 0, width, 96],
            Grid: [0, -top, width - 32, 196],
            Intrinsic: [0, -top, left, 60],
            Source: [0, -top, 112, 60],
            Peer: [left + 8, -top, right, 60],
            Tail: [0, 136 - top, left, 60],
        },
    })));
process.exitCode = passed ? 0 : 1;
