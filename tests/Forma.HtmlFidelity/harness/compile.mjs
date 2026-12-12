import { readFile } from 'node:fs/promises';
import { dirname, resolve } from 'node:path';
import { parse } from 'parse5';
import postcss from 'postcss';
import selectorParser from 'postcss-selector-parser';

const supportedElements = new Set(['html', 'body', 'main', 'header', 'nav', 'section', 'div', 'h1', 'h2', 'p', 'button', 'canvas', 'output']);
const supportedProperties = new Set([
  'align-items', 'background-color', 'border', 'border-top', 'border-bottom', 'border-color', 'border-radius',
  'box-shadow', 'box-sizing', 'color', 'display', 'font-family', 'font-size', 'font-weight', 'gap',
  'grid-template-columns', 'height', 'letter-spacing', 'line-height', 'margin', 'margin-top',
  'max-height', 'max-width', 'min-height', 'min-width', 'outline', 'outline-offset', 'overflow', 'padding', 'padding-bottom',
  'padding-top', 'text-align', 'text-shadow', 'white-space', 'width',
]);

export async function compileFixture(htmlPath) {
  const document = parse(await readFile(htmlPath, 'utf8'));
  const html = document.childNodes.find(node => node.tagName === 'html');
  const head = html.childNodes.find(node => node.tagName === 'head');
  const stylesheet = head.childNodes.find(node => node.tagName === 'link' &&
    node.attrs.some(attribute => attribute.name === 'rel' && attribute.value === 'stylesheet'));
  const cssPath = resolve(dirname(htmlPath), stylesheet.attrs.find(attribute => attribute.name === 'href').value);
  const css = postcss.parse(await readFile(cssPath, 'utf8'), { from: cssPath });
  const fonts = {};
  const rules = [];

  function addRules(nodes, maximumWidth = null) {
    for (const rule of nodes) {
      if (rule.type === 'comment') continue;
      if (rule.type === 'atrule' && rule.name === 'media') {
        const match = /^\(max-width:\s*(\d+)px\)$/.exec(rule.params);
        if (!match || maximumWidth !== null) throw rule.error('Expected one max-width query');
        addRules(rule.nodes, Number(match[1]));
        continue;
      }
      if (rule.type === 'atrule' && rule.name === 'font-face') {
        const declarations = Object.fromEntries(rule.nodes.map(({ prop, value }) => [prop, value]));
        const asset = /^url\((assets\/[\w.-]+)\)$/.exec(declarations.src);
        if (!asset) throw rule.error('Expected a bundled font asset');
        fonts[declarations['font-family']] = asset[1];
        continue;
      }
      if (rule.type !== 'rule') throw rule.error('Unsupported fixture CSS construct');
      for (const selector of selectorParser().astSync(rule.selector).nodes) {
        const parts = [[]];
        let id = 0;
        let classLike = 0;
        let tag = 0;
        for (const test of selector.nodes) {
          if (test.type === 'combinator' && test.value === ' ') {
            parts.push([]);
            continue;
          }
          if (test.type === 'id') id++;
          else if (['attribute', 'class', 'pseudo'].includes(test.type)) classLike++;
          else if (test.type === 'tag') tag++;
          else if (test.type !== 'universal') throw rule.error(`Unsupported selector ${test}`);
          if (test.type === 'pseudo' && ![':root', ':focus-visible'].includes(test.value))
            throw rule.error(`Unsupported pseudo-class ${test}`);
          if (test.type === 'attribute' && test.operator !== '=')
            throw rule.error(`Expected an equality selector: ${test}`);
          parts.at(-1).push({ kind: test.type, name: test.attribute ?? test.value, value: test.type === 'attribute' ? test.value : null });
        }
        const properties = {};
        for (const declaration of rule.nodes.filter(entry => entry.type === 'decl')) {
          if (declaration.important) throw declaration.error('Important declarations are outside this experiment');
          if (!supportedProperties.has(declaration.prop) && !declaration.prop.startsWith('--'))
            throw declaration.error('Property is outside the Phase 0 rendering profile');
          if (declaration.prop === 'box-sizing' && declaration.value !== 'border-box')
            throw declaration.error('The Phase 0 fixture requires border-box sizing');
          properties[declaration.prop] = declaration.value;
        }
        rules.push({ parts, maximumWidth, properties, specificity: [id, classLike, tag] });
      }
    }
  }

  function element(node) {
    if (!supportedElements.has(node.tagName)) throw new Error(`Element <${node.tagName}> is outside the Phase 0 rendering profile`);
    const children = node.childNodes ?? [];
    return {
      tag: node.tagName,
      attributes: Object.fromEntries(node.attrs.map(({ name, value }) => [name, value])),
      text: children.filter(child => child.nodeName === '#text').map(child => child.value).join('').trim().replace(/\s+/g, ' '),
      children: children.filter(child => child.tagName && child.tagName !== 'head').map(element),
    };
  }

  addRules(css.nodes);
  rules.sort((a, b) => a.specificity[0] - b.specificity[0] || a.specificity[1] - b.specificity[1] || a.specificity[2] - b.specificity[2]);
  return { root: element(html), rules, fonts };
}
