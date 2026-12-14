// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

import { replayScrollGeometry } from './scroll-geometry-replay.mjs';

const [output, MonoGame, FNA] = process.argv.slice(2);
if (process.argv.length !== 5) {
    throw new Error('Usage: node row-flex-height.mjs <output> <MonoGame-host.dll> <FNA-host.dll>');
}

const contractFile = new URL('../fixtures/row-flex-height.json', import.meta.url);
const passed = await replayScrollGeometry(contractFile, output, { MonoGame, FNA },
    ['--aspect-sizing-scroll', 'row-flex-height'], ({ probes, steps }) =>
        steps.map(({ width, expectedScrollTop: top, expectedHeights: heights }) => {
            const boxes = {
                Scrollport: [0, 0, width, 96],
                Flow: [0, -top, 180, 240],
                CenterRow: [0, -top, 180, 120],
                StretchRow: [0, 120 - top, 180, 120],
                Fixed: [0, 120 - top, 20, heights[0]],
                End: [20, 240 - top - heights[0], 20, heights[0]],
                InlineStretch: [40, 120 - top, 20, 120],
                AutoDefault: [60, 120 - top, 20, 120],
            };
            for (const [index, id] of probes.slice(3, 10).entries()) {
                const height = heights[index];
                const y = ['Centered', 'Inline', 'InlineAuto'].includes(id) ? (120 - height) / 2 : 0;
                boxes[id] = [index * 20, y - top, 20, height];
            }
            return { scrollTop: top, maxScrollTop: 144, boxes };
        }));
process.exitCode = passed ? 0 : 1;
