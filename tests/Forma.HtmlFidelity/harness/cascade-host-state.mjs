import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { chromium } from 'playwright';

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

  for (const [index, step] of steps.entries()) {
    if (step.scale !== undefined) {
      await cdp.send('Emulation.setDeviceMetricsOverride', {
        ...viewport, deviceScaleFactor: step.scale, mobile: false,
      });
      await page.waitForFunction(scale =>
        devicePixelRatio === scale &&
        document.querySelector('main').dataset.density === (scale >= 1.5 ? 'high' : 'normal'), step.scale);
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

    const { actual, unchanged } = await page.evaluate(() => {
      const opacity = id => Number(getComputedStyle(document.getElementById(id)).opacity);
      const { width, height } = document.getElementById('First').getBoundingClientRect();
      return {
        actual: [document.activeElement.id, document.querySelector('main').dataset.input,
          opacity('Sample'), opacity('First'), opacity('Second')],
        unchanged: [opacity('Outside'), opacity('Third'), innerWidth, innerHeight, width, height],
      };
    });
    assert.deepEqual(actual, step.expected, `Step ${index}`);
    assert.deepEqual(unchanged, [0.75, 1, 400, 240, 400, 32], `Unchanged controls and CSS viewport, step ${index}`);
    console.log(`Cascade step ${index}: ${JSON.stringify(actual)}`);
  }
  console.log(`CascadeHostState passed in Chromium ${browser.version()}.`);
} finally {
  await browser.close();
}
