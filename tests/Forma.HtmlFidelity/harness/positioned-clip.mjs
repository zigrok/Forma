// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

import { replayScrollGeometry } from './scroll-geometry-replay.mjs';

const [output, MonoGame, FNA] = process.argv.slice(2);
if (process.argv.length !== 5)
    throw new Error('Usage: node positioned-clip.mjs <output> <MonoGame-host.dll> <FNA-host.dll>');

const contractFile = new URL('../fixtures/positioned-clip.json', import.meta.url);
const passed = await replayScrollGeometry(contractFile, output, { MonoGame, FNA },
    ['--aspect-sizing-scroll', 'positioned-clip'], contract =>
        contract.steps.map(({ width, height = contract.height, expectedScrollTop: top, hitProbes }) => {
            const previewWidth = width - 64;
            const previewHeight = height * .4;
            const previewTop = 12 - top;
            const contentHeight = 12 + previewHeight + 62;
            return {
                scrollTop: top,
                maxScrollTop: contentHeight - 96,
                boxes: {
                    Scrollport: [0, 0, width, 96],
                    Flow: [0, -top, previewWidth, contentHeight],
                    Lead: [0, -top, previewWidth, 12],
                    Preview: [0, previewTop, previewWidth, previewHeight],
                    Selection: [previewWidth * .62, previewTop + previewHeight * .45, previewWidth * .55, previewHeight * .7],
                    Footer: [0, previewTop + previewHeight, previewWidth, 62],
                },
                hits: Object.fromEntries(hitProbes.map(({ id, expected }) => [id, expected])),
            };
        }));
process.exitCode = passed ? 0 : 1;
