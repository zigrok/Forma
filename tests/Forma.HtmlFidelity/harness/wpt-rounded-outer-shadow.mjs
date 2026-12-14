// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

import { createHash } from 'node:crypto';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { chromium } from 'playwright';
import { PNG } from 'pngjs';
import { comparePixels } from './compare.mjs';

const [cache, output, ...nativeCaptures] = process.argv.slice(2);
if (!cache || !output || ![0, 2].includes(nativeCaptures.length)) {
  throw new Error('Usage: node wpt-rounded-outer-shadow.mjs <upstream-cache> <output-dir> [mono-game.png fna.png]');
}

const fixtureDir = new URL('../fixtures/wpt/', import.meta.url);
const fixture = new URL('RoundedOuterShadow.html', fixtureDir);
const inventory = JSON.parse(await readFile(new URL('rounded-outer-shadow.json', fixtureDir), 'utf8'));
const sha256 = bytes => createHash('sha256').update(bytes).digest('hex');
for (const [path, expected] of Object.entries(inventory.files)) {
  if (sha256(await readFile(join(cache, path))) !== expected) throw new Error(`WPT input hash mismatch: ${path}`);
}

const expectedStyle = [
  { id: 'Fourth', bounds: [40, 40, 20, 20], radius: '5px', shadow: 'rgb(0, 0, 0) 0px 0px 0px 20px' },
  { id: 'Eighth', bounds: [136, 36, 28, 28], radius: '2px', shadow: 'rgb(0, 0, 0) 0px 0px 0px 16px' },
];
// Opaque samples separated from the curved edges. The first point in each tile
// would be white if the spread were simply added to the border radius.
const probes = [[0, 26], [100, 23]].flatMap(([offset, shoulder]) => [
  ['small radius', offset + shoulder, shoulder, 0],
  ['outside rounded corner', offset + 20, 20, 255],
  ['straight edge', offset + 50, 20, 0],
  ['outside spread extent', offset + 50, 19, 255],
  ['inside border box', offset + 50, 50, 255],
]);

await mkdir(output, { recursive: true });
const browser = await chromium.launch({ args: ['--force-color-profile=srgb', '--disable-background-networking'] });
const report = {
  kind: 'wpt-rounded-outer-shadow', chromium: browser.version(), upstream: inventory.upstreamRevision,
  mode: nativeCaptures.length ? 'browser-and-native' : 'browser-only',
  inputs: inventory.files, adaptationSha256: sha256(await readFile(fixture)), cases: [],
};
try {
  const page = await browser.newPage({
    viewport: { width: 1100, height: 300 }, deviceScaleFactor: 1, offline: true, javaScriptEnabled: false,
  });
  const original = await capture(pathToFileURL(resolve(cache, inventory.test)), 'upstream');
  const fuzzy = '0-25;0-90';
  if (await page.locator('meta[name=fuzzy]').getAttribute('content') !== fuzzy) {
    throw new Error('Pinned upstream WPT fuzzy bounds changed');
  }
  const reference = await capture(pathToFileURL(resolve(cache, inventory.reference)), 'upstream-reference');
  await overlay('chromium-upstream', reference, original);
  let maximumChannelDifference = 0;
  let changedPixels = 0;
  for (let i = 0; i < original.data.length; i += 4) {
    let difference = 0;
    for (let channel = 0; channel < 3; channel++) {
      difference = Math.max(difference, Math.abs(original.data[i + channel] - reference.data[i + channel]));
    }
    maximumChannelDifference = Math.max(maximumChannelDifference, difference);
    if (difference !== 0) changedPixels++;
  }
  report.cases.push({
    id: 'chromium-upstream', fuzzy, maximumChannelDifference, changedPixels,
    passed: maximumChannelDifference <= 25 && changedPixels <= 90,
  });

  await page.setViewportSize({ width: 200, height: 100 });
  const adapted = await capture(fixture, 'browser');
  const observed = await page.evaluate(ids => ids.map(id => {
    const element = document.getElementById(id);
    const { x, y, width, height } = element.getBoundingClientRect();
    const style = getComputedStyle(element);
    return { id, bounds: [x, y, width, height], radius: style.borderRadius, shadow: style.boxShadow };
  }), expectedStyle.map(({ id }) => id));
  report.cases.push({
    id: 'chromium-adaptation-style-and-bounds', expected: expectedStyle, observed,
    passed: JSON.stringify(observed) === JSON.stringify(expectedStyle),
  });
  inspectProbes('chromium-adaptation-paint', adapted);

  for (const [index, peer] of ['MonoGame', 'FNA'].entries()) {
    const filename = nativeCaptures[index];
    if (!filename) {
      report.cases.push({ id: peer, status: 'deferred' });
      continue;
    }
    const bytes = await readFile(filename).catch(error => {
      if (error.code !== 'ENOENT') throw error;
      return null;
    });
    if (!bytes) {
      report.cases.push({ id: peer, status: 'missing-capture', passed: false, filename });
      continue;
    }
    await writeFile(join(output, `${peer}.png`), bytes);
    const native = PNG.sync.read(bytes);
    if (native.width !== adapted.width || native.height !== adapted.height) {
      report.cases.push({ id: peer, status: 'wrong-capture-size', width: native.width, height: native.height, passed: false });
      continue;
    }
    await overlay(peer, adapted, native);
    inspectProbes(peer, native);
  }

  async function capture(url, name) {
    await page.goto(url.href);
    return PNG.sync.read(await page.screenshot({ path: join(output, `${name}.png`) }));
  }

  async function overlay(id, reference, comparison) {
    const { overlay } = comparePixels(reference, comparison, [0, 0, reference.width, reference.height], 1);
    await writeFile(join(output, `${id}-diff.png`), PNG.sync.write(overlay));
  }
} finally {
  await browser.close();
}

function inspectProbes(id, png) {
  const results = probes.map(([label, x, y, gray]) => {
    const offset = (y * png.width + x) * 4;
    const expected = [gray, gray, gray, 255];
    const observed = [...png.data.subarray(offset, offset + 4)];
    return { label, x, y, expected, observed, passed: observed.every((value, index) => value === expected[index]) };
  });
  report.cases.push({ id, probes: results, passed: results.every(result => result.passed) });
}

report.passed = report.cases.every(result => result.passed !== false);
await writeFile(join(output, 'report.json'), `${JSON.stringify(report, null, 2)}\n`);
if (!report.passed) process.exitCode = 1;
