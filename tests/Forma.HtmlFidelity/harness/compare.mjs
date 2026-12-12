import { PNG } from 'pngjs';

export function compareGeometry(browser, forma, policy) {
  const failures = [];
  if (browser.focus !== forma.focus) failures.push({ kind: 'focus', expected: browser.focus, actual: forma.focus });
  for (const id of new Set([...Object.keys(browser.boxes), ...Object.keys(forma.boxes)])) {
    const expected = browser.boxes[id];
    const actual = forma.boxes[id];
    if (!expected || !actual) {
      failures.push({ kind: 'visibility', id, expected: !!expected, actual: !!actual });
      continue;
    }
    const delta = expected.bounds.map((coordinate, index) => Math.abs(coordinate - actual.bounds[index]));
    if (Math.max(...delta) > policy.boundsCssPx)
      failures.push({ kind: 'bounds', id, expected: expected.bounds, actual: actual.bounds, delta });
    if (JSON.stringify(expected.lines) !== JSON.stringify(actual.lines))
      failures.push({ kind: 'line-breaks', id, expected: expected.lines, actual: actual.lines });
    if (expected.lines.length && expected.font !== actual.font)
      failures.push({ kind: 'font', id, expected: expected.font, actual: actual.font });
    if (expected.lines.length && Math.abs(expected.fontSize - actual.fontSize) > policy.fontSizeCssPx)
      failures.push({ kind: 'font-size', id, expected: expected.fontSize, actual: actual.fontSize });
  }
  return failures;
}

function range(image, box) {
  const [x, y, width, height] = box;
  return {
    left: Math.max(0, Math.floor(x)), right: Math.min(image.width, Math.ceil(x + width)),
    top: Math.max(0, Math.floor(y)), bottom: Math.min(image.height, Math.ceil(y + height)),
  };
}

function channel(image, offset, channelIndex) {
  const alpha = image.data[offset + 3];
  return channelIndex === 3 ? alpha : image.data[offset + channelIndex] * alpha / 255;
}

export function comparePixels(browser, forma, crop, threshold) {
  if (browser.width !== forma.width || browser.height !== forma.height) throw new Error('Unmatched image resolutions');
  const bounds = range(browser, crop);
  const overlay = new PNG({ width: browser.width, height: browser.height });
  let sum = 0, changed = 0, count = 0;
  for (let y = 0; y < browser.height; y++) {
    for (let x = 0; x < browser.width; x++) {
      const offset = (y * browser.width + x) * 4;
      const errors = [0, 1, 2, 3].map(c => Math.abs(channel(browser, offset, c) - channel(forma, offset, c)));
      const difference = Math.max(...errors);
      if (x >= bounds.left && x < bounds.right && y >= bounds.top && y < bounds.bottom) {
        sum += errors.reduce((total, item) => total + item, 0) / errors.length;
        changed += Number(difference >= threshold);
        count++;
      }
      for (let c = 0; c < 3; c++) overlay.data[offset + c] = difference >= threshold
        ? [255, 35, 136][c] : Math.round(channel(browser, offset, c) * .55);
      overlay.data[offset + 3] = 255;
    }
  }
  return { overlay, meanError: sum / count, differenceRatio: changed / count };
}

export function measureGlow(reference, noGlow, candidate, canvasBounds) {
  const bounds = range(reference, canvasBounds);
  let signal = 0, response = 0;
  for (let y = bounds.top; y < bounds.bottom; y++) {
    for (let x = bounds.left; x < bounds.right; x++) {
      const offset = (y * reference.width + x) * 4;
      for (let c = 0; c < 3; c++) {
        const base = channel(noGlow, offset, c);
        const expected = channel(reference, offset, c) - base;
        if (expected < 2) continue;
        response += expected * (channel(candidate, offset, c) - base);
        signal += expected * expected;
      }
    }
  }
  if (signal === 0) throw new Error('No glow visible in the browser control');
  return response / signal;
}
