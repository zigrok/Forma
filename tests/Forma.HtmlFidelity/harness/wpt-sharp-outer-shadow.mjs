// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

import { createHash } from 'node:crypto';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';
import { chromium } from 'playwright';
import { PNG } from 'pngjs';
import { comparePixels } from './compare.mjs';

const [cache, output, ...nativeCaptures] = process.argv.slice(2);
if (!cache || !output || ![0, 2].includes(nativeCaptures.length))
  throw new Error('Usage: node wpt-sharp-outer-shadow.mjs <upstream-cache> <output-dir> [mono-game.png fna.png]');

const fixtureDir = new URL('../fixtures/wpt/', import.meta.url);
const fixture = new URL('SharpOuterShadow.html', fixtureDir);
const inventory = JSON.parse(await readFile(new URL('sharp-outer-shadow.json', fixtureDir), 'utf8'));
for (const [path, expected] of Object.entries(inventory.files)) {
  const actual = createHash('sha256').update(await readFile(join(cache, path))).digest('hex');
  if (actual !== expected) throw new Error(`WPT input hash mismatch: ${path}`);
}

const width = 528;
const height = 264;
const names = [
  'DownRight', 'DownRightSpread', 'UpRight', 'UpRightSpread',
  'DownLeft', 'DownLeftSpread', 'UpLeft', 'UpLeftSpread',
];
const expected = names.map((id, index) => {
  const xOffset = index === 0 ? 11 : index < 4 ? 10 : -10;
  const yOffset = index % 4 < 2 ? 10 : -10;
  const spread = index % 2 === 0 ? 0 : 15;
  return {
    id,
    bounds: [26 + 132 * (index % 4), 26 + 132 * Math.floor(index / 4), 80, 80],
    boxShadow: `rgb(0, 0, 0) ${xOffset}px ${yOffset}px 0px ${spread}px`,
    xOffset, yOffset, spread,
  };
});

await mkdir(output, { recursive: true });
const browser = await chromium.launch({ args: ['--force-color-profile=srgb', '--disable-background-networking'] });
const report = {
  kind: 'wpt-sharp-outer-shadow', chromium: browser.version(), upstream: inventory.upstreamRevision,
  mode: nativeCaptures.length ? 'browser-and-native' : 'browser-only',
  inputs: inventory.files, adaptationSha256: createHash('sha256').update(await readFile(fixture)).digest('hex'),
  cases: [],
};
try {
  const context = await browser.newContext({
    viewport: { width: 800, height: 320 }, deviceScaleFactor: 1, offline: true, javaScriptEnabled: false,
  });
  const page = await context.newPage();
  const original = await capture(pathToFileURL(join(cache, inventory.test)), 'upstream');
  const reference = await capture(pathToFileURL(join(cache, inventory.reference)), 'upstream-reference');
  await compare('chromium-upstream', reference, original);

  await page.setViewportSize({ width, height });
  const adapted = await capture(fixture, 'browser');
  const observed = await page.evaluate(ids => ids.map(id => {
    const element = document.getElementById(id);
    const { x, y, width, height } = element.getBoundingClientRect();
    return { id, bounds: [x, y, width, height], boxShadow: getComputedStyle(element).boxShadow };
  }), names);
  const expectedStyleAndBounds = expected.map(({ id, bounds, boxShadow }) => ({ id, bounds, boxShadow }));
  report.cases.push({
    id: 'chromium-adaptation-style-and-bounds', expected: expectedStyleAndBounds, observed,
    passed: JSON.stringify(observed) === JSON.stringify(expectedStyleAndBounds),
  });

  const mask = new PNG({ width, height });
  mask.data.fill(255);
  for (const { bounds: [x, y, w, h], xOffset, yOffset, spread } of expected) {
    for (let row = y + yOffset - spread; row < y + h + yOffset + spread; row++) {
      for (let column = x + xOffset - spread; column < x + w + xOffset + spread; column++) {
        if (column >= x && column < x + w && row >= y && row < y + h) continue;
        const offset = (row * width + column) * 4;
        mask.data.fill(0, offset, offset + 3);
      }
    }
  }
  await writeFile(join(output, 'geometry-mask.png'), PNG.sync.write(mask));
  await compare('chromium-adaptation-paint', mask, adapted);

  for (const [index, peer] of ['MonoGame', 'FNA'].entries()) {
    const filename = nativeCaptures[index];
    if (!filename) {
      report.cases.push({ id: peer, status: 'deferred' });
      continue;
    }
    let native;
    try {
      native = await readFile(filename);
    } catch (error) {
      if (error.code !== 'ENOENT') throw error;
      report.cases.push({ id: peer, status: 'missing-capture', passed: false, filename });
      continue;
    }
    await writeFile(join(output, `${peer}.png`), native);
    await compare(peer, adapted, PNG.sync.read(native));
  }

  async function capture(url, name) {
    await page.goto(url.href);
    return PNG.sync.read(await page.screenshot({ path: join(output, `${name}.png`) }));
  }

  async function compare(id, expected, observed) {
    if (observed.width !== expected.width || observed.height !== expected.height) {
      report.cases.push({
        id, expectedSize: [expected.width, expected.height], observedSize: [observed.width, observed.height], passed: false,
      });
      return;
    }
    const { meanError, differenceRatio, overlay } = comparePixels(
      expected, observed, [0, 0, expected.width, expected.height], 1,
    );
    await writeFile(join(output, `${id}-diff.png`), PNG.sync.write(overlay));
    report.cases.push({ id, meanError, differenceRatio, passed: meanError === 0 && differenceRatio === 0 });
  }
} finally {
  await browser.close();
}

report.passed = report.cases.every(result => result.passed !== false);
await writeFile(join(output, 'report.json'), `${JSON.stringify(report, null, 2)}\n`);
if (!report.passed) process.exitCode = 1;
