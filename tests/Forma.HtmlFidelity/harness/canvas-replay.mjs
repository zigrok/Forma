import { readFile, writeFile } from 'node:fs/promises';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { chromium } from 'playwright';
import { PNG } from 'pngjs';
import { comparePixels } from './compare.mjs';

const here = dirname(fileURLToPath(import.meta.url));
const fixturePath = resolve(here, '../../Forma.CanvasReplayFixture');
const [outputArgument, ...targets] = process.argv.slice(2);
const browserOnly = targets.length === 1 && targets[0] === '--browser-only';
if (!outputArgument || (!browserOnly && (targets.length === 0 || targets.some(target => target.startsWith('--')))))
  throw new Error('Expected an output directory and runtime labels or --browser-only.');
const runtimeLabels = browserOnly ? [] : targets;
const output = resolve(outputArgument);
const fixture = JSON.parse(await readFile(join(fixturePath, 'commands.json'), 'utf8'));
const fontBytes = fixture.font ? await readFile(join(fixturePath, fixture.font.file), 'utf8') : null;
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
  // Canvas 2D: https://html.spec.whatwg.org/multipage/canvas.html#transformations
  // The clip stays where it was set, restore retrieves both clip and transform,
  // and the element's backing surface starts at its own nonzero document origin.
  'relative-transform': [[30,12,'ff0000'],[20,12,backdrop],[36,12,backdrop],
    [6,28,'00ff00'],[26,32,backdrop],[2,2,'0000ff'],[-1,2,backdrop]],
  // https://html.spec.whatwg.org/multipage/canvas.html#line-styles
  'solid-stroke-joins': [[17,9,'ff0000'],[20,6,'ff0000'],[4,10,backdrop],
    [37,8,'00ff00'],[36,6,backdrop],[53,10,'00ff00'],[56,10,backdrop],
    [77,9,'0000ff'],[80,6,backdrop],[62,10,'0000ff'],
    [11,31,'ffff00'],[8,28,backdrop],[39,31,'00ffff'],[36,28,'00ffff']],
  // https://html.spec.whatwg.org/multipage/canvas.html#path2d-objects
  // https://html.spec.whatwg.org/multipage/canvas.html#drawing-paths-to-the-canvas
  'path-fill-and-clip': [
    [12,12,'ff0000'], [5,11,backdrop], [12,18,backdrop],
    [36,12,'00ff00'], [29,12,'00ff00'],
    [60,12,backdrop], [53,12,'0000ff'],
    [84,12,backdrop], [77,12,'ffff00'],
    [12,36,'ff0000'], [5,35,backdrop], [12,42,backdrop],
    [36,36,'00ff00'], [29,36,'00ff00'], [29,29,backdrop], [24,36,backdrop],
    [60,36,backdrop], [53,36,'0000ff'], [53,29,backdrop], [48,36,backdrop],
  ],
  // https://html.spec.whatwg.org/multipage/canvas.html#dom-canvasgradient-addcolorstop
  // Padding, both sides of duplicate stops, interpolation, and a reflected fill.
  'opaque-horizontal-gradient-stops': [[3,12,backdrop], [8,12,'ff0000'], [35,12,'ff0000'],
    [36,12,'00e000'], [42,12,'00e000'], [48,12,'00627e'], [56,12,'0000e0'], [68,12,backdrop],
    [53,36,backdrop], [56,36,'0000e0'], [69,36,'00e000'], [70,36,'ff0000'],
    [84,36,'ff0000'], [86,36,backdrop]],
  // https://html.spec.whatwg.org/multipage/canvas.html#dom-context-2d-clearrect
  'clear-transformed-and-clipped': [
    [19,16,'ff0000'], [20,16,backdrop], [43,16,backdrop], [44,16,'ff0000'],
    [20,9,'ff0000'], [20,10,backdrop], [20,40,'ff0000'],
    [23,24,backdrop], [24,24,'ff0000'], [31,24,'ff0000'], [32,24,backdrop],
    [69,12,backdrop], [78,18,'0000ff'], [82,18,'0000ff'], [82,12,'ff0000'],
    [48,2,'ff0000'], [-1,45,backdrop], [0,45,backdrop], [6,45,'ff0000'], [0,43,'ff0000'],
  ],
  // https://www.w3.org/TR/compositing-1/#porterduffcompositingoperators_dstout
  // One and two fractional erasures must retain less color and alpha; full erase exposes the parent.
  'destination-out-path': [
    [19,16,'ff0000'], [20,16,'af0b11'], [31,16,'af0b11'], [32,16,'7a121c'],
    [43,16,'7a121c'], [44,16,'ff0000'], [20,9,'ff0000'], [20,40,'ff0000'],
    [23,24,'af0b11'], [24,24,'ff0000'], [31,24,'ff0000'], [32,24,'7a121c'],
    [63,12,'ff0000'], [64,12,backdrop], [79,12,backdrop], [80,12,'ff0000'],
    [78,18,'0000ff'], [48,2,'ff0000'], [-1,45,backdrop], [0,45,backdrop], [6,45,'ff0000'],
  ],
  // https://html.spec.whatwg.org/multipage/canvas.html#drawing-images
  // The edge probes exclude the magenta border; probes at the color split require nearest sampling.
  'opaque-bitmap-nearest-crop': [[7,6,backdrop], [8,5,backdrop], [8,6,'ff0000'],
    [19,13,'ff0000'], [20,13,'00ff00'], [19,14,'0000ff'], [20,14,'ffff00'],
    [31,21,'ffff00'], [32,21,backdrop], [31,22,backdrop],
    [47,27,backdrop], [48,27,'00ff00'], [59,34,'00ff00'], [60,34,'ff0000'],
    [59,35,'ffff00'], [60,35,'0000ff'], [71,42,'0000ff'], [72,42,backdrop]],
  // https://html.spec.whatwg.org/multipage/canvas.html#shadows
  // The fill covers its shadow; the offset ignores the transform and the source can lie outside the clip.
  'opaque-rectangle-hard-shadow': [[12,8,'ff0000'], [19,13,'ff0000'], [19,18,'00ff00'],
    [33,15,'00ff00'], [34,15,backdrop], [17,18,backdrop], [29,20,backdrop],
    [44,9,'ffff00'], [50,14,backdrop], [12,33,backdrop], [25,34,backdrop], [26,29,'0000ff'],
    [33,35,'0000ff'], [34,34,backdrop], [28,36,backdrop], [39,31,'ffff00'],
    [54,26,'ffff00'], [62,31,backdrop]],
  // https://html.spec.whatwg.org/multipage/canvas.html#drawing-text-to-the-bitmap
  // Exact probes use fully covered ink and background outside Chromium's one-pixel edge fringe.
  'opaque-text-line-anchors': [[8,10,backdrop], [10,8,'ff0000'], [13,8,backdrop],
    [15,17,'ff0000'], [19,12,'ff0000'], [23,19,'ff0000'], [25,16,backdrop], [20,20,backdrop],
    [37,9,backdrop], [39,8,'00ff00'], [40,17,'00ff00'], [43,10,backdrop],
    [48,12,'00ff00'], [52,19,'00ff00'], [54,15,backdrop],
    [68,30,backdrop], [70,28,'0000ff'], [74,30,backdrop], [75,37,'0000ff'],
    [79,32,'0000ff'], [83,39,'0000ff'], [85,38,backdrop]],
  // https://html.spec.whatwg.org/multipage/canvas.html#dom-context-2d-arc
  // https://html.spec.whatwg.org/multipage/canvas.html#dom-context-2d-ellipse
  'angle-based-arcs': [
    [14,13,'ff0000'], [16,16,'ff0000'], [14,10,backdrop], [11,15,backdrop],
    [48,13,'00ff00'], [52,9,'00ff00'], [55,15,'00ff00'], [52,17,'00ff00'], [45,13,backdrop],
    [72,9,'0000ff'], [72,18,'0000ff'], [71,14,'0000ff'], [78,14,backdrop], [73,22,backdrop],
    [53,33,'00ffff'], [53,37,backdrop], [49,33,backdrop],
    [27,37,'ffff00'], [25,40,'ffff00'], [28,41,'ffff00'], [22,41,backdrop], [30,39,backdrop], [28,34,backdrop],
    [8,31,'ff00ff'], [11,35,'ff00ff'], [14,34,backdrop], [9,39,backdrop],
  ],
  // https://html.spec.whatwg.org/multipage/canvas.html#dom-canvasgradient-addcolorstop
  // At 0 the outgoing stop is visible; at 1 the incoming stop determines the ramp.
  'opaque-gradient-stop-boundaries': [[7,12,backdrop], [8,12,'e00000'], [20,12,'e00000'],
    [39,12,'e00000'], [40,12,'00e000'], [55,12,'00e000'], [63,12,'00e000'],
    [68,12,'00627e'], [71,12,'000ed2'], [72,12,backdrop],
    [7,32,backdrop], [8,32,'00ffff'], [22,32,'00ffff'], [37,32,'00ffff'], [38,32,backdrop]],
};

