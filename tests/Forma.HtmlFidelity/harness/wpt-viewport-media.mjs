// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

import { execFileSync, spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isDeepStrictEqual } from 'node:util';
import { chromium } from 'playwright';

const [cache, output, monoGameHost, fnaHost] = process.argv.slice(2);
if (process.argv.length !== 6) {
    throw new Error('Usage: node wpt-viewport-media.mjs <wpt-cache> <output> <MonoGame-host.dll> <FNA-host.dll>');
}

const fixtures = new URL('../fixtures/wpt/', import.meta.url);
const contractFile = new URL('viewport-media.json', fixtures);
const contractBytes = await readFile(contractFile);
const contract = JSON.parse(contractBytes);
const fixtureBytes = await readFile(new URL(contract.fixture, fixtures));
const sha256 = bytes => createHash('sha256').update(bytes).digest('hex');
const probeIds = Object.keys(contract.queries);
const expected = contract.steps.map(step => Object.fromEntries(probeIds.map(id =>
    [id, step.matches.includes(id) ? contract.matched : contract.unmatched])));

await mkdir(output, { recursive: true });
const verify = spawnSync(process.env.FORMA_WPT_PYTHON ?? 'python3',
    [fileURLToPath(new URL('wpt-fixtures.py', import.meta.url)), cache]);
if (verify.error) throw verify.error;
const integrityPath = join(output, 'verify.json');
await writeFile(integrityPath, verify.stdout);
if (verify.status !== 0) throw new Error(`WPT cache verification failed: ${integrityPath}`);
const integrity = JSON.parse(verify.stdout);

const origin = 'http://wpt-fixtures.test';
const adaptationPath = `/${contract.fixture}`;
const browser = await chromium.launch();
let upstream;
let browserSamples;
const chromiumVersion = browser.version();
try {
    const page = await browser.newPage({ serviceWorkers: 'block' });
    await page.route('**/*', async route => {
        const url = new URL(route.request().url());
        if (url.origin !== origin) return route.abort();
        if (url.pathname === adaptationPath)
            return route.fulfill({ body: fixtureBytes, contentType: 'text/html' });
        const path = url.pathname.slice(1);
        if (Object.hasOwn(integrity.files, path)) return route.fulfill({ path: join(cache, path) });
        return route.fulfill({ status: 404 });
    });

    await page.goto(`${origin}/${contract.upstreamPath}`);
    await page.waitForSelector('#results > tbody > tr', { state: 'attached' });
    const rows = await page.locator('#results > tbody > tr').evaluateAll(elements =>
        elements.map(row => ({ description: row.children[1].textContent, result: row.className })));
    const upstreamExpected = Object.values(contract.queries).map(query => ({
        description: `matchMedia('${query}').matches should update immediately`,
        result: 'overall-pass',
    }));
    const selected = rows.filter(row =>
        upstreamExpected.some(entry => entry.description === row.description));
    upstream = {
        path: contract.upstreamPath,
        sha256: integrity.files[contract.upstreamPath].actualSha256,
        totalSubtests: rows.length,
        expected: upstreamExpected,
        observed: selected,
        passed: isDeepStrictEqual(selected.toSorted(byDescription), upstreamExpected.toSorted(byDescription)),
    };

    await page.goto(`${origin}${adaptationPath}`);
    browserSamples = [];
    for (const { width, height } of contract.steps) {
        await page.setViewportSize({ width, height });
        browserSamples.push(await page.evaluate(ids => Object.fromEntries(ids.map(id => {
            const element = document.getElementById(id);
            const { height } = element.getBoundingClientRect();
            return [id, { height, opacity: Number(getComputedStyle(element).opacity) }];
        })), probeIds));
    }
} finally {
    await browser.close();
}

const peers = {};
for (const [name, host] of Object.entries({ MonoGame: monoGameHost, FNA: fnaHost })) {
    const capture = join(output, `${name}.json`);
    try {
        const hostSha256 = sha256(await readFile(host));
        execFileSync('dotnet', [host, '--wpt-viewport-media', fileURLToPath(contractFile), capture],
            { stdio: 'inherit' });
        const samples = JSON.parse(await readFile(capture));
        peers[name] = {
            hostSha256,
            samples,
            matchesExpected: isDeepStrictEqual(samples, expected),
            matchesChromium: isDeepStrictEqual(samples, browserSamples),
        };
    } catch (error) {
        peers[name] = { error: error.message, matchesExpected: false, matchesChromium: false };
    }
}

const chromiumMatchesExpected = isDeepStrictEqual(browserSamples, expected);
const distinctHosts = Boolean(peers.MonoGame.hostSha256 && peers.FNA.hostSha256 &&
    peers.MonoGame.hostSha256 !== peers.FNA.hostSha256);
const passed = upstream.passed && chromiumMatchesExpected && distinctHosts &&
    Object.values(peers).every(peer => peer.matchesExpected && peer.matchesChromium);
const report = {
    kind: 'wpt-viewport-media',
    wptRevision: integrity.upstreamRevision,
    chromiumVersion,
    adaptation: { path: contract.fixture, sha256: sha256(fixtureBytes), contractSha256: sha256(contractBytes) },
    comparison: 'exact CSS pixel heights and opacity',
    upstream,
    steps: contract.steps,
    expected,
    chromium: { samples: browserSamples, matchesExpected: chromiumMatchesExpected },
    distinctHosts,
    peers,
    passed,
};
await writeFile(join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n');
console.log(`${passed ? 'PASS' : 'FAIL'}: ${join(output, 'report.json')}`);
process.exitCode = passed ? 0 : 1;

function byDescription(left, right) {
    return left.description.localeCompare(right.description);
}
