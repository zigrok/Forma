// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { join } from 'node:path';
import { isDeepStrictEqual } from 'node:util';
import { chromium } from 'playwright';

const [output, monoGameHost, fnaHost] = process.argv.slice(2);
if (process.argv.length !== 5) {
    throw new Error('Usage: node fixed-opacity-animation.mjs <output> <MonoGame-host.dll> <FNA-host.dll>');
}

const fixture = new URL('../fixtures/FixedOpacityAnimation.html', import.meta.url);
const source = await readFile(fixture, 'utf8');
const sha256 = bytes => createHash('sha256').update(bytes).digest('hex');
// CSS Animations 1: linear interpolation applies separately between keyframes.
// At 1000 ms the animation has no fill, so the cascade supplies the base opacity again.
const { timesMs, opacity: expected } = JSON.parse(await readFile(new URL('../fixtures/fixed-opacity-animation.json', import.meta.url)));

const browser = await chromium.launch({ args: ['--disable-gpu'] });
const chromiumVersion = browser.version();
let browserSamples;
let negativeSamples;
try {
    const page = await browser.newPage({ offline: true });
    await page.setContent(source);
    browserSamples = await capture(page);
    // Change only the Chromium stylesheet. Endpoints and the cascade are untouched;
    // the comparison must catch the loss of the intermediate keyframe.
    await page.setContent(source);
    await page.evaluate(() => {
        const keyframes = [...document.styleSheets[0].cssRules]
            .find(rule => rule instanceof CSSKeyframesRule && rule.name === 'pulse');
        keyframes.deleteRule('50%');
    });
    negativeSamples = await capture(page);
} finally {
    await browser.close();
}

const peers = {};
for (const [name, host] of Object.entries({ MonoGame: monoGameHost, FNA: fnaHost })) {
    const hostSha256 = sha256(await readFile(host));
    const stdout = execFileSync('dotnet', [host, '--fixed-opacity-animation', ...timesMs.map(String)], { encoding: 'utf8' });
    const samples = JSON.parse(stdout);
    peers[name] = {
        hostSha256,
        samples,
        matchesExpected: isDeepStrictEqual(samples, expected),
        matchesChromium: isDeepStrictEqual(samples, browserSamples),
    };
}

const distinctHosts = peers.MonoGame.hostSha256 !== peers.FNA.hostSha256;
const chromiumMatchesExpected = isDeepStrictEqual(browserSamples, expected);
const negative = {
    change: 'Remove the 50% keyframe in Chromium only',
    samples: negativeSamples,
    rejected: isDeepStrictEqual(negativeSamples, [0.25, 0.3125, 0.375, 0.4375, 0.125, 0.125])
        && Object.values(peers).every(peer => !isDeepStrictEqual(peer.samples, negativeSamples)),
};
const passed = distinctHosts && chromiumMatchesExpected && negative.rejected
    && Object.values(peers).every(peer => peer.matchesExpected && peer.matchesChromium);
const report = {
    kind: 'fixed-opacity-animation',
    chromiumVersion,
    fixture: { path: 'FixedOpacityAnimation.html', sha256: sha256(source) },
    comparison: 'exact effective opacity at each fixed time',
    timesMs,
    expected,
    chromium: { samples: browserSamples, matchesExpected: chromiumMatchesExpected },
    distinctHosts,
    peers,
    negative,
    passed,
};
await mkdir(output, { recursive: true });
const reportPath = join(output, 'report.json');
await writeFile(reportPath, JSON.stringify(report, null, 2) + '\n');
console.log(`${passed ? 'PASS' : 'FAIL'}: ${reportPath}`);
process.exitCode = passed ? 0 : 1;

async function capture(page) {
    return page.evaluate(async times => {
        const tile = document.getElementById('Tile');
        const [animation] = tile.getAnimations();
        animation.pause();
        await animation.ready;
        return times.map(time => {
            animation.currentTime = time;
            return Number(getComputedStyle(tile).opacity);
        });
    }, timesMs);
}
