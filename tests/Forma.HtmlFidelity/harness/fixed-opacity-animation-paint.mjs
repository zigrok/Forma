// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

import { createHash } from 'node:crypto';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { join } from 'node:path';
import { isDeepStrictEqual } from 'node:util';
import { chromium } from 'playwright';
import { PNG } from 'pngjs';
import { comparePixels } from './compare.mjs';

const [output, ...captures] = process.argv.slice(2);
const browserOnly = isDeepStrictEqual(captures, ['--browser-only']);
if (!output || (!browserOnly && captures.length !== 2) || (!browserOnly && captures[0] === captures[1]))
    throw new Error('Usage: node fixed-opacity-animation-paint.mjs <output> <MonoGame-dir> <FNA-dir> | <output> --browser-only');

const fixtures = new URL('../fixtures/', import.meta.url);
const source = await readFile(new URL('FixedOpacityAnimation.html', fixtures));
const contractBytes = await readFile(new URL('fixed-opacity-animation.json', fixtures));
const { timesMs, opacity, negativeTimeMs, baseOpacity, viewport: [width, height], tile, backdrop } = JSON.parse(contractBytes);
const [left, top, tileWidth, tileHeight] = tile;
const sha256 = bytes => createHash('sha256').update(bytes).digest('hex');
const fixtureSha256 = sha256(source);
const contractSha256 = sha256(contractBytes);
const { mapCropMeanError: meanErrorLimit, differencePixelThreshold } =
    JSON.parse(await readFile(new URL('./tolerances.json', import.meta.url)));
// Apply the existing solid-panel crop limit to the tile alone; backdrop and alpha are exact.
const policy = { meanErrorLimit, differencePixelThreshold, maximumChangedRatio: 0 };
const negativeId = `no-animation-t${negativeTimeMs}`;
const expiredId = `t${timesMs.at(-1)}`;
const animatedMidpointId = `t${negativeTimeMs}`;

await mkdir(output, { recursive: true });
const browser = await chromium.launch({ args: ['--disable-gpu', '--force-color-profile=srgb'] });
const report = {
    kind: 'fixed-opacity-animation-paint', chromiumVersion: browser.version(),
    mode: browserOnly ? 'browser-preflight' : 'browser-and-native',
    fixtureSha256, contractSha256, policy, tile, backdrop, timesMs, opacity, browser: {}, peers: {},
};
const reference = new Map();
try {
    const page = await browser.newPage({ viewport: { width, height }, deviceScaleFactor: 1, offline: true });
    await loadFixture();
    await page.evaluate(async () => {
        const [pulse] = document.getElementById('Tile').getAnimations();
        pulse.pause();
        await pulse.ready;
        // Keep the same animation handle after it passes the no-fill endpoint.
        window.pulse = pulse;
    });
    for (const [index, time] of timesMs.entries()) {
        await page.evaluate(time => { window.pulse.currentTime = time; }, time);
        await browserFrame(`t${time}`, opacity[index]);
    }

    await loadFixture();
    await page.evaluate(() => { document.getElementById('Tile').style.animation = 'none'; });
    await browserFrame(negativeId, baseOpacity);

    async function loadFixture() {
        await page.setContent(source.toString('utf8'));
        await page.addStyleTag({ content: `body { margin: ${top}px 0 0 ${left}px; background: rgb(${backdrop.slice(0, 3).join(',')}); }` });
    }

    async function browserFrame(id, expectedOpacity) {
        const observed = await page.evaluate(() => {
            const tile = document.getElementById('Tile');
            const { x, y, width, height } = tile.getBoundingClientRect();
            return { bounds: [x, y, width, height], opacity: Number(getComputedStyle(tile).opacity) };
        });
        const png = PNG.sync.read(await page.screenshot({ path: join(output, `Chromium-${id}.png`) }));
        reference.set(id, png);
        const guards = inspect(png, tile);
        report.browser[id] = {
            ...observed, guards,
            passed: observed.opacity === expectedOpacity && isDeepStrictEqual(observed.bounds, tile)
                && guards.passed && guards.painted === tileWidth * tileHeight,
        };
    }
} finally {
    await browser.close();
}

