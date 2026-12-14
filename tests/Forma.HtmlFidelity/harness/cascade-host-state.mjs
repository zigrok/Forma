import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { chromium } from 'playwright';

const start = performance.now();
const fixtures = new URL('../../Forma.Xaml.Build.Integration/Views/', import.meta.url);
const steps = JSON.parse(await readFile(new URL('cascade-host-state.json', fixtures), 'utf8'));
const viewport = { width: 400, height: 240 };
const browser = await chromium.launch({ args: ['--disable-gpu'] });
try {
  const page = await browser.newPage({ offline: true, viewport });
  await page.addInitScript(() => {
    const pad = { mapping: 'standard', buttons: Array.from({ length: 17 }, () => ({ pressed: false })) };
    window.padReads = 0;
    Object.defineProperty(navigator, 'getGamepads', {
      value: () => {
        window.padReads++;
        return [pad];
      },
    });
    window.setDpad = state => {
      pad.buttons[12].pressed = state === 'Up';
      pad.buttons[13].pressed = state === 'Down';
      return window.padReads;
    };
  });
  await page.goto(new URL('CascadeHostState.html', fixtures).href);
  const cdp = await page.context().newCDPSession(page);
  const ready = performance.now();
  let hostMs = 0;
  let checkMs = 0;
  let scale = 1;

  for (const [index, step] of steps.entries()) {
    const stepStart = performance.now();
    viewport.width = step.width ?? viewport.width;
    scale = step.scale ?? scale;
    if (step.scale !== undefined || step.width !== undefined) {
      await cdp.send('Emulation.setDeviceMetricsOverride', {
        ...viewport, deviceScaleFactor: scale, mobile: false,
      });
      await page.waitForFunction(({ expectedScale, expectedWidth }) =>
        devicePixelRatio === expectedScale && innerWidth === expectedWidth &&
        document.querySelector('main').dataset.density === (expectedScale >= 1.5 ? 'high' : 'normal'),
      { expectedScale: scale, expectedWidth: viewport.width });
    }
    if (step.locale !== undefined) {
      await page.evaluate(locale => { document.documentElement.lang = locale; }, step.locale);
      await page.waitForFunction(locale => document.querySelector('main').dataset.locale === locale, step.locale);
    }
    if (step.pointer !== undefined) await page.locator(`#${step.pointer}`).click();
    if (step.pad !== undefined) {
      assert.ok(['Down', 'Up', 'Neutral'].includes(step.pad));
      const previousReads = await page.evaluate(state => window.setDpad(state), step.pad);
      await page.waitForFunction(count => window.padReads > count, previousReads);
    }

    hostMs += performance.now() - stepStart;
    const checkStart = performance.now();
    const { actual, nearer, unchanged } = await page.evaluate(() => {
      const opacity = id => Number(getComputedStyle(document.getElementById(id)).opacity);
      const { width, height } = document.getElementById('First').getBoundingClientRect();
      return {
        actual: [document.activeElement.id, document.querySelector('main').dataset.input,
          opacity('Sample'), opacity('First'), opacity('Second')],
        nearer: opacity('Nearer'),
        unchanged: [opacity('Outside'), opacity('Third'), innerWidth, innerHeight, width, height],
      };
    });
    assert.deepEqual(actual, step.expected, `Step ${index}`);
    assert.deepEqual(unchanged, [0.75, 1, viewport.width, 240, 400, 32], `Unchanged controls and CSS viewport, step ${index}`);
    assert.equal(nearer, step.nearer, `Nearer sample, step ${index}`);
    checkMs += performance.now() - checkStart;
    console.log(`Cascade step ${index}: ${JSON.stringify(actual)}`);
    console.log(`Cascade inherited ${index}: ${nearer}`);
  }
  console.log(`Cascade timing ms: setup=${(ready - start).toFixed(3)} host=${hostMs.toFixed(3)} check=${checkMs.toFixed(3)}`);
  console.log(`CascadeHostState passed in Chromium ${browser.version()}.`);
} finally {
  await browser.close();
}
