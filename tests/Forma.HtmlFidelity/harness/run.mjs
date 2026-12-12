import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { cp, mkdir, readFile, readdir, stat, writeFile } from 'node:fs/promises';
import { basename, dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { chromium } from 'playwright';
import { PNG } from 'pngjs';
import { compileFixture } from './compile.mjs';
import { compareGeometry, comparePixels, measureGlow } from './compare.mjs';
import { inspectDom, platformFonts, renderCanvases } from './browser.mjs';

const here = dirname(fileURLToPath(import.meta.url));
const fixtures = resolve(here, '../fixtures');
const [output, host, rid, assetsPath] = process.argv.slice(2);
const policy = JSON.parse(await readFile(join(here, 'tolerances.json'), 'utf8'));
const cases = [
  { name: 'map-wide-pointer', fixture: 'map', width: 960, height: 590, mode: 'pointer' },
  { name: 'map-wide-controller', fixture: 'map', width: 960, height: 590, mode: 'controller' },
  { name: 'map-compact-pointer', fixture: 'map', width: 570, height: 840, mode: 'pointer' },
  { name: 'map-compact-controller', fixture: 'map', width: 570, height: 840, mode: 'controller' },
  ...[18, 60, 104].map(speed => ({ name: `dial-${speed}`, fixture: 'dial', width: 960, height: 240, mode: 'pointer', speed })),
];
const browser = await chromium.launch({ args: ['--force-color-profile=srgb'] });
const image = file => readFile(file).then(PNG.sync.read);
async function writeJson(file, object) {
  await writeFile(file, JSON.stringify(object, null, 2) + '\n');
}

async function browserCapture(spec, html, out, needGlowControl) {
  const sample = JSON.parse(await readFile(join(dirname(html), 'sample.json'), 'utf8'));
  const page = await browser.newPage({
    viewport: { width: spec.width, height: spec.height },
    deviceScaleFactor: 1,
    locale: 'en-US',
  });
  try {
    await page.goto(pathToFileURL(html).href);
    await page.evaluate(({ mode, speed, map }) => {
      document.documentElement.dataset.mode = mode;
      if (speed !== undefined) document.getElementById('speed').textContent = String(speed);
      else {
        document.getElementById('selected').textContent = map.name;
        document.getElementById('map-name').textContent = map.name;
        document.getElementById('dimensions').textContent = `${map.width} × ${map.height}`;
      }
      return document.fonts.ready.then(() => undefined);
    }, { ...spec, map: sample.map });
    if (spec.mode === 'controller') {
      await page.keyboard.press('Tab');
      await page.keyboard.press('Tab');
    }
    await page.evaluate(renderCanvases, { speed: spec.speed ?? 0, sample });
    const metrics = await page.evaluate(inspectDom);
    await platformFonts(page, metrics);
    await writeJson(join(out, 'browser.json'), metrics);
    await page.screenshot({ path: join(out, 'browser.png'), omitBackground: true, animations: 'disabled' });
    if (needGlowControl) {
      await page.evaluate(renderCanvases, { speed: spec.speed, sample, glow: false });
      await page.screenshot({ path: join(out, 'browser-no-glow.png'), omitBackground: true, animations: 'disabled' });
      await page.evaluate(renderCanvases, { speed: spec.speed, sample });
      await page.evaluate(async () => {
        const image = new Image();
        image.src = 'assets/race-frame.png';
        await image.decode();
        Object.assign(document.documentElement.style, { backgroundImage: 'url("assets/race-frame.png")', backgroundSize: '100vw 100vh' });
      });
      await page.screenshot({ path: join(out, 'browser-composited.png'), animations: 'disabled' });
    }
    return metrics;
  } finally {
    await page.close();
  }
}

async function runCase(spec, source = fixtures, mutation = '') {
  const out = join(output, spec.name);
  await mkdir(out, { recursive: true });
  const html = join(source, spec.fixture + '.html');
  const compiled = join(out, 'compiled.json');
  await writeJson(compiled, await compileFixture(html));
  const needsGlow = spec.fixture === 'dial';
  const expected = await browserCapture(spec, html, out, needsGlow);
  const nativePng = join(out, 'forma.png');
  const nativeJson = join(out, 'forma.json');
  execFileSync(host, [compiled, source, nativePng, nativeJson, spec.width, spec.height, spec.mode, spec.speed ?? 0, mutation].map(String),
    { stdio: 'inherit' });
  const actual = JSON.parse(await readFile(nativeJson, 'utf8'));
  const [browserImage, formaImage] = await Promise.all([image(join(out, 'browser.png')), image(nativePng)]);
  const failures = compareGeometry(expected, actual, policy);
  const crop = expected.boxes[needsGlow ? 'speed-card' : 'picker'].bounds;
  if (crop[0] < 0 || crop[1] < 0 || crop[0] + crop[2] > spec.width || crop[1] + crop[3] > spec.height)
    failures.push({ kind: 'fixture-viewport', bounds: crop });
  const pixels = comparePixels(browserImage, formaImage, crop, policy.differencePixelThreshold);
  await writeFile(join(out, 'difference.png'), PNG.sync.write(pixels.overlay));
  if (pixels.meanError > (needsGlow ? policy.dialCropMeanError : policy.mapCropMeanError))
    failures.push({ kind: 'paint', meanError: pixels.meanError });
  let glowSignal = null;
  let canvasError = null;
  let compositeError = null;
  if (needsGlow) {
    const canvas = expected.boxes['speed-dial'].bounds;
    const control = await image(join(out, 'browser-no-glow.png'));
    glowSignal = measureGlow(browserImage, control, formaImage, canvas);
    canvasError = comparePixels(browserImage, formaImage, canvas, policy.differencePixelThreshold).meanError;
    if (canvasError > policy.dialCanvasMeanError) failures.push({ kind: 'canvas', meanError: canvasError });
    if (glowSignal < policy.minimumGlowSignal) failures.push({ kind: 'missing-glow', glowSignal });
    const [browserComposite, formaComposite] = await Promise.all([
      image(join(out, 'browser-composited.png')), image(join(out, 'forma-composited.png')),
    ]);
    const composite = comparePixels(browserComposite, formaComposite, crop, policy.differencePixelThreshold);
    await writeFile(join(out, 'difference-composited.png'), PNG.sync.write(composite.overlay));
    compositeError = composite.meanError;
    if (compositeError > policy.dialCropMeanError) failures.push({ kind: 'composite', meanError: compositeError });
  }
  const result = {
    ...spec, passed: failures.length === 0, failures,
    pixels: { meanError: pixels.meanError, differenceRatio: pixels.differenceRatio, canvasError, glowSignal, compositeError },
    canvasBackend: actual.canvasBackend,
    thorvgLinkMode: actual.thorvgLinkMode,
    benchmark: { redrawMilliseconds: actual.redrawMilliseconds, managedBytesPerRedraw: actual.allocatedBytes,
      svgRasterizations: actual.svgRasterizations },
    artifactDirectory: spec.name,
  };
  await writeJson(join(out, 'result.json'), result);
  if (!mutation)
    console.log(`${result.passed ? 'PASS' : 'FAIL'} ${spec.name}  error ${pixels.meanError.toFixed(3)}`, failures.map(x => x.kind + (x.id ? ':' + x.id : '')).join(', '));
  return { result, expected, actual, nativePng };
}

try {
  const results = [];
  for (const spec of cases) results.push((await runCase(spec)).result);
  const mutations = [];
  for (const [name, spec, expectedKind] of [
    ['shift-preview', cases[0], 'bounds'],
    ['fallback-font', cases[0], 'font'],
    ['missing-glow', cases[5], 'missing-glow'],
  ]) {
    const { result } = await runCase({ ...spec, name: `mutation-${name}` }, fixtures, name);
    const detected = result.failures.some(failure => failure.kind === expectedKind);
    mutations.push({ name, expectedKind, detected, result });
    console.log(`${detected ? 'DETECTED' : 'MISSED'} ${name} mutation via ${expectedKind}`);
  }

  const editedSource = join(output, 'edited-source');
  await cp(fixtures, editedSource, { recursive: true });
  const css = join(editedSource, 'fixture.css');
  const original = await readFile(css, 'utf8');
  const changed = original.replace('--surface: #091322;', '--surface: #263754;');
  if (original === changed) throw new Error('The shared CSS edit did not apply');
  await writeFile(css, changed);
  const edited = await runCase({ ...cases[0], name: 'shared-css-edit' }, editedSource);
  const beforeBrowser = await image(join(output, cases[0].name, 'browser.png'));
  const beforeForma = await image(join(output, cases[0].name, 'forma.png'));
  const afterBrowser = await image(join(output, edited.result.artifactDirectory, 'browser.png'));
  const afterForma = await image(edited.nativePng);
  const sample = png => Array.from(png.data.subarray((40 * png.width + 43) * 4, (40 * png.width + 43) * 4 + 4));
  const cssEdit = {
    result: edited.result,
    browser: { before: sample(beforeBrowser), after: sample(afterBrowser) },
    forma: { before: sample(beforeForma), after: sample(afterForma) },
  };
  const matchesColors = JSON.stringify(cssEdit.browser) === JSON.stringify(cssEdit.forma);
  cssEdit.passed = matchesColors && cssEdit.browser.before.join() !== cssEdit.browser.after.join() && edited.result.passed;

  const files = (await readdir(dirname(host), { withFileTypes: true })).filter(entry => entry.isFile()).map(entry => entry.name);
  const packagedBuildTools = files.filter(file => /playwright|browser|html\.compiler|xaml\.compiler|cecil|hotreload/i.test(file));
  const assets = JSON.parse(await readFile(assetsPath, 'utf8'));
  const skiaPackages = Object.keys(assets.libraries).filter(name => /skia/i.test(name));
  const skiaFiles = files.filter(file => /skia/i.test(file));
  const publishLines = (await readFile(join(output, 'publish.log'), 'utf8')).split('\n');
  const diagnostics = publishLines.filter(line => /\b(warning|error)\s+[A-Z]{2,}\d+:/i.test(line));
  const linkerDiagnostics = publishLines.filter(line => /\bld: (warning|error):/i.test(line)).map(line => line.trim());
  const runtimeFiles = await Promise.all(files.filter(file => file === basename(host) || /\.(dylib|so|dll)$/.test(file))
    .map(async file => ({ path: file, bytes: (await stat(join(dirname(host), file))).size })));
  const inputs = ['map.html', 'dial.html', 'fixture.css', 'sample.json', 'assets/Exo2-Variable.ttf',
    'assets/Orbitron-Regular.ttf', 'assets/race-frame.png'];
  const inputHashes = Object.fromEntries(await Promise.all(inputs.map(async file => [file,
    createHash('sha256').update(await readFile(join(fixtures, file))).digest('hex')])));
  const passed = results.every(result => result.passed) && mutations.every(mutation => mutation.detected) && cssEdit.passed &&
    diagnostics.length === 0 && packagedBuildTools.length === 0 && skiaPackages.length === 0 && skiaFiles.length === 0;
  const report = {
    passed, browser: browser.version(), inputHashes, policy, results, mutations, cssEdit,
    publish: {
      runtime: rid,
      canvasBackend: results[0].canvasBackend,
      thorvgLinkMode: results[0].thorvgLinkMode,
      nativeExecutable: basename(host),
      bytes: (await stat(host)).size,
      runtimeFiles, runtimeBytes: runtimeFiles.reduce((total, file) => total + file.bytes, 0),
      diagnostics, linkerDiagnostics, packagedBuildTools, skiaPackages, skiaFiles,
    },
  };
  await writeJson(join(output, 'report.json'), report);
  console.log(`\n${passed ? 'PASS' : 'FAIL'} report: ${join(output, 'report.json')}`);
  process.exitCode = passed ? 0 : 1;
} finally {
  await browser.close();
}
