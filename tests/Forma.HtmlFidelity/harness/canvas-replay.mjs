import { readFile, writeFile } from 'node:fs/promises';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { chromium } from 'playwright';
import { PNG } from 'pngjs';
import { comparePixels } from './compare.mjs';

const here = dirname(fileURLToPath(import.meta.url));
const fixturePath = resolve(here, '../../Forma.CanvasReplayFixture');
const [outputArgument, ...runtimeLabels] = process.argv.slice(2);
if (!outputArgument || runtimeLabels.length === 0)
  throw new Error('Expected an output directory and at least one runtime label.');
const output = resolve(outputArgument);
const fixture = JSON.parse(await readFile(join(fixturePath, 'commands.json'), 'utf8'));
const [width, height] = fixture.viewport;
const [ox, oy] = fixture.origin;
const crop = [...fixture.origin, ...fixture.canvas];
const policy = { differencePixelThreshold: 22, meanErrorLimit: .35, differenceRatioLimit: .02 };
const backdrop = '102032';
const restored = '5fd6b2';
const stripe = '7b62d7';
const probes = {
  identity: [[14,20,backdrop],[8,20,stripe],[2,15,backdrop],[84,39,restored]],
  nonuniform: [[38,18,backdrop],[18,20,stripe],[12,20,backdrop],[84,39,restored]],
  reflected: [[42,18,backdrop],[26,20,stripe],[75,20,backdrop],[84,39,restored]],
  collapsed: [[8,20,stripe],[18,20,stripe],[45,20,backdrop],[84,39,restored]],
};

const browser = await chromium.launch({ args: ['--force-color-profile=srgb'] });
const report = { browser: browser.version(), policy, cases: {} };
try {
  const page = await browser.newPage({ viewport: { width, height }, deviceScaleFactor: 1 });
  await page.goto(pathToFileURL(join(fixturePath, 'ReplayView.html')).href);
  await page.addStyleTag({ content: 'body { margin: ' + oy + 'px 0 0 ' + ox + 'px; background: #102032; } canvas { display: block; }' });
  await page.addScriptTag({ path: join(fixturePath, 'browser-replay.js') });
  await page.evaluate(({ paths, commands, canvas }) => {
    const replay = createCanvasReplay(paths, commands);
    const element = document.querySelector('canvas');
    window.renderSample = matrix => {
      [element.width, element.height] = canvas;
      replay(element.getContext('2d'), { sample: matrix });
    };
  }, fixture);
  for (const sample of fixture.cases) {
    const id = sample.id;
    await page.evaluate(matrix => window.renderSample(matrix), sample.matrix);
    const browserFrame = PNG.sync.read(await page.screenshot({ path: join(output, 'browser-' + id + '.png') }));
    const results = {};
    for (const runtime of runtimeLabels) {
      const frame = PNG.sync.read(await readFile(join(output, runtime + '-' + id + '.png')));
      const { overlay, ...metrics } = comparePixels(browserFrame, frame, crop, policy.differencePixelThreshold);
      const sampled = probes[id].map(([x, y, expected]) => ({
        x, y, expected,
        browser: colorAt(browserFrame, x, y),
        runtime: colorAt(frame, x, y),
      }));
      results[runtime] = { ...metrics, probes: sampled };
      await writeFile(join(output, runtime + '-' + id + '-diff.png'), PNG.sync.write(overlay));
    }
    report.cases[id] = results;
  }
} finally {
  await browser.close();
}

await writeFile(join(output, 'canvas-replay-report.json'), JSON.stringify(report, null, 2) + '\n');
for (const [id, results] of Object.entries(report.cases)) {
  for (const [runtime, result] of Object.entries(results)) {
    const mismatch = result.probes.find(probe => probe.browser !== probe.expected || probe.runtime !== probe.expected);
    if (mismatch) throw new Error(runtime + ' ' + id + ' control pixel ' + JSON.stringify(mismatch));
    if (result.meanError > policy.meanErrorLimit || result.differenceRatio > policy.differenceRatioLimit)
      throw new Error(runtime + ' ' + id + ' exceeds the visual tolerance');
    console.log(id, runtime, result.meanError.toFixed(6), result.differenceRatio.toFixed(6));
  }
}

function colorAt(frame, x, y) {
  const offset = ((oy + y) * frame.width + ox + x) * 4;
  return frame.data.subarray(offset, offset + 3).toString('hex');
}
