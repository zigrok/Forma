// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { chromium } from 'playwright';

const sha256 = bytes => createHash('sha256').update(bytes).digest('hex');

export async function replayScrollGeometry(contractFile, output, hosts, command, expectedSamples) {
    const contractBytes = await readFile(contractFile);
    const contract = JSON.parse(contractBytes);
    const html = await readFile(new URL(contract.fixture, contractFile), 'utf8');
    const toleranceBytes = await readFile(new URL('tolerances.json', import.meta.url));
    const { boundsCssPx } = JSON.parse(toleranceBytes);
    const expected = expectedSamples(contract);
    const compare = (actual, reference) => compareSamples(actual, reference, contract.steps, boundsCssPx);

    await mkdir(output, { recursive: true });
    const phaseElapsedMs = {};
    let started = performance.now();
    const browser = await chromium.launch({ args: ['--disable-gpu'] });
    const chromiumVersion = browser.version();
    let browserSamples;
    try {
        browserSamples = await captureChromium(browser, html, contract);
    } finally {
        await browser.close();
    }
    phaseElapsedMs.chromium = performance.now() - started;

    const peers = {};
    for (const [name, host] of Object.entries(hosts)) {
        const capture = join(output, `${name}.json`);
        started = performance.now();
        execFileSync('dotnet', [host, ...command, fileURLToPath(contractFile), capture], { stdio: 'inherit' });
        phaseElapsedMs[name] = performance.now() - started;
        const samples = JSON.parse(await readFile(capture));
        peers[name] = {
            hostSha256: sha256(await readFile(host)),
            samples,
            expectedMismatches: compare(samples, expected),
            chromiumMismatches: compare(samples, browserSamples),
        };
    }

    const browserMismatches = compare(browserSamples, expected);
    const peerMismatches = compare(peers.FNA.samples, peers.MonoGame.samples);
    const distinctHosts = peers.MonoGame.hostSha256 !== peers.FNA.hostSha256;
    const passed = distinctHosts && browserMismatches.length === 0 && peerMismatches.length === 0 &&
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
        peerMismatches,
        phaseElapsedMs,
        passed,
    };
    await writeFile(join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n');
    console.log(`${passed ? 'PASS' : 'FAIL'}: ${join(output, 'report.json')}`);
    return passed;
}

async function captureChromium(browser, html, contract) {
    const page = await browser.newPage({ deviceScaleFactor: 1 });
    await page.setContent(html);
    // The browser document shell is outside the compiled Forma view.
    await page.addStyleTag({ content: 'body { margin: 0; }' });
    const samples = [];
    for (const { width, height = contract.height, scrollTop } of contract.steps) {
        await page.setViewportSize({ width, height });
        samples.push(await page.evaluate(({ scrollTop, ids }) => {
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
    return samples;
}

function compareSamples(actual, reference, steps, boundsCssPx) {
    const mismatches = [];
    if (actual.length !== reference.length) {
        mismatches.push({ field: 'sample count', actual: actual.length, expected: reference.length });
    }
    for (const [index, sample] of reference.entries()) {
        const observed = actual[index];
        const step = steps[index].id;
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
