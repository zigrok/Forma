import assert from 'node:assert/strict';
import { chromium } from 'playwright';

const fixture = new URL('../../Forma.Xaml.Build.Integration/Views/ScopedResponsiveToken.html', import.meta.url);
const browser = await chromium.launch({ args: ['--disable-gpu'] });
try {
  const context = await browser.newContext({ offline: true, viewport: { width: 361, height: 240 } });
  const page = await context.newPage();
  await page.goto(fixture.href);

  for (const [width, rescoped, nearer] of [[361, 0.75, 0.75], [360, 0.25, 0.375], [361, 0.75, 0.75]]) {
    await page.setViewportSize({ width, height: 240 });
    const actual = await page.evaluate(() =>
      ['Rescoped', 'Nearer', 'Pinned', 'Outside'].map(id => Number(getComputedStyle(document.getElementById(id)).opacity)));
    assert.deepEqual(actual, [rescoped, nearer, 0.5, 0.75], `Viewport width ${width}`);
  }
  console.log(`ScopedResponsiveToken passed in Chromium ${browser.version()}.`);
} finally {
  await browser.close();
}