report.browser.negative = await checkNegative('Chromium', reference.get(negativeId));
for (const [index, directory] of (browserOnly ? [] : captures.entries())) {
    const runtime = ['MonoGame', 'FNA'][index];
    try {
        const manifest = JSON.parse(await readFile(join(directory, 'manifest.json'), 'utf8'));
        const manifestMatches = isDeepStrictEqual(manifest, {
            runtime, fixtureSha256, contractSha256, timesMs, opacity, negative: { timeMs: negativeTimeMs, opacity: baseOpacity },
        });
        const clear = inspect(await loadPng(directory, 'clear'));
        const frames = {};
        for (const [id, expected] of reference) {
            const native = await loadPng(directory, id);
            const guards = inspect(native, tile);
            const comparison = await compare(`${runtime}-${id}`, expected, native);
            frames[id] = {
                guards, comparison,
                passed: guards.passed && guards.painted === tileWidth * tileHeight && comparison.passed,
            };
        }
        const negative = await checkNegative(runtime, await loadPng(directory, negativeId));
        report.peers[runtime] = {
            manifest, manifestMatches, clear, frames, negative,
            passed: manifestMatches && clear.passed && negative.passed && Object.values(frames).every(frame => frame.passed),
        };
    } catch (error) {
        report.peers[runtime] = { error: error.message, passed: false };
    }
}

report.passed = Object.values(report.browser).every(result => result.passed)
    && Object.values(report.peers).every(result => result.passed);
const reportPath = join(output, 'paint-report.json');
await writeFile(reportPath, `${JSON.stringify(report, null, 2)}\n`);
console.log(`${report.passed ? 'PASS' : 'FAIL'} (${report.mode}): ${reportPath}`);
process.exitCode = report.passed ? 0 : 1;

function inspect(png, bounds) {
    if (png.width !== width || png.height !== height)
        return { size: [png.width, png.height], passed: false };
    const [x0, y0, w, h] = bounds ?? [0, 0, 0, 0];
    let backdropMismatches = 0, alphaMismatches = 0, painted = 0;
    for (let y = 0; y < height; y++) {
        for (let x = 0; x < width; x++) {
            const offset = 4 * (y * width + x);
            const isBackdrop = backdrop.every((channel, i) => png.data[offset + i] === channel);
            const inside = x >= x0 && x < x0 + w && y >= y0 && y < y0 + h;
            if (!inside && !isBackdrop) backdropMismatches++;
            if (inside && !isBackdrop) painted++;
            if (png.data[offset + 3] !== 255) alphaMismatches++;
        }
    }
    return { backdropMismatches, alphaMismatches, painted, passed: backdropMismatches === 0 && alphaMismatches === 0 };
}

async function loadPng(directory, id) {
    return PNG.sync.read(await readFile(join(directory, `${id}.png`)));
}

async function compare(id, expected, actual) {
    if (actual.width !== expected.width || actual.height !== expected.height)
        return { size: [actual.width, actual.height], passed: false };
    const { meanError, differenceRatio, overlay } = comparePixels(expected, actual, tile, differencePixelThreshold);
    await writeFile(join(output, `${id}-diff.png`), PNG.sync.write(overlay));
    return { meanError, differenceRatio, passed: meanError <= meanErrorLimit && differenceRatio <= policy.maximumChangedRatio };
}

async function checkNegative(runtime, noAnimation) {
    const versusExpired = await compare(`${runtime}-negative-vs-base`, reference.get(expiredId), noAnimation);
    const versusAnimated = await compare(`${runtime}-negative-vs-midpoint`, reference.get(animatedMidpointId), noAnimation);
    return {
        versusExpired, versusAnimated,
        passed: versusExpired.passed && versusAnimated.meanError > meanErrorLimit
            && versusAnimated.differenceRatio > policy.maximumChangedRatio,
    };
}
