export default {
  defaultTheme: 'light',
  start() {
    for (const inherited of document.querySelectorAll('dl.inheritedMembers')) {
      const list = inherited.querySelector('dd');
      if (!list) continue;
      const group = document.createElement('details');
      group.className = 'docs-inherited';
      const summary = document.createElement('summary');
      summary.textContent = `Inherited members (${list.children.length})`;
      group.append(summary, ...list.childNodes);
      inherited.replaceWith(group);
    }

    const search = document.querySelector('#search-query');
    if (search) {
      search.addEventListener('keydown', (event) => {
        if (event.key === 'Enter') event.preventDefault();
        if (event.key !== 'Escape') return;
        search.value = '';
        search.dispatchEvent(new Event('input'));
        search.blur();
      });

      document.addEventListener('keydown', (event) => {
        if (event.key !== '/' || event.metaKey || event.ctrlKey || event.altKey || search.disabled ||
            document.querySelector('#navpanel').getClientRects().length === 0 ||
            event.target.closest('input, textarea, select, [contenteditable]')) return;
        event.preventDefault();
        search.focus();
      });
    }

    const navbar = document.querySelector('#navbar');
    if (!navbar) return;

    // Docfx renders the theme picker asynchronously and replaces its markup when the theme changes.
    new MutationObserver(() => {
      const picker = navbar.querySelector('.icons .dropdown-toggle');
      if (!picker) return;
      picker.tabIndex = 0;
      picker.setAttribute('role', 'button');
      picker.setAttribute('aria-label', picker.title);
    }).observe(navbar, { childList: true, subtree: true });
    navbar.addEventListener('keydown', (event) => {
      if ((event.key === 'Enter' || event.key === ' ') && event.target.matches('.icons .dropdown-toggle')) {
        event.preventDefault();
        event.target.click();
      }
    });

    const root = new URL(document.querySelector('.navbar-brand').href);
    const route = location.pathname.slice(root.pathname.lastIndexOf('/') + 1);
    const section = route.startsWith('api/') ? 'api' : route === 'stories.html' ? 'stories' : 'guide';
    if (route && route !== 'index.html') {
      document.querySelector(`[data-section="${section}"]`)?.setAttribute('aria-current', 'true');
    }
  },
};
