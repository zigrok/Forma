import assert from "node:assert/strict";
import { fileURLToPath } from "node:url";
import { chromium } from "playwright";
import { PNG } from "pngjs";

const fixture = new URL("../../Forma.Xaml.Build.Integration/Views/SvgObjectFitView.html", import.meta.url);
const browser = await chromium.launch({ headless: true, args: ["--disable-gpu"] });
const observations = [];
try {
  for (const scale of [1, 1.25, 1.5, 1.75, 2, 2.5]) {
    const page = await browser.newPage({ viewport: { width: 320, height: 80 }, deviceScaleFactor: scale });
    try {
      await page.route(/^https?:/, route => route.abort());
      await page.goto(fixture.href);
      for (const [width, fit, roomyPaint] of [
        [320, "contain", [0, 4, 64, 32]],
        [200, "scale-down", [16, 12, 32, 16]],
        [320, "contain", [0, 4, 64, 32]],
      ]) {
        await page.setViewportSize({ width, height: 80 });
        const grid = await page.locator("main > div").boundingBox();
        for (const [id, offset, boxWidth] of [["Roomy", 0, 64], ["Narrow", 64, 16]]) {
          const image = await page.locator(`#${id}`).evaluate(async element => {
            await element.decode();
            const { x, y, width, height } = element.getBoundingClientRect();
            return { x, y, width, height, natural: [element.naturalWidth, element.naturalHeight],
              fit: getComputedStyle(element).objectFit };
          });
          assert.deepEqual(
            [image.x - grid.x, image.y - grid.y, image.width, image.height, image.natural, image.fit],
            [offset, 0, boxWidth, 40, [32, 16], fit], `${id} at ${width}px, ${scale}×`);
        }

        const pixels = PNG.sync.read(await page.screenshot({
          clip: { x: grid.x, y: grid.y, width: 80, height: 40 },
        }));
        assert.deepEqual([pixels.width, pixels.height], [80 * scale, 40 * scale]);
        const ink = [roomyPaint, [64, 16, 16, 8]].map(rect => rect.map(value => value * scale));
        for (let y = 0; y < pixels.height; y++) {
          for (let x = 0; x < pixels.width; x++) {
            const inside = ink.some(([left, top, w, h]) => x >= left && x < left + w && y >= top && y < top + h);
            const index = (y * pixels.width + x) * 4;
            const expected = inside ? [0x23, 0x80, 0xc0, 255] : [255, 255, 255, 255];
            assert.deepEqual([...pixels.data.subarray(index, index + 4)], expected,
              `${width}px at ${scale}×, pixel (${x}, ${y})`);
          }
        }
        observations.push({ width, scale, fit, roomyPaint, narrowPaint: [64, 16, 16, 8] });
      }
    } finally {
      await page.close();
    }
  }
  console.log(JSON.stringify({ chromium: browser.version(), fixture: fileURLToPath(fixture), observations }, null, 2));
} finally {
  await browser.close();
}
