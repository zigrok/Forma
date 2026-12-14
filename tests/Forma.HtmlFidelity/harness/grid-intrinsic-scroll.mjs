// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { chromium } from 'playwright';

const [output, monoGameHost, fnaHost] = process.argv.slice(2);
if (process.argv.length !== 5) {
    throw new Error('Usage: node grid-intrinsic-scroll.mjs <output> <MonoGame-host.dll> <FNA-host.dll>');
}

const contractFile = new URL('../fixtures/grid-intrinsic-scroll.json', import.meta.url);
const contractBytes = await readFile(contractFile);
const contract = JSON.parse(contractBytes);
const html = await readFile(new URL(contract.fixture, contractFile), 'utf8');
const toleranceBytes = await readFile(new URL('tolerances.json', import.meta.url));
const { boundsCssPx } = JSON.parse(toleranceBytes);
const sha256 = bytes => createHash('sha256').update(bytes).digest('hex');
const expected = contract.steps.map(({ width, expectedColumns: [left, right], expectedScrollTop: top }) => ({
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
}));

await mkdir(output, { recursive: true });
const browser = await chromium.launch({ args: ['--disable-gpu'] });
const chromiumVersion = browser.version();
let browserSamples;
try {
    const page = await browser.newPage({ deviceScaleFactor: 1 });
    await page.setContent(html);
    // The browser document shell is outside the compiled Forma view.
    await page.addStyleTag({ content: 'body { margin: 0; }' });
    browserSamples = [];
    for (const { width, scrollTop } of contract.steps) {
        await page.setViewportSize({ width, height: contract.height });
        browserSamples.push(await page.evaluate(({ scrollTop, ids }) => {
            const scrollport = document.getElementById('Scrollport');
            if (scrollTop !== undefined) scrollport.scrollTop = scrollTop;
            return {
                scrollTop: scrollport.scrollTop,
                maxScrollTop: scrollport.scrollHeight - scrollport.clientHeight,
                boxes: Object.fromEntries(ids.map(id => {
                    const { x, y, width, height } = document.getElementById(id).getBoundingClientRect();
                    return [id, [x, y, width, height]];
                })),
            };
        }, { scrollTop, ids: contract.probes }));
    }
} finally {
    await browser.close();
}

const peers = {};
for (const [name, host] of Object.entries({ MonoGame: monoGameHost, FNA: fnaHost })) {
    const capture = join(output, `${name}.json`);
    execFileSync('dotnet', [host, '--grid-intrinsic-scroll', fileURLToPath(contractFile), capture], { stdio: 'inherit' });
    const samples = JSON.parse(await readFile(capture));
    peers[name] = {
        hostSha256: sha256(await readFile(host)),
        samples,
        expectedMismatches: compare(samples, expected),
        chromiumMismatches: compare(samples, browserSamples),
    };
}

const browserMismatches = compare(browserSamples, expected);
const distinctHosts = peers.MonoGame.hostSha256 !== peers.FNA.hostSha256;
const passed = distinctHosts && browserMismatches.length === 0 &&
    Object.values(peers).every(peer => !peer.expectedMismatches.length && !peer.chromiumMismatches.length);
const report = {
    matrixRow: contract.matrixRow,
    chromiumVersion,
    inputs: { fixtureSha256: sha256(html), contractSha256: sha256(contractBytes), toleranceSha256: sha256(toleranceBytes) },
    boundsCssPx,
    steps: contract.steps,
    expected,
    chromium: { samples: browserSamples, expectedMismatches: browserMismatches },
    distinctHosts,
    peers,
    passed,
};
await writeFile(join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n');
console.log(`${passed ? 'PASS' : 'FAIL'}: ${join(output, 'report.json')}`);
process.exitCode = passed ? 0 : 1;

function compare(actual, reference) {
    const mismatches = [];
    if (actual.length !== reference.length) {
        mismatches.push({ field: 'sample count', actual: actual.length, expected: reference.length });
    }
    for (const [index, sample] of reference.entries()) {
        const observed = actual[index];
        const step = contract.steps[index].id;
        check('scrollTop', observed?.scrollTop, sample.scrollTop);
        check('maxScrollTop', observed?.maxScrollTop, sample.maxScrollTop);
        for (const [id, box] of Object.entries(sample.boxes)) {
            for (const [component, field] of ['x', 'y', 'width', 'height'].entries()) {
                check(`${id}.${field}`, observed?.boxes?.[id]?.[component], box[component]);
            }
        }

        function check(field, value, expected) {
            if (!Number.isFinite(value) || Math.abs(value - expected) > boundsCssPx) {
                mismatches.push({ step, field, actual: value ?? null, expected });
            }
        }
    }
    return mismatches;
}
