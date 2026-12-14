import assert from 'node:assert/strict';
import { chromium } from 'playwright';

const fixture = new URL('../../Forma.Xaml.Compiler.Tests/Fixtures/NestedFocusWithin.html', import.meta.url);
const browser = await chromium.launch({ args: ['--disable-gpu'] });
try {
  const context = await browser.newContext({ offline: true, viewport: { width: 320, height: 240 } });
  const page = await context.newPage();
  await page.goto(fixture.href);

  await check('BODY', 0.25);
  await page.keyboard.press('Tab');
  await check('Inside', 0.75);
  await page.keyboard.press('Tab');
  await check('Outside', 0.25);
  await page.locator('#Inside').click();
  await check('Inside', 0.75);
  await page.locator('#Outside').click();
  await check('Outside', 0.25);
  console.log(`NestedFocusWithin passed in Chromium ${browser.version()}.`);

  async function check(focus, opacity) {
    const actual = await page.evaluate(() => ({
      focus: document.activeElement.id || document.activeElement.tagName,
      indicator: Number(getComputedStyle(document.getElementById('Indicator')).opacity),
      unrelated: Number(getComputedStyle(document.getElementById('Unrelated')).opacity),
    }));
    assert.deepEqual(actual, { focus, indicator: opacity, unrelated: 0.25 });
  }
} finally {
  await browser.close();
}