const browser = await chromium.launch({ args: ['--force-color-profile=srgb'] });
const report = { browser: browser.version(), policy, browserProbes: {}, cases: {} };
try {
  const page = await browser.newPage({ viewport: { width, height }, deviceScaleFactor: 1 });
  await page.goto(pathToFileURL(join(fixturePath, 'ReplayView.html')).href);
  await page.addStyleTag({ content: 'body { margin: ' + oy + 'px 0 0 ' + ox + 'px; background: #102032; } canvas { display: block; }' });
  await page.addScriptTag({ path: join(fixturePath, 'browser-replay.js') });
  report.fontMetrics = await page.evaluate(async ({ fixture: { paths, commands, canvas, bitmap, font }, fontBytes }) => {
    const element = document.querySelector('canvas');
    const image = bitmap ? createReplayBitmap(bitmap) : undefined;
    let textFont;
    let metrics = null;
    if (font) {
      const name = 'Forma Canvas Probe';
      const face = new FontFace(name, Uint8Array.from(atob(fontBytes), ch => ch.charCodeAt(0)));
      document.fonts.add(await face.load());
      textFont = `${font.size}px "${name}"`;
      const context = element.getContext('2d');
      context.font = textFont;
      context.textAlign = 'left';
      context.textBaseline = 'alphabetic';
      const measured = context.measureText(font.probeText);
      metrics = Object.fromEntries(Object.keys(font.metrics).map(key => [key, measured[key]]));
    }
    window.renderSample = sample => {
      [element.width, element.height] = canvas;
      const replay = createCanvasReplay(paths, sample.commands ?? commands, image, textFont);
      replay(element.getContext('2d'), { sample: sample.matrix });
    };
    return metrics;
  }, { fixture, fontBytes });
  for (const sample of fixture.cases) {
    const id = sample.id;
    await page.evaluate(sample => window.renderSample(sample), sample);
    const browserFrame = PNG.sync.read(await page.screenshot({ path: join(output, 'browser-' + id + '.png') }));
    const browserProbes = probes[id].map(([x, y, expected]) => ({ x, y, expected, browser: colorAt(browserFrame, x, y) }));
    report.browserProbes[id] = browserProbes;
    const results = {};
    for (const runtime of runtimeLabels) {
      const frame = PNG.sync.read(await readFile(join(output, runtime + '-' + id + '.png')));
      const { overlay, ...metrics } = comparePixels(browserFrame, frame, crop, policy.differencePixelThreshold);
      const sampled = browserProbes.map(probe => ({ ...probe, runtime: colorAt(frame, probe.x, probe.y) }));
      results[runtime] = { ...metrics, probes: sampled };
      await writeFile(join(output, runtime + '-' + id + '-diff.png'), PNG.sync.write(overlay));
    }
    report.cases[id] = results;
  }
} finally {
  await browser.close();
}

await writeFile(join(output, 'canvas-replay-report.json'), JSON.stringify(report, null, 2) + '\n');
for (const [key, expected] of Object.entries(fixture.font?.metrics ?? {})) {
  if (report.fontMetrics[key] !== expected)
    throw new Error(`Chromium Canvas text metric ${key}: expected ${expected}, got ${report.fontMetrics[key]}`);
}
for (const [id, samples] of Object.entries(report.browserProbes)) {
  const mismatch = samples.find(probe => probe.browser !== probe.expected);
  if (mismatch) throw new Error('Chromium ' + id + ' control pixel ' + JSON.stringify(mismatch));
  if (browserOnly) console.log(id, 'Chromium', `${samples.length}/${samples.length} probes passed`);
}
for (const [id, results] of Object.entries(report.cases)) {
  for (const [runtime, result] of Object.entries(results)) {
    const mismatch = result.probes.find(probe => probe.runtime !== probe.expected);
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
