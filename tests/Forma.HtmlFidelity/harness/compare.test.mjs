import assert from 'node:assert/strict';
import test from 'node:test';
import { PNG } from 'pngjs';
import { compareGeometry, comparePixels, measureGlow } from './compare.mjs';
import { compileFixture } from './compile.mjs';
import { fileURLToPath } from 'node:url';

const policy = { boundsCssPx: 1, fontSizeCssPx: 0.06 };
const reference = { focus: 'tile', boxes: { tile: { bounds: [5, 9, 20, 25], lines: ['One', 'two'], font: 'Exo 2', fontSize: 16 } } };

test('geometry, line breaking, font choice, and focus are independently measured', () => {
  assert.deepEqual(compareGeometry(reference, structuredClone(reference), policy), []);
  const changed = structuredClone(reference);
  changed.focus = null;
  Object.assign(changed.boxes.tile, { bounds: [8, 9, 20, 25], lines: ['One two'], font: 'Serif' });
  assert.deepEqual(compareGeometry(reference, changed, policy).map(error => error.kind), ['focus', 'bounds', 'line-breaks', 'font']);
});

test('fully transparent paint does not produce a pixel mismatch', () => {
  const one = new PNG({ width: 1, height: 1 });
  const two = new PNG({ width: 1, height: 1 });
  two.data[0] = 255;
  assert.equal(comparePixels(one, two, [0, 0, 1, 1], 20).meanError, 0);
});

test('glow metric distinguishes painted and missing glow against the browser control', () => {
  const clear = new PNG({ width: 1, height: 1 });
  const glow = new PNG({ width: 1, height: 1 });
  glow.data.set([0, 40, 60, 255]);
  assert.equal(measureGlow(glow, clear, glow, [0, 0, 1, 1]), 1);
  assert.equal(measureGlow(glow, clear, clear, [0, 0, 1, 1]), 0);
});

test('standard HTML compiles with the real selector, font, and breakpoint data intact', async () => {
  const path = fileURLToPath(new URL('../fixtures/map.html', import.meta.url));
  const fixture = await compileFixture(path);
  assert.equal(fixture.fonts.Exo, 'assets/Exo2-Variable.ttf');
  assert.equal(fixture.root.tag, 'html');
  assert.equal(fixture.root.children[0].children[0].attributes.id, 'picker');
  const grids = fixture.rules.filter(rule => rule.parts[0][0]?.name === 'map-layout');
  assert.deepEqual(grids.map(rule => [rule.maximumWidth, rule.properties['grid-template-columns']]), [
    [null, 'minmax(190px, 275px) minmax(0, 1fr)'], [760, 'minmax(0, 1fr)'],
  ]);
});
