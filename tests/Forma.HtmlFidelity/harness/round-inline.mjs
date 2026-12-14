import { readFile } from 'node:fs/promises';
import { chromium } from 'playwright';

const fixture = new URL('../../Forma.Xaml.Compiler.Tests/Fixtures/RoundInline.html', import.meta.url);
const font = new URL('../fixtures/assets/Exo2-Variable.ttf', import.meta.url);
const browser = await chromium.launch({ args: ['--disable-gpu'] });
try {
  const page = await browser.newPage({ offline: true });
  await page.setContent(await readFile(fixture, 'utf8'));
  await page.evaluate(async bytes => {
    const face = new FontFace('Exo Fixture', `url(data:font/ttf;base64,${bytes})`, { weight: '100 900' });
    document.fonts.add(await face.load());
    // The Forma host supplies this same family through its theme.
    document.body.style.fontFamily = face.family;
    await document.fonts.ready;
  }, (await readFile(font)).toString('base64'));

  const frames = [];
  for (const viewport of [360, 280, 360]) {
    await page.setViewportSize({ width: viewport, height: 100 });
    frames.push(await page.evaluate(() => {
      const row = document.querySelector('#RoundRow');
      const label = document.querySelector('#Round');
      const rowBox = row.getBoundingClientRect();
      const { x, y, width, height } = label.getBoundingClientRect();
      const afterStrong = label.lastChild;
      const slash = afterStrong.textContent.indexOf('/');
      const range = document.createRange();
      range.setStart(afterStrong, slash);
      range.setEnd(afterStrong, slash + 1);
      const broken = document.querySelector('#RoundBreak');
      const breakRow = document.querySelector('#BreakRow').getBoundingClientRect();
      const breakBox = broken.getBoundingClientRect();
      const words = ['ROUND', '04', 'SECTOR', '/'];
      const walker = document.createTreeWalker(broken, NodeFilter.SHOW_TEXT);
      const starts = {};
      while (walker.nextNode()) {
        const node = walker.currentNode;
        for (const word of words) {
          const start = node.textContent.indexOf(word);
          if (start < 0) continue;
          const character = document.createRange();
          character.setStart(node, start);
          character.setEnd(node, start + 1);
          const rect = character.getBoundingClientRect();
          starts[word] = { x: rect.left - breakBox.left, y: rect.top };
        }
      }
      const firstLineTop = starts.ROUND.y;
      for (const start of Object.values(starts)) start.y -= firstLineTop;
      return {
        viewport: innerWidth, rowWidth: rowBox.width, x: x - rowBox.x, y: y - rowBox.y, width, height,
        strongX: label.querySelector('strong').getBoundingClientRect().left - x,
        suffixX: range.getBoundingClientRect().left - x,
        text: label.innerText,
        hardBreak: {
          rowWidth: breakRow.width, x: breakBox.left - breakRow.left, y: breakBox.top - breakRow.top,
          width: breakBox.width, height: breakBox.height, starts, text: broken.innerText,
        },
      };
    }));
  }
  console.log(JSON.stringify({ chromium: browser.version(), frames }, null, 2));
} finally {
  await browser.close();
}
