const view = document.querySelector('#CascadeHostState');
const buttons = Array.from(view.querySelectorAll('button'));

function applyLocale() {
  view.dataset.locale = document.documentElement.lang;
}

document.documentElement.lang = 'en-US';
applyLocale();
new MutationObserver(applyLocale).observe(document.documentElement, { attributeFilter: ['lang'] });
view.dataset.input = 'pointer';
view.addEventListener('pointerdown', () => { view.dataset.input = 'pointer'; });

let previousDown = false;
let previousUp = false;
function updateHost() {
  const density = devicePixelRatio >= 1.5 ? 'high' : 'normal';
  if (view.dataset.density !== density) view.dataset.density = density;

  const pad = Array.from(navigator.getGamepads()).find(device => device?.mapping === 'standard');
  const down = pad?.buttons[13].pressed ?? false;
  const up = pad?.buttons[12].pressed ?? false;
  if ((down && !previousDown) || (up && !previousUp)) {
    const index = buttons.indexOf(document.activeElement);
    const next = buttons[index + (down && !previousDown ? 1 : -1)];
    view.dataset.input = 'gamepad';
    next?.focus();
  }
  previousDown = down;
  previousUp = up;
  requestAnimationFrame(updateHost);
}
requestAnimationFrame(updateHost);
