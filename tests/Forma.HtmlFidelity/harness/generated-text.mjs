import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { chromium } from 'playwright';

const fixtures = new URL('../../Forma.Xaml.Build.Integration/Views/', import.meta.url);
const expected = JSON.parse(await readFile(new URL('generated-text.json', fixtures), 'utf8'));
const browser = await chromium.launch({ args: ['--disable-gpu'] });
try {
  const page = await browser.newPage({ offline: true });
  await page.goto(new URL('GeneratedText.html', fixtures).href);
  const cdp = await page.context().newCDPSession(page);
  const { strings, documents: [{ nodes, layout, textBoxes }] } = await cdp.send('DOMSnapshot.captureSnapshot', {
    computedStyles: [],
  });
  for (const [id, text] of Object.entries(expected)) {
    const host = nodes.attributes.findIndex(attributes => attributes.some((name, i) =>
      i % 2 === 0 && strings[name] === 'id' && strings[attributes[i + 1]] === id));
    assert.notEqual(host, -1, id);
    // Snapshot node order places both pseudo-elements before the DOM children.
    // Use the laid-out text fragments in visual order for this single-line LTR fixture.
    const fragments = textBoxes.layoutIndex.flatMap((index, i) => {
      const node = layout.nodeIndex[index];
      if (nodes.parentIndex[node] !== host) return [];
      const [x, y] = textBoxes.bounds[i];
      const start = textBoxes.start[i];
      const content = strings[layout.text[index]].slice(start, start + textBoxes.length[i]);
      return [{ x, y, content }];
    });
    const rendered = fragments.sort((a, b) => a.y - b.y || a.x - b.x)
      .map(fragment => fragment.content).join('');
    assert.equal(rendered, text, id);
    console.log(`${id}: ${JSON.stringify(rendered)}`);
  }
  console.log(`Chromium ${browser.version()}`);
} finally {
  await browser.close();
}
