// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

import { replayScrollGeometry } from './scroll-geometry-replay.mjs';

const [output, MonoGame, FNA] = process.argv.slice(2);
if (process.argv.length !== 5)
    throw new Error('Usage: node wrapped-flex-text.mjs <output> <MonoGame-host.dll> <FNA-host.dll>');

const contractFile = new URL('../fixtures/wrapped-flex-text.json', import.meta.url);
const passed = await replayScrollGeometry(contractFile, output, { MonoGame, FNA },
    ['--aspect-sizing-scroll', 'wrapped-flex-text'], ({ layouts, steps, textProbe }) =>
        steps.map(({ width, layout, expectedScrollTop: top }) => {
            const { cardsHeight, ...items } = layouts[layout];
            const flowWidth = width - 24;
            const boxes = {
                Scrollport: [0, 0, width, 64],
                Flow: [0, 0, flowWidth, cardsHeight + 64],
                Cards: [0, 0, flowWidth, cardsHeight],
                Readout: [0, 0, 96, 40],
                Footer: [0, cardsHeight, flowWidth, 64],
                ...items,
            };
            for (const [id, bounds] of Object.entries(boxes)) {
                if (id !== 'Scrollport') boxes[id] = [bounds[0], bounds[1] - top, bounds[2], bounds[3]];
            }
            return { scrollTop: top, maxScrollTop: cardsHeight, boxes, text: textProbe.expected };
        }));
process.exitCode = passed ? 0 : 1;
